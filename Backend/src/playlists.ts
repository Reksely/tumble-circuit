import { randomInt } from 'node:crypto';
import type { DB } from './db.js';
import type { LobbyOptions } from './lobbies.js';

export const publicModes = ['knockout','teams','grand_prix','endless','survival','battle'] as const;
export type PublicMode = typeof publicModes[number];
export const publicWaitMs = 20000;
// Indexed by Unity GameCatalog course id; a contract test checks both catalogs.
export const mapPlayerLimits = [32,24,32,12,16,16,24,12,8,12,16,16,24,12] as const;
// Courses 11-13 are released together with client protocol 5. A worker still on
// protocol 4 cannot accept a protocol 5 client at all, so the two halves can never
// disagree about how many maps exist; they must be deployed as one build.
export const releasedMapCount = 14;
export const releasedMap = (id: number) => Number.isInteger(id) && id >= 0 && id < releasedMapCount;
export function playlistCapacity(mode: string, playlist: number[]): number {
  if(!playlist.length||playlist.some(id=>!Number.isInteger(id)||id<0||id>=mapPlayerLimits.length))throw new Error('INVALID_PLAYLIST');
  return mode==='knockout'?mapPlayerLimits[playlist[0]]:Math.min(...playlist.map(id=>mapPlayerLimits[id]));
}
export function fitPlaylist(options: LobbyOptions): LobbyOptions {
  return {...options,maxPlayers:Math.min(options.maxPlayers,playlistCapacity(options.mode,options.playlist))};
}
export const races = [0,1,2,5,6,11,12].filter(releasedMap);
export const survival = [3,4,9,10,13].filter(releasedMap);
export function shuffle<T>(values: T[], pick: (max: number) => number = randomInt): T[] {
  const result = [...values];
  for (let i=result.length-1;i>0;i--) { const j=pick(i+1); [result[i],result[j]]=[result[j],result[i]]; }
  return result;
}
export function publicPlaylist(key: PublicMode, pick: (max: number) => number = randomInt): LobbyOptions { return fitPlaylist(drawPlaylist(key,pick)); }
function drawPlaylist(key: PublicMode, pick: (max: number) => number): LobbyOptions {
  const common = {maxPlayers:32,botFill:true,abilities:true};
  switch(key) {
    case 'teams': return {...common,mode:'teams',maxPlayers:16,teamCount:4,playlist:[shuffle(races,pick)[0],4]};
    case 'battle': return {...common,mode:'teams',maxPlayers:8,teamCount:2,playlist:[8]};
    case 'endless': return {...common,mode:'endless',maxPlayers:16,playlist:[4]};
    case 'survival': return {...common,mode:'knockout',maxPlayers:16,playlist:shuffle(survival,pick).slice(0,3)};
    case 'grand_prix': return {...common,mode:'grand_prix',playlist:shuffle([...races,...survival,7],pick).slice(0,3)};
    default: {
      const first=shuffle([...races,7],pick)[0];
      const second=shuffle([...races,...survival,7].filter(id=>id!==first),pick)[0];
      return {...common,mode:'knockout',playlist:[first,second,shuffle(survival.filter(id=>id!==second),pick)[0]]};
    }
  }
}

// DAILY ROTATION. The lineup a player can queue for is a pure function of the UTC day:
// every server and client derives the same set from the same date string, it changes at
// UTC midnight and nothing is persisted. A table would only add a second source of truth
// that a deploy or a missed seeding job could let drift from this code. Like mission
// periods (rewards.ts), a day's lineup expires; it never rolls over.
const curated: Record<PublicMode,{title:string;subtitle:string}> = {
  knockout:{title:'CLASSIC',subtitle:'Make the cut. Be the last courier standing.'},
  teams:{title:'TEAMS',subtitle:'Qualify together. Win as a team.'},
  grand_prix:{title:'GRAND PRIX',subtitle:'Score points across every round.'},
  endless:{title:'ENDLESS BLOCKS',subtitle:'Survive the blocks. Beat your time.'},
  survival:{title:'SURVIVAL',subtitle:'Three survival rounds. Outlast the field.'},
  battle:{title:'BLOOM BATTLE',subtitle:'Two teams of four. Keep your team alive.'},
};
export const rotationSize = 4;
export interface RotationMode extends LobbyOptions { key: PublicMode; title: string; subtitle: string }
// FNV-1a seeds mulberry32; both are fixed algorithms, so the draw for a date never changes
// across Node versions the way a library PRNG might.
export function seededPick(seed: string) {
  let a=2166136261;
  for(let i=0;i<seed.length;i++)a=Math.imul(a^seed.charCodeAt(i),16777619);
  return (max: number) => {
    a=a+0x6D2B79F5|0;let t=Math.imul(a^a>>>15,1|a);t=t+Math.imul(t^t>>>7,61|t)^t;
    return ((t^t>>>14)>>>0)%max;
  };
}
// Classic always leads so the main mode is never a day away; the rest of the lineup rotates.
export function dailyRotation(day: string): RotationMode[] {
  const pick=seededPick('rotation:'+day);
  const keys: PublicMode[]=['knockout',...shuffle(publicModes.filter(k=>k!=='knockout'),pick).slice(0,rotationSize-1)];
  return keys.map(key=>({key,...curated[key],...publicPlaylist(key,pick)}));
}
export async function rotationView(db: DB) {
  const r=(await db.query(`SELECT now() AS now,date_trunc('day',now() AT TIME ZONE 'UTC') AT TIME ZONE 'UTC' AS day,
    (date_trunc('day',now() AT TIME ZONE 'UTC')+interval '1 day') AT TIME ZONE 'UTC' AS ends`)).rows[0];
  const day=(r.day as Date).toISOString().slice(0,10);
  return {serverTime:(r.now as Date).toISOString(),day,endsAt:(r.ends as Date).toISOString(),modes:dailyRotation(day)};
}

export function poolCapacity(mode:string,pools:{maps:number[]}[]):number {
  const relevant=mode==='knockout'?pools.slice(0,1):pools;
  return Math.min(...relevant.flatMap(p=>p.maps.map(id=>playlistCapacity('grand_prix',[id]))));
}
export function drawPools(pools:{maps:number[]}[],pick=randomInt):number[] {
  const chosen:number[]=[];
  for(const pool of pools) {
    const fresh=pool.maps.filter(id=>!chosen.includes(id));
    const candidates=fresh.length?fresh:pool.maps;
    chosen.push(candidates[pick(candidates.length)]);
  }
  return chosen;
}

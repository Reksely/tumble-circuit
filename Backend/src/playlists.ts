import { randomInt } from 'node:crypto';
import type { LobbyOptions } from './lobbies.js';

export const publicModes = ['knockout','teams','grand_prix','endless','survival','battle'] as const;
export type PublicMode = typeof publicModes[number];
export const publicWaitMs = 20000;
// Indexed by Unity GameCatalog course id; a contract test checks both catalogs.
export const mapPlayerLimits = [32,24,32,12,16,16,24,12,8,12,16,16,24,12] as const;
// Courses 11-13 are authored but not yet coordinated with the live worker protocol.
// Their capacities stay in the table so the client and server catalogs remain in
// contract, while selection, matchmaking and validation stay on the released range
// until a coordinated protocol bump ships them.
export const releasedMapCount = 11;
export const releasedMap = (id: number) => Number.isInteger(id) && id >= 0 && id < releasedMapCount;
export function playlistCapacity(mode: string, playlist: number[]): number {
  if(!playlist.length||playlist.some(id=>!Number.isInteger(id)||id<0||id>=mapPlayerLimits.length))throw new Error('INVALID_PLAYLIST');
  return mode==='knockout'?mapPlayerLimits[playlist[0]]:Math.min(...playlist.map(id=>mapPlayerLimits[id]));
}
export function fitPlaylist(options: LobbyOptions): LobbyOptions {
  return {...options,maxPlayers:Math.min(options.maxPlayers,playlistCapacity(options.mode,options.playlist))};
}
const races = [0,1,2,5,6,11,12].filter(releasedMap);
const survival = [3,4,9,10,13].filter(releasedMap);
export function shuffle(values: number[], pick = randomInt): number[] {
  const result = [...values];
  for (let i=result.length-1;i>0;i--) { const j=pick(i+1); [result[i],result[j]]=[result[j],result[i]]; }
  return result;
}
export function publicPlaylist(key: PublicMode): LobbyOptions { return fitPlaylist(drawPlaylist(key)); }
function drawPlaylist(key: PublicMode): LobbyOptions {
  const common = {maxPlayers:32,botFill:true,abilities:true};
  switch(key) {
    case 'teams': return {...common,mode:'teams',maxPlayers:16,teamCount:4,playlist:[shuffle(races)[0],4]};
    case 'battle': return {...common,mode:'teams',maxPlayers:8,teamCount:2,playlist:[8]};
    case 'endless': return {...common,mode:'endless',maxPlayers:16,playlist:[4]};
    case 'survival': return {...common,mode:'knockout',maxPlayers:16,playlist:shuffle(survival).slice(0,3)};
    case 'grand_prix': return {...common,mode:'grand_prix',playlist:shuffle([...races,...survival,7]).slice(0,3)};
    default: {
      const first=shuffle([...races,7])[0];
      const second=shuffle([...races,...survival,7].filter(id=>id!==first))[0];
      return {...common,mode:'knockout',playlist:[first,second,shuffle(survival.filter(id=>id!==second))[0]]};
    }
  }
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

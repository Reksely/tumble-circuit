import { randomInt } from 'node:crypto';
import type { LobbyOptions } from './lobbies.js';

export const publicModes = ['knockout','teams','grand_prix','endless','survival','battle'] as const;
export type PublicMode = typeof publicModes[number];
export const publicWaitMs = 20000;
const races = [0,1,2,5,6];
const survival = [3,4,9,10];
export function shuffle(values: number[], pick = randomInt): number[] {
  const result = [...values];
  for (let i=result.length-1;i>0;i--) { const j=pick(i+1); [result[i],result[j]]=[result[j],result[i]]; }
  return result;
}
export function publicPlaylist(key: PublicMode): LobbyOptions {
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

import type { DB } from './db.js';
import { races, seededPick, shuffle, survival } from './playlists.js';

// DAILY EVENTS. Like the mode rotation (playlists.ts) the day's set is a pure function of
// the UTC date, drawn with the same seeded PRNG. Unlike the rotation it cannot stay derived:
// progress and claims reference an events row by foreign key, and a claim is a wallet
// ledger entry keyed 'event:'+id. So the set is MATERIALISED on read, under an id that
// embeds the date, with an insert that does nothing on conflict. That makes concurrent
// reads idempotent and, more importantly, means an existing row is never rewritten:
// yesterday's row, its progress and its ledger entries stay exactly as earned and can
// never collide with today's. One-off events published through /internal/events are
// untouched and run alongside; the daily set is additive.
export type EventMetric = 'matches'|'finishes'|'wins';
interface Activity { key: string; title: string; description: string; metric: EventMetric; target: [number,number]; route: (pick: (max: number) => number) => number[]; showcase?: boolean }
const one = <T>(pool: T[], pick: (max: number) => number) => shuffle(pool,pick)[0];
// Every reward is earned by playing this route: the Bolt value scales with what the
// activity asks for, and a look is only ever one of the whole-look skins the catalogue
// already hands out for play. There is nothing here to buy, watch or unlock with money.
const activities: Activity[] = [
  {key:'sprint',title:'Sprint Cup',description:'One race, no second chances. Keep entering.',metric:'matches',target:[3,5],route:pick=>[one(races,pick)]},
  {key:'gauntlet',title:'Courier Gauntlet',description:'A race into two survival rounds. Reach the end.',metric:'finishes',target:[2,3],route:pick=>[one(races,pick),...shuffle(survival,pick).slice(0,2)]},
  {key:'showdown',title:'Showdown',description:'Two races back to back. Take the win.',metric:'wins',target:[1,2],route:pick=>shuffle(races,pick).slice(0,2)},
  {key:'battle',title:'Bloom Battle Day',description:'Two teams of four in the Bloom Hunt arena.',metric:'matches',target:[2,4],route:()=>[8]},
  {key:'circuit',title:'Survival Circuit',description:'Two survival rounds. Outlast the field.',metric:'finishes',target:[2,4],route:pick=>shuffle(survival,pick).slice(0,2)},
  {key:'showcase',title:'Star Run',description:'A full three-round route with a look to earn.',metric:'finishes',target:[4,6],route:pick=>{const r=shuffle(races,pick);return [r[0],one(survival,pick),r[1]];},showcase:true},
];
const boltsPer: Record<EventMetric,number> = {matches:35,finishes:60,wins:150};
export const showcaseSkins = ['skin_picnic','skin_bubble','skin_petaldream','skin_mintpost'];
export const dailyEventCount = 2;
export interface DailyEvent { id: string; key: string; title: string; description: string; metric: EventMetric; target: number; rewardBolts: number; rewardCosmetic: string|null; playlist: number[] }
// Ids use only [a-z0-9_] because that is what the claim route accepts for an event id.
export const dailyEventId = (key: string, day: string) => `daily_${key}_${day.replace(/-/g,'')}`;
export const isDailyEventId = (id: string) => id.startsWith('daily_');
export function dailyEvents(day: string): DailyEvent[] {
  const pick=seededPick('events:'+day);
  // The lead activity walks the list by day number, so every activity headlines within six
  // days and never twice running; the second card is drawn from whatever neither yesterday's,
  // today's nor tomorrow's lead uses, so no two consecutive days share a full set.
  const index=Math.floor(Date.parse(day+'T00:00:00Z')/86400000);
  const at=(i: number)=>activities[(i%activities.length+activities.length)%activities.length];
  const lead=at(index),second=one(activities.filter(a=>a!==lead&&a!==at(index-1)&&a!==at(index+1)),pick);
  return [lead,second].map(a=>{
    const target=a.target[0]+pick(a.target[1]-a.target[0]+1);
    return {id:dailyEventId(a.key,day),key:a.key,title:a.title,description:a.description,metric:a.metric,target,
      rewardBolts:boltsPer[a.metric]*target,rewardCosmetic:a.showcase?showcaseSkins[pick(showcaseSkins.length)]:null,playlist:a.route(pick)};
  });
}
export async function materializeDailyEvents(db: DB) {
  const r=(await db.query(`SELECT now() AS now,date_trunc('day',now() AT TIME ZONE 'UTC') AT TIME ZONE 'UTC' AS day,
    (date_trunc('day',now() AT TIME ZONE 'UTC')+interval '1 day') AT TIME ZONE 'UTC' AS ends`)).rows[0];
  const day=(r.day as Date).toISOString().slice(0,10);
  for(const e of dailyEvents(day))await db.query(`INSERT INTO events(id,title,description,starts_at,ends_at,metric,target,reward_bolts,reward_cosmetic,playlist)
    VALUES($1,$2,$3,$4,$5,$6,$7,$8,$9,$10) ON CONFLICT (id) DO NOTHING`,
    [e.id,e.title,e.description,r.day,r.ends,e.metric,e.target,e.rewardBolts,e.rewardCosmetic,JSON.stringify(e.playlist)]);
  return {serverTime:(r.now as Date).toISOString(),day,resetsAt:(r.ends as Date).toISOString()};
}

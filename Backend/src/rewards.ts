import type pg from 'pg';
import { ensure, transaction, type DB } from './db.js';
import { credit } from './progression.js';

const missions = [
  {id:'daily_play',period:'daily',title:'Play 3 matches',metric:'matches',target:3,bolts:40,xp:80},
  {id:'daily_finish',period:'daily',title:'Reach the final',metric:'finishes',target:1,bolts:30,xp:60},
  {id:'daily_win',period:'daily',title:'Win a match',metric:'wins',target:1,bolts:50,xp:100},
  {id:'weekly_play',period:'weekly',title:'Play 12 matches',metric:'matches',target:12,bolts:150,xp:300},
  {id:'weekly_finish',period:'weekly',title:'Reach 6 finals',metric:'finishes',target:6,bolts:100,xp:250},
  {id:'weekly_win',period:'weekly',title:'Win 3 matches',metric:'wins',target:3,bolts:200,xp:350},
] as const;
// Version 1 has no paid or currency-gated reward track. Keep the existing
// response/ledger track names so already-earned rewards and old clients survive.
const passCost=0;
export class Rewards {
  constructor(readonly pool: pg.Pool) {}
  async clock(db: DB) {
    const r=(await db.query(`SELECT now() AS now,date_trunc('month',now() AT TIME ZONE 'UTC') AT TIME ZONE 'UTC' AS season,
      (date_trunc('month',now() AT TIME ZONE 'UTC')+interval '1 month') AT TIME ZONE 'UTC' AS ends,
      date_trunc('day',now() AT TIME ZONE 'UTC') AT TIME ZONE 'UTC' AS daily,
      date_trunc('week',now() AT TIME ZONE 'UTC') AT TIME ZONE 'UTC' AS weekly`)).rows[0];
    return {...r,id:(r.season as Date).toISOString().slice(0,7)};
  }
  async passView(db: DB,player: string) {
    const c=await this.clock(db);
    const rows=(await db.query(`SELECT reason,xp FROM wallet_ledger WHERE player_id=$1 AND created_at>=$2 AND created_at<$3`,[player,c.season,c.ends])).rows;
    const xp=rows.reduce((sum,r)=>sum+((r.reason.startsWith('match:')||r.reason.startsWith('mission:'))?r.xp:0),0);
    const prefix='pass:'+c.id+':';
    const premium=true;
    const tiers=Array.from({length:12},(_,index)=>{
      const tier=index+1;
      return {tier,xp:tier*150,freeBolts:tier%3===0?75:40,premiumBolts:tier%3===0?100:65,
        cosmetic:({3:'skin_bubble',6:'skin_petaldream',9:'skin_star',12:'skin_dewdrop'} as Record<number,string>)[tier]??null,
        freeClaimed:rows.some(r=>r.reason===prefix+'free:'+tier),premiumClaimed:rows.some(r=>r.reason===prefix+'premium:'+tier)};
    });
    return {season:c.id,title:'Garden Pass',endsAt:(c.ends as Date).toISOString(),serverTime:(c.now as Date).toISOString(),xp,level:Math.min(12,Math.floor(xp/150)),premium,cost:passCost,tiers};
  }
  pass(player: string) {return this.passView(this.pool,player);}
  async claimReadyPass(player:string) {
    const pass=await this.pass(player);let claimed=0;
    for(const tier of pass.tiers.filter(t=>t.xp<=pass.xp))for(const track of ['free','premium'] as const) {
      if(track==='free'?tier.freeClaimed:tier.premiumClaimed)continue;
      if((await this.claimPass(player,pass.season,tier.tier,track)).awarded)claimed++;
    }
    return {claimed};
  }
  async unlock(player: string,season: string) {
    const pass=await this.passView(this.pool,player);ensure(pass.season===season,409,'SEASON_CHANGED');
    return {unlocked:true,purchased:false};
  }
  async claimPass(player: string,season: string,tier: number,track: 'free'|'premium') {
    return transaction(this.pool,async db=>{
      await db.query('SELECT id FROM players WHERE id=$1 FOR UPDATE',[player]);
      const pass=await this.passView(db,player);ensure(pass.season===season,409,'SEASON_CHANGED');
      const reward=pass.tiers.find(t=>t.tier===tier);ensure(reward,400,'INVALID_INPUT');
      ensure(pass.xp>=reward.xp,409,'REWARD_LOCKED');ensure(track==='free'||pass.premium,409,'PASS_REQUIRED');
      if(track==='free'?reward.freeClaimed:reward.premiumClaimed)return {claimed:true,awarded:false};
      let bolts=track==='free'?reward.freeBolts:reward.premiumBolts;
      if(track==='premium'&&reward.cosmetic) {
        const item=await db.query('INSERT INTO inventory(player_id,cosmetic_id) VALUES($1,$2) ON CONFLICT DO NOTHING RETURNING cosmetic_id',[player,reward.cosmetic]);
        if(!item.rowCount)bolts+=80;
      }
      await credit(db,player,'pass:'+season+':'+track+':'+tier,bolts);
      return {claimed:true,awarded:true};
    });
  }
  async missionView(db: DB,player: string) {
    const c=await this.clock(db);
    const result=[];
    for(const period of ['daily','weekly'] as const) {
      const start=c[period] as Date,end=new Date(start.getTime()+(period==='daily'?1:7)*86400000);
      const counts=(await db.query(`SELECT count(*)::int AS matches,count(*) FILTER(WHERE p.finished)::int AS finishes,
        count(*) FILTER(WHERE p.finished AND p.place=1)::int AS wins FROM match_players p JOIN matches m ON m.id=p.match_id
        JOIN lobbies l ON l.id=m.lobby_id WHERE p.player_id=$1 AND m.state='finished' AND l.visibility='public' AND m.finished_at>=$2 AND m.finished_at<$3`,[player,start,end])).rows[0];
      for(const m of missions.filter(m=>m.period===period)) {
        const key=m.id+':'+start.toISOString().slice(0,10);
        const claimed=!!(await db.query('SELECT 1 FROM wallet_ledger WHERE player_id=$1 AND reason=$2',[player,'mission:'+key])).rowCount;
        result.push({...m,key,progress:Math.min(m.target,counts[m.metric]),claimed,endsAt:end.toISOString()});
      }
    }
    return {serverTime:(c.now as Date).toISOString(),missions:result};
  }
  missions(player: string) {return this.missionView(this.pool,player);}
  async claimReadyMissions(player:string) {
    const missions=await this.missions(player);let claimed=0;
    for(const mission of missions.missions.filter(m=>!m.claimed&&m.progress>=m.target))
      if((await this.claimMission(player,mission.key)).awarded)claimed++;
    return {claimed};
  }
  async claimMission(player: string,key: string) {
    return transaction(this.pool,async db=>{
      await db.query('SELECT id FROM players WHERE id=$1 FOR UPDATE',[player]);
      const all=await this.missionView(db,player);const mission=all.missions.find(m=>m.key===key);
      ensure(mission,409,'MISSION_EXPIRED');ensure(mission.progress>=mission.target,409,'REWARD_LOCKED');
      const awarded=await credit(db,player,'mission:'+key,mission.bolts,mission.xp);
      return {claimed:true,awarded};
    });
  }
}

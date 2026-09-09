import type {FastifyInstance,FastifyRequest} from 'fastify';
import {z} from 'zod';
import type {Rewards} from './rewards.js';
export function registerRewardActions(app:FastifyInstance,rewards:Rewards,actor:(r:FastifyRequest)=>Promise<string>) {
  app.post('/v1/pass/claim-ready',async r=>{const player=await actor(r);z.object({}).strict().parse(r.body??{});return rewards.claimReadyPass(player);});
  app.post('/v1/missions/claim-ready',async r=>{const player=await actor(r);z.object({}).strict().parse(r.body??{});return rewards.claimReadyMissions(player);});
}

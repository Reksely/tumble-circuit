import {test} from 'node:test';
import assert from 'node:assert/strict';
import {queuedSlots} from '../src/lobbies.js';
import {publicWaitMs} from '../src/playlists.js';
test('queue reserves bot slots progressively without changing human membership',()=>{
 const room={visibility:'public',bot_fill:true,state:'waiting',max_players:16,created_at:new Date(0)};
 assert.equal(queuedSlots(room,1,0),1);
 assert.equal(queuedSlots(room,1,publicWaitMs/2),8);
 assert.equal(queuedSlots(room,1,publicWaitMs),16);
 assert.equal(queuedSlots(room,4,publicWaitMs),16);
 assert.equal(queuedSlots({...room,bot_fill:false},1,publicWaitMs),1);
 assert.equal(queuedSlots({...room,visibility:'private'},1,publicWaitMs),1);
 assert.equal(queuedSlots(room,16,0),16);
});

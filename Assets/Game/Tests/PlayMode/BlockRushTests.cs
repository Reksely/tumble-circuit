using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TumbleCircuit.Online;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class BlockRushTests
    {
        MatchDirector game;
        [UnitySetUp] public IEnumerator Setup() {
            game=MatchDirector.Instance;if(!game)game=new GameObject("Rush Test").AddComponent<MatchDirector>();
            yield return null;game.enabled=true;Time.captureDeltaTime=1f/60;game.StartMatch(PlayMode.Practice,6,0);
            while(game.Phase==MatchPhase.Countdown)yield return null;
            game.enabled=false;
        }
        [UnityTearDown] public IEnumerator Cleanup(){game.enabled=true;game.GoHome();Time.captureDeltaTime=0;yield return null;}
        void Settle(Vector3 p) {game.Player.Teleport(p);game.Player.SetCommand(new RunnerCommand());Physics.SyncTransforms();for(int i=0;i<20;i++)game.Player.Simulate(1f/60);}
        [Test] public void RaceWavesStayBoundedAndHaveRoutesInsideTheDeck() {
            Assert.AreEqual(6,game.Course.Index);Assert.AreEqual(CourseKind.Race,game.Course.Kind);Assert.IsTrue(game.Course.BlockDash.IsRush);
            game.Course.BlockDash.Advance(BlockDashArena.RushStart(0),false);
            Assert.IsTrue(game.Course.BlockDash.ActiveBlocks.Any(b=>b.Bit==0));Assert.IsTrue(game.Course.BlockDash.ActiveBlocks.Any(b=>b.Bit==7),"Walls must cover the deck edges as well as the assisted route.");
            for(int id=0;id<128;id++)Assert.IsTrue(Enumerable.Range(1,6).Any(c=>BlockDashArena.RushKind(id,c,0)==DashBlockKind.Empty&&BlockDashArena.RushKind(id,c,1)==DashBlockKind.Empty));
            for(float t=0;t<91;t+=.05f)Assert.LessOrEqual(Enumerable.Range(0,128).Count(id=>BlockDashArena.RushStart(id)<=t&&BlockDashArena.RushFront(id)-(t-BlockDashArena.RushStart(id))*BlockDashArena.RushSpeed(id)>=BlockDashArena.RushBack(id)),BlockDashArena.RushMaxActiveWaves);
        }
        [Test] public void ImportedBridgeMeshMatchesItsFlatCollisionShape() {
            var tile=game.Course.Root.transform.Find("Crumbling bridge 3");
            var renderers=tile.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;
            foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            Assert.AreEqual(.3f,bounds.size.y,.05f);Assert.AreEqual(3,bounds.size.z,.05f);Assert.AreEqual(.03f,bounds.max.y,.03f);
            var laser=game.Course.Root.transform.Find("Ribbon laser 0");renderers=laser.GetComponentsInChildren<Renderer>();bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            Assert.Less(bounds.size.y,.8f);Assert.Greater(bounds.size.x,4);
        }
        [UnityTest] public IEnumerator BridgeCollapsesUnderActualCourierThenRestores() {
            Settle(new Vector3(0,.1f,41.5f));Assert.IsTrue(game.Player.Grounded);
            var rush=game.Course.Rush;rush.Advance(1,true);Assert.Greater(rush.Capture(1)[3],0);
            rush.Advance(1+BlockRushCourse.CollapseDelay+.05f,true);Physics.SyncTransforms();
            Assert.IsFalse(Physics.Raycast(new Vector3(0,1,41.5f),Vector3.down,2,~0,QueryTriggerInteraction.Ignore),"Collapsed bridge must remove its collision.");
            game.Player.SetCommand(new RunnerCommand());for(int i=0;i<55;i++)game.Player.Simulate(.04f);
            Assert.Less(game.Player.transform.position.z,5,"A falling racer must respawn instead of being eliminated.");Assert.IsTrue(game.Player.Active);
            rush.Advance(6,true);Physics.SyncTransforms();Assert.IsTrue(Physics.Raycast(new Vector3(0,1,41.5f),Vector3.down,2,~0,QueryTriggerInteraction.Ignore));
            yield return null;
        }
        [UnityTest] public IEnumerator RibbonLaserRespawnsAtTheEarnedCheckpoint() {
            game.Player.Checkpoint=1;game.Player.RespawnPoint=new Vector3(0,.2f,49.5f);
            Settle(new Vector3(Mathf.Sin(.64f)*4,.1f,65));game.Course.Rush.Advance(1,true);
            Assert.AreEqual(49.5f,game.Player.transform.position.z,.1f);Assert.AreEqual(1,game.Player.Checkpoint);Assert.IsTrue(game.Player.Active);yield return null;
        }
        [UnityTest] public IEnumerator DangerBlockConsumesContactAfterCheckpointRespawn() {
            var arena=game.Course.BlockDash;arena.Advance(BlockDashArena.RushStart(11)+1,false);
            var cell=arena.ActiveBlocks.First(b=>b.Kind==DashBlockKind.Danger);
            game.Player.Checkpoint=1;game.Player.RespawnPoint=new Vector3(0,.2f,49.5f);
            Assert.IsTrue(arena.Touch(cell,game.Player),"Respawning consumes the contact so the old swept push cannot displace the respawn.");
            Assert.AreEqual(game.Player.RespawnPoint,game.Player.transform.position);yield return null;
        }
        [Test] public void FullRushSnapshotFitsPacketAndPreservesBridgeTimers() {
            var s=new RaceSnapshot{Course=6,Round=1,Rounds=1,Capacity=32,Phase=MatchPhase.Playing,Elapsed=10,Winner=-1,
                Runners=Enumerable.Range(0,32).Select(i=>new RaceRunnerState{Slot=(byte)i}).ToArray(),FinishOrder=Enumerable.Range(0,32).Select(i=>(byte)i).ToArray(),
                BlockWaves=Enumerable.Range(0,6).Select(i=>new BlockWaveState{Id=(ushort)i,Broken=3}).ToArray(),BridgeTimers=Enumerable.Repeat(3.4f,14).ToArray()};
            var w=new FastBufferWriter(RaceProtocol.MaxSnapshotBytes,Allocator.Temp);
            try{RaceProtocol.WriteSnapshot(ref w,s);Assert.LessOrEqual(w.Length,1200);var r=new FastBufferReader(w,Allocator.Temp);try{var copy=RaceProtocol.ReadSnapshot(ref r);Assert.AreEqual(6,copy.BlockWaves.Length);CollectionAssert.AreEqual(s.BridgeTimers,copy.BridgeTimers);}finally{r.Dispose();}}finally{w.Dispose();}
        }
        [UnityTest] public IEnumerator LateReplicaKeepsCollapsedBridgeMissing() {
            var timers=new float[14];timers[3]=3;
            game.ConfigureOnline(new RaceAllocation{matchId="rush",mode="knockout",playlist=new[]{6},maxPlayers=1,players=new[]{new RacePlayer{id="runner",name="Runner"}}},0,false);
            game.ApplyRace(new RaceSnapshot{Tick=1,Course=6,Round=1,Rounds=1,Capacity=1,Phase=MatchPhase.Playing,Elapsed=10,Winner=-1,FinishOrder=Array.Empty<byte>(),BridgeTimers=timers,Runners=new[]{new RaceRunnerState{Slot=0,Position=Vector3.zero}}});
            Physics.SyncTransforms();Assert.IsFalse(Physics.Raycast(new Vector3(0,1,41.5f),Vector3.down,2,~0,QueryTriggerInteraction.Ignore));
            Assert.AreEqual(3,game.Course.Rush.Capture(10)[3],.002f);yield return null;
        }
    }
}

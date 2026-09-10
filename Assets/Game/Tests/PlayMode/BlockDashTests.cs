using System.Collections;
using System.Linq;
using NUnit.Framework;
using TumbleCircuit.Online;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class BlockDashTests
    {
        MatchDirector game;
        [UnitySetUp] public IEnumerator Setup()
        {
            game=MatchDirector.Instance;if(!game)game=new GameObject("Block Test Game").AddComponent<MatchDirector>();
            yield return null;game.enabled=true;Time.captureDeltaTime=1f/60;
            game.StartMatch(PlayMode.Practice,4,0);
            while(game.Phase==MatchPhase.Countdown)yield return null;
            game.enabled=false;
        }
        [UnityTearDown] public IEnumerator Cleanup(){game.enabled=true;game.GoHome();Time.captureDeltaTime=0;yield return null;}
        void Settle(Vector3 position)
        {
            game.Player.Teleport(position);game.Player.SetCommand(new RunnerCommand{Move=Vector2.zero});Physics.SyncTransforms();
            for(int i=0;i<20;i++)game.Player.Simulate(1f/60);
        }
        [Test] public void EveryWaveHasAnAccessibleRouteAndTheActiveSetIsBounded()
        {
            for(int id=0;id<100;id++) {
                Assert.IsTrue(Enumerable.Range(0,8).Any(c=>BlockDashArena.Kind(id,c,0)==DashBlockKind.Empty&&BlockDashArena.Kind(id,c,1)==DashBlockKind.Empty),"Missing body-height route in wave "+id);
            }
            for(float t=0;t<76;t+=.1f) {
                int count=Enumerable.Range(0,40).Count(id=>BlockDashArena.StartTime(id)<=t&&15-(t-BlockDashArena.StartTime(id))*BlockDashArena.Speed(id)>=-12);
                Assert.LessOrEqual(count,BlockDashArena.MaxActiveWaves);
            }
        }
        [UnityTest] public IEnumerator SolidWavePushesAnIdleCourierOffTheFixedFloor()
        {
            var arena=game.Course.BlockDash;Settle(new Vector3(-7,.1f,0));
            float start=BlockDashArena.StartTime(0),duration=(BlockDashArena.Front-BlockDashArena.Back)/BlockDashArena.Speed(0)+2;
            for(int i=0;i<duration/.04f&&game.Player.Active;i++){arena.Advance(start+i*.04f,true);game.Player.Simulate(.04f);}
            Assert.IsTrue(game.Player.Eliminated,"An idle courier in a blocked column must be pushed off, not tunnel through the wave.");
            Assert.AreEqual(Vector3.one,game.Course.Arena.localScale,"Block Dash has a fixed floor.");
            yield return null;
        }
        [UnityTest] public IEnumerator OpenLaneStaysSafeAndRoundedMeshIsImported()
        {
            var prefab=Resources.Load<GameObject>("SoftBlock");Assert.IsNotNull(prefab);
            Assert.Greater(prefab.GetComponentInChildren<MeshFilter>().sharedMesh.vertexCount,24,"The Blender bevel must survive export.");
            var arena=game.Course.BlockDash;Settle(new Vector3(-3,.1f,0));
            for(int i=0;i<160;i++){arena.Advance(2+i*.04f,true);game.Player.Simulate(.04f);}
            Assert.IsTrue(game.Player.Active);Assert.Greater(game.Player.transform.position.y,-.1f);
            Assert.Less(Mathf.Abs(game.Player.transform.position.z),.2f,"The first open lane must not have an invisible wall.");
            yield return null;
        }
        [UnityTest] public IEnumerator LowBlocksCanBeJumpedAndCarryAStandingCourier()
        {
            var arena=game.Course.BlockDash;float t=BlockDashArena.StartTime(1)+(15-1.8f)/BlockDashArena.Speed(1);
            arena.Advance(t,false);Settle(new Vector3(-5,.1f,-1));
            game.Player.SetCommand(new RunnerCommand{Move=Vector2.up,Jump=true});
            float peak=0;
            for(int i=0;i<36;i++){game.Player.Simulate(1f/60);peak=Mathf.Max(peak,game.Player.transform.position.y);}
            Assert.Greater(peak,BlockDashArena.CellHeight);Assert.Greater(game.Player.transform.position.z,2.8f,"Jump must clear a low wall using the actual controller.");
            Settle(new Vector3(-5,BlockDashArena.CellHeight+.06f,1.8f));
            Assert.IsTrue(game.Player.Grounded);
            float before=game.Player.transform.position.z;
            game.Player.SetCommand(new RunnerCommand{Move=Vector2.zero});
            for(int i=1;i<=20;i++){arena.Advance(t+i*.02f,true);game.Player.Simulate(.02f);}
            Assert.AreEqual(before-BlockDashArena.Speed(1)*.4f,game.Player.transform.position.z,.15f,"A courier on top must travel with the wave.");
            Assert.Greater(game.Player.transform.position.y,1.2f);yield return null;
        }
        [UnityTest] public IEnumerator MarkedDangerCellEliminatesOnPhysicalContact()
        {
            var arena=game.Course.BlockDash;arena.Advance(BlockDashArena.StartTime(5)+2,false);
            var cell=arena.ActiveBlocks.First(b=>b.WaveId==5&&b.Kind==DashBlockKind.Danger);
            Settle(new Vector3(cell.transform.position.x,.1f,cell.transform.position.z-1.2f));
            game.Player.SetCommand(new RunnerCommand{Move=Vector2.up});
            for(int i=0;i<20&&game.Player.Active;i++)game.Player.Simulate(1f/60);
            Assert.IsTrue(game.Player.Eliminated);yield return null;
        }
        [UnityTest] public IEnumerator DiveBreaksFragileCellsAndLateReplicaRestoresTheHole()
        {
            var arena=game.Course.BlockDash;float t=BlockDashArena.StartTime(4)+3;
            arena.Advance(t,false);
            var cell=arena.ActiveBlocks.First(b=>b.WaveId==4&&b.Kind==DashBlockKind.Fragile&&b.Bit<8);
            Settle(new Vector3(cell.transform.position.x,.1f,cell.transform.position.z-1.2f));
            game.Player.transform.rotation=Quaternion.identity;
            game.Player.SetCommand(new RunnerCommand{Jump=true});game.Player.Simulate(1f/60);
            // The takeoff grace deliberately rejects a second press in the same instant, so
            // pressing on two consecutive frames is an accidental double tap and never dives.
            // Hold the press back until the courier is properly airborne, as CoursePlayTests
            // was already corrected to do in 415bf3b.
            for(int i=0;i<9;i++){game.Player.SetCommand(default);game.Player.Simulate(1f/60);}
            game.Player.SetCommand(new RunnerCommand{Jump=true});game.Player.Simulate(1f/60);
            for(int i=0;i<24;i++)game.Player.Simulate(1f/60);
            var states=arena.Capture();Assert.IsTrue(states.Any(s=>s.Id==4&&s.Broken!=0),"The actual motor collision during a dive must break a fragile cell.");
            uint broken=states.First(s=>s.Id==4).Broken;
            game.ConfigureOnline(new RaceAllocation{matchId="block-test",mode="knockout",playlist=new[]{4},maxPlayers=1,players=new[]{new RacePlayer{id="block-human",name="Tester"}}},0,false);
            game.ApplyRace(new RaceSnapshot{Tick=1,Phase=MatchPhase.Playing,Round=1,Rounds=1,Course=4,Capacity=1,Mode=PlayMode.Knockout,Winner=-1,Elapsed=t,FinishOrder=new byte[0],BlockWaves=states,Runners=new[]{new RaceRunnerState{Slot=0,Position=new Vector3(-3,.1f,-3)}}});
            Assert.AreEqual(Vector3.one,game.Course.Arena.localScale,"A late block-survival replica must keep the fixed arena dimensions.");
            Assert.AreEqual(broken,game.Course.BlockDash.Capture().First(s=>s.Id==4).Broken);
            Assert.IsFalse(game.Course.BlockDash.ActiveBlocks.Any(b=>b.WaveId==4&&(broken&(1u<<b.Bit))!=0),"Reconnect must not restore already broken geometry.");
            var remote=game.Course.BlockDash.ActiveBlocks.First(b=>b.Kind==DashBlockKind.Fragile);
            Assert.IsFalse(game.Course.BlockDash.Touch(remote,game.Player),"A replica cannot authorize destruction.");
            yield return null;
        }
    }
}

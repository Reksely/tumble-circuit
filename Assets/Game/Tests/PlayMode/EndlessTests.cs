using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TumbleCircuit.Online;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class EndlessTests
    {
        MatchDirector game;
        RaceAllocation Allocation(int count=2)=>new RaceAllocation{matchId="endless-test",mode="endless",playlist=new[]{4},maxPlayers=count,players=Enumerable.Range(0,count).Select(i=>new RacePlayer{id="runner-"+i,name="Runner "+i}).ToArray()};
        [UnitySetUp] public IEnumerator Setup() {
            game=MatchDirector.Instance;if(!game)game=new GameObject("Endless test").AddComponent<MatchDirector>();yield return null;
            Time.captureDeltaTime=1f/60;game.enabled=true;game.ConfigureOnline(Allocation(),0,true);
            while(game.Phase==MatchPhase.Countdown)yield return null;game.enabled=false;
        }
        [UnityTearDown] public IEnumerator Cleanup(){game.enabled=true;game.GoHome();Time.captureDeltaTime=0;yield return null;}
        void StepAt(float elapsed) {
            typeof(MatchDirector).GetProperty("Elapsed").SetValue(game,elapsed);
            foreach(var r in game.Runners.Where(r=>r.Active))r.Teleport(new Vector3(0,50,0));
            game.SendMessage("FixedUpdate");
        }
        [UnityTest] public IEnumerator LastSurvivorContinuesPastNormalTimeoutAndResultsRankActualSurvival() {
            StepAt(80);game.Fall(game.Runners[1]);int firstTime=game.SurvivalTicks(1);
            StepAt(90);Assert.AreEqual(MatchPhase.Playing,game.Phase);Assert.IsTrue(game.Runners[0].Active);
            Assert.AreEqual(firstTime,game.SurvivalTicks(1),"Eliminated clocks must stay frozen.");
            Assert.Greater(game.SurvivalTicks(0),9000);Assert.IsTrue(float.IsPositiveInfinity(game.TimeLeft));
            game.Fall(game.Runners[0]);game.SendMessage("FixedUpdate");
            Assert.AreEqual(MatchPhase.Podium,game.Phase);Assert.AreEqual(0,game.Winner);
            var result=game.OnlineResults();Assert.AreEqual(1,result.placements.Single(p=>p.playerId=="runner-0").place);
            Assert.IsTrue(result.placements.All(p=>p.finished));Assert.IsEmpty(game.Standings.FinishOrder);yield return null;
        }
        [UnityTest] public IEnumerator LateForfeitCannotBeatACompletedRunAndAllForfeitsHaveNoWinner() {
            StepAt(10);game.Fall(game.Runners[0]);StepAt(20);game.Forfeit(1);game.SendMessage("FixedUpdate");
            Assert.AreEqual(0,game.Winner);Assert.AreEqual(2,game.OnlineResults().placements.Single(p=>p.playerId=="runner-1").place);
            Assert.IsFalse(game.OnlineResults().placements.Single(p=>p.playerId=="runner-1").finished);
            var snapshot=game.CaptureRace(1,_=>0);game.ConfigureOnline(Allocation(),0,false);game.ApplyRace(snapshot);
            Assert.AreEqual(0,game.EndlessOrder()[0],"The replica podium must rank a late forfeit below completed runs too.");
            game.ConfigureOnline(Allocation(),0,true);game.enabled=true;while(game.Phase==MatchPhase.Countdown)yield return null;game.enabled=false;
            game.Forfeit(0);game.Forfeit(1);game.SendMessage("FixedUpdate");Assert.AreEqual(-1,game.Winner);
        }
        [UnityTest] public IEnumerator SoloRunEndsOnFallAndSavesTheDeviceBest() {
            int prior=game.Profile.endlessBestTicks;game.StartMatch(PlayMode.Endless,0,0);game.enabled=true;
            while(game.Phase==MatchPhase.Countdown)yield return null;game.enabled=false;
            Assert.AreEqual(4,game.Course.Index);Assert.AreEqual(1,game.RoundCount);StepAt(80);Assert.AreEqual(MatchPhase.Playing,game.Phase);
            game.Fall(game.Player);game.SendMessage("FixedUpdate");Assert.AreEqual(MatchPhase.Podium,game.Phase);
            Assert.AreEqual(Mathf.Max(prior,game.SurvivalTicks(0)),ProfileStore.Load().endlessBestTicks);
            game.Profile.endlessBestTicks=prior;ProfileStore.Save(game.Profile);yield return null;
        }
        [UnityTest] public IEnumerator WaveScheduleContinuesBeyondOldAndUshortLimitsWithBoundedGeometry() {
            foreach(int id in new[]{0,1,18,19,20,127,128,999,65535,70000}) {
                float time=BlockDashArena.StartTime(id)+.05f;Assert.AreEqual(id,BlockDashArena.WaveAtTime(time));
                Assert.AreEqual(id-1,BlockDashArena.WaveAtTime(BlockDashArena.StartTime(id)-.05f));
                game.Course.BlockDash.Advance(time,false);Assert.AreEqual(id+1,game.Course.BlockDash.WaveNumber);
                var states=game.Course.BlockDash.Capture();Assert.LessOrEqual(states.Length,BlockDashArena.MaxActiveWaves);
                Assert.IsTrue(states.Any(w=>w.Id==id));Assert.LessOrEqual(game.Course.BlockDash.ActiveBlocks.Count,72);yield return null;
            }
            for(int id=0;id<100000;id+=127)Assert.IsTrue(Enumerable.Range(0,8).Any(c=>BlockDashArena.Kind(id,c,0)==DashBlockKind.Empty&&BlockDashArena.Kind(id,c,1)==DashBlockKind.Empty));
        }
        [UnityTest] public IEnumerator LateReplicaRestoresLongSurvivalTimesAndBrokenHighNumberWave() {
            StepAt(BlockDashArena.StartTime(70000)+.1f);var snapshot=game.CaptureRace(1,_=>0);
            snapshot.BlockWaves.Single(w=>w.Id==70000);snapshot.BlockWaves[snapshot.BlockWaves.Length-1].Broken=1;
            int time=game.SurvivalTicks(0);game.ConfigureOnline(Allocation(),0,false);game.ApplyRace(snapshot);
            Assert.AreEqual(time,game.SurvivalTicks(0));Assert.AreEqual(70001,game.Course.BlockDash.WaveNumber);
            Assert.AreEqual(1,game.Course.BlockDash.Capture().Single(w=>w.Id==70000).Broken);
            Assert.IsFalse(game.HasSimulationAuthority);yield return null;
        }
        [Test] public void FullEndlessPacketRetainsDayLongTimesAndHighWaveIdsWithinBudget() {
            var snapshot=new RaceSnapshot{Tick=1,Phase=MatchPhase.Playing,Round=1,Rounds=1,Course=4,Capacity=1,Mode=PlayMode.Endless,Winner=-1,Elapsed=200000,FinishOrder=Array.Empty<byte>(),BlockWaves=new[]{new BlockWaveState{Id=70000,Broken=1},new BlockWaveState{Id=70001},new BlockWaveState{Id=70002}},Runners=Enumerable.Range(0,32).Select(i=>new RaceRunnerState{Slot=(byte)i,Score=20000000-i}).ToArray()};
            var writer=new FastBufferWriter(RaceProtocol.MaxSnapshotBytes,Allocator.Temp);
            try{RaceProtocol.WriteSnapshot(ref writer,snapshot);Assert.LessOrEqual(writer.Length,1200);var reader=new FastBufferReader(writer,Allocator.Temp);
                try{var copy=RaceProtocol.ReadSnapshot(ref reader);Assert.AreEqual(20000000,copy.Runners[0].Score);Assert.AreEqual(70002,copy.BlockWaves[2].Id);}finally{reader.Dispose();}
            }finally{writer.Dispose();}
            Assert.AreEqual("150:00.01",MatchDirector.SurvivalTime(900001));
            var invalid=Allocation();invalid.playlist=new[]{0};Assert.Throws<ArgumentException>(()=>game.ConfigureOnline(invalid,0,true));
        }
    }
}

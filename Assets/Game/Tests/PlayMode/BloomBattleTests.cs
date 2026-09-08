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
    public sealed class BloomBattleTests
    {
        MatchDirector game;
        BloomBattle Battle=>game.Course.Battle;
        static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        BattleSideState[] States=>(BattleSideState[])typeof(BloomBattle).GetField("sides",Private).GetValue(Battle);
        RaceAllocation Allocation()=>new RaceAllocation{matchId="battle-test",mode="teams",playlist=new[]{8},maxPlayers=8,teamCount=2,players=Enumerable.Range(0,8).Select(i=>new RacePlayer{id="battle-player-"+i,name="Courier "+i,team=i%2}).ToArray()};
        RunnerMotor Runner(int slot)=>game.Runners.Single(r=>r.Id==slot);
        [UnitySetUp] public IEnumerator Setup()
        {
            game=MatchDirector.Instance;if(!game)game=new GameObject("Battle test").AddComponent<MatchDirector>();yield return null;
            Time.captureDeltaTime=1f/60;game.enabled=true;game.ConfigureOnline(Allocation(),0,true);
            while(game.Phase==MatchPhase.Countdown)yield return null;game.enabled=false;
            foreach(var r in game.Runners){r.IsBot=false;r.Teleport(BloomBattle.Origin(game.TeamOf(r.Id))+new Vector3(-6+r.Id,.1f,-7));r.SetCommand(default);}
            Physics.SyncTransforms();
        }
        [UnityTearDown] public IEnumerator Cleanup(){game.enabled=true;game.GoHome();Time.captureDeltaTime=0;yield return null;}
        void Gather(int team,int id)
        {
            var r=Runner(team);r.Teleport(BloomBattle.PickupPosition(team,id,Battle.Side(team).Cycle)-Vector3.up*.75f);
            Assert.IsTrue(Battle.Collect(team,id,r));Assert.IsFalse(Battle.Collect(team,id,r),"One flower can only be claimed once.");
            r.Teleport(BloomBattle.Origin(team)+new Vector3(0,.1f,-7));
        }
        [Test] public void OwnCourtPickupsChargeOnceAndQueueWithoutDiscardingOverflow()
        {
            Assert.AreEqual(180,game.RoundDuration);Assert.AreEqual(8,game.Runners.Count);
            Runner(1).Teleport(BloomBattle.PickupPosition(0,0,0)-Vector3.up*.75f);
            Assert.IsFalse(Battle.Collect(0,0,Runner(1)));Runner(1).Teleport(BloomBattle.Origin(1)+Vector3.up*.1f);
            for(int id=0;id<4;id++)Gather(0,id);Assert.AreEqual(6,Battle.Side(0).Charge);
            Battle.Tick(6);Gather(0,3);Assert.AreEqual(9,Battle.Side(0).Charge);
            Assert.IsTrue(Battle.LaunchAttack(0,BattleAttack.Twister));Assert.AreEqual(1,Battle.Side(0).Charge);
            Assert.AreEqual(BattleAttack.Twister,Battle.Side(1).Attack);Assert.AreEqual(BattleAttack.None,Battle.Side(0).Attack);
            States[0].Charge=12;Assert.IsFalse(Battle.LaunchAttack(0,BattleAttack.RibbonRing));Assert.AreEqual(12,Battle.Side(0).Charge);
        }
        [Test] public void CourtsHaveIndependentRevivalAndCannotBeCrossed()
        {
            game.Fall(Runner(2));var orb=Battle.Revival(0);orb.Tick(orb.State.NextSpawn);Assert.IsTrue(orb.State.Active);
            Runner(1).Teleport(orb.State.Position-Vector3.up*.85f);Assert.IsFalse(orb.TryCollect(Runner(1)));Assert.IsTrue(Runner(2).Eliminated);
            Runner(0).Teleport(orb.State.Position-Vector3.up*.85f);Assert.IsTrue(orb.TryCollect(Runner(0)));Assert.IsTrue(Runner(2).Active);
            Assert.Less(Mathf.Abs(Runner(2).transform.position.x-BloomBattle.Origin(0).x),8);
            Battle.Tick(.1f);Assert.IsTrue(Runner(1).Eliminated,"Transferring to the other team's court must eliminate the runner.");
        }
        [TestCase(BattleAttack.PetalShower)] [TestCase(BattleAttack.Twister)] [TestCase(BattleAttack.PollenBombs)]
        [TestCase(BattleAttack.Sidewind)] [TestCase(BattleAttack.RibbonRing)] [TestCase(BattleAttack.FireflyBeam)]
        public void AttackEffectsRespectTheWarningAndOnlyAffectTheirTargetTeam(BattleAttack kind)
        {
            States[0].Charge=8;Assert.IsTrue(Battle.LaunchAttack(0,kind));
            float start=Battle.Side(1).AttackStart;
            var victim=Runner(1);var origin=BloomBattle.Origin(1);
            float age=kind==BattleAttack.PetalShower?1.4f:kind==BattleAttack.PollenBombs?2.01f:kind==BattleAttack.RibbonRing?3:0.5f;
            Vector3 p=origin+new Vector3(0,.1f,0);
            if(kind==BattleAttack.PetalShower||kind==BattleAttack.PollenBombs)p=BloomBattle.ScatterPoint(1,1,0);
            if(kind==BattleAttack.Twister)p=BloomBattle.TwisterPoint(1,age);
            if(kind==BattleAttack.RibbonRing)p=origin+new Vector3(6,.1f,BloomBattle.RingZ(age));
            if(kind==BattleAttack.FireflyBeam)p=Battle.Side(1).AttackPoint;
            victim.Teleport(p);Physics.SyncTransforms();Battle.Tick(start+.5f);
            Assert.IsTrue(victim.Active);Assert.AreEqual(0,victim.Stun);Assert.AreEqual(p.x,victim.transform.position.x,.01f);
            // Exercise the physical effect at its impact time, independently of random attack selection.
            typeof(BloomBattle).GetMethod("ApplyAttack",Private).Invoke(Battle,new object[]{1,age,.04f});
            if(kind==BattleAttack.RibbonRing)Assert.IsTrue(victim.Eliminated);
            else if(kind==BattleAttack.Sidewind)Assert.Greater(victim.transform.position.x,p.x+.05f);
            else Assert.Greater(victim.Stun,0,"Impact must reach the actual runner motor.");
            Assert.IsTrue(Runner(0).Active);Assert.AreEqual(0,Runner(0).Stun);
        }
        [Test] public void RingOpeningCanBeJumpedThroughAndBothCourtStatesSurviveReconnect()
        {
            Assert.IsFalse(BloomBattle.RingTouches(new Vector3(0,.8f,BloomBattle.RingZ(3)),3));
            Battle.AdvanceWaves(20,false);Gather(0,0);Gather(1,3);States[0].Charge=8;Battle.LaunchAttack(0,BattleAttack.FireflyBeam);
            var snapshot=game.CaptureRace(31,_=>7);snapshot.Elapsed=BlockDashArena.StartTime(4)+1;
            snapshot.Battle[0].Waves=new[]{new BlockWaveState{Id=4,Broken=1}};
            snapshot.Battle[1].Waves=new[]{new BlockWaveState{Id=4,Broken=2}};
            snapshot.Battle[0].Orb=new RevivalOrbState{Active=true,Position=BloomBattle.Origin(0)+Vector3.up,NextSpawn=25};
            var writer=new FastBufferWriter(RaceProtocol.MaxSnapshotBytes,Allocator.Temp);
            RaceSnapshot copy;
            try{RaceProtocol.WriteSnapshot(ref writer,snapshot);Assert.LessOrEqual(writer.Length,1200);var reader=new FastBufferReader(writer,Allocator.Temp);try{copy=RaceProtocol.ReadSnapshot(ref reader);}finally{reader.Dispose();}}finally{writer.Dispose();}
            game.ConfigureOnline(Allocation(),0,false);game.ApplyRace(copy);
            Assert.AreEqual(1,Battle.Side(0).Collected);Assert.AreEqual(8,Battle.Side(1).Collected);
            Assert.AreEqual(BattleAttack.FireflyBeam,Battle.Side(1).Attack);Assert.IsTrue(Battle.Revival(0).State.Active);
            Assert.AreEqual(1u,Battle.Court(0).Capture().Single(w=>w.Id==4).Broken);Assert.AreEqual(2u,Battle.Court(1).Capture().Single(w=>w.Id==4).Broken);
            Assert.IsFalse(Battle.Collect(0,1,Runner(0)));Assert.IsFalse(Battle.LaunchAttack(0,BattleAttack.Sidewind));
            Assert.AreEqual(Vector3.one,game.Course.Arena.localScale);
        }
        [UnityTest] public IEnumerator BotsCollectLaunchAttacksAndSettleATeamResult()
        {
            foreach(var r in game.Runners){r.Teleport(r.RespawnPoint);r.IsBot=true;}game.enabled=true;
            bool attacked=false;float deadline=Time.time+190;
            while(game.Phase!=MatchPhase.Podium&&Time.time<deadline){attacked|=Battle.Side(0).AttackSerial>0||Battle.Side(1).AttackSerial>0;yield return null;}
            game.enabled=false;Assert.AreEqual(MatchPhase.Podium,game.Phase);Assert.IsTrue(attacked,"Ordinary bot movement must gather enough charge to actually launch an attack.");
            Assert.GreaterOrEqual(game.WinningTeam,0);var result=game.OnlineResults().placements;
            Assert.AreEqual(4,result.Count(p=>p.finished));Assert.AreEqual(2,result.Select(p=>p.place).Distinct().Count());
        }
        [UnityTest] public IEnumerator EliminationKeepsTheCameraWithTheTeamOnAuthorityAndReplica()
        {
            game.Fall(Runner(0));game.enabled=true;yield return new WaitForFixedUpdate();game.enabled=false;
            Assert.AreEqual(0,game.TeamOf(game.CameraTarget.Id));Assert.IsTrue(game.CameraTarget.Active);
            var snapshot=game.CaptureRace(72,_=>0);game.ConfigureOnline(Allocation(),0,false);game.ApplyRace(snapshot);
            Assert.IsTrue(game.Player.Eliminated);Assert.AreEqual(0,game.TeamOf(game.CameraTarget.Id));Assert.IsTrue(game.CameraTarget.Active);
        }
        [Test] public void MaximumBattleSnapshotFitsAndInvalidStatesAreRejected()
        {
            var snapshot=game.CaptureRace(70,_=>99);snapshot.FinishOrder=Enumerable.Range(0,8).Select(i=>(byte)i).ToArray();
            for(int team=0;team<2;team++){
                snapshot.Battle[team].Charge=31;snapshot.Battle[team].Total=ushort.MaxValue;snapshot.Battle[team].Collected=15;
                snapshot.Battle[team].Waves=Enumerable.Range(60,3).Select(i=>new BlockWaveState{Id=i,Broken=BlockDashArena.ValidMask}).ToArray();
            }
            Copy(snapshot);
            snapshot.Battle[0].Charge=32;Assert.Throws<FormatException>(()=>Copy(snapshot));snapshot.Battle[0].Charge=31;
            snapshot.Battle[0].Attack=(BattleAttack)7;Assert.Throws<FormatException>(()=>Copy(snapshot));snapshot.Battle[0].Attack=BattleAttack.None;
            snapshot.Battle[1].Waves[1].Id=60;Assert.Throws<FormatException>(()=>Copy(snapshot));snapshot.Battle[1].Waves[1].Id=61;
            snapshot.Battle[1].AttackPoint=new Vector3(float.NaN,0,0);Assert.Throws<FormatException>(()=>Copy(snapshot));
        }
        static RaceSnapshot Copy(RaceSnapshot snapshot)
        {
            var writer=new FastBufferWriter(RaceProtocol.MaxSnapshotBytes,Allocator.Temp);
            try{RaceProtocol.WriteSnapshot(ref writer,snapshot);Assert.LessOrEqual(writer.Length,1200);var reader=new FastBufferReader(writer,Allocator.Temp);try{return RaceProtocol.ReadSnapshot(ref reader);}finally{reader.Dispose();}}finally{writer.Dispose();}
        }
    }
}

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
    public sealed class BloomHuntTests
    {
        MatchDirector game;
        RaceAllocation Allocation(string mode="knockout",int[] routes=null)=>new RaceAllocation{matchId="bloom-test",mode=mode,playlist=routes??new[]{7},maxPlayers=4,players=Enumerable.Range(0,4).Select(i=>new RacePlayer{id="collector-"+i,name="Collector "+i}).ToArray()};
        [UnitySetUp] public IEnumerator Setup(){game=MatchDirector.Instance;if(!game)game=new GameObject("Bloom test").AddComponent<MatchDirector>();yield return null;Time.captureDeltaTime=1f/60;yield return Begin(Allocation());}
        IEnumerator Begin(RaceAllocation allocation){game.enabled=true;game.ConfigureOnline(allocation,0,true);while(game.Phase==MatchPhase.Countdown)yield return null;game.enabled=false;foreach(var r in game.Runners){r.IsBot=false;r.Teleport(new Vector3(30+r.Id,1,0));}}
        [UnityTearDown] public IEnumerator Cleanup(){game.enabled=true;game.GoHome();Time.captureDeltaTime=0;yield return null;}
        void Gather(int token,int slot=0){var r=game.Runners.Single(x=>x.Id==slot);r.Teleport(BloomHunt.Position(token)-Vector3.up*.75f);game.Course.Collection.Tick();r.Teleport(new Vector3(30+slot,1,0));}
        [UnityTest] public IEnumerator PhysicalContestsConsumeOnceAndBonusesUnlockThenResetTheStage(){
            var hunt=game.Course.Collection;Assert.AreEqual(75,game.RoundDuration);Assert.IsFalse(hunt.Collect(0,game.Player),"Remote claims cannot grant points.");
            game.Player.Teleport(BloomHunt.Position(0)-Vector3.up*.75f+Vector3.right*.7f);
            game.Runners[1].Teleport(BloomHunt.Position(0)-Vector3.up*.75f+Vector3.right*.1f);hunt.Tick();hunt.Tick();
            Assert.AreEqual(0,hunt.Points(0));Assert.AreEqual(1,hunt.Points(1));Assert.IsFalse(hunt.Available(0));
            foreach(var r in game.Runners)r.Teleport(new Vector3(30+r.Id,1,0));
            Gather(24);Assert.AreEqual(0,hunt.Points(0));
            for(int i=1;i<12;i++)Gather(i);Assert.IsTrue(hunt.BonusesOpen);Gather(28);Assert.AreEqual(19,hunt.Points(0));
            for(int i=12;i<28;i++)Gather(i);
            Assert.AreEqual(2,hunt.Stage);Assert.AreEqual(0u,hunt.Collected);Assert.IsTrue(hunt.Available(0));Assert.IsFalse(hunt.Available(24));Assert.AreEqual(43,hunt.Points(0));yield return null;
        }
        [UnityTest] public IEnumerator FallsCostTwoAndTimeoutRanksActualScorersWithoutFinishTriggerShortcuts(){
            for(int i=0;i<5;i++)Gather(i);Gather(5,1);Gather(6,1);Gather(7,2);
            game.Fall(game.Player);Assert.AreEqual(3,game.Course.Collection.Points(0));Assert.IsTrue(game.Player.Active);
            Assert.That(Vector3.Distance(game.Player.transform.position,game.Player.RespawnPoint),Is.LessThan(.01f));
            game.TryFinish(game.Player);Assert.AreEqual(0,game.Standings.FinishOrder.Count);
            game.SendMessage("TimeoutRound");Assert.AreEqual(MatchPhase.Podium,game.Phase);Assert.AreEqual(0,game.Winner);
            var p=game.OnlineResults().placements;CollectionAssert.AreEqual(new[]{1,2,3,4},p.OrderBy(x=>x.playerId).Select(x=>x.place));Assert.AreEqual(1,p.Count(x=>x.finished));yield return null;
        }
        [UnityTest] public IEnumerator ForfeitsCannotQualifyAndEmptyRoundsHaveNoWinner(){
            Gather(0);Gather(1);Gather(2,1);game.Forfeit(0);game.SendMessage("TimeoutRound");Assert.AreEqual(1,game.Winner);Assert.IsFalse(game.OnlineResults().placements.Single(x=>x.playerId=="collector-0").finished);
            yield return Begin(Allocation());game.Fall(game.Player);Assert.AreEqual(0,game.Course.Collection.Points(0));game.SendMessage("TimeoutRound");Assert.AreEqual(-1,game.Winner);Assert.IsTrue(game.OnlineResults().placements.All(x=>!x.finished));
        }
        [UnityTest] public IEnumerator LateJoinRestoresSharedPickupsAndRoundScores(){
            Gather(0);Gather(1,1);var snapshot=game.CaptureRace(15,_=>3);
            game.ConfigureOnline(Allocation(),0,false);game.ApplyRace(snapshot);
            Assert.IsFalse(game.HasSimulationAuthority);Assert.AreEqual(1,game.Course.Collection.Points(0));Assert.AreEqual(1,game.Course.Collection.Points(1));Assert.IsFalse(game.Course.Collection.Available(0));Assert.IsTrue(game.Course.Collection.Available(2));
            Assert.IsFalse(game.Course.Root.transform.Find("Bloom 0").gameObject.activeSelf);
            Assert.IsFalse(game.Course.Collection.Collect(2,game.Player));yield return null;
        }
        [UnityTest] public IEnumerator MixedGrandPrixRetainsEntrantsAndResetsCollectionScores(){
            yield return Begin(Allocation("grand_prix",new[]{7,6,7}));Gather(0);Gather(1,1);game.SendMessage("TimeoutRound");Assert.AreEqual(MatchPhase.RoundResults,game.Phase);int score=game.Scores[0];game.NextRound();Assert.AreEqual(6,game.Course.Index);Assert.AreEqual(4,game.Runners.Count);
            game.enabled=true;while(game.Phase==MatchPhase.Countdown)yield return null;game.enabled=false;game.SendMessage("TimeoutRound");game.NextRound();Assert.AreEqual(7,game.Course.Index);Assert.AreEqual(0,game.Course.Collection.Points(0));Assert.AreEqual(score,game.Scores[0]);yield return null;
        }
        [UnityTest] public IEnumerator SimulatedBotsGatherAndFinishBeforeTheRoundDeadline(){
            yield return Begin(Allocation());foreach(var r in game.Runners){r.Teleport(r.RespawnPoint);r.IsBot=true;}game.enabled=true;
            float deadline=Time.time+85;while(game.Phase!=MatchPhase.Podium&&Time.time<deadline)yield return null;
            game.enabled=false;Assert.AreEqual(MatchPhase.Podium,game.Phase);Assert.That(game.Elapsed,Is.InRange(75,76));Assert.Greater(game.Course.Collection.Points(game.Winner),0);Assert.GreaterOrEqual(game.Runners.Count(r=>game.Course.Collection.Points(r.Id)>0),2);
        }
        [Test] public void FullThirtyTwoPlayerSnapshotFitsDatagramAndRetainsScores(){
            var snapshot=new RaceSnapshot{Tick=1,Phase=MatchPhase.Podium,Round=1,Rounds=1,Course=7,Capacity=32,Mode=PlayMode.GrandPrix,Winner=0,BloomStage=42,CollectedBlooms=BloomHunt.CommonMask,FinishOrder=Enumerable.Range(0,32).Select(i=>(byte)i).ToArray(),Runners=Enumerable.Range(0,32).Select(i=>new RaceRunnerState{Slot=(byte)i,Blooms=(ushort)(65535-i),Score=320-i*10}).ToArray()};
            var writer=new FastBufferWriter(RaceProtocol.MaxSnapshotBytes,Allocator.Temp);
            try{RaceProtocol.WriteSnapshot(ref writer,snapshot);Assert.LessOrEqual(writer.Length,1200);var reader=new FastBufferReader(writer,Allocator.Temp);try{var copy=RaceProtocol.ReadSnapshot(ref reader);Assert.AreEqual(42,copy.BloomStage);Assert.AreEqual(snapshot.CollectedBlooms,copy.CollectedBlooms);Assert.AreEqual(65504,copy.Runners[31].Blooms);Assert.AreEqual(32,copy.FinishOrder.Length);}finally{reader.Dispose();}}finally{writer.Dispose();}
        }
        [Test] public void CollectibleUsesAuthoredFlowerMeshesAtPlayableScale(){var prefab=Resources.Load<GameObject>("BloomPickup");Assert.IsNotNull(prefab);var instance=UnityEngine.Object.Instantiate(prefab);try{var meshes=instance.GetComponentsInChildren<MeshRenderer>();Assert.AreEqual(2,meshes.Length);Assert.IsTrue(meshes.Any(m=>m.name=="BloomCenter"));var bounds=meshes[0].bounds;foreach(var mesh in meshes)bounds.Encapsulate(mesh.bounds);Assert.That(bounds.size.x,Is.InRange(.9f,1.3f));Assert.That(bounds.size.y,Is.InRange(.9f,1.3f));Assert.Less(bounds.size.z,.5f);Assert.IsEmpty(instance.GetComponentsInChildren<Collider>());}finally{UnityEngine.Object.DestroyImmediate(instance);}}
    }
}

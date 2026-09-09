using System.Collections;
using System.Linq;
using NUnit.Framework;
using TumbleCircuit.Online;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class RaceAuthorityTests
    {
        MatchDirector game;
        RaceAllocation Allocation(bool abilities=false)=>new RaceAllocation{matchId="test-match",mode="knockout",maxPlayers=2,playlist=new[]{0},abilities=abilities,players=new[]{new RacePlayer{id="host",name="Host"},new RacePlayer{id="guest",name="Guest"}}};
        [UnitySetUp]public IEnumerator Setup(){game=MatchDirector.Instance;if(!game)game=new GameObject("Authority Test").AddComponent<MatchDirector>();Time.captureDeltaTime=1f/60;yield return null;}
        [UnityTearDown]public IEnumerator Cleanup(){game.GoHome();Time.captureDeltaTime=0;yield return null;}
        [UnityTest]public IEnumerator ReplicaCannotSetFinishOrApplyItsOwnHazardImpulse()
        {
            game.ConfigureOnline(Allocation(),1,false);
            game.ApplyRace(new RaceSnapshot{Tick=1,Phase=MatchPhase.Playing,Round=1,Rounds=1,Course=0,Capacity=1,Winner=-1,Mode=PlayMode.Knockout,FinishOrder=new byte[0],Runners=new[]{new RaceRunnerState{Slot=0,Flags=8,Position=new Vector3(0,.2f,0)},new RaceRunnerState{Slot=1,Flags=8,Position=new Vector3(2,.2f,0)}}});
            var player=game.Player;Assert.AreEqual(1,player.Id);Assert.IsTrue(player.Grounded,"Grounded state must come from the server for remote controllers.");
            player.Checkpoint=game.Course.Checkpoints.Count;game.TryFinish(player);player.Knock(Vector3.forward*100);
            Assert.IsFalse(player.Qualified);Assert.AreEqual(0,game.Standings.FinishOrder.Count);Assert.AreEqual(0,player.Stun);
            yield return null;
        }
        [UnityTest]public IEnumerator FailedRaceLoadClearsPartialWorldAndOffersFreshMatch()
        {
            game.ConfigureOnline(Allocation(),1,false);
            game.ApplyRace(new RaceSnapshot{Tick=1,Phase=MatchPhase.Playing,Round=1,Rounds=1,Course=0,Capacity=1,Winner=-1,Mode=PlayMode.Knockout,FinishOrder=new byte[0],Runners=new[]{new RaceRunnerState{Slot=0,Flags=8,Position=Vector3.zero},new RaceRunnerState{Slot=1,Flags=8,Position=Vector3.right*2}}});
            game.Hud.RaceLoadFailed();yield return null;
            Assert.IsFalse(game.IsOnline);Assert.IsNull(game.Course);Assert.AreEqual(MatchPhase.Home,game.Phase);
            Assert.IsTrue(Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None).Any(b=>b.name=="FIND NEW MATCH"));
        }
        [UnityTest]public IEnumerator ServerDisablesAbilitiesEvenWhenInputRequestsDash()
        {
            game.ConfigureOnline(Allocation(),-1,true);
            while(game.Phase==MatchPhase.Countdown)yield return null;
            var runner=game.Runners.First(r=>r.Id==0);
            runner.SetCommand(new RunnerCommand{Move=Vector2.up,Dash=true});runner.Simulate(1f/30);
            Assert.AreEqual(0,runner.DashCooldown);Assert.LessOrEqual(new Vector2(runner.Velocity.x,runner.Velocity.z).magnitude,8.61f);
        }
        [UnityTest]public IEnumerator UnattendedMatchFinishesWithoutAwardingAWinToAnAbsentPlayer()
        {
            var allocation=Allocation();allocation.botFill=true;allocation.maxPlayers=8;allocation.playlist=new[]{0,9,4};
            game.ConfigureOnline(allocation,-1,true);
            game.FinishUnattendedOnlineMatch();
            Assert.AreEqual(MatchPhase.Podium,game.Phase);
            Assert.AreEqual(-1,game.Winner);
            var results=game.OnlineResults();Assert.AreEqual(2,results.placements.Length);
            Assert.IsTrue(results.placements.All(p=>!p.finished));
            game.FinishUnattendedOnlineMatch();Assert.AreEqual(MatchPhase.Podium,game.Phase);
            yield return null;
        }
    }
}

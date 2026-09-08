using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TumbleCircuit.Online;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TumbleCircuit.Tests
{
    public sealed class ResultsUiTests
    {
        static Button Button(string name)=>Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.name==name);
        static bool Text(string value)=>Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(t=>t.text==value);
        static IEnumerator Begin(MatchDirector game,PlayMode mode,int map,int bots=0,int rounds=1) {
            game.StartMatch(mode,map,bots,rounds);typeof(MatchDirector).GetProperty("Phase").SetValue(game,MatchPhase.Playing);yield return null;
        }
        [UnityTest] public IEnumerator RoundBoardPagesAllQualifiersAndDestroysItsPortraitOnContinue() {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Results test").AddComponent<MatchDirector>();yield return null;
            yield return Begin(game,PlayMode.GrandPrix,0,31,2);
            foreach(var runner in game.Runners.ToArray()){runner.Checkpoint=game.Course.Checkpoints.Count;game.TryFinish(runner);}
            Assert.AreEqual(MatchPhase.RoundResults,game.Phase);Assert.IsTrue(Text("QUALIFIED!"));
            Assert.IsFalse(Text("DELIVERED! · Place 1"),"The race toast must clear before displaying the result header.");
            Assert.AreEqual(1,Object.FindObjectsByType<ResultStage>(FindObjectsSortMode.None).Length);
            for(int p=0;p<6;p++) {
                Assert.AreEqual(p==5?2:6,Object.FindObjectsByType<LobbyPanel>(FindObjectsSortMode.None).Count(r=>r.name.StartsWith("Result row ")));
                if(p<5){Button("›").onClick.Invoke();yield return null;}
            }
            Button("NEXT ROUND").onClick.Invoke();yield return null;
            Assert.AreEqual(MatchPhase.Countdown,game.Phase);Assert.AreEqual(2,game.RoundNumber);
            Assert.IsEmpty(Object.FindObjectsByType<ResultStage>(FindObjectsSortMode.None));
            Assert.IsFalse(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t=>t.name=="Result portrait studio"));
            game.GoHome();yield return null;
        }
        [UnityTest] public IEnumerator ReplayKeepsOriginalRouteAndRosterAndLocalResultsNeverShowRewards() {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Replay test").AddComponent<MatchDirector>();yield return null;
            yield return Begin(game,PlayMode.GrandPrix,1,3,2);
            foreach(var runner in game.Runners.ToArray()){runner.Checkpoint=game.Course.Checkpoints.Count;game.TryFinish(runner);}
            game.NextRound();typeof(MatchDirector).GetProperty("Phase").SetValue(game,MatchPhase.Playing);
            foreach(var runner in game.Runners.ToArray()){runner.Checkpoint=game.Course.Checkpoints.Count;game.TryFinish(runner);}
            yield return null;Assert.AreEqual(MatchPhase.Podium,game.Phase);Assert.AreEqual(2,game.Course.Index);
            Assert.IsTrue(Text("LOCAL RUN COMPLETE"));Assert.IsFalse(Text("REWARDS SAVED"));
            Button("VIEW STANDINGS").onClick.Invoke();yield return null;Assert.IsTrue(Text("FINAL SCOREBOARD"));
            Button("‹ BACK TO RESULTS").onClick.Invoke();yield return null;
            Button("PLAY AGAIN").onClick.Invoke();yield return null;
            Assert.AreEqual(1,game.Course.Index);Assert.AreEqual(2,game.RoundCount);Assert.AreEqual(4,game.Runners.Count);
            game.GoHome();yield return null;
        }
        [UnityTest] public IEnumerator ReplicaResultsShowSharedTeamWinAndOnlyConfirmedReceiptAmounts() {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Receipt UI test").AddComponent<MatchDirector>();yield return null;
            game.ConfigureOnline(new RaceAllocation{matchId="receipt-ui-test",mode="teams",playlist=new[]{4},maxPlayers=4,teamCount=2,
                players=Enumerable.Range(0,4).Select(i=>new RacePlayer{id=i.ToString(),name="Courier "+i,team=i%2,equipment=new EquippedSlots{body=i%2==0?"body_mallow":"body_cloud"}}).ToArray()},2,false);
            game.ApplyRace(new RaceSnapshot{Tick=1,Phase=MatchPhase.Podium,Round=1,Rounds=1,Course=4,Mode=PlayMode.Teams,Capacity=4,Winner=0,FinishOrder=new byte[]{0,2},
                Runners=Enumerable.Range(0,4).Select(i=>new RaceRunnerState{Slot=(byte)i,Flags=(byte)(i%2==0?1:2),Score=i%2==0?100:0,Position=new Vector3(i,0,0)}).ToArray()});
            yield return null;Assert.IsTrue(Text("VICTORY!"));Assert.IsTrue(Text("WINNING TEAM"));Assert.IsTrue(Text("SAVING YOUR RESULT…"));
            var apply=typeof(GameHud).GetMethod("ApplyReceipt",BindingFlags.NonPublic|BindingFlags.Instance);
            apply.Invoke(game.Hud,new object[]{new MatchConnection{state="playing",awarded=false}});Assert.IsFalse(Text("REWARDS SAVED"));
            apply.Invoke(game.Hud,new object[]{new MatchConnection{state="finished",visibility="public",awarded=true,place=1,reward_bolts=125,reward_xp=230}});yield return null;
            Assert.IsTrue(Text("REWARDS SAVED"));Assert.IsTrue(Text("+125"));Assert.IsTrue(Text("+230"));
            apply.Invoke(game.Hud,new object[]{new MatchConnection{state="finished",visibility="private",place=1}});yield return null;
            Assert.IsTrue(Text("PRIVATE RUN SAVED"));Assert.IsFalse(Text("+125"));Assert.IsFalse(Text("+230"));
            Assert.IsNotNull(Button("RETURN TO PARTY"));Assert.IsFalse(Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b=>b.name=="PLAY AGAIN"));
            Button("VIEW STANDINGS").onClick.Invoke();yield return null;
            Assert.IsTrue(Text("×"),"Eliminated finalists must not receive a qualification checkmark.");
            game.GoHome();yield return null;
        }
        [UnityTest] public IEnumerator ReturningToPartyWorksWhileTheHomeAccountRefreshIsBusy() {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Return party test").AddComponent<MatchDirector>();yield return null;
            var hud=game.Hud;var flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var serviceField=typeof(GameHud).GetField("service",flags);var busyField=typeof(GameHud).GetField("serviceBusy",flags);
            var previous=serviceField.GetValue(hud);
            using(var client=new GameServiceClient("https://results-ui.invalid",new DeviceCredentials())) {
                var room=new PartySnapshot{code="RESULT",visibility="public",host_id="host",state="finished",mode="knockout",max_players=32,playlist=new[]{0,1,3},members=new[]{new PartyMember{id="host",name="Finished courier",equipment=new EquippedSlots{body="body_cloud"}}}};
                typeof(GameServiceClient).GetProperty("Party").SetValue(client,room);
                serviceField.SetValue(hud,client);busyField.SetValue(hud,true);
                try {
                    typeof(GameHud).GetMethod("ReturnToResultParty",flags).Invoke(hud,null);yield return null;
                    Assert.AreEqual(MatchPhase.Home,game.Phase);Assert.IsTrue(Text("Finished courier"));
                    Assert.IsNotNull(Button("LEAVE LOBBY"));Assert.IsFalse(Text("PLAY WITH FRIENDS"));
                    Assert.IsFalse(Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b=>b.name=="PLAY"));
                }finally{serviceField.SetValue(hud,previous);busyField.SetValue(hud,false);game.GoHome();}
            }
            yield return null;
        }
    }
}

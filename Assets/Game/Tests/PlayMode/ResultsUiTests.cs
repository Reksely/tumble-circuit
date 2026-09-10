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
            yield return Begin(game,PlayMode.GrandPrix,0,22,2);
            foreach(var runner in game.Runners.ToArray()){runner.Checkpoint=game.Course.Checkpoints.Count;game.TryFinish(runner);}
            Assert.AreEqual(MatchPhase.RoundResults,game.Phase);Assert.IsTrue(Text("QUALIFIED!"));
            Assert.IsFalse(Text("DELIVERED! · Place 1"),"The race toast must clear before displaying the result header.");
            // The round board is a single lineup of every courier rather than the paged
            // portrait board it used to be, so there is no ResultStage and no page buttons
            // here. The behaviour under test is unchanged: every courier in the round is
            // shown exactly once, the local courier is marked, and continuing cleans up.
            var cells=Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t=>t.name.StartsWith("Round podium ")).Select(t=>t.name).ToArray();
            Assert.AreEqual(game.Runners.Count,cells.Length,"Every courier must appear on the round board.");
            Assert.AreEqual(cells.Length,cells.Distinct().Count(),"No courier may be listed twice.");
            Assert.IsTrue(Text("YOU"),"The local courier must be identifiable on the board.");
            Assert.IsTrue(Text(game.Standings.FinishOrder.Count+" QUALIFIED"));
            Button("NEXT ROUND").onClick.Invoke();yield return null;
            Assert.AreEqual(MatchPhase.Countdown,game.Phase);Assert.AreEqual(2,game.RoundNumber);
            Assert.IsEmpty(Object.FindObjectsByType<ResultStage>(FindObjectsSortMode.None));
            Assert.IsFalse(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t=>t.name=="Result portrait studio"));
            game.GoHome();yield return null;
        }
        static readonly string[] Dressing={"Result decoration","Result stage glow","Next action glow","Result character portrait","Local courier spotlight"};
        // Every decorative element of a result scene must let taps through to the next action.
        static void AssertDressingIsPassive(params string[] required) {
            var dressing=Object.FindObjectsByType<Graphic>(FindObjectsSortMode.None).Where(g=>Dressing.Contains(g.name)).ToArray();
            Assert.IsNotEmpty(dressing);
            foreach(string name in required)Assert.IsTrue(dressing.Any(g=>g.name==name),name+" must be part of the scene.");
            foreach(var graphic in dressing)Assert.IsFalse(graphic.raycastTarget,graphic.name+" must never intercept the next action.");
        }
        static void AssertNextAction(string title) {
            var button=Button(title);Assert.IsTrue(button.interactable);Assert.IsTrue(button.targetGraphic.raycastTarget);
            var glow=Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Single(t=>t.name=="Next action glow");
            Assert.AreEqual(button.transform.parent,glow.parent);
            Assert.Less(glow.GetSiblingIndex(),button.transform.GetSiblingIndex(),"The glow draws under the button, never over it.");
        }
        [UnityTest] public IEnumerator PodiumStagesTheWinnerSceneWithAnUnblockedNextAction() {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Podium scene test").AddComponent<MatchDirector>();yield return null;
            yield return Begin(game,PlayMode.Practice,0,3,1);
            foreach(var runner in game.Runners.ToArray()){runner.Checkpoint=game.Course.Checkpoints.Count;game.TryFinish(runner);}
            yield return null;Assert.AreEqual(MatchPhase.Podium,game.Phase);Assert.IsTrue(Text("PRACTICE COMPLETE"));
            var stage=Object.FindObjectsByType<ResultStage>(FindObjectsSortMode.None).Single();
            Assert.IsTrue(stage.Staged);Assert.IsTrue(stage.Celebration,"A podium with a winner is a celebration scene.");
            Assert.IsNotEmpty(Object.FindObjectsByType<ResultScene>(FindObjectsSortMode.None));
            AssertDressingIsPassive("Result decoration","Result stage glow","Result character portrait");
            AssertNextAction("PLAY AGAIN");
            Assert.IsNotNull(Button("VIEW STANDINGS"));Assert.IsNotNull(Button("HOME"));
            yield return null;yield return null;
            Assert.AreEqual(1,Object.FindObjectsByType<ResultStage>(FindObjectsSortMode.None).Length,"The scene never spawns extra portraits while it plays.");
            game.GoHome();yield return null;
            Assert.IsEmpty(Object.FindObjectsByType<ResultStage>(FindObjectsSortMode.None));
            Assert.IsFalse(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t=>t.name=="Result portrait studio"));
        }
        [UnityTest] public IEnumerator EliminatedCourierGetsTheSoftSceneAndTheRoundBoardStaysPortraitFree() {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Elimination scene test").AddComponent<MatchDirector>();yield return null;
            yield return Begin(game,PlayMode.Practice,0,3,1);
            foreach(var runner in game.Runners.Where(r=>r.Id!=game.LocalPlayerId).ToArray()){runner.Checkpoint=game.Course.Checkpoints.Count;game.TryFinish(runner);}
            typeof(MatchDirector).GetMethod("EndRound",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(game,null);yield return null;
            Assert.AreEqual(MatchPhase.Podium,game.Phase);Assert.AreNotEqual(game.LocalPlayerId,game.Winner);Assert.IsTrue(Text("ELIMINATED"));
            Button("VIEW STANDINGS").onClick.Invoke();yield return null;
            var stage=Object.FindObjectsByType<ResultStage>(FindObjectsSortMode.None).Single();
            Assert.IsTrue(stage.Staged);Assert.IsFalse(stage.Celebration,"The standings board shows the local courier's own, softer scene.");
            AssertDressingIsPassive("Result stage glow","Result character portrait");
            AssertNextAction("‹ BACK TO RESULTS");
            game.GoHome();yield return null;
            Assert.IsEmpty(Object.FindObjectsByType<ResultStage>(FindObjectsSortMode.None));
        }
        [UnityTest] public IEnumerator RoundBoardSpotlightsTheLocalCourierWithoutALivePortrait() {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Round board scene test").AddComponent<MatchDirector>();yield return null;
            yield return Begin(game,PlayMode.GrandPrix,0,5,2);
            foreach(var runner in game.Runners.ToArray()){runner.Checkpoint=game.Course.Checkpoints.Count;game.TryFinish(runner);}
            Assert.AreEqual(MatchPhase.RoundResults,game.Phase);
            // The lineup is the scene here: the local courier is lit, the page is dressed, and
            // there is still no live portrait on the round board.
            Assert.IsEmpty(Object.FindObjectsByType<ResultStage>(FindObjectsSortMode.None));
            Assert.IsNotEmpty(Object.FindObjectsByType<ResultScene>(FindObjectsSortMode.None));
            AssertDressingIsPassive("Result decoration","Local courier spotlight");
            Assert.AreEqual(1,Object.FindObjectsByType<Graphic>(FindObjectsSortMode.None).Count(g=>g.name=="Local courier spotlight"));
            AssertNextAction("NEXT ROUND");
            game.GoHome();yield return null;
        }
        [UnityTest] public IEnumerator ReplayKeepsOriginalRouteAndRosterAndLocalResultsNeverShowRewards() {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Replay test").AddComponent<MatchDirector>();yield return null;
            yield return Begin(game,PlayMode.GrandPrix,1,3,2);
            foreach(var runner in game.Runners.ToArray()){runner.Checkpoint=game.Course.Checkpoints.Count;game.TryFinish(runner);}
            game.NextRound();typeof(MatchDirector).GetProperty("Phase").SetValue(game,MatchPhase.Playing);
            foreach(var runner in game.Runners.ToArray()){runner.Checkpoint=game.Course.Checkpoints.Count;game.TryFinish(runner);}
            yield return null;Assert.AreEqual(MatchPhase.Podium,game.Phase);Assert.AreEqual(2,game.Course.Index);
            Assert.IsTrue(Text("PRACTICE COMPLETE"));Assert.IsFalse(Text("REWARDS SAVED"));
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
            yield return null;Assert.IsTrue(Text("VICTORY!"));Assert.IsTrue(Text("WINNING TEAM"));Assert.IsTrue(Text("SAVING…"));
            var apply=typeof(GameHud).GetMethod("ApplyReceipt",BindingFlags.NonPublic|BindingFlags.Instance);
            apply.Invoke(game.Hud,new object[]{new MatchConnection{state="playing",awarded=false}});Assert.IsFalse(Text("REWARDS SAVED"));
            // The receipt panel was redesigned: the header is "YOUR REWARDS" and the amounts
            // animate up from +0 through RewardCountUp, so the final figures only exist once
            // the count-up finishes. Reduced motion writes them immediately, which is what
            // this assertion needs; the behaviour under test is unchanged, namely that a
            // public awarded receipt shows both reward amounts and a private one shows none.
            bool reduced=game.Profile.reducedMotion;game.Profile.reducedMotion=true;
            try {
                apply.Invoke(game.Hud,new object[]{new MatchConnection{state="finished",visibility="public",awarded=true,place=1,reward_bolts=125,reward_xp=230}});yield return null;
                Assert.IsTrue(Text("YOUR REWARDS"));Assert.IsTrue(Text("+125"));Assert.IsTrue(Text("+230"));
            } finally { game.Profile.reducedMotion=reduced; }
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
                    Assert.AreEqual(MatchPhase.Home,game.Phase);Assert.IsTrue(Text("MATCH COMPLETE"));
                    Assert.IsNotNull(Button("HOME"));Assert.IsFalse(Text("PLAY WITH FRIENDS"));
                    Assert.IsFalse(Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b=>b.name=="PLAY"));
                }finally{serviceField.SetValue(hud,previous);busyField.SetValue(hud,false);game.GoHome();}
            }
            yield return null;
        }
    }
}

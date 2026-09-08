using System.Collections;
using System.Linq;
using NUnit.Framework;
using TumbleCircuit.Online;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class TeamRaceTests
    {
        MatchDirector game;
        RaceAllocation Allocation(int teams=2,int[] routes=null)=>new RaceAllocation{matchId="team-race",mode="teams",playlist=routes??new[]{6},maxPlayers=teams*2,teamCount=teams,players=Enumerable.Range(0,teams*2).Select(i=>new RacePlayer{id="racer-"+i,name="Racer "+i,team=i%teams}).ToArray()};
        [UnitySetUp] public IEnumerator Setup() {
            game=MatchDirector.Instance;if(!game)game=new GameObject("Team race test").AddComponent<MatchDirector>();yield return null;
            game.enabled=true;Time.captureDeltaTime=1f/60;game.ConfigureOnline(Allocation(),0,true);
            while(game.Phase==MatchPhase.Countdown)yield return null;game.enabled=false;
            foreach(var r in game.Runners)r.IsBot=false;
        }
        [UnityTearDown] public IEnumerator Cleanup(){game.enabled=true;game.GoHome();Time.captureDeltaTime=0;yield return null;}
        void Finish(int slot){var r=game.Runners.Single(p=>p.Id==slot);r.Checkpoint=game.Course.Checkpoints.Count;game.TryFinish(r);}
        [UnityTest] public IEnumerator CollectiveFinishesBeatOneFastRunnerAndTimeoutAdvancesWholeTeam() {
            Assert.IsTrue(game.IsTeamRace);Assert.IsNull(game.Teams);
            Finish(0);Finish(1);Finish(3); // Sky 4, Coral 3+2. Sky's remaining runner is unfinished.
            Assert.AreEqual(4,game.TeamRacePoints(0));Assert.AreEqual(5,game.TeamRacePoints(1));
            Assert.AreEqual(MatchPhase.Playing,game.Phase);
            game.SendMessage("TimeoutRound");Assert.AreEqual(1,game.WinningTeam);
            Assert.IsFalse(game.Runners.Single(r=>r.Id==0).Qualified,"Crossing first is not team qualification.");
            Assert.IsTrue(game.OnlineResults().placements.Where(p=>p.playerId=="racer-1"||p.playerId=="racer-3").All(p=>p.place==1&&p.finished));yield return null;
        }
        [UnityTest] public IEnumerator TiedPointsUseEarliestFinishAndNoFinishHasNoWinner() {
            Finish(0);Finish(1);Finish(3);Finish(2); // 4+1 versus 3+2.
            Assert.AreEqual(MatchPhase.Podium,game.Phase);Assert.AreEqual(0,game.WinningTeam);
            Assert.AreEqual(5,game.TeamRacePoints(0));Assert.AreEqual(5,game.TeamRacePoints(1));
            game.ConfigureOnline(Allocation(),0,true);game.enabled=true;while(game.Phase==MatchPhase.Countdown)yield return null;game.enabled=false;
            game.SendMessage("TimeoutRound");Assert.AreEqual(-1,game.Winner);Assert.IsTrue(game.OnlineResults().placements.All(p=>!p.finished));yield return null;
        }
        [UnityTest] public IEnumerator MixedPlaylistAdvancesUnfinishedTeammatesButExcludesForfeits() {
            game.ConfigureOnline(Allocation(4,new[]{6,4}),0,true);game.enabled=true;while(game.Phase==MatchPhase.Countdown)yield return null;game.enabled=false;
            Finish(0);Finish(1);game.Forfeit(4);game.SendMessage("TimeoutRound");
            Assert.AreEqual(MatchPhase.RoundResults,game.Phase);
            Assert.IsTrue(game.Runners.Single(r=>r.Id==5).Qualified,"An unfinished teammate advances with Coral.");
            Assert.IsFalse(game.Runners.Single(r=>r.Id==4).Qualified,"A forfeited teammate cannot advance.");
            game.NextRound();Assert.AreEqual(4,game.Course.Index);Assert.IsNotNull(game.Teams);
            CollectionAssert.AreEquivalent(new[]{0,1,5},game.Runners.Select(r=>r.Id));yield return null;
        }
        [UnityTest] public IEnumerator SnapshotRestoresScoresAndTeamQualificationIndependentlyOfFinishes() {
            Finish(1);game.SendMessage("TimeoutRound");var snapshot=game.CaptureRace(1,_=>0);
            game.ConfigureOnline(Allocation(),0,false);game.ApplyRace(snapshot);
            Assert.AreEqual(4,game.TeamRacePoints(1));Assert.AreEqual(1,game.WinningTeam);
            Assert.IsTrue(game.Runners.Single(r=>r.Id==3).Qualified);Assert.IsFalse(game.Standings.FinishOrder.Contains(3));
            Assert.IsNull(game.Teams);Assert.IsFalse(game.CanRevive(0));yield return null;
        }
        [UnityTest] public IEnumerator PublicSquadsFillEvenlyAndAdvanceFromSixteenToEightToOneWinningTeam() {
            var allocation=Allocation(4,new[]{6,4});allocation.maxPlayers=16;allocation.botFill=true;
            allocation.players=allocation.players.Take(2).ToArray();
            game.ConfigureOnline(allocation,0,true);game.enabled=true;while(game.Phase==MatchPhase.Countdown)yield return null;game.enabled=false;
            Assert.AreEqual(16,game.Runners.Count);
            foreach(int team in Enumerable.Range(0,4))Assert.AreEqual(4,game.Runners.Count(r=>game.TeamOf(r.Id)==team));
            Assert.AreEqual(14,game.Runners.Count(r=>r.IsBot));
            foreach(var runner in game.Runners)runner.IsBot=false;
            Finish(0);Finish(1);game.SendMessage("TimeoutRound");
            Assert.AreEqual(MatchPhase.RoundResults,game.Phase);
            game.NextRound();Assert.AreEqual(8,game.Runners.Count);Assert.AreEqual(4,game.Course.Index);
            game.enabled=true;while(game.Phase==MatchPhase.Countdown)yield return null;game.enabled=false;
            foreach(var runner in game.Runners)runner.IsBot=false;
            foreach(var runner in game.Runners.Where(r=>game.TeamOf(r.Id)==1).ToArray())game.Fall(runner);
            game.SendMessage("TickTeams");Assert.AreEqual(MatchPhase.Podium,game.Phase);Assert.AreEqual(0,game.WinningTeam);
            var results=game.OnlineResults().placements;Assert.AreEqual(2,results.Length);
            Assert.AreEqual(1,results.Single(p=>p.playerId=="racer-0").place);
            Assert.AreEqual(2,results.Single(p=>p.playerId=="racer-1").place);
        }
        [UnityTest] public IEnumerator FallsEliminateAndUncatchableTeamEndsWithoutWaitingForTimeout() {
            Finish(0);Assert.IsFalse(game.TeamRaceDecided());
            game.Fall(game.Runners.Single(r=>r.Id==1));
            Assert.IsTrue(game.Runners.Single(r=>r.Id==1).Eliminated);Assert.IsFalse(game.CanRevive(1));
            Assert.IsTrue(game.TeamRaceDecided(),"Coral's last courier can earn at most three points against Sky's four.");
            game.enabled=true;yield return new WaitForFixedUpdate();game.enabled=false;
            Assert.AreEqual(MatchPhase.Podium,game.Phase);Assert.AreEqual(0,game.WinningTeam);
            Assert.IsTrue(game.Runners.Single(r=>r.Id==2).Qualified);
        }
    }
}

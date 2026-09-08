using System.Collections;
using System.Linq;
using NUnit.Framework;
using TumbleCircuit.Online;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class TeamSurvivalTests
    {
        MatchDirector game;
        [UnitySetUp] public IEnumerator Setup()
        {
            game=MatchDirector.Instance;if(!game)game=new GameObject("Team Test Game").AddComponent<MatchDirector>();
            yield return null;game.enabled=true;Time.captureDeltaTime=1f/60;Random.InitState(923);
            game.StartMatch(PlayMode.Teams,4,5,1);while(game.Phase==MatchPhase.Countdown)yield return null;
            game.enabled=false;
            foreach(var r in game.Runners){r.IsBot=false;r.Teleport(new Vector3(-6,.1f,-7));r.SetCommand(default);}
        }
        [UnityTearDown] public IEnumerator Cleanup(){game.enabled=true;game.GoHome();Time.captureDeltaTime=0;yield return null;}
        RunnerMotor Runner(int id)=>game.Runners.First(r=>r.Id==id);
        void Collect(int slot)
        {
            game.Teams.Tick(game.Teams.State.NextSpawn);
            Assert.IsTrue(game.Teams.State.Active);
            Runner(slot).Teleport(game.Teams.State.Position-Vector3.up*.85f);
            Assert.IsTrue(game.Teams.TryCollect(Runner(slot)));
        }
        [UnityTest] public IEnumerator OrbsReviveInEliminationOrderAndCanBeDeniedByAFullTeam()
        {
            var orb=Resources.Load<GameObject>("RevivalOrb");Assert.IsNotNull(orb);Assert.AreEqual(2,orb.GetComponentsInChildren<MeshFilter>().Length);
            game.Fall(Runner(4));game.Fall(Runner(2));Collect(0);
            Assert.IsTrue(Runner(4).Active);Assert.IsTrue(Runner(2).Eliminated);
            Assert.IsFalse(game.Standings.IsEliminated(4));Assert.AreEqual(2,game.Teams.ActiveTeams);
            Assert.That(game.Teams.State.NextSpawn-game.Elapsed,Is.InRange(6f,12f));
            Runner(0).Teleport(new Vector3(-6,.1f,-7));Runner(4).Teleport(new Vector3(-6,.1f,-7));
            Collect(1);Assert.IsTrue(Runner(2).Eliminated,"A full opposing team consumes the orb without reviving its opponent.");
            Assert.IsFalse(game.Teams.State.Active);yield return null;
        }
        [UnityTest] public IEnumerator WholeWinningTeamQualifiesIncludingItsEliminatedMember()
        {
            game.Fall(Runner(2));foreach(int id in new[]{1,3,5})game.Fall(Runner(id));
            game.enabled=true;yield return new WaitForFixedUpdate();game.enabled=false;
            Assert.AreEqual(MatchPhase.Podium,game.Phase);Assert.AreEqual(0,game.WinningTeam);
            foreach(int id in new[]{0,2,4})Assert.IsTrue(game.Standings.IsQualified(id),"The winning team shares qualification.");
        }
        [UnityTest] public IEnumerator OrbStateRestoresForLateClientsWithoutClientCollectionAuthority()
        {
            var allocation=new RaceAllocation{matchId="team-replica",mode="teams",playlist=new[]{4},maxPlayers=6,teamCount=2,players=Enumerable.Range(0,6).Select(i=>new RacePlayer{id="team-player-"+i,name="Courier "+i,team=i%2}).ToArray()};
            game.ConfigureOnline(allocation,0,false);
            var orb=new RevivalOrbState{Active=true,Position=new Vector3(1,1,-2),NextSpawn=8};
            game.ApplyRace(new RaceSnapshot{Tick=1,Phase=MatchPhase.Playing,Round=1,Rounds=1,Course=4,Capacity=6,Mode=PlayMode.Teams,Winner=-1,Elapsed=9,Orb=orb,FinishOrder=new byte[0],Runners=Enumerable.Range(0,6).Select(i=>new RaceRunnerState{Slot=(byte)i,Position=orb.Position-Vector3.up*.85f,Flags=8}).ToArray()});
            Assert.IsTrue(game.Teams.State.Active);Assert.AreEqual(orb.Position,game.Teams.State.Position);
            Assert.IsFalse(game.Teams.TryCollect(game.Player));Assert.IsTrue(game.Teams.State.Active);
            Assert.AreEqual(1,game.TeamOf(3));yield return null;
        }
        [UnityTest] public IEnumerator ForfeitedTeammatesCannotReturnAndTeamResultsSharePlaces()
        {
            var allocation=new RaceAllocation{matchId="team-authority",mode="teams",playlist=new[]{4},maxPlayers=6,teamCount=2,players=Enumerable.Range(0,6).Select(i=>new RacePlayer{id="team-player-"+i,name="Courier "+i,team=i%2}).ToArray()};
            game.ConfigureOnline(allocation,0,true);game.enabled=true;while(game.Phase==MatchPhase.Countdown)yield return null;game.enabled=false;
            game.Forfeit(2);Assert.IsFalse(game.CanRevive(2));Assert.IsFalse(game.ReviveTeammate(2,new Vector3(0,.1f,0)));
            foreach(int id in new[]{1,3,5})game.Fall(Runner(id));
            game.enabled=true;yield return new WaitForFixedUpdate();game.enabled=false;
            var results=game.OnlineResults().placements;
            Assert.AreEqual(1,results.Single(p=>p.playerId=="team-player-0").place);
            Assert.AreEqual(1,results.Single(p=>p.playerId=="team-player-4").place);
            Assert.IsFalse(results.Single(p=>p.playerId=="team-player-2").finished);
            Assert.AreEqual(2,results.Single(p=>p.playerId=="team-player-1").place);
        }
    }
}

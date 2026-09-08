using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TumbleCircuit.Online;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class MapCapacityTests
    {
        MatchDirector game;bool enabled;
        [UnitySetUp]public IEnumerator Setup(){game=MatchDirector.Instance;if(!game)game=new GameObject("Map capacity test").AddComponent<MatchDirector>();yield return null;enabled=game.enabled;game.enabled=false;}
        [UnityTearDown]public IEnumerator Cleanup(){game.enabled=enabled;game.GoHome();yield return null;}
        RaceAllocation Allocation(string mode,int count,int[] route)=>new RaceAllocation{matchId="capacity",mode=mode,maxPlayers=count,playlist=route,botFill=true,players=new[]{new RacePlayer{id="human",name="Human"}}};
        [UnityTest]public IEnumerator EveryPracticeMapClampsPopulationAndKeepsUniqueSpawns()
        {
            foreach(int map in Enumerable.Range(0,GameCatalog.Courses.Length)) {
                game.StartMatch(PlayMode.Practice,map,31);
                Assert.AreEqual(GameCatalog.Courses[map].MaxPlayers,game.Runners.Count,"Map "+map);
                Assert.AreEqual(game.Runners.Count,game.Runners.Select(r=>r.transform.position).Distinct().Count());
                game.GoHome();yield return null;
            }
        }
        [Test]public void ServerRejectsOversizedSmallMapsEvenWithoutBotFill()
        {
            foreach(bool bots in new[]{false,true}) {
                var a=Allocation("knockout",16,new[]{9});a.botFill=bots;
                Assert.Throws<ArgumentException>(()=>game.ConfigureOnline(a,-1,true));
            }
            Assert.Throws<ArgumentException>(()=>game.ConfigureOnline(Allocation("grand_prix",32,new[]{0,9}),-1,true));
        }
        [Test]public void KnockoutQualifiesTwelveOfThirtyTwoBeforeTheSmallArena()
        {
            game.ConfigureOnline(Allocation("knockout",32,new[]{0,9,10}),-1,true);
            Assert.AreEqual(32,game.Runners.Count);Assert.AreEqual(12,game.Standings.Capacity);
            typeof(MatchDirector).GetProperty("Phase").SetValue(game,MatchPhase.Playing);
            foreach(var runner in game.Runners.Take(12)){runner.Checkpoint=game.Course.Checkpoints.Count;game.TryFinish(runner);}
            Assert.AreEqual(MatchPhase.RoundResults,game.Phase);game.NextRound();
            Assert.AreEqual(9,game.Course.Index);Assert.AreEqual(12,game.Runners.Count);Assert.AreEqual(6,game.Standings.Capacity);
            Assert.IsTrue(game.Runners.All(r=>r.Id<12));
        }
        [Test]public void GrandPrixRetainsItsWholeFieldAcrossSmallAndLargeMaps()
        {
            game.ConfigureOnline(Allocation("grand_prix",12,new[]{0,9}),-1,true);
            typeof(MatchDirector).GetProperty("Phase").SetValue(game,MatchPhase.Playing);
            foreach(var runner in game.Runners){runner.Checkpoint=game.Course.Checkpoints.Count;game.TryFinish(runner);}
            game.NextRound();Assert.AreEqual(12,game.Runners.Count);Assert.AreEqual(9,game.Course.Index);
            game.ResetOnline();game.StartMatch(PlayMode.GrandPrix,0,31,3);
            Assert.AreEqual(12,game.Runners.Count,"Local GP must also fit its final Orbital Sweep map.");
        }
    }
}

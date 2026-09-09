using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class FeatureCourseTests
    {
        MatchDirector game;bool enabled;
        void Playing()=>typeof(MatchDirector).GetProperty("Phase").SetValue(game,MatchPhase.Playing);
        [UnitySetUp] public IEnumerator Setup(){game=MatchDirector.Instance;if(!game)game=new GameObject("Feature course tests").AddComponent<MatchDirector>();yield return null;enabled=game.enabled;game.enabled=false;}
        [UnityTearDown] public IEnumerator Cleanup(){game.GoHome();game.enabled=enabled;yield return null;}
        [UnityTest] public IEnumerator NewRaceRoutesHavePhysicalFinishersAndRecoveryCheckpoints()
        {
            var random=Random.state;var simulation=Physics.simulationMode;Physics.simulationMode=SimulationMode.Script;
            try {
                foreach(int course in new[]{11,12})foreach(int seed in new[]{23,41}) {
                    Random.InitState(seed);game.StartMatch(PlayMode.Practice,course,15);game.Player.IsBot=true;Playing();Physics.SyncTransforms();
                    Assert.GreaterOrEqual(game.Course.Checkpoints.Count,3);Assert.That(game.Course.FinishZ,Is.InRange(200,240));
                    for(int i=0;i<Mathf.CeilToInt((game.RoundDuration+1)/Time.fixedDeltaTime)&&game.Phase==MatchPhase.Playing;i++){game.SendMessage("FixedUpdate");Physics.Simulate(Time.fixedDeltaTime);}
                    int finished=game.Runners.Count(r=>r.Qualified);
                    Debug.Log($"FEATURE_RACE course={course} seed={seed} finishers={finished} duration={game.Elapsed:F2}");
                    Assert.AreEqual(MatchPhase.Podium,game.Phase);Assert.GreaterOrEqual(finished,4,"New course must be traversable by independent ordinary motors: "+course);
                    game.GoHome();yield return null;
                }
            }finally{Random.state=random;Physics.simulationMode=simulation;}
        }
        [UnityTest] public IEnumerator TippingFloorCarriesStandingCourierWithoutAHit()
        {
            game.StartMatch(PlayMode.Practice,11,0);Playing();var tip=game.Course.Hazards.First(h=>h.Pattern==CourseHazard.Motion.Tip);
            game.Player.Teleport(tip.transform.position+new Vector3(0,.2f,3));Physics.SyncTransforms();for(int i=0;i<30;i++)game.Player.Simulate(.02f);
            Assert.IsTrue(game.Player.Grounded);var before=game.Player.transform.position;tip.ApplyMotion(3);
            Assert.Greater(Vector3.Distance(before,game.Player.transform.position),.1f);Assert.AreEqual(0,game.Player.Stun);
            yield return null;
        }
        [UnityTest] public IEnumerator SnowballWarningPrecedesARealAuthoritativeHit()
        {
            game.StartMatch(PlayMode.Practice,12,0);Playing();var shot=game.Course.Projectiles[0];
            Assert.IsFalse(shot.PositionAt(3.4f,out _));Assert.IsTrue(shot.PositionAt(5.65f,out var position));
            game.Player.Teleport(new Vector3(position.x,.1f,position.z));Physics.SyncTransforms();
            Assert.Less(game.Course.GroundGrip(game.Player.transform.position),1);Assert.AreEqual(1,game.Course.GroundGrip(new Vector3(0,.1f,70)));
            shot.Advance(5.65f,true);Assert.Greater(game.Player.Stun,0);
            game.Player.Teleport(game.Player.transform.position);shot.Advance(5.66f,false);Assert.AreEqual(0,game.Player.Stun,"Replica presentation must not inflict a second hit.");
            yield return null;
        }
        [UnityTest] public IEnumerator SeedImpactIsTelegraphedAndDetonatesOnlyOncePerWave()
        {
            game.StartMatch(PlayMode.Practice,13,0);Playing();var barrage=game.Course.Barrage;
            Assert.IsTrue(SeedBarrage.Wave(6.2f,0,out _,out _,out var target));game.Player.Teleport(target+Vector3.up*.1f);Physics.SyncTransforms();
            barrage.Advance(6.2f,true);Assert.AreEqual(0,game.Player.Stun);
            barrage.Advance(8.12f,true);Assert.Greater(game.Player.Stun,0);
            game.Player.Teleport(target+Vector3.up*.1f);barrage.Advance(8.2f,true);Assert.AreEqual(0,game.Player.Stun);
            yield return null;
        }
        [UnityTest] public IEnumerator IceCarriesMomentumWhileOrdinaryGroundStopsAtOnce()
        {
            game.StartMatch(PlayMode.Practice,12,0);Playing();var player=game.Player;
            float Slide(Vector3 spot)
            {
                player.Teleport(spot);Physics.SyncTransforms();
                for(int i=0;i<24;i++){player.SetCommand(new RunnerCommand{Move=Vector2.right});player.Simulate(1f/60);}
                float from=player.transform.position.x;
                for(int i=0;i<10;i++){player.SetCommand(default);player.Simulate(1f/60);}
                return player.transform.position.x-from;
            }
            float ice=Slide(new Vector3(0,.2f,47));
            Assert.Less(game.Course.GroundGrip(player.transform.position),1,"The winter landing must read as ice.");
            float ground=Slide(new Vector3(0,.2f,70));
            Assert.AreEqual(1,game.Course.GroundGrip(player.transform.position),"The plain landing must keep full grip.");
            Debug.Log($"ICE_GRIP ice={ice:F3} ground={ground:F3}");
            Assert.Less(ground,.05f,"Ordinary ground must keep its immediate stop.");
            Assert.Greater(ice,ground+.25f,"Ice must carry the courier after the stick returns.");
            yield return null;
        }
        [UnityTest] public IEnumerator BarrageOpponentsStepOutOfATelegraphedImpact()
        {
            var simulation=Physics.simulationMode;Physics.simulationMode=SimulationMode.Script;var random=Random.state;
            try {
                Random.InitState(23);game.StartMatch(PlayMode.Practice,13,7);game.Player.IsBot=true;Playing();Physics.SyncTransforms();
                for(int i=0;i<Mathf.CeilToInt(6.05f/Time.fixedDeltaTime);i++){game.SendMessage("FixedUpdate");Physics.Simulate(Time.fixedDeltaTime);}
                Assert.IsTrue(SeedBarrage.Wave(game.Elapsed,0,out _,out float age,out var target));
                Assert.Less(age,SeedBarrage.ImpactAt,"The wave must still be a warning when the couriers are parked on it.");
                foreach(var runner in game.Runners)runner.Teleport(target+new Vector3((runner.Id%3-1)*.4f,.1f,(runner.Id/3-1)*.4f));
                Physics.SyncTransforms();
                for(int i=0;i<Mathf.CeilToInt(1.5f/Time.fixedDeltaTime);i++){game.SendMessage("FixedUpdate");Physics.Simulate(Time.fixedDeltaTime);}
                int inside=game.Runners.Count(r=>r.Active&&new Vector2(r.transform.position.x-target.x,r.transform.position.z-target.z).magnitude<SeedBarrage.BlastRadius);
                Debug.Log($"BARRAGE_DODGE inside={inside} of {game.Runners.Count} elapsed={game.Elapsed:F2}");
                Assert.LessOrEqual(inside,1,"Opponents must clear a telegraphed blast instead of standing in it.");
            }finally{Physics.simulationMode=simulation;Random.state=random;}
            yield return null;
        }
        [UnityTest] public IEnumerator BarrageUsesIndependentOpponentsAndSettles()
        {
            var random=Random.state;var simulation=Physics.simulationMode;Physics.simulationMode=SimulationMode.Script;
            try {
                Random.InitState(23);game.StartMatch(PlayMode.Practice,13,31);game.Player.IsBot=true;Playing();Physics.SyncTransforms();Assert.AreEqual(12,game.Runners.Count);
                for(int i=0;i<Mathf.CeilToInt((game.RoundDuration+1)/Time.fixedDeltaTime)&&game.Phase==MatchPhase.Playing;i++){game.SendMessage("FixedUpdate");Physics.Simulate(Time.fixedDeltaTime);}
                Assert.AreEqual(MatchPhase.Podium,game.Phase);Assert.Greater(game.Elapsed,15);Assert.AreEqual(1,game.Standings.FinishOrder.Count);
                Debug.Log($"BARRAGE_CROWD duration={game.Elapsed:F2} winner={game.Winner}");
            }finally{Random.state=random;Physics.simulationMode=simulation;}
            yield return null;
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class RaceOpponentTests
    {
        [UnityTest] public IEnumerator BotSightIgnoresCouriersAsFloorAndSeesGatesBehindThem()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Opponent sight test").AddComponent<MatchDirector>();yield return null;
            bool enabled=game.enabled;game.enabled=false;
            var point=new Vector3(600,40,600);
            var person=new GameObject("Courier on a gap");var motor=person.AddComponent<RunnerMotor>();person.transform.position=point+Vector3.down*2;
            var body=person.GetComponent<CharacterController>();body.height=1.8f;body.radius=.36f;body.center=Vector3.up*.9f;
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=point+Vector3.down*.7f;floor.transform.localScale=new Vector3(3,.2f,3);floor.SetActive(false);
            var gate=GameObject.CreatePrimitive(PrimitiveType.Cube);gate.transform.position=point+Vector3.forward*2+Vector3.up;gate.transform.localScale=new Vector3(3,2,.4f);gate.AddComponent<CourseHazard>();
            try {
                var brain=new BotBrain(game,motor);var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
                var ground=typeof(BotBrain).GetMethod("GroundAhead",flags);var sight=typeof(BotBrain).GetMethod("HazardAhead",flags);
                Physics.SyncTransforms();
                Assert.IsFalse((bool)ground.Invoke(brain,new object[]{point}),"Another courier must not hide a missing floor.");
                floor.SetActive(true);Physics.SyncTransforms();Assert.IsTrue((bool)ground.Invoke(brain,new object[]{point}));
                person.transform.position=point+Vector3.forward*.8f;Physics.SyncTransforms();
                object[] args={point,Vector3.forward,3f,default(RaycastHit)};
                Assert.IsTrue((bool)sight.Invoke(brain,args),"A courier in front must not hide the gate.");
                Assert.AreEqual(gate.GetComponent<Collider>(),((RaycastHit)args[3]).collider);
            }finally{UnityEngine.Object.DestroyImmediate(person);UnityEngine.Object.DestroyImmediate(floor);UnityEngine.Object.DestroyImmediate(gate);game.enabled=enabled;}
        }
        [UnityTest] public IEnumerator AuthoredMovingLandingsCarryCouriersWithoutHittingThem()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Moving landing test").AddComponent<MatchDirector>();yield return null;
            bool enabled=game.enabled;game.enabled=false;
            try {
                foreach(int course in new[]{0,2}) {
                    game.StartMatch(PlayMode.Practice,course,0);
                    typeof(MatchDirector).GetProperty("Phase").SetValue(game,MatchPhase.Playing);
                    var motion=game.Course.Hazards.First(h=>h.WalkableMotion);
                    game.Player.Teleport(motion.transform.position+new Vector3(course==0?3:0,.2f,0));Physics.SyncTransforms();
                    for(int i=0;i<30;i++)game.Player.Simulate(.02f);
                    Assert.IsTrue(game.Player.Grounded);
                    Vector3 before=game.Player.transform.position;motion.ApplyMotion(course==0?1:.05f);
                    Assert.Greater(Vector3.Distance(before,game.Player.transform.position),.02f);
                    Assert.AreEqual(0,game.Player.Stun,"Standing on a moving landing must not count as hitting a hazard.");
                    Assert.Greater(game.Course.FinishZ,220);Assert.GreaterOrEqual(game.Course.Checkpoints.Count,4);
                    game.GoHome();yield return null;
                }
            }finally{game.enabled=enabled;game.GoHome();}
        }
        [UnityTest] public IEnumerator IndependentOpponentsCompleteRaceRoutesAndCollectFlowers()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Race opponent test").AddComponent<MatchDirector>();yield return null;
            bool enabled=game.enabled;game.enabled=false;var random=UnityEngine.Random.state;var simulation=Physics.simulationMode;Physics.simulationMode=SimulationMode.Script;
            var rows=new List<string>{"course,seed,qualified,duration,early_lane_spread"};
            try {
                foreach(int course in new[]{0,1,2,5,6,7})foreach(int seed in new[]{23,41}) {
                    UnityEngine.Random.InitState(seed);game.StartMatch(PlayMode.Practice,course,15);game.Player.IsBot=true;
                    typeof(MatchDirector).GetProperty("Phase").SetValue(game,MatchPhase.Playing);Physics.SyncTransforms();
                    float spread=0;int samples=0;
                    for(int frame=0;frame<Mathf.CeilToInt((game.RoundDuration+1)/Time.fixedDeltaTime)&&game.Phase==MatchPhase.Playing;frame++) {
                        game.SendMessage("FixedUpdate");Physics.Simulate(Time.fixedDeltaTime);
                        if(frame%25==0&&game.Elapsed>2&&game.Elapsed<12) {
                            var active=game.Runners.Where(r=>r.Active).Select(r=>r.transform.position.x).ToArray();
                            if(active.Length>2){float mean=active.Average();spread+=Mathf.Sqrt(active.Select(x=>(x-mean)*(x-mean)).Average());samples++;}
                        }
                    }
                    int qualified=game.Runners.Count(r=>r.Qualified);float average=spread/Mathf.Max(1,samples);
                    rows.Add(FormattableString.Invariant($"{course},{seed},{qualified},{game.Elapsed:F2},{average:F3}"));
                    Assert.AreEqual(MatchPhase.Podium,game.Phase);
                    Assert.GreaterOrEqual(qualified,4,"Too few opponents completed course "+course);
                    Assert.Greater(average,.8f,"The field collapsed into one lane on course "+course);
                    game.GoHome();yield return null;
                }
            }finally{File.WriteAllLines(Path.Combine(Application.dataPath,"../Verification/race-opponent-metrics.csv"),rows);Physics.simulationMode=simulation;UnityEngine.Random.state=random;game.enabled=enabled;game.GoHome();}
        }
    }
}

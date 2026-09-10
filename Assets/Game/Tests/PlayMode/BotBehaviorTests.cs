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
    public sealed class BotBehaviorTests
    {
        static void Set(MatchDirector game,string property,object value)=>typeof(MatchDirector).GetProperty(property).SetValue(game,value);
        [UnityTest] public IEnumerator SurvivalCrowdsUseDifferentPathsThroughTheOrdinaryMotor()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Bot behavior test").AddComponent<MatchDirector>();yield return null;
            bool enabled=game.enabled;game.enabled=false;var savedRandom=UnityEngine.Random.state;
            var rows=new List<string>{"course,population,seed,first_out,half_out,duration,upward_impulses,radial_spread,close_pair_samples"};
            try {
                foreach(int course in new[]{9,3})foreach(int population in new[]{8,16,32})foreach(int seed in new[]{11,29,47}) {
                    UnityEngine.Random.InitState(seed);game.StartMatch(PlayMode.Practice,course,population-1);game.Player.IsBot=true;
                    Set(game,"Phase",MatchPhase.Playing);Physics.SyncTransforms();
                    float first=-1,half=-1,spread=0;int samples=0,jumps=0,close=0;
                    var airborne=new bool[population];
                    // Long enough for the round to reach its own timeout, whichever course
                    // this is. The old flat 4600 was (90+2)/.02, the ordinary survival
                    // round, so Prism's 105 s round could only ever settle by wiping the
                    // crowd out early and never by the administrative ranking below it.
                    int budget=Mathf.CeilToInt((game.RoundDuration+2)/.02f);
                    for(int frame=0;frame<budget&&game.Phase==MatchPhase.Playing;frame++) {
                        game.SendMessage("FixedUpdate");
                        var active=game.Runners.Where(r=>r.Active).ToArray();
                        // Timeout's ranking eliminates remaining runners administratively.
                        // Do not count that as a physical fall; -1 means not reached.
                        if(game.Elapsed<(course==9?90:75)) {
                            if(active.Length<population&&first<0)first=game.Elapsed;if(active.Length<=population/2&&half<0)half=game.Elapsed;
                        }
                        foreach(var runner in game.Runners) {
                            bool rising=runner.Velocity.y>5;
                            if(rising&&!airborne[runner.Id])jumps++;airborne[runner.Id]=rising;
                            Assert.IsFalse(float.IsNaN(runner.transform.position.x));
                        }
                        if(frame%50==0&&active.Length>=4) {
                            var radii=active.Select(r=>new Vector2(r.transform.position.x,r.transform.position.z).magnitude).ToArray();
                            float mean=radii.Average();spread+=Mathf.Sqrt(radii.Select(v=>(v-mean)*(v-mean)).Average());samples++;
                            for(int i=0;i<active.Length;i++)for(int j=i+1;j<active.Length;j++)if(Vector3.Distance(active[i].transform.position,active[j].transform.position)<.55f)close++;
                        }
                    }
                    float averageSpread=spread/Mathf.Max(1,samples);
                    rows.Add(FormattableString.Invariant($"{course},{population},{seed},{first:F2},{half:F2},{game.Elapsed:F2},{jumps},{averageSpread:F3},{close}"));
                    Assert.AreEqual(MatchPhase.Podium,game.Phase,"Round must still settle.");
                    Assert.Greater(averageSpread,.65f,"Opponents collapsed into a persistent ring.");
                    Assert.Greater(game.Elapsed,10,"The whole crowd was lost during the opening.");
                    game.GoHome();yield return null;
                }
            }finally {
                Directory.CreateDirectory(Path.Combine(Application.dataPath,"../Verification"));
                File.WriteAllLines(Path.Combine(Application.dataPath,"../Verification/bot-survival-metrics.csv"),rows);
                UnityEngine.Random.state=savedRandom;game.enabled=enabled;game.GoHome();
            }
        }
        [UnityTest] public IEnumerator EmptyArenaDoesNotCausePeriodicIdleHopping()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Bot jump test").AddComponent<MatchDirector>();yield return null;
            bool enabled=game.enabled;game.enabled=false;
            try {
                game.StartMatch(PlayMode.Practice,3,7);Set(game,"Phase",MatchPhase.Playing);game.Course.Hazards=Array.Empty<CourseHazard>();
                var brain=new BotBrain(game,game.Runners[1]);
                for(int i=0;i<500;i++){Set(game,"Elapsed",i*.02f);Assert.IsFalse(brain.Command().Jump,"Jumping must respond to a hazard, not an idle timer.");}
            }finally{game.enabled=enabled;game.GoHome();}
        }
    }
}

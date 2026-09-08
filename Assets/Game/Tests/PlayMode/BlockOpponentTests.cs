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
    public sealed class BlockOpponentTests
    {
        [UnityTest] public IEnumerator BlockCrowdsSpreadInDepthAndSurviveTheOpeningWaves()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Block opponent test").AddComponent<MatchDirector>();yield return null;
            bool enabled=game.enabled;game.enabled=false;var random=UnityEngine.Random.state;
            var rows=new List<string>{"population,seed,first_out,half_out,duration,depth_spread"};
            try {
                foreach(int count in new[]{8,12,16})foreach(int seed in new[]{17,31,53}) {
                    UnityEngine.Random.InitState(seed);game.StartMatch(PlayMode.Practice,4,count-1);game.Player.IsBot=true;Assert.AreEqual(count,game.Runners.Count);
                    typeof(MatchDirector).GetProperty("Phase").SetValue(game,MatchPhase.Playing);Physics.SyncTransforms();
                    float first=-1,half=-1,spread=0;int samples=0;
                    for(int frame=0;frame<6000&&game.Phase==MatchPhase.Playing;frame++) {
                        game.SendMessage("FixedUpdate");
                        var active=game.Runners.Where(r=>r.Active).ToArray();
                        if(active.Length<count&&first<0)first=game.Elapsed;if(active.Length<=count/2&&half<0)half=game.Elapsed;
                        if(frame%50==0&&active.Length>=4&&game.Elapsed>3) {
                            var depth=active.Select(r=>r.transform.position.z).ToArray();float mean=depth.Average();
                            spread+=Mathf.Sqrt(depth.Select(z=>(z-mean)*(z-mean)).Average());samples++;
                        }
                    }
                    float average=spread/Mathf.Max(1,samples);
                    rows.Add(FormattableString.Invariant($"{count},{seed},{first:F2},{half:F2},{game.Elapsed:F2},{average:F3}"));
                    Assert.AreEqual(MatchPhase.Podium,game.Phase);
                    Assert.Greater(game.Elapsed,20,"The opening waves must not wipe the crowd.");
                    Assert.Greater(average,1.2f,"Couriers returned to the same waiting line.");
                    game.GoHome();yield return null;
                }
            }finally{File.WriteAllLines(Path.Combine(Application.dataPath,"../Verification/block-opponent-metrics.csv"),rows);UnityEngine.Random.state=random;game.enabled=enabled;game.GoHome();}
        }
    }
}

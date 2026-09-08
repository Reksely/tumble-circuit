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
                    for(int frame=0;frame<4800&&game.Phase==MatchPhase.Playing;frame++) {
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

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
    public sealed class PetalPacingTests
    {
        [UnityTest] public IEnumerator CrowdsHaveTimeToChooseTilesInsteadOfCollapsingTogetherAtTheOpening()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Petal pacing test").AddComponent<MatchDirector>();yield return null;
            bool enabled=game.enabled;game.enabled=false;var random=UnityEngine.Random.state;
            var rows=new List<string>{"tiles_per_layer,warning,population,seed,first_out,half_out,duration,top_at_10,middle_at_10,bottom_at_10"};
            try {
                foreach(int population in new[]{8,12,16})foreach(int seed in Enumerable.Range(0,10).Select(i=>11+i*18)) {
                    UnityEngine.Random.InitState(seed);game.StartMatch(PlayMode.Practice,10,population-1);game.Player.IsBot=true;Assert.AreEqual(population,game.Runners.Count);
                    typeof(MatchDirector).GetProperty("Phase").SetValue(game,MatchPhase.Playing);Physics.SyncTransforms();
                    float first=-1,half=-1;int[] tierAtTen={-1,-1,-1};bool sampled=false;
                    for(int frame=0;frame<4600&&game.Phase==MatchPhase.Playing;frame++) {
                        game.SendMessage("FixedUpdate");int alive=game.Runners.Count(r=>r.Active);
                        if(game.Elapsed<PetalPlunge.RoundSeconds) {
                            if(first<0&&alive<population)first=game.Elapsed;
                            if(half<0&&alive<=population/2)half=game.Elapsed;
                        }
                        if(!sampled&&game.Elapsed>=10) {
                            for(int tier=0;tier<3;tier++)tierAtTen[tier]=game.Runners.Count(r=>r.Active&&PetalPlunge.LayerAt(r.transform.position.y)==tier);
                            sampled=true;
                        }
                    }
                    rows.Add(FormattableString.Invariant($"{game.Course.Petal.PlayableTiles},{PetalPlunge.WarningSeconds},{population},{seed},{first:F2},{half:F2},{game.Elapsed:F2},{tierAtTen[0]},{tierAtTen[1]},{tierAtTen[2]}"));
                    Assert.AreEqual(MatchPhase.Podium,game.Phase);
                    Assert.Greater(game.Elapsed,35,"The crowd exhausted all tiers too early.");
                    Assert.AreEqual(1,game.Standings.FinishOrder.Count,"Each crowded survival round must resolve a winner.");
                    Assert.Greater(tierAtTen[0]+tierAtTen[1],0,"Every courier dropped to the final tier in the opening ten seconds.");
                    game.GoHome();yield return null;
                }
            }finally {
                Directory.CreateDirectory(Path.Combine(Application.dataPath,"../Verification"));
                File.WriteAllLines(Path.Combine(Application.dataPath,"../Verification/petal-pacing-metrics.csv"),rows);
                UnityEngine.Random.state=random;game.enabled=enabled;game.GoHome();
            }
        }
    }
}

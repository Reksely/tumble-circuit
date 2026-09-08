#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Linq;
using TumbleCircuit.Services;
using UnityEngine;
namespace TumbleCircuit.Online
{
    // Development-only process fixture. Sends ordinary input over the real transport;
    // it has no authority to set positions, checkpoints, qualification or rewards.
    [DefaultExecutionOrder(100)]
    public sealed class RaceSmokeClient:MonoBehaviour
    {
        MatchDirector game;int round;bool reported;float started,nextProgress;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartFixture() {
            if(!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TC_SMOKE_CONNECTION_FILE")))new GameObject("Network Smoke Client").AddComponent<RaceSmokeClient>();
        }
        void Start() {
            game=MatchDirector.Instance;started=Time.unscaledTime;
            var connection=JsonUtility.FromJson<MatchConnection>(File.ReadAllText(Environment.GetEnvironmentVariable("TC_SMOKE_CONNECTION_FILE")));
            game.NetworkRace.Connect(connection);
        }
        void Update() {
            if(!game)return;
            if(game.IsOnline&&game.Player&&game.Phase==MatchPhase.Playing)game.Player.SetCommand(float.TryParse(Environment.GetEnvironmentVariable("TC_SMOKE_FALL_AFTER"),out float fallAfter)&&game.Elapsed>=fallAfter?new RunnerCommand{Move=Vector2.down}:game.Player.RouteAssistCommand());
            if(game.IsOnline&&game.Player&&Time.unscaledTime>=nextProgress){nextProgress=Time.unscaledTime+5;Debug.Log("TC_SMOKE_PROGRESS slot="+game.LocalPlayerId+" z="+game.Player.Progress.ToString("F1")+" checkpoint="+game.Player.Checkpoint+" grounded="+game.Player.Grounded+" model="+game.Player.Visual.name+(game.IsCollection?" blooms="+game.Course.Collection.Points(game.LocalPlayerId)+" stage="+game.Course.Collection.Stage:"")+(game.IsBattle?" battleSerials="+game.Course.Battle.Side(0).AttackSerial+","+game.Course.Battle.Side(1).AttackSerial+" battleCharge="+game.Course.Battle.Side(0).Total+","+game.Course.Battle.Side(1).Total:""));}
            if(game.IsOnline&&game.RoundNumber!=round){round=game.RoundNumber;Debug.Log("TC_SMOKE_ROUND "+round+" slot="+game.LocalPlayerId+" map="+game.Course.Index+" couriers="+game.Runners.Count+" qualifiers="+game.Standings.Capacity);}
            if(game.IsOnline&&game.Course?.Petal&&Time.unscaledTime>=nextPetalProgress){nextPetalProgress=Time.unscaledTime+5;Debug.Log("TC_SMOKE_PETAL elapsed="+game.Elapsed.ToString("F2")+" gone="+Enumerable.Range(0,PetalPlunge.TileCount).Count(i=>game.Course.Petal.Gone(i,game.Elapsed))+" tier="+(game.Player?PetalPlunge.LayerAt(game.Player.transform.position.y):-1));}
            if(game.IsOnline&&game.Phase==MatchPhase.Podium&&!reported){reported=true;Debug.Log("TC_SMOKE_PODIUM winner="+game.Winner+" slot="+game.LocalPlayerId+" finishers="+game.Standings.FinishOrder.Count);}
            if(Time.unscaledTime-started>480){Debug.LogError("TC_SMOKE_TIMEOUT");Application.Quit(3);}
        }
        float nextPetalProgress;
    }
}
#endif

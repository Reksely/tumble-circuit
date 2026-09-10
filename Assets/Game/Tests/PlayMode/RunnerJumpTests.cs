using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class RunnerJumpTests
    {
        MatchDirector game;
        bool wasEnabled;
        [UnitySetUp] public IEnumerator Setup()
        {
            game=MatchDirector.Instance;
            if(!game)game=new GameObject("Jump regression").AddComponent<MatchDirector>();
            yield return null;
            wasEnabled=game.enabled;game.enabled=false;
            game.StartMatch(PlayMode.Practice,0,0);
            typeof(MatchDirector).GetProperty("Phase").SetValue(game,MatchPhase.Playing);
            Physics.SyncTransforms();
            for(int i=0;i<30;i++)game.Player.Simulate(1f/60);
            Assert.IsTrue(game.Player.Grounded);
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            game.GoHome();game.enabled=wasEnabled;yield return null;
        }
        [UnityTest] public IEnumerator RepeatedPressesCannotRelaunchDuringAnAirborneDive()
        {
            var runner=game.Player;
            runner.SetCommand(new RunnerCommand{Jump=true});runner.Simulate(1f/60);
            float launch=runner.Velocity.y;int dives=0;bool diving=false,landed=false;
            for(int i=0;i<180;i++) {
                // Moving block walls can move a controller before the motor's next tick.
                runner.MoveWithObstacle(Vector3.right*.005f);
                runner.SetCommand(new RunnerCommand{Jump=i%3==0});runner.Simulate(1f/60);
                if(runner.IsDiving&&!diving)dives++;
                diving=runner.IsDiving;
                if(runner.Grounded){landed=true;break;}
                Assert.Less(runner.Velocity.y,launch,"A repeated press must not reset airborne jump velocity.");
            }
            Assert.IsTrue(landed,"Spamming must still return the runner to the floor.");
            Assert.AreEqual(1,dives,"Only one dive is available until landing.");
            yield return null;
        }
        [UnityTest] public IEnumerator AccidentalDoubleTapDoesNotDiveButDeliberateAirbornePressDoes()
        {
            var runner=game.Player;
            runner.SetCommand(new RunnerCommand{Jump=true});runner.Simulate(1f/60);
            for(int i=0;i<4;i++) { runner.SetCommand(new RunnerCommand{Jump=true});runner.Simulate(1f/60); }
            Assert.IsFalse(runner.IsDiving,"Rapid taps during takeoff must not trigger an unintended forward burst.");
            for(int i=0;i<8;i++)runner.Simulate(1f/60);
            runner.SetCommand(new RunnerCommand{Jump=true});runner.Simulate(1f/60);
            Assert.IsTrue(runner.IsDiving,"A deliberate second press after takeoff still dives.");
            for(int i=0;i<120&&!runner.Grounded;i++)runner.Simulate(1f/60);
            Assert.IsTrue(runner.Grounded);runner.Simulate(1f/60);
            Assert.IsFalse(runner.IsDiving,"Landing ends the dive pose and burst.");
            yield return null;
        }
        // Reports standing, running and dive travel separately so the horizontal reach is a
        // measured number rather than a feeling. The bound is the widest gap any course
        // asks a courier to clear (~5.5 units, course 2 z 118->131) plus margin.
        [UnityTest] public IEnumerator JumpAndDiveTravelStayInsideTheirTunedBudget()
        {
            // Setup already started the round, forced Playing and settled the courier;
            // game.enabled is false here, so waiting on a countdown would never return.
            var player=game.Player;player.IsBot=false;

            float Travel(Vector2 move,bool dive)
            {
                player.Teleport(new Vector3(0,.2f,20));
                for(int i=0;i<12;i++){player.SetCommand(new RunnerCommand{Move=move});player.Simulate(1f/60);}
                var from=player.transform.position;
                player.SetCommand(new RunnerCommand{Move=move,Jump=true});player.Simulate(1f/60);
                bool dived=false;
                for(int i=0;i<180&&!player.Grounded;i++) {
                    var command=new RunnerCommand{Move=move};
                    if(dive&&!dived&&i>=9){command.Jump=true;dived=true;}
                    player.SetCommand(command);player.Simulate(1f/60);
                }
                return Vector3.Distance(new Vector3(from.x,0,from.z),new Vector3(player.transform.position.x,0,player.transform.position.z));
            }
            float standing=Travel(Vector2.zero,false);
            float running=Travel(Vector2.up,false);
            float diving=Travel(Vector2.up,true);
            Debug.Log($"JUMP_TRAVEL standing={standing:F2} running={running:F2} dive={diving:F2}");
            // Reported, not policed. This harness drives Simulate directly with no physics
            // step of its own, so its absolute distances are smaller than a real round's and
            // must not be turned into balance thresholds; the authored gaps are proven
            // traversable by CoursePlayTests and FeatureCourseTests instead. What is asserted
            // here is only what this harness can honestly establish.
            Assert.Less(standing,1.5f,"A standing jump must go almost straight up.");
            Assert.Greater(running,standing+2f,"Running must carry the courier substantially further than standing still.");
            Assert.LessOrEqual(running,7.5f,"A running jump must not float across whole sections.");
            Assert.GreaterOrEqual(diving,running,"A dive must never travel less than the jump it extends.");
            Assert.Less(diving,running+6f,"The dive boost must stay trimmed.");
            yield return null;
        }
        [UnityTest] public IEnumerator RespawnDiscardsInputQueuedBeforeTeleport()
        {
            var runner=game.Player;
            runner.SetCommand(new RunnerCommand{Jump=true,Move=Vector2.up});
            runner.Teleport(new Vector3(0,3,0));Physics.SyncTransforms();runner.Simulate(1f/60);
            Assert.Less(runner.Velocity.y,0,"Pre-respawn input cannot launch or dive after teleport.");
            Assert.Less(new Vector2(runner.Velocity.x,runner.Velocity.z).magnitude,.01f);
            Assert.IsFalse(runner.IsDiving);
            yield return null;
        }
    }
}

using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TumbleCircuit.Online;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class RunnerParticipationTests
    {
        MatchDirector game;
        bool wasEnabled;
        [UnitySetUp] public IEnumerator Setup()
        {
            game=MatchDirector.Instance;if(!game)game=new GameObject("Participation test").AddComponent<MatchDirector>();
            yield return null;wasEnabled=game.enabled;game.enabled=false;
            game.StartMatch(PlayMode.Teams,4,3,1);
            typeof(MatchDirector).GetProperty("Phase").SetValue(game,MatchPhase.Playing);
        }
        [UnityTearDown] public IEnumerator Cleanup(){game.enabled=wasEnabled;game.GoHome();yield return null;}
        [Test] public void EliminatedBodyAndTeamMarkerLeaveTheCourtImmediately()
        {
            var runner=game.Player;runner.SetCommand(new RunnerCommand{Move=Vector2.one,Jump=true});
            game.Fall(runner);Physics.SyncTransforms();
            Assert.IsFalse(runner.GetComponent<CharacterController>().enabled);
            Assert.IsFalse(runner.Visual.gameObject.activeInHierarchy);Assert.IsFalse(runner.TeamMarker.gameObject.activeInHierarchy);
            Assert.IsFalse(Physics.OverlapSphere(runner.transform.position+Vector3.up,.8f).Any(c=>c.GetComponentInParent<RunnerMotor>()==runner));
            Assert.IsFalse(runner.TakeCommand().Jump);Assert.AreEqual(Vector3.zero,runner.Velocity);
            Assert.Contains(runner,game.Runners,"Keep the runner record for standings and snapshots.");
        }
        [Test] public void GenuineRevivalRestoresBodyAndCollisionWithoutOldInput()
        {
            var runner=game.Player;game.Fall(runner);
            Assert.IsTrue(game.ReviveTeammate(runner.Id,new Vector3(1,.1f,1)));
            Assert.IsTrue(runner.Active);Assert.IsTrue(runner.GetComponent<CharacterController>().enabled);
            Assert.IsTrue(runner.Visual.gameObject.activeInHierarchy);Assert.IsTrue(runner.TeamMarker.gameObject.activeInHierarchy);
            Assert.AreEqual(Vector2.zero,runner.TakeCommand().Move);
        }
        [Test] public void SnapshotEliminationAndRevivalRemainVisualOnlyOnAReplica()
        {
            var runner=game.Player;runner.SetReplica(true);
            runner.ApplyReplica(new RaceRunnerState{Slot=0,Flags=2,Position=Vector3.zero},true);
            Assert.IsFalse(runner.Visual.gameObject.activeInHierarchy);Assert.IsFalse(runner.GetComponent<CharacterController>().enabled);
            runner.ApplyReplica(new RaceRunnerState{Slot=0,Flags=8,Position=Vector3.one},false);
            Assert.IsTrue(runner.Visual.gameObject.activeInHierarchy);Assert.IsTrue(runner.TeamMarker.gameObject.activeInHierarchy);
            Assert.IsFalse(runner.GetComponent<CharacterController>().enabled,"A revived replica must not gain local physics authority.");
            runner.Teleport(Vector3.one);Assert.IsFalse(runner.GetComponent<CharacterController>().enabled);
        }
        [Test] public void QualifiedCourierCanCelebrateWithoutBlockingOtherFinishers()
        {
            var runner=game.Player;runner.Qualified=true;
            Assert.IsTrue(runner.Visual.gameObject.activeInHierarchy);Assert.IsFalse(runner.GetComponent<CharacterController>().enabled);
        }
        [Test] public void TierVisibilityCannotRestoreAnEliminatedBodyOrBeOverriddenByASnapshot()
        {
            var runner=game.Player;runner.SetReplica(true);runner.SetArenaVisible(false);
            runner.ApplyReplica(new RaceRunnerState{Flags=8},false);
            Assert.IsFalse(runner.Visual.gameObject.activeInHierarchy);
            runner.Eliminated=true;runner.SetArenaVisible(true);
            Assert.IsFalse(runner.Visual.gameObject.activeInHierarchy);Assert.IsFalse(runner.TeamMarker.gameObject.activeInHierarchy);
            runner.Eliminated=false;Assert.IsTrue(runner.Visual.gameObject.activeInHierarchy);
        }
    }
}

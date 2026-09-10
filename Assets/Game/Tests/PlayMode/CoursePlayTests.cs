using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class CoursePlayTests
    {
        MatchDirector game;
        [UnitySetUp] public IEnumerator Setup()
        {
            game = MatchDirector.Instance;
            if (!game) game = new GameObject("Test Game").AddComponent<MatchDirector>();
            Time.captureDeltaTime = 1f / 60; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            Random.InitState(121);
            yield return null;
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            game.GoHome(); Time.captureDeltaTime = 0; yield return null;
        }
        [UnityTest] public IEnumerator SkyportCanBeCompletedThroughPhysicalCheckpointTriggers() { yield return RunRace(0); }
        [UnityTest] public IEnumerator PunchlineCanBeCompletedThroughPhysicalCheckpointTriggers() { yield return RunRace(1); }
        [UnityTest] public IEnumerator TurboCanBeCompletedThroughPhysicalCheckpointTriggers() { yield return RunRace(2); }
        [UnityTest] public IEnumerator CloudHopCanBeCompletedThroughPhysicalCheckpointTriggers() { yield return RunRace(5); }
        [UnityTest] public IEnumerator PetalRushCanBeCompletedThroughPhysicalCheckpointTriggers() { yield return RunRace(6); }
        IEnumerator RunRace(int index)
        {
            game.StartMatch(PlayMode.Practice, index, 7); game.Player.IsBot = true;
            for (int frame = 0; frame < Mathf.CeilToInt((game.RoundDuration+MatchDirector.RoundIntroLength+2)*60) && game.Phase != MatchPhase.Podium; frame++) yield return null;
            string positions = string.Join("; ", game.Runners.Select(r => r.Id + ": z=" + r.Progress.ToString("F1") + ", cp=" + r.Checkpoint + ", furthest=" + r.Furthest.ToString("F1")));
            Debug.Log("COURSE_TRAVERSAL " + index + " finishers=" + game.Standings.FinishOrder.Count + " " + positions);
            Assert.AreEqual(MatchPhase.Podium, game.Phase, "A round must reach its terminal state.");
            Assert.GreaterOrEqual(game.Standings.FinishOrder.Count, 4, "At least half the deterministic test couriers should finish: " + positions);
            Assert.AreEqual(0, game.LastBolts, "Practice must not grant currency.");
        }
        [UnityTest] public IEnumerator OrbitalSweepHasTerminalOutcome() { yield return RunSurvival(3); }
        [UnityTest] public IEnumerator ParcelPanicHasTerminalOutcome() { yield return RunSurvival(4); }
        IEnumerator RunSurvival(int index)
        {
            game.StartMatch(PlayMode.Practice, index, 15); game.Player.IsBot = true;
            for (int frame = 0; frame < Mathf.CeilToInt((game.RoundDuration+MatchDirector.RoundIntroLength+2)*60) && game.Phase != MatchPhase.Podium; frame++) yield return null;
            Assert.AreEqual(MatchPhase.Podium, game.Phase);
            Assert.LessOrEqual(game.Standings.ActiveCount, 1);
            Assert.LessOrEqual(game.Standings.FinishOrder.Count, 1, "Survival awards a single winning place.");
            Debug.Log("SURVIVAL_COMPLETE " + index + " winner=" + game.Winner + " elapsed=" + game.Elapsed + " eliminated=" + game.Runners.Count(r => r.Eliminated));
        }
        [UnityTest] public IEnumerator JumpDiveCheckpointAndRespawnUseTheActualMotor()
        {
            game.StartMatch(PlayMode.Practice, 0, 0);
            while (game.Phase == MatchPhase.Countdown) yield return null;
            var player = game.Player;
            for (int i = 0; i < 15; i++) yield return null;
            Assert.IsTrue(player.Grounded);
            var meshes = player.Visual.GetComponentsInChildren<Renderer>();
            Bounds visible = meshes[0].bounds;
            foreach (var mesh in meshes) visible.Encapsulate(mesh.bounds);
            // Re-baselined for the approved compact silhouette (.88 width, 9% shorter
            // Cloud_Head): upright now measures ~1.52. A model imported on its side
            // collapses to roughly its width, so this still catches a bad orientation.
            Assert.Greater(visible.size.y, 1.45f, "Idle animation must preserve the upright FBX import orientation.");
            player.IsBot = false;
            player.SetCommand(new RunnerCommand { Jump = true });
            // Feed the command-driven simulation directly before the next fixed tick.
            player.Simulate(1f/60);
            Assert.Greater(player.Velocity.y, 0, "Jump must create upward velocity.");
            // A dive is a deliberate airborne press. The takeoff grace rejects a second tap
            // in the same instant, so hold the press back until the courier is properly airborne.
            for (int i = 0; i < 9; i++) { player.SetCommand(default); player.Simulate(1f/60); }
            player.SetCommand(new RunnerCommand { Jump = true }); player.Simulate(1f/60);
            Assert.Greater(new Vector2(player.Velocity.x, player.Velocity.z).magnitude, 9, "Deliberate airborne press must dive forward.");
            player.Teleport(new Vector3(0, .2f, game.Course.FinishZ)); game.TryFinish(player);
            Assert.IsFalse(player.Qualified, "Skipping checkpoints must not finish a race.");
            player.RespawnPoint = new Vector3(2, .2f, 49); player.Teleport(new Vector3(0, -10, 65)); game.Fall(player);
            Assert.Less(Vector3.Distance(player.transform.position, player.RespawnPoint), .01f);
            Assert.IsFalse(player.Eliminated, "Race falls respawn rather than eliminate.");
        }
        [UnityTest] public IEnumerator CloudHopCapsTheFieldAndSpawnsOnSolidDepartureDeck()
        {
            game.StartMatch(PlayMode.Practice, 5, 31);
            Assert.AreEqual(16,game.Runners.Count);
            yield return new WaitForFixedUpdate();
            foreach (var runner in game.Runners)
                Assert.IsTrue(Physics.Raycast(runner.transform.position + Vector3.up * .1f, Vector3.down, 1, ~0, QueryTriggerInteraction.Ignore), "Spawn lacks floor: " + runner.Id);
        }
        [UnityTest] public IEnumerator OfflineGrandPrixCannotMintOnlineCurrency()
        {
            int bolts=game.Profile.bolts,xp=game.Profile.experience;
            game.StartMatch(PlayMode.GrandPrix,0,0,1);game.Player.IsBot=true;
            for(int frame=0;frame<Mathf.CeilToInt((game.RoundDuration+MatchDirector.RoundIntroLength+2)*60)&&game.Phase!=MatchPhase.Podium;frame++)yield return null;
            Assert.AreEqual(MatchPhase.Podium,game.Phase);
            Assert.AreEqual(0,game.LastBolts);Assert.AreEqual(0,game.LastXP);
            Assert.AreEqual(bolts,game.Profile.bolts);Assert.AreEqual(xp,game.Profile.experience);
        }
        [UnityTest] public IEnumerator OverheadGateDoesNotOccludeTheFollowedCourier()
        {
            game.StartMatch(PlayMode.Practice, 0, 0);
            while (game.Phase == MatchPhase.Countdown) yield return null;
            game.Player.Teleport(new Vector3(0, .15f, 8));
            for (int i = 0; i < 60; i++) yield return null;
            var target = game.Player.transform.position + Vector3.up * .8f;
            var delta = target - game.Camera.transform.position;
            var blockers = Physics.RaycastAll(game.Camera.transform.position, delta.normalized, delta.magnitude - .5f, ~0, QueryTriggerInteraction.Ignore)
                .Where(h => h.collider.GetComponentInParent<RunnerMotor>() == null).ToArray();
            Assert.AreEqual(0, blockers.Length, "The departure sign must not cover the player.");
        }
    }
}

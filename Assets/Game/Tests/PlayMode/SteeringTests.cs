using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    // The character previews were spinning against the drag and were corrected. Gameplay steering
    // is a separate path — it rotates the move command by the eye and then faces the direction of
    // travel — so these pin down that it is NOT mirrored, and would catch a fix to the previews
    // being copied into gameplay by mistake.
    public sealed class SteeringTests
    {
        [UnityTest] public IEnumerator HoldingRightCarriesTheCourierToScreenRightAndFacesItThatWay()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Steering Test Game").AddComponent<MatchDirector>();
            yield return null;game.enabled=true;Time.captureDeltaTime=1f/60;
            game.StartMatch(PlayMode.Practice,0,0);
            // Simulate() only runs while the round is live, so the countdown has to finish first.
            while(game.Phase==MatchPhase.Countdown)yield return null;
            yield return null;
            try {
                var runner=game.Player;Assert.IsNotNull(runner);
                // Captured while the director still drives the camera, then the director is parked
                // so it cannot overwrite the command being tested.
                var cameraRight=game.Camera.transform.right;
                game.enabled=false;
                for(int i=0;i<20;i++){runner.SetCommand(new RunnerCommand());runner.Simulate(1f/60);}
                var start=runner.transform.position;
                for(int i=0;i<12;i++){runner.SetCommand(new RunnerCommand{Move=Vector2.right});runner.Simulate(1f/60);}
                // Only the ground plane matters; a platform edge could add a fall.
                var travel=runner.transform.position-start;travel.y=0;
                Assert.Greater(travel.magnitude,.1f,"The courier must actually travel while right is held.");
                Assert.Greater(Vector3.Dot(travel.normalized,Vector3.right),.8f,
                    "Holding right must carry the courier toward world +X, not away from it.");
                Assert.Greater(Vector3.Dot(travel.normalized,cameraRight),.8f,
                    "Holding right must carry the courier toward the right of the screen the player is looking at.");
                Assert.Greater(Vector3.Dot(runner.transform.forward,Vector3.right),.8f,
                    "The courier faces the way it travels; a mirrored facing would point it back the other way.");
            } finally {game.enabled=true;Time.captureDeltaTime=0;game.GoHome();}
            yield return null;
        }

        [Test]
        public void SteeringFollowsWhereTheFreeLookCameraActuallyPoints()
        {
            // Mirrors MatchDirector's gameplay orbit and its race chase offset.
            var orbit=new CameraOrbit(0,24,1,.62f,1.35f);
            foreach(float yaw in new[]{0f,45f,90f,180f,270f}) {
                orbit.Recenter();orbit.Claim(1);
                orbit.Drag(1,new Vector2(yaw/CameraOrbit.DragDegreesPerPixel,0));
                orbit.Release(1);
                // The camera sits at this offset from the courier and looks back along it.
                var offset=orbit.Offset(new Vector3(0,4.45f,-7.05f));
                var look=(-offset).normalized;
                var cameraRight=Vector3.Cross(Vector3.up,look).normalized;
                // This is the rotation MatchDirector applies to the move command before sending it.
                var steered=(Quaternion.Euler(0,orbit.Yaw,0)*Vector3.right).normalized;
                Assert.Greater(Vector3.Dot(steered,cameraRight),.95f,
                    $"At yaw {yaw} a right press must travel toward the camera's right, not against it.");
            }
        }
    }
}

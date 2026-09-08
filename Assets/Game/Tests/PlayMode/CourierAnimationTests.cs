using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class CourierAnimationTests
    {
        [UnityTest] public IEnumerator BlinkClosesBothEyesWithTheirGlintsAndRestoresAuthoredShape() {
            foreach(string body in new[]{"body_cloud","body_mallow"}) {
                var owner=new GameObject("Blink test");var visual=WorldArt.Robot(owner.transform,GameCatalog.Orange,new EquippedSlots{body=body});
                var animation=visual.GetComponent<CourierAnimation>();animation.ManualPreview=true;
                animation.RenderPose(CourierPose.Idle,0,2,1,0,true);
                var eyes=visual.GetComponentsInChildren<Renderer>().Where(r=>r.name=="Eye_Left"||r.name=="Eye_Right").ToArray();
                var glints=visual.GetComponentsInChildren<Renderer>().Where(r=>r.name.StartsWith("Eye_Glint")).ToArray();
                Assert.AreEqual(2,eyes.Length);Assert.AreEqual(2,glints.Length);
                var sizes=eyes.Select(r=>r.bounds.size).ToArray();
                animation.RenderPose(CourierPose.Idle,0,2,.04f,0,true);
                for(int i=0;i<eyes.Length;i++){Assert.Less(eyes[i].bounds.size.y,sizes[i].y*.1f);Assert.AreEqual(sizes[i].x,eyes[i].bounds.size.x,.002f);}
                Assert.IsTrue(glints.All(r=>!r.enabled));
                animation.RenderPose(CourierPose.Idle,0,2,1,0,true);
                for(int i=0;i<eyes.Length;i++)Assert.Less((sizes[i]-eyes[i].bounds.size).magnitude,.002f);
                Assert.IsTrue(glints.All(r=>r.enabled));UnityEngine.Object.Destroy(owner);yield return null;
            }
        }
        [UnityTest] public IEnumerator CelebrationHandsStayVisibleOutsideTheRoundBody() {
            foreach(string body in new[]{"body_cloud","body_mallow"}) {
                var owner=new GameObject("Hand silhouette test");var visual=WorldArt.Robot(owner.transform,GameCatalog.Orange,new EquippedSlots{body=body});
                var animation=visual.GetComponent<CourierAnimation>();animation.ManualPreview=true;animation.RenderPose(CourierPose.Celebrate,0,0);
                var parts=visual.GetComponentsInChildren<Transform>();var bounds=parts.Single(t=>t.name=="Cloud_Head").GetComponent<Renderer>().bounds;
                var hands=parts.Where(t=>t.name=="LeftArm"||t.name=="RightArm").Select(t=>t.GetComponentInChildren<Renderer>().bounds).ToArray();
                Assert.Greater(hands.Max(b=>b.max.x),bounds.max.x+.025f);Assert.Less(hands.Min(b=>b.min.x),bounds.min.x-.025f);
                UnityEngine.Object.Destroy(owner);yield return null;
            }
        }
        [UnityTest] public IEnumerator EveryPosePreservesCollisionWhileReducedMotionRestoresBody() {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Motion test").AddComponent<MatchDirector>();yield return null;
            game.StartMatch(PlayMode.Practice,0,0);var runner=game.Player;var visual=runner.Visual;
            var animator=visual.GetComponent<CourierAnimation>();animator.ManualPreview=true;
            var controller=runner.GetComponent<CharacterController>();var center=controller.center;float height=controller.height,radius=controller.radius;
            Vector3 position=runner.transform.position,scale=visual.localScale;Quaternion rotation=visual.localRotation;
            foreach(CourierPose pose in Enum.GetValues(typeof(CourierPose))) {
                animator.RenderPose(pose,8.6f,1.4f,1,0,false);
                Assert.AreEqual(position,runner.transform.position);Assert.AreEqual(center,controller.center);Assert.AreEqual(height,controller.height);Assert.AreEqual(radius,controller.radius);
                Assert.IsEmpty(visual.GetComponentsInChildren<Collider>());
            }
            animator.RenderPose(CourierPose.Celebrate,8.6f,1.4f,1,1,true);
            Assert.Less((visual.localScale-scale).magnitude,.001f);Assert.Less(Quaternion.Angle(visual.localRotation,rotation),.01f);
            game.GoHome();yield return null;
        }
        [UnityTest] public IEnumerator ReplicaUsesServerDiveFlagAndClearsItOnLanding() {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Dive replica test").AddComponent<MatchDirector>();yield return null;
            game.StartMatch(PlayMode.Practice,0,0);var runner=game.Player;runner.SetReplica(true);
            runner.ApplyReplica(new Online.RaceRunnerState{Slot=0,Flags=16,Position=new Vector3(0,2,0),Velocity=new Vector3(0,2,12)},true);
            Assert.IsTrue(runner.IsDiving);yield return null;
            Assert.AreEqual(CourierPose.Dive,runner.Visual.GetComponent<CourierAnimation>().CurrentPose);
            runner.ApplyReplica(new Online.RaceRunnerState{Slot=0,Flags=8,Position=new Vector3(0,.1f,0)},true);Assert.IsFalse(runner.IsDiving);
            game.GoHome();yield return null;
        }
    }
}

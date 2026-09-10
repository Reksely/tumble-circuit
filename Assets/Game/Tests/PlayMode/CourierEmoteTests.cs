using System.Linq;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using TumbleCircuit.Online;

namespace TumbleCircuit.Tests
{
    public sealed class CourierEmoteTests
    {
        [UnityTest] public IEnumerator PlayerEmotesRejectLocomotionUnknownBytesAndStunnedRunners()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Emote validation test").AddComponent<MatchDirector>();
            yield return null;game.StartMatch(PlayMode.Practice,0,0);yield return null;
            try {
                var runner=game.Player;runner.SetReplica(true);
                runner.ApplyReplica(new RaceRunnerState{Flags=8,Position=runner.transform.position},true);
                foreach(var value in new[]{1,2,3,5,6,7})Assert.IsTrue(NetworkRace.CanEmote(runner,(CourierEmote)value),"Free emote "+value);
                foreach(var value in new[]{0,4,8,255})Assert.IsFalse(NetworkRace.CanEmote(runner,(CourierEmote)value),"Untrusted emote byte "+value);
                runner.ApplyReplica(new RaceRunnerState{Flags=8,Stun=1,Position=runner.transform.position},true);
                Assert.IsFalse(NetworkRace.CanEmote(runner,CourierEmote.Hug));
            } finally {game.GoHome();}
        }
        [Test]
        public void BlenderExportContainsDistinctMotionsAndReturnsEveryJointToRest()
        {
            var library=Resources.Load<CourierEmoteLibrary>("CourierEmotes");
            Assert.That(library,Is.Not.Null);Assert.That(library.clips.Length,Is.EqualTo(7));
            foreach(var clip in library.clips.Where(c=>c.emote!=CourierEmote.Run)) {
                Assert.That(clip.duration,Is.InRange(1.8f,2.6f));
                foreach(var track in new[]{clip.body,clip.leftHand,clip.rightHand}) {
                    foreach(var endpoint in new[]{track[0],track[track.Length-1]}) {
                        Assert.That(endpoint.position.magnitude,Is.LessThan(.001f),clip.emote.ToString());
                        Assert.That(Quaternion.Angle(endpoint.rotation,Quaternion.identity),Is.LessThan(.1f),clip.emote.ToString());
                        Assert.That(Vector3.Distance(endpoint.scale,Vector3.one),Is.LessThan(.001f));
                    }
                }
            }
            Assert.That(library.Find(CourierEmote.Hop).body.Max(p=>p.position.y),Is.InRange(.3f,.4f));
            var wave=library.Find(CourierEmote.Wave);
            Assert.That(wave.leftHand.Max(p=>Quaternion.Angle(p.rotation,Quaternion.identity)),Is.GreaterThan(90));
            Assert.That(wave.rightHand.Max(p=>Quaternion.Angle(p.rotation,Quaternion.identity)),Is.LessThan(.1f));
            Assert.That(library.Find(CourierEmote.Cheer).rightHand.Max(p=>Quaternion.Angle(p.rotation,Quaternion.identity)),Is.GreaterThan(90));
        }

        // The run cycle is authored separately from the emote sheet, in ArtSource/courier_run.blend,
        // and baked over the sheet's Run clip by CourierRunImport. These assertions are what
        // distinguishes the authored cycle from the old thirteen-frame placeholder, so a build that
        // skipped the run bake fails here instead of shipping the wrong locomotion.
        [Test]
        public void RunCycleIsTheAuthoredTwentyFourFrameLoopWithOpposedLegs()
        {
            var run=Resources.Load<CourierEmoteLibrary>("CourierEmotes").Find(CourierEmote.Run);
            Assert.That(run,Is.Not.Null);
            Assert.That(run.leftFoot.Length,Is.EqualTo(25),"Frames 1-25 of the authored cycle.");
            Assert.That(run.duration,Is.EqualTo(1f).Within(.001f),"24 frames at 24fps is one second.");
            // Frame 25 repeats frame 1, so wrapping the phase cannot pop.
            Assert.That(Vector3.Distance(run.leftFoot[0].position,run.leftFoot[24].position),Is.LessThan(.001f));
            Assert.That(Quaternion.Angle(run.leftFoot[0].rotation,run.leftFoot[24].rotation),Is.LessThan(.1f));
            // The authored stride swings the legs a full step apart and the arms oppose them.
            float legs=Quaternion.Angle(run.leftFoot[0].rotation,run.rightFoot[0].rotation);
            Assert.That(legs,Is.GreaterThan(20),"Legs must be opposed at the contact pose, not walking together.");
            Assert.That(Quaternion.Angle(run.leftHand[0].rotation,run.rightHand[0].rotation),Is.GreaterThan(10),
                "Arms swing opposite each other.");
            // Restrained arms: the authored swing is about ten degrees, nowhere near a wave.
            Assert.That(run.leftHand.Max(p=>Quaternion.Angle(p.rotation,Quaternion.identity)),Is.LessThan(30));
            // Nothing in the authored cycle pumps the body wider.
            foreach(var track in new[]{run.body,run.leftHand,run.rightHand,run.leftFoot,run.rightFoot})
                foreach(var frame in track)
                    Assert.That(Vector3.Distance(frame.scale,Vector3.one),Is.LessThan(.001f),"No width pumping is authored.");
        }

        [UnityTest] public IEnumerator InterruptedEmoteReleasesGraduallyInsteadOfSnappingBackToTheRunPose()
        {
            var holder=new GameObject("Emote release root");
            var model=Object.Instantiate(Resources.Load<GameObject>("CourierBuddy"),holder.transform);
            try {
                var hand=model.GetComponentsInChildren<Transform>().First(t=>t.name=="LeftArm");
                var animation=model.AddComponent<CourierAnimation>();animation.ManualPreview=true;animation.Initialize();
                animation.RenderPose(CourierPose.Run,8,.5f);var rest=hand.localPosition;var restTurn=hand.localRotation;
                float start=Time.unscaledTime;animation.PlayEmote(CourierEmote.Wave);
                while(Time.unscaledTime-start<.2f)yield return null;
                animation.RenderPose(CourierPose.Idle,0,.5f);
                float raised=Quaternion.Angle(hand.localRotation,restTurn);
                Assert.That(raised,Is.GreaterThan(45),"Wave should raise the arm while standing still");
                // Running interrupts the wave. The arm must ease back rather than snap in one frame.
                animation.RenderPose(CourierPose.Run,8,.5f);
                Assert.That(Quaternion.Angle(hand.localRotation,restTurn),Is.GreaterThan(raised*.5f),"Interrupted emote snapped back immediately");
                float cancelled=Time.unscaledTime;while(Time.unscaledTime-cancelled<.25f)yield return null;
                animation.RenderPose(CourierPose.Run,8,.5f);
                Assert.That(Quaternion.Angle(hand.localRotation,restTurn),Is.LessThan(.5f),"Released emote must leave no offset behind");
                Assert.That(Vector3.Distance(hand.localPosition,rest),Is.LessThan(.00001f));
            } finally {Object.DestroyImmediate(holder);}
        }

        [TestCase("CourierBuddy")]
        [TestCase("CourierMallowRound")]
        public void CelebrationMovesOnlyTheVisualAndRunningRestoresJointOffsets(string modelName)
        {
            var holder=new GameObject("Stationary gameplay root");holder.transform.position=new Vector3(4,2,7);
            var model=Object.Instantiate(Resources.Load<GameObject>(modelName),holder.transform);
            try {
                var hand=model.GetComponentsInChildren<Transform>().First(t=>t.name=="LeftArm");var rest=hand.localPosition;
                var animation=model.AddComponent<CourierAnimation>();animation.ManualPreview=true;animation.Initialize();
                // The authored run cycle swings the arms with a little travel of their own, so
                // running is compared against a clean run pose rather than the rest pivot. Each
                // frame reposes the joint from rest before sampling, so this is reproducible.
                animation.RenderPose(CourierPose.Run,8,.8f);var running=hand.localPosition;
                Assert.That(Vector3.Distance(running,rest),Is.LessThan(.001f),"Running keeps the arm near its authored pivot.");
                animation.RenderPose(CourierPose.Celebrate,0,.7f);
                Assert.That(Vector3.Distance(hand.localPosition,rest),Is.GreaterThan(.0001f));
                Assert.That(holder.transform.position,Is.EqualTo(new Vector3(4,2,7)));
                animation.RenderPose(CourierPose.Run,8,.8f);
                Assert.That(Vector3.Distance(hand.localPosition,running),Is.LessThan(.00001f),
                    "A finished celebration must leave no offset behind on the running pose.");
            } finally {Object.DestroyImmediate(holder);}
        }
    }
}

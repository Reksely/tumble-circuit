using NUnit.Framework;
using UnityEngine;

namespace TumbleCircuit.Tests
{
    public sealed class CameraOrbitTests
    {
        static CameraOrbit Fresh()=>new CameraOrbit(0,24,1,.62f,1.35f);

        [Test] public void OneGestureOwnsTheViewAndASecondFingerCannotStealIt()
        {
            var orbit=Fresh();
            Assert.IsTrue(orbit.Claim(1),"The first pointer takes the view.");
            Assert.IsFalse(orbit.Claim(2),"A second finger must not fight the first for the camera.");
            orbit.Drag(2,new Vector2(400,0));
            Assert.AreEqual(0,orbit.Yaw,.0001f,"Input from an unowned pointer must be ignored.");
            orbit.Drag(1,new Vector2(100,0));
            Assert.Greater(orbit.Yaw,0,"The owning pointer still steers the view.");
            // Releasing the wrong finger must not hand the camera over mid-drag.
            orbit.Release(2);Assert.IsTrue(orbit.Dragging);
            orbit.Release(1);Assert.IsFalse(orbit.Dragging);
            Assert.IsTrue(orbit.Claim(2),"Once released, the next gesture may take the view.");
        }

        [Test] public void PitchIsBoundedWhileYawWrapsFreelyThroughAFullTurn()
        {
            var orbit=Fresh();
            orbit.Claim(1);
            orbit.Drag(1,new Vector2(0,-100000));Assert.AreEqual(CameraOrbit.MaxPitch,orbit.Pitch,.001f);
            orbit.Drag(1,new Vector2(0,100000));Assert.AreEqual(CameraOrbit.MinPitch,orbit.Pitch,.001f);
            orbit.Drag(1,new Vector2(10000,0));
            Assert.That(orbit.Yaw,Is.InRange(0f,360f),"Yaw wraps rather than winding up without limit.");
        }

        [Test] public void ZoomStaysInsideItsBoundsAndAFixedRangeIgnoresIt()
        {
            var orbit=Fresh();
            orbit.Zoom(-100);Assert.AreEqual(1.35f,orbit.Distance,.001f);
            orbit.Zoom(100);Assert.AreEqual(.62f,orbit.Distance,.001f);
            var fixedRange=new CameraOrbit(0,24,1,1,1);
            fixedRange.Zoom(50);Assert.AreEqual(1,fixedRange.Distance,.0001f,"A preview with no zoom range must not drift.");
        }

        [Test] public void AnUntouchedOrbitReportsTheAuthoredRestPoseSoFramingIsUnchanged()
        {
            var orbit=Fresh();
            Assert.IsFalse(orbit.Adjusted,"A fresh view must be indistinguishable from the authored camera.");
            orbit.Claim(1);orbit.Drag(1,new Vector2(40,0));
            Assert.IsTrue(orbit.Adjusted);
            orbit.Recenter();
            Assert.IsFalse(orbit.Adjusted,"Recentre returns exactly to the authored pose.");
        }

        [Test] public void PauseAndContextChangeDropAStrandedGestureWithoutMovingTheView()
        {
            var orbit=Fresh();
            orbit.Claim(7);orbit.Drag(7,new Vector2(90,0));
            float looked=orbit.Yaw;
            // A finger held through a pause or modal never delivers its release.
            orbit.ReleaseAll();
            Assert.IsFalse(orbit.Dragging,"Ownership must not survive a pause.");
            Assert.AreEqual(looked,orbit.Yaw,.0001f,"Dropping the gesture must not snap the view back.");
            orbit.Drag(7,new Vector2(500,0));
            Assert.AreEqual(looked,orbit.Yaw,.0001f,"The stranded pointer cannot resume without re-claiming.");
            orbit.Reset();
            Assert.IsFalse(orbit.Adjusted,"A new context starts from the authored pose.");
        }

        [Test] public void ControllerLookRespectsTheSameBoundsAndIgnoresStickDrift()
        {
            var orbit=Fresh();
            orbit.Look(new Vector2(.05f,.05f),1);
            Assert.AreEqual(0,orbit.Yaw,.0001f,"A resting stick must not creep the camera.");
            orbit.Look(new Vector2(1,0),1);Assert.Greater(orbit.Yaw,0);
            for(int i=0;i<20;i++)orbit.Look(new Vector2(0,-1),1);
            Assert.AreEqual(CameraOrbit.MaxPitch,orbit.Pitch,.001f,"Stick look obeys the same pitch ceiling as a drag.");
        }
    }
}

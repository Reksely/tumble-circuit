using System.Collections;
using System.Linq;
using NUnit.Framework;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class CourierExpressionTests
    {
        [UnityTest] public IEnumerator ExpressionsStayOnTheFaceAndRestoreTheSmileForBothBodies() {
            foreach(string body in new[]{"body_cloud","body_mallow"}) {
                var owner=new GameObject("Expression fit test");owner.transform.rotation=Quaternion.Euler(0,137,0);
                var visual=WorldArt.Robot(owner.transform,GameCatalog.Orange,new EquippedSlots{body=body,head="head_crown"});
                var animation=visual.GetComponent<CourierAnimation>();animation.ManualPreview=true;
                var renderers=visual.GetComponentsInChildren<Renderer>(true);
                var mouth=renderers.Single(r=>r.name=="Mouth_Open");var tongue=renderers.Single(r=>r.name=="Mouth_Tongue");var smile=renderers.Single(r=>r.name=="Smile");
                var eyes=renderers.Where(r=>r.name=="Eye_Left"||r.name=="Eye_Right").ToArray();
                animation.RenderPose(CourierPose.Idle,0,2,1,0,true);
                var smilePosition=smile.bounds.center;float eyeSpan=Vector3.Distance(eyes[0].bounds.center,eyes[1].bounds.center);
                Assert.IsFalse(mouth.gameObject.activeInHierarchy);Assert.IsTrue(smile.enabled);
                foreach(var pose in new[]{CourierPose.Jump,CourierPose.Celebrate,CourierPose.Fall,CourierPose.Stunned}) {
                    animation.RenderPose(pose,0,2,1,0,true);
                    Assert.IsTrue(mouth.gameObject.activeInHierarchy);Assert.IsFalse(smile.enabled);
                    Assert.Less(Vector3.Distance(smilePosition,mouth.bounds.center),.045f,"Expression must stay at the authored mouth, including on a turned model.");
                    Assert.Less(mouth.bounds.size.magnitude,eyeSpan*.95f,"The mouth should remain smaller than the eye spacing.");
                    Assert.AreEqual(pose==CourierPose.Jump||pose==CourierPose.Celebrate,tongue.enabled);
                    Assert.Less(Vector3.Distance(tongue.bounds.center,mouth.bounds.center),mouth.bounds.extents.magnitude);
                }
                animation.RenderPose(CourierPose.Out,0,2,1,0,true);Assert.IsTrue(smile.enabled);Assert.IsFalse(mouth.gameObject.activeInHierarchy);
                animation.RenderPose(CourierPose.Idle,0,2,1,0,true);
                Assert.Less(Vector3.Distance(smilePosition,smile.bounds.center),.001f);
                Assert.IsEmpty(visual.GetComponentsInChildren<Collider>(true));
                Object.Destroy(owner);yield return null;
            }
        }
        [UnityTest] public IEnumerator EarInsetsMoveWithTheirShellsAndReducedMotionRestoresTheirPosition() {
            var owner=new GameObject("Ear motion test");var visual=WorldArt.Robot(owner.transform,GameCatalog.Mint,new EquippedSlots{body="body_mallow"});
            var animation=visual.GetComponent<CourierAnimation>();animation.ManualPreview=true;
            var parts=visual.GetComponentsInChildren<Transform>(true);
            animation.RenderPose(CourierPose.Idle,0,2,1,0,true);
            foreach(string side in new[]{"Left","Right"}) {
                var outer=parts.Single(t=>t.name=="MallowEar_"+side);var inner=parts.Single(t=>t.name=="MallowInner_"+side);
                var rest=outer.localToWorldMatrix;var relationship=outer.worldToLocalMatrix*inner.localToWorldMatrix;
                animation.RenderPose(CourierPose.Run,8.6f,.4f);
                Assert.Greater(Quaternion.Angle(rest.rotation,outer.rotation),1);
                var moved=outer.worldToLocalMatrix*inner.localToWorldMatrix;
                for(int i=0;i<16;i++)Assert.AreEqual(relationship[i],moved[i],.002f,"Inset must remain seated in the ear while it moves.");
                animation.RenderPose(CourierPose.Run,8.6f,.4f,1,0,true);
                for(int i=0;i<16;i++)Assert.AreEqual(rest[i],outer.localToWorldMatrix[i],.002f);
            }
            int count=parts.Length;for(int i=0;i<60;i++)animation.RenderPose(CourierPose.Celebrate,0,i*.05f);
            Assert.AreEqual(count,visual.GetComponentsInChildren<Transform>(true).Length,"Animation must not create new geometry every frame.");
            Object.Destroy(owner);yield return null;
        }
    }
}

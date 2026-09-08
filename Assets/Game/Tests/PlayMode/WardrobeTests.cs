using System.Collections;
using System.Linq;
using NUnit.Framework;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class WardrobeTests
    {
        [UnityTest]public IEnumerator WearablesFollowNativePivotsAndKeepGameplayCollisionUnchanged()
        {
            string[] heads={"head_captain","head_crown","head_orbit"};
            foreach(string body in new[]{"body_cloud","body_mallow"})foreach(string head in heads) {
                var owner=new GameObject("Wardrobe fit test");
                var robot=WorldArt.Robot(owner.transform,GameCatalog.Orange,new EquippedSlots{body=body,head=head,back="back_jets"});
                yield return null;
                var transforms=robot.GetComponentsInChildren<Transform>();
                var hat=transforms.First(t=>t.parent&&t.parent.name=="Head"&&(t.name.Contains("Cap")||t.name.Contains("Crown")||t.name.Contains("Headphones")));
                var hatBounds=hat.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
                Assert.Greater(hatBounds.center.y,head=="head_orbit"?1.0f:1.3f);Assert.Less(hatBounds.max.y,2.2f);Assert.Less(hatBounds.size.x,head=="head_orbit"?1.85f:1.3f);
                var pack=transforms.First(t=>t.name.StartsWith("TwinJetPack"));
                var packBounds=pack.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
                Assert.Less(packBounds.center.z,-.2f);Assert.Greater(packBounds.center.z,-1f);Assert.Greater(packBounds.center.y,.4f);Assert.Less(packBounds.max.y,1.4f);
                Assert.IsEmpty(robot.GetComponentsInChildren<Collider>());
                Assert.IsFalse(transforms.FirstOrDefault(t=>t.name=="Antenna_Stem"));
                Object.Destroy(owner);yield return null;
            }
        }
    }
}

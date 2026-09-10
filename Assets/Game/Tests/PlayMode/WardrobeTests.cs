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
        // Rewritten for the complete-skin looks introduced in fa6896d. Head and back pieces
        // are no longer chosen slot by slot, so the pieces are exercised through the skins
        // that carry them. Every behavioural assertion of the original fixture is kept:
        // a hat sits on the crown of the head at a sane size, a pack sits behind the body,
        // gameplay collision is untouched, and the legacy antenna never survives a look.
        [UnityTest]public IEnumerator WearablesFollowNativePivotsAndKeepGameplayCollisionUnchanged()
        {
            foreach(var look in new[]{"skin_picnic","skin_dewdrop","skin_bubble"}) {
                var owner=new GameObject("Wardrobe fit test");
                var robot=WorldArt.Robot(owner.transform,GameCatalog.Orange,new EquippedSlots{body=look});
                yield return null;
                var transforms=robot.GetComponentsInChildren<Transform>();
                var hat=transforms.First(t=>t.parent&&t.parent.name=="Head"&&(t.name.Contains("Cap")||t.name.Contains("Crown")||t.name.Contains("Headphones")));
                var hatBounds=hat.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
                bool orbit=look=="skin_bubble";
                Assert.Greater(hatBounds.center.y,orbit?1.0f:1.3f,look);
                Assert.Less(hatBounds.max.y,2.2f,look);
                Assert.Less(hatBounds.size.x,orbit?1.85f:1.3f,look);
                Assert.IsEmpty(robot.GetComponentsInChildren<Collider>(),"A look must never add gameplay collision.");
                Assert.IsFalse(transforms.FirstOrDefault(t=>t.name=="Antenna_Stem"),"The legacy antenna must be hidden under a hat.");
                Object.Destroy(owner);yield return null;
            }
        }

        [UnityTest]public IEnumerator BackPiecesSitBehindTheBodyWithoutCollision()
        {
            var owner=new GameObject("Wardrobe pack test");
            var robot=WorldArt.Robot(owner.transform,GameCatalog.Orange,new EquippedSlots{body="skin_star"});
            yield return null;
            var pack=robot.GetComponentsInChildren<Transform>().First(t=>t.name.StartsWith("TwinJetPack"));
            var packBounds=pack.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
            Assert.Less(packBounds.center.z,-.2f);Assert.Greater(packBounds.center.z,-1f);
            Assert.Greater(packBounds.center.y,.4f);Assert.Less(packBounds.max.y,1.4f);
            Assert.IsEmpty(robot.GetComponentsInChildren<Collider>());
            Object.Destroy(owner);yield return null;
        }
    }
}

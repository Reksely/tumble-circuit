using System.Collections;
using System.Linq;
using NUnit.Framework;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class CosmeticPreviewTests
    {
        // Rewritten for the complete-skin looks of fa6896d: browsing previews a whole look
        // rather than combining slot pieces, and legacy head/back equipment is ignored.
        // The behavioural assertions of the original fixture are preserved: previewing must
        // never mutate saved equipment, must build the previewed look from real assets, and
        // must add no gameplay collision.
        [UnityTest] public IEnumerator PreviewShowsTheChosenLookWithoutChangingSavedEquipment() {
            var equipped=new EquippedSlots{body="body_mallow",paint="paint_lilac",head="head_captain",back="back_jets"};
            string before=JsonUtility.ToJson(equipped);
            var outfit=CosmeticThumbnails.PreviewOutfit(new CosmeticItem{id="skin_dewdrop",slot="body"},equipped);
            var owner=new GameObject("Cosmetic composition test");var visual=WorldArt.Robot(owner.transform,GameCatalog.Paints[2],outfit);
            var parts=visual.GetComponentsInChildren<Transform>();
            // skin_dewdrop is the mallow base wearing the signal crown.
            Assert.IsTrue(parts.Any(t=>t.name.StartsWith("SignalCrown")),"The previewed look must be built from its real asset.");
            Assert.IsTrue(parts.Any(t=>t.name.StartsWith("MallowEar_")));
            Assert.IsFalse(parts.Any(t=>t.name.StartsWith("CaptainCap")),"Legacy slot equipment must not leak into a complete look.");
            Assert.IsFalse(parts.Any(t=>t.name.StartsWith("TwinJetPack")),"Legacy slot equipment must not leak into a complete look.");
            Assert.AreEqual(before,JsonUtility.ToJson(equipped),"Browsing must never mutate the saved equipment object.");
            Assert.IsEmpty(visual.GetComponentsInChildren<Collider>());Object.Destroy(owner);yield return null;
        }
        [Test] public void CachedPicturesDistinguishBodyPaintWearablesAndCameraSide() {
            var current=new EquippedSlots{body="body_cloud",paint="paint_tangerine",head="head_captain",back="back_jets"};
            string key=CosmeticThumbnails.CacheKey(current,false);
            Assert.AreNotEqual(key,CosmeticThumbnails.CacheKey(current,true));
            foreach(var item in new[]{new CosmeticItem{id="body_mallow",slot="body"},new CosmeticItem{id="paint_lilac",slot="paint"},new CosmeticItem{id="head_crown",slot="head"},new CosmeticItem{id="back_parcel",slot="back"}})
                Assert.AreNotEqual(key,CosmeticThumbnails.CacheKey(CosmeticThumbnails.PreviewOutfit(item,current),false));
        }
    }
}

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
        [UnityTest] public IEnumerator PreviewCombinesRealAssetsWithoutChangingEquippedLook() {
            var equipped=new EquippedSlots{body="body_mallow",paint="paint_lilac",head="head_captain",back="back_jets"};string before=JsonUtility.ToJson(equipped);
            var outfit=CosmeticThumbnails.PreviewOutfit(new CosmeticItem{id="head_crown",slot="head"},equipped);
            var owner=new GameObject("Cosmetic composition test");var visual=WorldArt.Robot(owner.transform,GameCatalog.Paints[2],outfit);
            var parts=visual.GetComponentsInChildren<Transform>();
            Assert.IsTrue(parts.Any(t=>t.name.StartsWith("SignalCrown")));Assert.IsTrue(parts.Any(t=>t.name.StartsWith("TwinJetPack")));
            Assert.IsTrue(parts.Any(t=>t.name.StartsWith("MallowEar_")));Assert.IsFalse(parts.Any(t=>t.name.StartsWith("CaptainCap")));
            Assert.AreEqual(GameCatalog.Paints[2],parts.Single(t=>t.name=="Cloud_Head").GetComponent<Renderer>().sharedMaterial.color);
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

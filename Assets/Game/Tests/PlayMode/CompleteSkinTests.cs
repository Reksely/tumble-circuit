using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using TumbleCircuit.Services;

namespace TumbleCircuit.Tests
{
    public sealed class CompleteSkinTests
    {
        [Test]
        public void CompleteSkinsIgnoreOldModularEquipmentAndKeepDistinctLooks()
        {
            var looks=new HashSet<string>();
            foreach(var id in CourierSkins.Ids) {
                var old=new EquippedSlots{body=id,paint="paint_solar",head="head_crown",back="back_jets"};
                Assert.IsTrue(CourierSkins.Resolve(old,out var first,out var paint));
                Assert.IsTrue(CourierSkins.Resolve(new EquippedSlots{body=id},out var second,out var otherPaint));
                Assert.AreEqual(JsonUtility.ToJson(first),JsonUtility.ToJson(second));Assert.AreEqual(paint,otherPaint);
                Assert.AreEqual("head_crown",old.head,"Preview must not edit saved equipment.");
                Assert.IsTrue(looks.Add(first.body+first.head+first.back+paint.ToString()));
                Assert.IsNotNull(Resources.Load<GameObject>(first.body=="body_mallow"?"CourierMallowRound":"CourierBuddy"));
            }
        }
    }
}

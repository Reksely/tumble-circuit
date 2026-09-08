using System.Collections;
using System.Linq;
using NUnit.Framework;
using TumbleCircuit.Online;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class CharacterBodyTests
    {
        [UnityTest] public IEnumerator MallowIsOneRoundBodyWithAttachedAccentsAndNoStudioGeometry() {
            Assert.IsNotNull(Resources.Load<GameObject>("CourierMallowRound"));
            var owner=new GameObject("Character silhouette test");var model=WorldArt.Robot(owner.transform,GameCatalog.Mint,new EquippedSlots{body="body_mallow"});yield return null;
            var parts=model.GetComponentsInChildren<Transform>();var body=parts.First(t=>t.name=="Cloud_Head").GetComponent<Renderer>().bounds;
            Assert.Greater(body.size.x/body.size.y,.95f);Assert.Less(body.size.x/body.size.y,1.25f);
            Assert.IsFalse(parts.Any(t=>t.name=="Floor"||t.name=="Key"||t.name=="Camera"||t.name=="Pear_Body"||t.name=="Cream_Belly"));
            Assert.AreEqual(2,parts.Count(t=>t.name.StartsWith("MallowEar_")));Assert.AreEqual(2,parts.Count(t=>t.name.StartsWith("MallowInner_")));
            foreach(var ear in parts.Where(t=>t.name.StartsWith("MallowEar_"))) {
                Assert.AreEqual("Head",ear.parent.parent.name);var b=ear.GetComponent<Renderer>().bounds;Assert.Less(b.min.y,body.max.y);Assert.Less(b.max.y,2.2f);
            }
            var tail=parts.First(t=>t.name=="MallowTail").GetComponent<Renderer>().bounds;Assert.Less(tail.center.z,0);Assert.Less(tail.size.y,.5f);
            Assert.IsEmpty(model.GetComponentsInChildren<Collider>());Assert.IsEmpty(model.GetComponentsInChildren<Camera>());Assert.IsEmpty(model.GetComponentsInChildren<Light>());
            Object.Destroy(owner);yield return null;
        }
        [UnityTest] public IEnumerator AllocationSelectsTheBodyWithoutChangingTheMotor() {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Character network test").AddComponent<MatchDirector>();yield return null;
            game.ConfigureOnline(new RaceAllocation{matchId="character-test",mode="grand_prix",playlist=new[]{6},maxPlayers=2,players=new[]{
                new RacePlayer{id="mallow",name="Mallow",equipment=new EquippedSlots{body="body_mallow",paint="paint_seaglass"}},
                new RacePlayer{id="cloud",name="Cloud",equipment=new EquippedSlots{body="body_cloud",paint="paint_seaglass"}}}},0,true);
            var mallow=game.Runners.First(r=>r.Id==0);var cloud=game.Runners.First(r=>r.Id==1);
            Assert.IsTrue(mallow.Visual.GetComponentsInChildren<Transform>().Any(t=>t.name=="MallowTail"));Assert.IsFalse(cloud.Visual.GetComponentsInChildren<Transform>().Any(t=>t.name=="MallowTail"));
            var a=mallow.GetComponent<CharacterController>();var b=cloud.GetComponent<CharacterController>();
            Assert.AreEqual(b.height,a.height);Assert.AreEqual(b.radius,a.radius);Assert.AreEqual(b.center,a.center);Assert.AreEqual(b.stepOffset,a.stepOffset);
            game.GoHome();yield return null;
        }
        [Test] public void BodySlotSurvivesProfileAndWelcomeSerialization() {
            var profile=new ServiceProfile{equipment=new[]{new EquippedItem{slot="body",cosmetic_id="body_mallow"},new EquippedItem{slot="paint",cosmetic_id="paint_lilac"}}};
            var outfit=CourierWardrobe.FromProfile(profile);Assert.AreEqual("body_mallow",outfit.body);Assert.AreEqual("paint_lilac",outfit.paint);
            var welcome=new RaceWelcome{slot=0,allocation=new RaceAllocation{players=new[]{new RacePlayer{equipment=outfit}}}};
            Assert.AreEqual("body_mallow",JsonUtility.FromJson<RaceWelcome>(JsonUtility.ToJson(welcome)).allocation.players[0].equipment.body);
        }
    }
}

using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class GardenPresentationTests
    {
        [Test] public void LobbyArchIsCenteredBehindTheActualShowcaseCharacter()
        {
            var prefab=Resources.Load<GameObject>("MeadowLobby");Assert.IsNotNull(prefab);
            var arch=prefab.GetComponentsInChildren<MeshFilter>()
                .Where(f=>f.GetComponent<Renderer>().sharedMaterial.name=="Garden_Rose")
                .SelectMany(f=>f.sharedMesh.vertices.Select(v=>f.transform.TransformPoint(v)))
                .Where(v=>Mathf.Abs(v.z-4)<.4f&&v.y>2).ToArray();
            Assert.Greater(arch.Length,100,"The Blender arch must be present in the shipped prefab.");
            Assert.AreEqual(2.3f,(arch.Min(v=>v.x)+arch.Max(v=>v.x))*.5f,.03f,"FBX axis conversion must preserve the hero's X position.");
            Assert.AreEqual(4,arch.Average(v=>v.z),.03f);
            Assert.IsEmpty(prefab.GetComponentsInChildren<Collider>());
            Assert.LessOrEqual(prefab.GetComponentsInChildren<Renderer>().Length,10,"Individual source petals should be batched for runtime.");
        }

        [UnityTest] public IEnumerator AuthoredRaceDecksKeepTheirVisibleTopsAndFallGaps()
        {
            var game=MatchDirector.Instance;
            if(!game)game=new GameObject("Garden Test Game").AddComponent<MatchDirector>();
            yield return null;
            foreach(int courseIndex in new[]{0,5})
            {
                game.StartMatch(PlayMode.Practice,courseIndex,0);yield return new WaitForFixedUpdate();
                var art=game.Course.Root.transform.Find(courseIndex==5?"CloudHopSet":"GardenRaceSet");
                Assert.IsNotNull(art,"The playable round must actually use the Blender set.");
                Assert.IsEmpty(art.GetComponentsInChildren<Collider>());
                float sampleZ=courseIndex==5?25:15;
                Assert.IsTrue(Physics.Raycast(new Vector3(2,.2f,sampleZ),Vector3.down,out var hit,1,~0,QueryTriggerInteraction.Ignore));
                Assert.AreEqual(.03f,hit.point.y,.01f);
                Assert.IsFalse(hit.collider.GetComponent<Renderer>().enabled,"Legacy collision slabs should not obscure the authored surface.");
                var vertices=art.GetComponentsInChildren<MeshFilter>()
                    .SelectMany(f=>f.sharedMesh.vertices.Select(v=>f.transform.TransformPoint(v))).ToArray();
                Assert.IsTrue(vertices.Any(v=>Mathf.Abs(v.y-.03f)<.01f&&v.z>0&&Mathf.Abs(v.x)<7.1f),"Visible deck tops must agree with the physical floor.");
                Assert.IsTrue(vertices.Any(v=>v.z>140&&v.z<149),"The course must extend toward the gameplay finish, in metres.");
                float gapZ=courseIndex==5?33:41.5f;
                Assert.IsFalse(Physics.Raycast(new Vector3(0,.2f,gapZ),Vector3.down,1,~0,QueryTriggerInteraction.Ignore),"The original jump gaps must remain open.");
                Assert.IsTrue(game.Course.Hazards.Any(h=>h.GetComponentsInChildren<Renderer>().Any(r=>r.enabled)),"Art replacement must retain visible moving hazards.");
            }
            game.GoHome();yield return null;
        }
    }
}

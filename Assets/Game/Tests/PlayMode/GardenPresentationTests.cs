using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class GardenPresentationTests
    {
        [UnityTest] public IEnumerator PondDressingUsesAuthoredMeshesWithoutChangingArenaCollision()
        {
            var game=MatchDirector.Instance;
            if(!game)game=new GameObject("Pond Test Game").AddComponent<MatchDirector>();
            yield return null;game.StartMatch(PlayMode.Practice,4,0);yield return null;
            var root=game.Course.Root.transform;var pond=root.Find("Pond garden");Assert.IsNotNull(pond);
            Assert.IsEmpty(pond.GetComponentsInChildren<Collider>());
            var water=pond.GetComponentsInChildren<Renderer>().First(r=>r.name.StartsWith("PondWater"));
            Assert.AreEqual("Tumble Circuit/Garden Water",water.sharedMaterial.shader.name);
            Assert.AreEqual(-4.25f,water.bounds.center.y,.01f);
            var hill=pond.GetComponentsInChildren<Renderer>().First(r=>r.name=="MeadowHill");
            Assert.AreEqual(33,hill.bounds.center.z,.1f,"Background hills belong behind the wave gate, matching the Blender composition.");
            var planting=root.Find("Pond leaves");Assert.IsNotNull(planting);
            Assert.Greater(planting.GetComponent<MeshFilter>().sharedMesh.vertexCount,1000);
            Assert.Less(planting.GetComponent<MeshFilter>().sharedMesh.vertexCount,500000);
            Assert.IsEmpty(planting.GetComponentsInChildren<Collider>());
            Assert.IsTrue(Physics.Raycast(new Vector3(2,.2f,0),Vector3.down,out var hit,1,~0,QueryTriggerInteraction.Ignore));
            Assert.AreEqual(.03f,hit.point.y,.01f);
            Assert.IsFalse(Physics.Raycast(new Vector3(12,.2f,0),Vector3.down,20,~0,QueryTriggerInteraction.Ignore),"Decorative water and banks must not catch eliminated players.");
            game.GoHome();yield return null;
        }
        [UnityTest] public IEnumerator RoundedObstaclesKeepTheirPhysicalEnvelopeAcrossCourses()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Padded obstacle test").AddComponent<MatchDirector>();yield return null;
            bool enabled=game.enabled;game.enabled=false;
            try {
                foreach(int index in new[]{0,1,3,5,7}) {
                    game.StartMatch(PlayMode.Practice,index,0);
                    foreach(var hazard in game.Course.Hazards)hazard.ApplyMotion(0);
                    Physics.SyncTransforms();int checkedBodies=0;
                    foreach(var box in game.Course.Root.GetComponentsInChildren<BoxCollider>().Where(c=>c.name=="Padded gate"||c.name=="Padded sweep arm"||c.name=="Upper bar")) {
                        var renderers=box.GetComponentsInChildren<Renderer>();Assert.IsNotEmpty(renderers);
                        var visible=renderers[0].bounds;foreach(var renderer in renderers)visible.Encapsulate(renderer.bounds);
                        Assert.Less(Vector3.Distance(visible.center,box.bounds.center),.02f,box.name+" center");
                        Assert.Less(Vector3.Distance(visible.size,box.bounds.size),.03f,box.name+" extent");
                        Assert.AreEqual(1,box.GetComponentsInChildren<Collider>().Count(c=>c.enabled),"Decorative padding must not add contacts.");
                        Assert.IsTrue(renderers.All(r=>r.sharedMaterial.shader.name=="Tumble Circuit/Cloud Character"));
                        Assert.Greater(box.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.vertexCount),24);
                        checkedBodies++;
                    }
                    Assert.Greater(checkedBodies,0);
                }
            }finally{game.enabled=enabled;game.GoHome();}
            yield return null;
        }

        [Test] public void RetainedGardenArchPreservesItsAuthoredCoordinates()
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
            foreach(int courseIndex in new[]{0,1,5})
            {
                game.StartMatch(PlayMode.Practice,courseIndex,0);yield return new WaitForFixedUpdate();
                // Mirror the production rule in CourseFactory: modular crossing routes
                // (0, 2, 5) instantiate the Surround variants, which carry the scenery.
                bool modular=courseIndex==0||courseIndex==2||courseIndex==5;
                string setName=courseIndex==1?"PierSet":courseIndex==5?"CloudHopSetSurround":modular?"GardenRaceSetSurround":"GardenRaceSet";
                var art=game.Course.Root.transform.Find(setName);
                Assert.IsNotNull(art,"The playable round must actually use the Blender set: "+setName);
                Assert.IsEmpty(art.GetComponentsInChildren<Collider>());
                if(courseIndex==1) {
                    var renderers=art.GetComponentsInChildren<Renderer>();Assert.LessOrEqual(renderers.Length,9,"The editable source must be batched by palette for runtime.");
                    var boards=renderers.Single(r=>r.sharedMaterial.name=="Pier_Wood");
                    Assert.AreEqual(.03f,boards.bounds.max.y,.01f);Assert.AreEqual(148,boards.bounds.max.z,.04f);Assert.AreEqual(-10,boards.bounds.min.z,.04f);
                    Assert.IsTrue(renderers.Any(r=>r.sharedMaterial.name=="Pier_Water"&&r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off));
                    Assert.IsFalse(Physics.Raycast(new Vector3(25,.2f,35),Vector3.down,20,~0,QueryTriggerInteraction.Ignore),"The lighthouse island is scenery and must not catch fallen racers.");
                    Assert.IsFalse(Physics.Raycast(new Vector3(0,.2f,84.5f),Vector3.down,1,~0,QueryTriggerInteraction.Ignore),"The second jump gap must remain open.");
                }
                float sampleZ=courseIndex==5?25:15;
                Assert.IsTrue(Physics.Raycast(new Vector3(2,.2f,sampleZ),Vector3.down,out var hit,1,~0,QueryTriggerInteraction.Ignore));
                // Two construction paths put the walkable top at different heights, by
                // design. A modular crossing route stands on Landing boxes, whose collider
                // is centred .37 below with a .74 height, so its top is exactly 0. A deck
                // uses PresentationCollision, centred .12 below with a .3 height, so its
                // top is .03. Either way the surface must be the invisible analytic shape.
                Assert.AreEqual(modular?0f:.03f,hit.point.y,.01f,setName);
                // A deck's collision slab carries a disabled Renderer; a crossing-route
                // Landing has no Renderer on its collider at all. Both satisfy the rule that
                // the collision shape must never be visible over the authored surface.
                var slab=hit.collider.GetComponent<Renderer>();
                Assert.IsTrue(slab==null||!slab.enabled,"Legacy collision slabs should not obscure the authored surface.");
                var vertices=art.GetComponentsInChildren<MeshFilter>()
                    .SelectMany(f=>f.sharedMesh.vertices.Select(v=>f.transform.TransformPoint(v))).ToArray();
                // The visible top must sit at the SAME height the raycast just proved the
                // physical floor to be, which differs by construction path (0 for modular
                // crossing routes standing on Landing boxes, .03 for authored decks).
                var walkway=vertices.Where(v=>v.z>0&&Mathf.Abs(v.x)<7.1f).Select(v=>v.y).ToArray();
                Assert.IsTrue(walkway.Any(y=>Mathf.Abs(y-hit.point.y)<.01f),"Visible deck tops must agree with the physical floor. "+setName+" floor "+hit.point.y.ToString("F3")+" has no vertex within 1 cm.");
                Assert.IsTrue(vertices.Any(v=>v.z>140&&v.z<149),"The course must extend toward the gameplay finish, in metres.");
                // The first authored fall gap, straight out of BuildCrossingRoute: course 0
                // lands -10..38 then 41..55, so its gap is centred on 39.5; course 5 lands
                // -10..16 then 18.5..31.5, centred on 33; the pier deck keeps its original
                // 41.5. A shared 41.5 samples the second landing's floor on course 0.
                float gapZ=courseIndex==5?33:courseIndex==0?39.5f:41.5f;
                Assert.IsFalse(Physics.Raycast(new Vector3(0,.2f,gapZ),Vector3.down,1,~0,QueryTriggerInteraction.Ignore),"The original jump gaps must remain open.");
                Assert.IsTrue(game.Course.Hazards.Any(h=>h.GetComponentsInChildren<Renderer>().Any(r=>r.enabled)),"Art replacement must retain visible moving hazards.");
            }
            game.GoHome();yield return null;
        }
    }
}

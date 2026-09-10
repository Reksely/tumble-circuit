using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class CourseSignageTests
    {
        MatchDirector game;bool enabled;
        static readonly int[] RaceCourses={0,1,2,5,6,11,12};
        [UnitySetUp] public IEnumerator Setup(){game=MatchDirector.Instance;if(!game)game=new GameObject("Course signage tests").AddComponent<MatchDirector>();yield return null;enabled=game.enabled;game.enabled=false;}
        [UnityTearDown] public IEnumerator Cleanup(){game.GoHome();game.enabled=enabled;yield return null;}
        static bool Words(TextMesh text)=>text&&!string.IsNullOrEmpty(text.text)&&text.text.Any(char.IsLetterOrDigit);
        [UnityTest] public IEnumerator CoursesRenderNoWordsIntoTheWorld()
        {
            // Glyph markers (lane arrows, snowflakes) may remain; labels and boards may not.
            foreach(int index in RaceCourses.Concat(new[]{4,7})) {
                game.StartMatch(PlayMode.Practice,index,0);yield return null;
                var words=game.Course.Root.GetComponentsInChildren<TextMesh>(true).Where(Words).Select(t=>t.text).ToArray();
                Assert.IsEmpty(words,"Course "+index+" still renders words: "+string.Join(", ",words));
                game.GoHome();yield return null;
            }
        }
        [UnityTest] public IEnumerator CheckpointAndFinishTriggersAreUnchanged()
        {
            foreach(int index in RaceCourses) {
                game.StartMatch(PlayMode.Practice,index,0);yield return null;
                var course=game.Course;var zones=course.Root.GetComponentsInChildren<CourseZone>(true);
                var checkpoints=zones.Where(z=>!z.Finish&&!z.Charge).OrderBy(z=>z.Checkpoint).ToArray();
                Assert.GreaterOrEqual(course.Checkpoints.Count,2,"Course "+index);
                Assert.AreEqual(course.Checkpoints.Count,checkpoints.Length,"Course "+index+" checkpoint triggers");
                for(int i=0;i<checkpoints.Length;i++) {
                    Assert.AreEqual(i,checkpoints[i].Checkpoint,"Course "+index);
                    Assert.AreEqual(course.Checkpoints[i],checkpoints[i].transform.localPosition.z,.001f,"Course "+index+" checkpoint "+i);
                    Assert.IsTrue(checkpoints[i].GetComponent<BoxCollider>().isTrigger);
                }
                var finish=zones.Where(z=>z.Finish).ToArray();
                Assert.AreEqual(1,finish.Length,"Course "+index+" finish trigger");
                Assert.AreEqual(course.FinishZ,finish[0].transform.localPosition.z,.001f,"Course "+index);
                Assert.IsTrue(finish[0].GetComponent<BoxCollider>().isTrigger);Assert.IsTrue(finish[0].GetComponent<Rigidbody>().isKinematic);
                game.GoHome();yield return null;
            }
        }
        [UnityTest] public IEnumerator EstablishedRoutesKeepTheirCheckpointPositions()
        {
            var expected=new System.Collections.Generic.Dictionary<int,(float[] checkpoints,float finish)>{
                {1,(new[]{48f,93f,156f,203f},232)},{5,(new[]{52f,100f,156f,203f},232)},{11,(new[]{56f,98f,174f},218)},{12,(new[]{70f,117f,177f},218)}};
            foreach(var pair in expected) {
                game.StartMatch(PlayMode.Practice,pair.Key,0);yield return null;
                CollectionAssert.AreEqual(pair.Value.checkpoints,game.Course.Checkpoints,"Course "+pair.Key);
                Assert.AreEqual(pair.Value.finish,game.Course.FinishZ,"Course "+pair.Key);
                game.GoHome();yield return null;
            }
        }
        [UnityTest] public IEnumerator GateDressingCarriesNoCollidersAndGatesKeepTheirs()
        {
            foreach(int index in RaceCourses) {
                game.StartMatch(PlayMode.Practice,index,0);yield return null;
                var course=game.Course;int gates=course.Checkpoints.Count+2;
                var all=course.Root.GetComponentsInChildren<Transform>(true);
                var dressing=all.Where(t=>t.name=="Gate dressing").ToArray();
                Assert.AreEqual(gates,dressing.Length,"Course "+index+" gate dressing");
                foreach(var root in dressing) {
                    Assert.IsEmpty(root.GetComponentsInChildren<Collider>(true),"Course "+index+" decorative gate marker must never collide");
                    Assert.IsNotEmpty(root.GetComponentsInChildren<Renderer>(true),"Course "+index+" gate marker must be visible");
                }
                Assert.AreEqual(gates*2,all.Count(t=>t.name=="Gate post"&&t.GetComponent<BoxCollider>()&&!t.GetComponent<BoxCollider>().isTrigger),"Course "+index+" gate posts");
                Assert.AreEqual(gates,all.Count(t=>t.name=="Gate sign"&&t.GetComponent<BoxCollider>()&&!t.GetComponent<BoxCollider>().isTrigger),"Course "+index+" gate headers");
                var beacons=course.Root.GetComponentsInChildren<CheckpointBeacon>(true).OrderBy(b=>b.Checkpoint).ToArray();
                Assert.AreEqual(course.Checkpoints.Count+1,beacons.Length,"Course "+index+" beacons: every checkpoint and the finish");
                for(int i=0;i<beacons.Length;i++)Assert.AreEqual(i,beacons[i].Checkpoint);
                game.GoHome();yield return null;
            }
        }
        [UnityTest] public IEnumerator BeaconLightsOnlyTheNextGateForTheLocalCourier()
        {
            game.StartMatch(PlayMode.Practice,11,0);yield return null;
            var beacons=game.Course.Root.GetComponentsInChildren<CheckpointBeacon>(true).OrderBy(b=>b.Checkpoint).ToArray();
            var player=game.Player;Assert.IsNotNull(player);
            // Update() refreshes every beacon each frame; no frame passes between a
            // counter change and these reads, so refresh them all explicitly.
            void Reach(int checkpoint){player.Checkpoint=checkpoint;foreach(var b in beacons)b.Refresh();}
            float Light(CheckpointBeacon b)=>b.Glow.GetColor("_EmissionColor").maxColorComponent;
            Reach(1);
            Assert.Greater(Light(beacons[1]),.5f,"The next gate must glow");
            Assert.Less(Light(beacons[2]),.5f,"A gate further ahead stays unlit");
            Assert.Less(Light(beacons[0]),.5f,"A cleared gate must stop drawing attention");
            Assert.Less(Vector4.Distance(GameCatalog.Mint,beacons[0].Glow.color),.01f,"A cleared gate turns mint");
            Assert.Less(Vector4.Distance(GameCatalog.Orange,beacons[1].Glow.color),.01f,"The next gate stays orange");
            Reach(game.Course.Checkpoints.Count);
            Assert.Greater(Light(beacons[beacons.Length-1]),.5f,"The finish glows once every checkpoint is cleared");
            Assert.Less(Light(beacons[1]),.5f,"The gate that was next goes quiet once passed");
            yield return null;
        }
    }
}

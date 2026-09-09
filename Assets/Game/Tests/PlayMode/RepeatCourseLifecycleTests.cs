using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class RepeatCourseLifecycleTests
    {
        [UnityTest] public IEnumerator SpinnerCoursesCanBeRebuiltAndLeaveOneCleanLobby()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Repeat course test").AddComponent<MatchDirector>();
            yield return null;
            for(int cycle=0;cycle<3;cycle++)foreach(int map in new[]{0,2,3}) {
                game.StartMatch(PlayMode.Practice,map,1);
                var course=game.Course.Root;
                Assert.IsNotNull(course.GetComponentsInChildren<Renderer>().FirstOrDefault(r=>r.name=="Pivot cap"));
                yield return null;
                game.GoHome();yield return null;
                Assert.IsTrue(course==null,"Previous course must be destroyed after returning home.");
                Assert.IsNull(game.Course);Assert.AreEqual(MatchPhase.Home,game.Phase);
                Assert.AreEqual(1,Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t=>t.name=="Home showcase"));
            }
        }
        [UnityTest] public IEnumerator FailedCourseConstructionDoesNotLeaveItsRootBehindLobby()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Failed course test").AddComponent<MatchDirector>();
            yield return null;game.GoHome();yield return null;
            // Fail after the root exists but before Build can return it to MatchDirector.
            Assert.Throws<System.NullReferenceException>(()=>CourseFactory.Build(null,0));
            Assert.IsFalse(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t=>t.name==GameCatalog.Courses[0].Name));
            yield return null;
            Assert.AreEqual(1,Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t=>t.name=="Home showcase"));
        }
    }
}

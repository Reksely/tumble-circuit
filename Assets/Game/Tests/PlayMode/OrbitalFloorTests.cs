using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class OrbitalFloorTests
    {
        [UnityTest] public IEnumerator CircularFloorSupportsFeetAtItsVisibleSurfaceAndShrinksWithTheArena()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Orbital floor test").AddComponent<MatchDirector>();yield return null;
            bool enabled=game.enabled;game.enabled=false;
            try {
                game.StartMatch(PlayMode.Practice,3,0);
                var surface=game.Course.Arena.Find("Arena surface").GetComponent<MeshCollider>();
                foreach(float scale in new[]{1f,.5f,.37f}) {
                    game.Course.Arena.localScale=new Vector3(scale,1,scale);Physics.SyncTransforms();
                    foreach(float x in new[]{0f,3f,7f}) {
                        Assert.IsTrue(surface.Raycast(new Ray(new Vector3(x*scale,12,0),Vector3.down),out var hit,20));
                        Assert.AreEqual(.08f,hit.point.y,.015f,"Physical floor must match the visible cylinder top.");
                    }
                    Assert.IsFalse(surface.Raycast(new Ray(new Vector3(10*scale,12,0),Vector3.down),out _,20));
                }
                game.Course.Arena.localScale=Vector3.one;game.Player.Teleport(new Vector3(4,.2f,4));Physics.SyncTransforms();
                typeof(MatchDirector).GetProperty("Phase").SetValue(game,MatchPhase.Playing);
                for(int i=0;i<100;i++)game.Player.Simulate(.02f);
                Assert.IsTrue(game.Player.Grounded);Assert.AreEqual(.08f,game.Player.transform.position.y,.08f);
            }finally{game.enabled=enabled;game.GoHome();}
        }
    }
}

using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TumbleCircuit.Online;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TumbleCircuit.Tests
{
    public sealed class PetalPlungeTests
    {
        static void Set(MatchDirector game,string property,object value)=>typeof(MatchDirector).GetProperty(property).SetValue(game,value);
        static RaceAllocation Allocation()=>new RaceAllocation{matchId="petal-test",mode="knockout",playlist=new[]{10},maxPlayers=2,players=new[]{new RacePlayer{id="a",name="A"},new RacePlayer{id="b",name="B"}}};
        [UnityTest] public IEnumerator AuthoredTileFitsItsColliderAndCountdownPreservesTheMapCapacity()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Petal asset test").AddComponent<MatchDirector>();yield return null;
            bool enabled=game.enabled;game.enabled=false;
            try {
                game.StartMatch(PlayMode.Practice,10,31);var arena=game.Course.Petal;
                Assert.AreEqual(16,game.Runners.Select(r=>r.transform.position).Distinct().Count());Assert.IsTrue(game.Runners.All(r=>r.transform.position.y>9));
                for(int i=0;i<50;i++)game.SendMessage("FixedUpdate");Assert.AreEqual(MatchPhase.Countdown,game.Phase);
                Assert.IsTrue(Enumerable.Range(0,PetalPlunge.TileCount).Where(i=>i%PetalPlunge.TilesPerLayer<arena.PlayableTiles).All(arena.Untouched));
                var source=Resources.Load<GameObject>("PetalTile");Assert.AreEqual(2,source.GetComponentsInChildren<MeshFilter>().Length);
                var model=game.Course.Arena.Find("Petal tile 0/Flower tile visual");Assert.IsNotNull(model);
                var mesh=model.GetComponentsInChildren<MeshFilter>().Single(f=>f.name.Contains("Base"));
#if UNITY_EDITOR
                // Inspect imported geometry without retaining a CPU copy in the shipped player.
                using(var data=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh.sharedMesh))
                using(var vertices=new NativeArray<Vector3>(data[0].vertexCount,Allocator.Temp)) {
                    data[0].GetVertices(vertices);
                    foreach(var vertex in vertices)Assert.IsTrue(PetalPlunge.Contains(0,mesh.transform.TransformPoint(vertex),-.025f),"Visual tile extends outside its physical footprint: "+mesh.transform.TransformPoint(vertex));
                }
#endif
                arena.SetViewLayer(2);Assert.IsTrue(model.gameObject.activeSelf,"Upper tiers remain present; only camera occluders fade.");Assert.IsTrue(game.Course.Arena.Find("Petal tile 0").GetComponent<MeshCollider>().enabled,"Hiding an upper tier must not disable authoritative collision.");
                Assert.AreEqual(Vector3.one,game.Course.Arena.localScale);
            }finally{game.enabled=enabled;game.GoHome();}
            yield return null;
        }
        [UnityTest] public IEnumerator AnIdleCourierConsumesThreeFloorsAndFallsThroughTheirPermanentHoles()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Petal fall test").AddComponent<MatchDirector>();yield return null;
            bool enabled=game.enabled;game.enabled=false;
            try {
                game.StartMatch(PlayMode.Practice,10,0);Set(game,"Phase",MatchPhase.Playing);Physics.SyncTransforms();
                for(int i=1;i<=600&&game.Player.Active;i++){float t=i*.02f;Set(game,"Elapsed",t);game.Course.Petal.Advance(t);game.Player.Simulate(.02f);}
                Assert.IsFalse(game.Player.Active);Assert.Less(game.Player.transform.position.y,-8);
                foreach(int index in new[]{0,PetalPlunge.TilesPerLayer,2*PetalPlunge.TilesPerLayer})Assert.IsTrue(game.Course.Petal.Gone(index,game.Elapsed),"A contacted layer did not permanently collapse.");
                game.Course.Petal.Advance(80);Assert.IsTrue(game.Course.Petal.Gone(0,80));
            }finally{game.enabled=enabled;game.GoHome();}
            yield return null;
        }
        [UnityTest] public IEnumerator FlyingAboveATileDoesNotConsumeItButLandingDoes()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Petal landing test").AddComponent<MatchDirector>();yield return null;
            bool enabled=game.enabled;game.enabled=false;
            try {
                game.StartMatch(PlayMode.Practice,10,0);Set(game,"Phase",MatchPhase.Playing);game.Player.Teleport(PetalPlunge.Center(1)+Vector3.up*1.5f);Physics.SyncTransforms();
                for(int i=1;i<=5;i++){Set(game,"Elapsed",i*.02f);game.Course.Petal.Advance(game.Elapsed);game.Player.Simulate(.02f);}
                Assert.IsTrue(game.Course.Petal.Untouched(1));
                for(int i=6;i<=30;i++){Set(game,"Elapsed",i*.02f);game.Course.Petal.Advance(game.Elapsed);game.Player.Simulate(.02f);}
                Assert.IsFalse(game.Course.Petal.Untouched(1));Assert.Greater(game.Course.Petal.Remaining(1,game.Elapsed),0);Assert.IsTrue(game.Course.Petal.Untouched(0));
            }finally{game.enabled=enabled;game.GoHome();}
            yield return null;
        }
        [UnityTest] public IEnumerator OrdinaryAssistedMovementFindsARouteAcrossCrumblingTiles()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Petal route test").AddComponent<MatchDirector>();yield return null;
            bool enabled=game.enabled;game.enabled=false;
            try {
                game.StartMatch(PlayMode.Practice,10,0);Set(game,"Phase",MatchPhase.Playing);Physics.SyncTransforms();
                for(int i=1;i<=900;i++) {
                    float t=i*.02f;Set(game,"Elapsed",t);game.Course.Petal.Advance(t);game.Player.SetCommand(game.Course.Petal.Assist(game.Player));game.Player.Simulate(.02f);
                    Assert.IsTrue(game.Player.Active,"Courier lost its route at "+t+" seconds, "+game.Player.transform.position);
                }
                Assert.Greater(Enumerable.Range(0,PetalPlunge.TileCount).Count(i=>game.Course.Petal.Gone(i,game.Elapsed)),10);
            }finally{game.enabled=enabled;game.GoHome();}
            yield return null;
        }
        [UnityTest] public IEnumerator LateReplicaRestoresHolesWarningsAndLowerTierVisibilityWithoutOwningCollision()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Petal replica test").AddComponent<MatchDirector>();yield return null;
            game.ConfigureOnline(Allocation(),0,false);var state=new byte[PetalPlunge.PackedBytes];state[0]=0x8f;
            game.ApplyRace(new RaceSnapshot{Tick=100,Phase=MatchPhase.Playing,Round=1,Rounds=1,Course=10,Mode=PlayMode.Knockout,Capacity=1,Winner=-1,Elapsed=20,PetalCells=state,
                FinishOrder=Array.Empty<byte>(),Runners=new[]{new RaceRunnerState{Slot=0,Flags=8,Position=PetalPlunge.Center(2*PetalPlunge.TilesPerLayer)},new RaceRunnerState{Slot=1,Flags=8,Position=PetalPlunge.Center(2)}}});
            var arena=game.Course.Petal;Assert.IsTrue(arena.Gone(0,20));Assert.AreEqual(8*PetalPlunge.StateQuantum,arena.Remaining(1,20),.001f);
            arena.Touch(2,game.Player,Vector3.up);Assert.IsTrue(arena.Untouched(2));float expired=20+8*PetalPlunge.StateQuantum+.1f;arena.Advance(expired);Assert.IsTrue(arena.Gone(1,expired));
            Assert.IsTrue(game.Course.Arena.GetComponentsInChildren<MeshCollider>().All(c=>!c.enabled));
            arena.SetViewLayer(2);Assert.IsTrue(game.Course.Arena.Find("Petal tile 2/Flower tile visual").gameObject.activeSelf);Assert.IsTrue(game.Course.Arena.Find("Petal tile "+(2*PetalPlunge.TilesPerLayer)+"/Flower tile visual").gameObject.activeSelf);
            Assert.IsTrue(game.Runners[1].Visual.gameObject.activeSelf);Assert.IsTrue(game.Player.Visual.gameObject.activeSelf);Assert.IsTrue(game.Player.Active);
            game.GoHome();yield return null;
        }
        [UnityTest] public IEnumerator ReplicaWarningsAndHolesNeverRewindBetweenQuantizedSnapshots()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Petal monotonic snapshot test").AddComponent<MatchDirector>();yield return null;
            game.ConfigureOnline(Allocation(),0,false);
            game.ApplyRace(new RaceSnapshot{Tick=1,Phase=MatchPhase.Playing,Round=1,Rounds=1,Course=10,Mode=PlayMode.Knockout,Capacity=1,Winner=-1,Elapsed=20,
                PetalCells=new byte[PetalPlunge.PackedBytes],FinishOrder=Array.Empty<byte>(),Runners=new[]{new RaceRunnerState{Slot=0,Flags=8,Position=PetalPlunge.Center(0)},new RaceRunnerState{Slot=1,Flags=8,Position=PetalPlunge.Center(2)}}});
            try {
                var arena=game.Course.Petal;var cells=new byte[PetalPlunge.PackedBytes];cells[0]=8;
                arena.Apply(20,cells);float deadline=20+arena.Remaining(0,20);
                arena.Apply(20.1f,cells);Assert.LessOrEqual(20.1f+arena.Remaining(0,20.1f),deadline+.001f);
                cells[0]=0;arena.Apply(20.2f,cells);Assert.IsFalse(arena.Untouched(0),"A later untouched value cannot reset a running warning.");
                arena.Advance(22);cells[0]=4;arena.Apply(22.1f,cells);Assert.IsTrue(arena.Gone(0,22.1f),"A predicted permanent hole cannot reappear.");
            }finally{game.GoHome();}
        }
        [UnityTest] public IEnumerator DescendingAndJumpingDoNotToggleTheViewedTier()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Petal tier transition test").AddComponent<MatchDirector>();yield return null;
            game.StartMatch(PlayMode.Practice,10,0);
            try {
                var arena=game.Course.Petal;
                Assert.AreEqual(0,arena.UpdateView(Vector3.up*9));
                Assert.AreEqual(0,arena.UpdateView(Vector3.up*6.6f),"Wait until approaching the next floor before changing camera tier.");
                Assert.AreEqual(1,arena.UpdateView(Vector3.up*5.2f));
                Assert.AreEqual(1,arena.UpdateView(Vector3.up*6.5f),"A hop or replicated vertical correction must not return to the upper tier.");
                Assert.AreEqual(2,arena.UpdateView(Vector3.up*.7f));
                Assert.AreEqual(2,arena.UpdateView(Vector3.up*1.9f));
                Assert.AreEqual(0,arena.UpdateView(Vector3.up*9),"Switching spectator target to an upper runner must still restore its view.");
            }finally{game.GoHome();}
        }
        [UnityTest] public IEnumerator FullCrowdConsumesTheArenaAndCompletesWithoutStalling()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Petal crowd test").AddComponent<MatchDirector>();yield return null;
            bool enabled=game.enabled;game.enabled=false;
            try {
                game.StartMatch(PlayMode.Practice,10,31);Physics.SyncTransforms();
                for(int i=0;i<5500&&game.Phase!=MatchPhase.Podium;i++) {
                    if(game.Phase==MatchPhase.Playing&&game.Player.Active)game.Player.SetCommand(game.Course.Petal.Assist(game.Player));
                    game.SendMessage("FixedUpdate");
                }
                Assert.AreEqual(MatchPhase.Podium,game.Phase);Assert.AreEqual(1,game.Standings.FinishOrder.Count);
                Assert.Greater(Enumerable.Range(0,PetalPlunge.TileCount).Count(i=>game.Course.Petal.Gone(i,game.Elapsed)),30);
                Assert.Less(game.Elapsed,PetalPlunge.RoundSeconds,"Crowded play should eliminate runners instead of stalling until timeout.");
            }finally{game.enabled=enabled;game.GoHome();}
            yield return null;
        }
        [UnityTest] public IEnumerator LastFallsWithinOneTickUseCrossingTimeInsteadOfRunnerIterationOrder()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Petal finish tie test").AddComponent<MatchDirector>();yield return null;
            bool enabled=game.enabled;game.enabled=false;
            try {
                foreach(bool reverse in new[]{false,true}) {
                    game.StartMatch(PlayMode.Practice,10,1);Set(game,"Phase",MatchPhase.Playing);Set(game,"Elapsed",20f);
                    foreach(var runner in game.Runners){runner.IsBot=false;runner.Teleport(new Vector3(runner.Id*2,runner.Id==0?-7.99f:-7.999f,0));}
                    if(reverse)game.Runners.Reverse();Physics.SyncTransforms();game.SendMessage("FixedUpdate");
                    Assert.AreEqual(MatchPhase.Podium,game.Phase);Assert.AreEqual(0,game.Winner);
                    CollectionAssert.AreEqual(new[]{0},game.Standings.FinishOrder);
                    Assert.IsFalse(game.Player.GetComponent<CharacterController>().enabled,"Terminal placement must not restore live collision.");
                }
            }finally{game.enabled=enabled;game.GoHome();}
        }
        [UnityTest] public IEnumerator FollowCameraKeepsTheCourierAndNearbyLandingChoicesReadableAcrossTiers()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Petal camera test").AddComponent<MatchDirector>();yield return null;
            bool enabled=game.enabled;game.enabled=false;bool motion=game.Profile.reducedMotion;game.Profile.reducedMotion=true;
            try {
                game.StartMatch(PlayMode.Practice,10,31);Set(game,"Phase",MatchPhase.Playing);
                foreach(int tier in new[]{0,1,2}) {
                    var center=PetalPlunge.Center(tier*PetalPlunge.TilesPerLayer+90);game.Player.Teleport(center+Vector3.up*.1f);game.SendMessage("LateUpdate");
                    var camera=game.Camera;var feet=camera.WorldToViewportPoint(center);var head=camera.WorldToViewportPoint(center+Vector3.up*1.8f);
                    Assert.Greater((head-feet).magnitude,.05f,"The courier must not become a tiny map marker in a full crowd.");
                    foreach(var offset in new[]{Vector3.left*4,Vector3.right*4,Vector3.forward*4,Vector3.back*4}) {
                        var landing=camera.WorldToViewportPoint(center+offset);Assert.Greater(landing.z,0);Assert.That(landing.x,Is.InRange(.08f,.92f));Assert.That(landing.y,Is.InRange(.1f,.9f));
                    }
                    var steady=camera.transform.position;game.Player.Teleport(center+Vector3.up*1.8f);game.SendMessage("LateUpdate");
                    Assert.Less(Vector3.Distance(steady,camera.transform.position),.01f,"Jumping should not bounce the camera.");
                    Assert.AreEqual(tier,game.Course.Petal.ViewLayer);
                }
            }finally{game.Profile.reducedMotion=motion;game.enabled=enabled;game.GoHome();}
        }
        [Test] public void AllTileStatesAndThirtyTwoRunnersFitOnePacketAndRejectMalformedTails()
        {
            var state=new byte[PetalPlunge.PackedBytes];for(int i=0;i<PetalPlunge.TileCount;i++)state[i/2]|=(byte)((i%16)<<((i%2)*4));
            var snapshot=new RaceSnapshot{Tick=42,Phase=MatchPhase.Playing,Round=1,Rounds=1,Course=10,Mode=PlayMode.GrandPrix,Capacity=32,Winner=-1,Elapsed=23,PetalCells=state,
                FinishOrder=Enumerable.Range(0,32).Select(i=>(byte)i).ToArray(),Runners=Enumerable.Range(0,32).Select(i=>new RaceRunnerState{Slot=(byte)i,Position=PetalPlunge.Center(i),Velocity=new Vector3(8.61f,-27.31f,1.02f),Score=100,Ack=uint.MaxValue-1}).ToArray()};
            var writer=new FastBufferWriter(RaceProtocol.MaxSnapshotBytes,Allocator.Temp);
            try {
                RaceProtocol.WriteSnapshot(ref writer,snapshot);Assert.LessOrEqual(writer.Length,1200);
                var reader=new FastBufferReader(writer,Allocator.Temp);try{
                    var restored=RaceProtocol.ReadSnapshot(ref reader);CollectionAssert.AreEqual(state,restored.PetalCells);Assert.AreEqual(32,restored.Runners.Length);
                    for(int i=0;i<32;i++) {
                        Assert.Less(Vector3.Distance(snapshot.Runners[i].Position,restored.Runners[i].Position),.009f);
                        Assert.Less(Vector3.Distance(snapshot.Runners[i].Velocity,restored.Runners[i].Velocity),.22f);
                        Assert.AreEqual(snapshot.Runners[i].Ack,restored.Runners[i].Ack);
                    }
                    Debug.Log("PETAL_MAX_PACKET_BYTES "+writer.Length);
                }finally{reader.Dispose();}
            }finally{writer.Dispose();}
            state[state.Length-1]|=0xf0;Assert.IsFalse(PetalPlunge.ValidState(state));
            writer=new FastBufferWriter(RaceProtocol.MaxSnapshotBytes,Allocator.Temp);try{Assert.Throws<FormatException>(()=>RaceProtocol.WriteSnapshot(ref writer,snapshot));}finally{writer.Dispose();}
            Assert.IsFalse(PetalPlunge.ValidState(new byte[2]));
        }
        [UnityTest] public IEnumerator SelectionLaunchesAndTimeoutFavorsTheHighestSurvivingTier()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Petal selection test").AddComponent<MatchDirector>();yield return null;
            game.GoHome();game.Hud.CourseSelect();
            var card=Resources.Load<Texture2D>("CourseCards/Course10");Assert.IsNotNull(card);Assert.AreEqual(768,card.width);Assert.AreEqual(432,card.height);
            if(!UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b=>b.name=="Local course 10"))UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.name=="›").onClick.Invoke();
            UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.name=="Local course 10").onClick.Invoke();
            Assert.IsFalse(UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.name=="TEAM PRACTICE →").interactable);
            UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.name=="PRACTICE →").onClick.Invoke();yield return null;Assert.AreEqual(10,game.Course.Index);
            game.ConfigureOnline(Allocation(),0,true);game.Player.Teleport(PetalPlunge.Center(2*PetalPlunge.TilesPerLayer));game.Runners[1].Teleport(PetalPlunge.Center(15));Set(game,"Phase",MatchPhase.Playing);Set(game,"Elapsed",PetalPlunge.RoundSeconds-.01f);game.SendMessage("FixedUpdate");
            Assert.AreEqual(MatchPhase.Podium,game.Phase);Assert.AreEqual(1,game.Winner);game.GoHome();yield return null;
        }
    }
}

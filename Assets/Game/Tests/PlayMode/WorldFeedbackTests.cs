using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TumbleCircuit.Online;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class WorldFeedbackTests
    {
        static void Set(MatchDirector game,string property,object value)=>typeof(MatchDirector).GetProperty(property).SetValue(game,value);
        [UnityTest] public IEnumerator ReplicaTransitionsEmitOnceAndRespectSnapAndReducedMotion()
        {
            // -nographics forces the Null device, which turns WorldFeedback.Available off no
            // matter what TC_ART_EFFECTS says, so the fixture would assert against a system
            // that can never emit. Skip instead of pretending; a real device runs every assert.
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null){Assert.Ignore("WorldFeedback needs a graphics device; -nographics forces the Null device.");yield break;}
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Feedback test").AddComponent<MatchDirector>();yield return null;
            bool enabled=game.enabled,reduced=game.Profile.reducedMotion;game.enabled=false;game.Profile.reducedMotion=false;
            // WorldFeedback.Available is off in batch mode unless this opt-in is set, so the
            // whole fixture silently asserted against a system that could never emit. The
            // process variable is restored below so no other test sees it.
            string effects=System.Environment.GetEnvironmentVariable("TC_ART_EFFECTS");
            System.Environment.SetEnvironmentVariable("TC_ART_EFFECTS","1");
            try {
                game.StartMatch(PlayMode.Practice,0,0);Set(game,"Phase",MatchPhase.Playing);
                var runner=game.Player;runner.SetReplica(true);var animation=runner.Visual.GetComponent<CourierAnimation>();
                var state=new RaceRunnerState{Slot=0,Position=new Vector3(0,1.2f,0),Velocity=Vector3.down*10};
                runner.ApplyReplica(state,true);animation.SendMessage("LateUpdate");Assert.IsNull(game.Course.Root.GetComponent<WorldFeedback>(),"Initial/rejoin state is silent.");
                state.Flags=8;state.Position=new Vector3(0,.1f,0);state.Velocity=Vector3.zero;
                runner.ApplyReplica(state,false);animation.SendMessage("LateUpdate");
                var feedback=game.Course.Root.GetComponent<WorldFeedback>();Assert.IsNotNull(feedback);Assert.AreEqual(1,feedback.BurstCount);Assert.Greater(feedback.LiveParticles,0);
                animation.SendMessage("LateUpdate");Assert.AreEqual(1,feedback.BurstCount,"A grounded frame is not another landing.");
                state.Checkpoint=1;runner.ApplyReplica(state,false);animation.SendMessage("LateUpdate");Assert.AreEqual(2,feedback.BurstCount);
                state.Stun=.4f;runner.ApplyReplica(state,false);animation.SendMessage("LateUpdate");Assert.AreEqual(3,feedback.BurstCount);
                runner.ApplyReplica(state,false);animation.SendMessage("LateUpdate");Assert.AreEqual(3,feedback.BurstCount,"Repeated snapshots must not replay impact/pickup effects.");
                state.Checkpoint=2;state.Position=new Vector3(0,0,30);runner.ApplyReplica(state,true);animation.SendMessage("LateUpdate");Assert.AreEqual(3,feedback.BurstCount);
                game.Profile.reducedMotion=true;state.Checkpoint=3;runner.ApplyReplica(state,false);animation.SendMessage("LateUpdate");Assert.AreEqual(3,feedback.BurstCount);
                game.Profile.reducedMotion=false;animation.SendMessage("LateUpdate");Assert.AreEqual(3,feedback.BurstCount,"Re-enabling motion must not replay hidden events.");
                int contacts=game.Course.Root.GetComponentsInChildren<Collider>().Length;
                var random=Random.state;
                for(int i=0;i<300;i++)WorldFeedback.Show(i%2==0?FeedbackBurst.Land:FeedbackBurst.Impact,runner.transform.position,GameCatalog.Mint,1,true);
                Assert.LessOrEqual(feedback.LiveParticles,WorldFeedback.ParticlesPerSystem*2);
                Assert.AreEqual(2,feedback.GetComponentsInChildren<ParticleSystem>().Length);
                Assert.AreEqual(contacts,game.Course.Root.GetComponentsInChildren<Collider>().Length);Assert.AreEqual(random,Random.state,"Effects cannot perturb gameplay random choices.");
                game.GoHome();yield return null;Assert.IsTrue(feedback==null,"Effects belong to the course and must be removed with it.");
            }finally{System.Environment.SetEnvironmentVariable("TC_ART_EFFECTS",effects);
                game.Profile.reducedMotion=reduced;game.enabled=enabled;game.GoHome();}
        }
        [UnityTest] public IEnumerator OrbitalReplicaMatchesTheAuthorityAtTheSlowerShrinkTimes()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Shrink replica test").AddComponent<MatchDirector>();yield return null;
            bool enabled=game.enabled;game.enabled=false;
            var allocation=new RaceAllocation{matchId="shrink-test",mode="knockout",playlist=new[]{3},maxPlayers=2,players=new[]{new RacePlayer{id="a",name="A"},new RacePlayer{id="b",name="B"}}};
            try {
                foreach(float time in new[]{20f,50f,85f}) {
                    game.ConfigureOnline(allocation,0,true);Set(game,"Phase",MatchPhase.Playing);Set(game,"Elapsed",time);
                    foreach(var runner in game.Runners){runner.IsBot=false;runner.Teleport(Vector3.up*15+Vector3.right*runner.Id);}
                    game.SendMessage("FixedUpdate");var scale=game.Course.Arena.localScale;var radius=game.Course.ArenaRadius;var snapshot=game.CaptureRace(1,_=>0);
                    if(time==20)Assert.AreEqual(Vector3.one,scale,"The new floor must stay full-sized until 22 seconds.");
                    game.ConfigureOnline(allocation,0,false);game.ApplyRace(snapshot);
                    Assert.Less(Vector3.Distance(scale,game.Course.Arena.localScale),.0001f);Assert.AreEqual(radius,game.Course.ArenaRadius,.0001f);
                }
            }finally{game.enabled=enabled;game.GoHome();}
        }
    }
}

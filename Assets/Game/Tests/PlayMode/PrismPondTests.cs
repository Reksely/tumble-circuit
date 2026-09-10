using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TumbleCircuit.Online;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TumbleCircuit.Tests
{
    public sealed class PrismPondTests
    {
        static void Set(MatchDirector game,string property,object value)=>typeof(MatchDirector).GetProperty(property).SetValue(game,value);
        [Test] public void RibbonsRespectWarningJumpClearanceAndSweptMotion()
        {
            var w=PrismPond.Wave(0);float mid=w.ActiveStart+w.Duration*.5f;
            Assert.IsFalse(PrismPond.SweptHit(w,w.Start,w.ActiveStart-.01f,Vector3.zero,Vector3.zero));
            Assert.IsTrue(PrismPond.SweptHit(w,mid-1,mid+1,Vector3.zero,Vector3.zero));
            Assert.IsFalse(PrismPond.SweptHit(w,mid-1,mid+1,Vector3.up*1.2f,Vector3.up*1.2f));
            Assert.IsTrue(PrismPond.SweptHit(w,mid-.01f,mid+.01f,new Vector3(0,0,-2),new Vector3(0,0,2)));
            w=PrismPond.Wave(1);mid=w.ActiveStart+w.Duration*.5f;
            Assert.IsTrue(PrismPond.SweptHit(w,mid-.1f,mid+.1f,new Vector3(0,0,4),new Vector3(0,0,4)));
        }
        [Test] public void TallWallsLeaveAGenuineBodyWidthOpening()
        {
            var w=PrismPond.Wave(2);float mid=w.ActiveStart+w.Duration*.5f;
            Assert.IsFalse(PrismPond.SweptHit(w,mid-.5f,mid+.5f,new Vector3(w.Gap,0,0),new Vector3(w.Gap,0,0)));
            Assert.IsTrue(PrismPond.SweptHit(w,mid-.5f,mid+.5f,new Vector3(w.Gap+1.8f,0,0),new Vector3(w.Gap+1.8f,0,0)),"The body radius must count at gap edges.");
            Assert.IsTrue(PrismPond.SweptHit(w,mid-.5f,mid+.5f,new Vector3(4,2,0),new Vector3(4,2,0)),"A normal jump cannot clear the tall wall.");
        }
        [Test] public void RingsDetectExpansionAndPlayerCrossingsWithoutHittingAirborneCouriers()
        {
            var w=PrismPond.Wave(3);float t=w.ActiveStart+w.Duration*(5-.65f)/14.85f;
            Assert.IsTrue(PrismPond.SweptHit(w,t-.2f,t+.2f,new Vector3(5,0,0),new Vector3(5,0,0)));
            Assert.IsFalse(PrismPond.SweptHit(w,t-.2f,t+.2f,new Vector3(5,1.2f,0),new Vector3(5,1.2f,0)));
            Assert.IsTrue(PrismPond.SweptHit(w,t-.01f,t+.01f,new Vector3(-7,0,0),new Vector3(7,0,0)),"Equal endpoint radii must not hide a through-ring crossing.");
            Assert.IsFalse(PrismPond.SweptHit(w,t-.2f,t+.2f,Vector3.zero,Vector3.zero),"The ring is a band, not a filled disk.");
        }
        [UnityTest] public IEnumerator AnActualJumpClearsARibbonThatEliminatesAnIdleCourier()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Prism jump test").AddComponent<MatchDirector>();yield return null;
            bool enabled=game.enabled;game.enabled=false;
            try {
                foreach(bool jump in new[]{false,true}) {
                    game.StartMatch(PlayMode.Practice,9,0);Set(game,"Phase",MatchPhase.Playing);var runner=game.Player;
                    runner.Teleport(new Vector3(0,.1f,0));runner.SetCommand(new RunnerCommand());
                    for(int i=0;i<20;i++)runner.Simulate(.02f);
                    var wave=PrismPond.Wave(0);float crossing=wave.ActiveStart+wave.Duration*.5f;
                    float start=crossing-1.45f;game.Course.Prism.Advance(start,false);float peak=0;bool jumped=false;
                    for(int i=1;i<=110;i++) {
                        float t=start+i*.02f;Set(game,"Elapsed",t);bool press=jump&&!jumped&&t>=crossing-.39f;
                        if(press)jumped=true;runner.SetCommand(new RunnerCommand{Jump=press});runner.Simulate(.02f);peak=Mathf.Max(peak,runner.transform.position.y);game.Course.Prism.Advance(t,true);
                    }
                    Assert.AreEqual(jump,runner.Active);if(jump)Assert.Greater(peak,1.2f);
                    Assert.AreEqual(Vector3.one,game.Course.Arena.localScale);yield return null;
                }
            }finally{game.enabled=enabled;game.GoHome();}
            yield return null;
        }
        [UnityTest] public IEnumerator LateReplicaReconstructsOnlyActiveWavesAndCannotEliminateLocally()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Prism replica test").AddComponent<MatchDirector>();yield return null;
            game.ConfigureOnline(new RaceAllocation{matchId="prism-replica",mode="knockout",playlist=new[]{9},maxPlayers=2,players=new[]{new RacePlayer{id="a",name="A"},new RacePlayer{id="b",name="B"}}},0,false);
            game.ApplyRace(new RaceSnapshot{Tick=100,Phase=MatchPhase.Playing,Round=1,Rounds=1,Course=9,Mode=PlayMode.Knockout,Capacity=1,Winner=-1,Elapsed=63,
                FinishOrder=new byte[0],Runners=new[]{new RaceRunnerState{Slot=0,Flags=8,Position=Vector3.zero},new RaceRunnerState{Slot=1,Flags=8,Position=Vector3.one}}});
            Assert.AreEqual(Vector3.one,game.Course.Arena.localScale);Assert.AreEqual(9,game.Course.ArenaRadius);
            for(float t=63;t<90;t+=.15f){game.Course.Prism.Advance(t,true);Assert.LessOrEqual(game.Course.Prism.ActiveWaveCount,2);}
            Assert.IsTrue(game.Player.Active);game.GoHome();yield return null;
        }
        [UnityTest] public IEnumerator AssistedCourierClearsAllThreePatternsWithOrdinaryMotorCommands()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Prism assist test").AddComponent<MatchDirector>();yield return null;
            bool enabled=game.enabled;game.enabled=false;
            try {
                game.StartMatch(PlayMode.Practice,9,0);Set(game,"Phase",MatchPhase.Playing);
                for(int i=1;i<=4500;i++) {
                    float t=i*.02f;Set(game,"Elapsed",t);var runner=game.Player;
                    runner.SetCommand(game.Course.Prism.Assist(runner));runner.Simulate(.02f);game.Course.Prism.Advance(t,true);
                    Assert.IsTrue(runner.Active,"Assisted courier failed at "+t+" seconds, wave "+PrismPond.Latest(t));
                }
            }finally{game.enabled=enabled;game.GoHome();}
            yield return null;
        }
        [UnityTest] public IEnumerator AStaleGroundedSnapshotCannotRepeatAnAssistedJumpAsADive()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Prism input test").AddComponent<MatchDirector>();yield return null;
            game.ConfigureOnline(new RaceAllocation{matchId="prism-input",mode="knockout",playlist=new[]{9},maxPlayers=2,players=new[]{new RacePlayer{id="a",name="A"},new RacePlayer{id="b",name="B"}}},0,false);
            // 92337c9 retimed the waves to Start=4+id*8.5 with a 1.65s warning, so wave 0 is
            // a ribbon sweeping Position=Lerp(11,-11,progress) over 8s from t=5.65. For a
            // courier at z=4.5 the assist can only fire while the ribbon is within
            // .39*speed ahead, which is t in roughly (7.65, 8.09). 7.8 sits inside it; the
            // fixture's old 6 is over a second early and no longer describes a jump at all.
            // The behaviour under test is unchanged: exactly one assisted jump per wave.
            const float ribbonContact=7.8f;
            game.ApplyRace(new RaceSnapshot{Tick=100,Phase=MatchPhase.Playing,Round=1,Rounds=1,Course=9,Mode=PlayMode.Knockout,Capacity=1,Winner=-1,Elapsed=ribbonContact,
                FinishOrder=new byte[0],Runners=new[]{new RaceRunnerState{Slot=0,Flags=8,Position=new Vector3(0,0,4.5f)},new RaceRunnerState{Slot=1,Flags=8,Position=Vector3.zero}}});
            Assert.IsTrue(game.Course.Prism.Assist(game.Player).Jump,"The assist must jump the ribbon it is about to meet.");
            for(int i=0;i<5;i++){Set(game,"Elapsed",ribbonContact+i*.02f);Assert.IsFalse(game.Course.Prism.Assist(game.Player).Jump,"A stale grounded snapshot must not repeat the jump.");}
            game.GoHome();yield return null;
        }
        [UnityTest] public IEnumerator PrismSelectionImportsEmitterAndFinishesThroughSurvivalRules()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Prism selection test").AddComponent<MatchDirector>();yield return null;
            game.GoHome();game.Hud.CourseSelect();
            if(!Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b=>b.name=="Local course 9"))Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.name=="›").onClick.Invoke();
            Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.name=="Local course 9").onClick.Invoke();yield return null;
            Assert.IsFalse(Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.name=="TEAM PRACTICE →").interactable);
            Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.name=="PRACTICE →").onClick.Invoke();yield return null;
            Assert.AreEqual(9,game.Course.Index);Assert.IsNotNull(game.Course.Prism);
            var card=Resources.Load<Texture2D>("CourseCards/Course9");Assert.IsNotNull(card);Assert.GreaterOrEqual(card.width,512);
            var emitter=Resources.Load<GameObject>("PrismEmitter");Assert.IsNotNull(emitter);Assert.AreEqual(4,emitter.GetComponentsInChildren<MeshFilter>().Length);
            Assert.AreEqual(8,game.Course.Arena.GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("Crystal emitter ")));
            Set(game,"Phase",MatchPhase.Playing);Set(game,"Elapsed",PrismPond.RoundSeconds-.01f);game.SendMessage("FixedUpdate");
            Assert.AreEqual(MatchPhase.Podium,game.Phase);Assert.AreEqual(Vector3.one,game.Course.Arena.localScale);game.GoHome();yield return null;
        }
    }
}

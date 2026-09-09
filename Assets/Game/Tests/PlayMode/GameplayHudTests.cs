using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TumbleCircuit.Tests
{
    public sealed class GameplayHudTests
    {
        MatchDirector game;
        bool wasEnabled;
        static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static void Set(MatchDirector target,string property,object value)=>typeof(MatchDirector).GetProperty(property).SetValue(target,value);
        void Refresh()=>typeof(GameHud).GetMethod("UpdateRace",Private).Invoke(game.Hud,null);
        void PreviewTouch(bool value)=>typeof(GameHud).GetField("previewTouchControls",Private).SetValue(game.Hud,value);
        [UnitySetUp] public IEnumerator Setup()
        {
            game=MatchDirector.Instance;
            if(!game)game=new GameObject("HUD playtest").AddComponent<MatchDirector>();
            yield return null;wasEnabled=game.enabled;game.enabled=false;
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            PreviewTouch(false);game.enabled=wasEnabled;game.GoHome();yield return null;
        }
        [UnityTest] public IEnumerator DesktopPlayHasNoTouchButtonsOrPersistentInstructionBanner()
        {
            game.StartMatch(PlayMode.Practice,9,7);
            Set(game,"Phase",MatchPhase.Playing);Set(game,"Elapsed",15f);Refresh();yield return null;
            if(!Application.isMobilePlatform)Assert.IsFalse(game.Hud.TouchControlsVisible);
            Assert.IsFalse(game.Hud.SpectatorControlsVisible);
            var visible=Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Select(t=>t.text).ToArray();
            Assert.IsFalse(visible.Any(t=>t.Contains("JUMP / DIVE")||t.Contains("WASD /")||t.Contains("STAY ON THE PLATFORM")));
            Assert.IsFalse(Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).Any(t=>t.name=="Round intro"));
        }
        [UnityTest] public IEnumerator TouchInputIsClearedOnEliminationAndControlsReturnOnRevival()
        {
            game.StartMatch(PlayMode.Practice,9,7);Set(game,"Phase",MatchPhase.Playing);PreviewTouch(true);Refresh();yield return null;
            Assert.IsTrue(game.Hud.TouchControlsVisible);
            var stick=Object.FindFirstObjectByType<TouchStick>();stick.Value=Vector2.one;
            Object.FindObjectsByType<PressAction>(FindObjectsSortMode.None).First(a=>a.name=="Jump and dive").Press();
            game.Player.Eliminated=true;game.CycleSpectator();Refresh();
            Assert.IsFalse(game.Hud.TouchControlsVisible);Assert.IsTrue(game.Hud.SpectatorControlsVisible);
            var command=game.Hud.ReadInput();Assert.AreEqual(Vector2.zero,command.Move);Assert.IsFalse(command.Jump);Assert.IsFalse(command.Dash);
            var before=game.CameraTarget;
            Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.name=="Next player").onClick.Invoke();
            Assert.AreNotEqual(before,game.CameraTarget);Assert.IsTrue(game.CameraTarget.Active);
            game.Player.Eliminated=false;Refresh();
            Assert.IsTrue(game.Hud.TouchControlsVisible);Assert.IsFalse(game.Hud.SpectatorControlsVisible);
        }
        [UnityTest] public IEnumerator ThumbControlsHaveLargeSeparateTargetsInsideTheSafeCanvas()
        {
            game.StartMatch(PlayMode.Practice,9,1);Set(game,"Phase",MatchPhase.Playing);PreviewTouch(true);Refresh();yield return null;
            var buttons=Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
            var jump=(RectTransform)buttons.Single(b=>b.name=="Jump and dive").transform;
            var dash=(RectTransform)buttons.Single(b=>b.name=="Dash").transform;
            Assert.GreaterOrEqual(jump.rect.width,190);Assert.GreaterOrEqual(dash.rect.width,144);
            Assert.Less(dash.anchoredPosition.x+dash.rect.width,jump.anchoredPosition.x);
            foreach(var rect in new[]{jump,dash}) {
                Assert.GreaterOrEqual(rect.anchoredPosition.x,0);
                Assert.LessOrEqual(rect.anchoredPosition.x+rect.rect.width,1600);
                Assert.LessOrEqual(-rect.anchoredPosition.y+rect.rect.height,900);
            }
            Assert.GreaterOrEqual(((RectTransform)Object.FindFirstObjectByType<TouchStick>().transform).rect.width,230);
        }
        [UnityTest] public IEnumerator DisabledAbilitiesDoNotExposeDashControls()
        {
            game.ConfigureOnline(new Online.RaceAllocation{matchId="hud-abilities",mode="knockout",playlist=new[]{9},maxPlayers=2,abilities=false,
                players=new[]{new Online.RacePlayer{id="a",name="A"},new Online.RacePlayer{id="b",name="B"}}},0,true);
            Set(game,"Phase",MatchPhase.Playing);PreviewTouch(true);Refresh();yield return null;
            Assert.IsTrue(game.Hud.TouchControlsVisible);
            Assert.IsFalse(Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b=>b.name=="Dash"));
        }
        [UnityTest] public IEnumerator SpectatorWithoutLocalRunnerHidesPlayerMarker()
        {
            game.StartMatch(PlayMode.Practice,9,1);Set(game,"Phase",MatchPhase.Playing);Refresh();yield return null;
            var marker=(RectTransform)typeof(GameHud).GetField("tagRect",Private).GetValue(game.Hud);
            Object.Destroy(game.Player.gameObject);yield return null;Refresh();
            Assert.IsFalse(marker.gameObject.activeSelf);
        }
        [UnityTest] public IEnumerator ReturningFromBackgroundAcceptsANewFingerAndClearsQueuedActions()
        {
            game.StartMatch(PlayMode.Practice,9,1);Set(game,"Phase",MatchPhase.Playing);PreviewTouch(true);Refresh();yield return null;
            var stick=Object.FindFirstObjectByType<TouchStick>();
            var events=UnityEngine.EventSystems.EventSystem.current;
            var center=RectTransformUtility.WorldToScreenPoint(null,stick.transform.position);
            stick.OnPointerDown(new UnityEngine.EventSystems.PointerEventData(events){pointerId=11,position=center+Vector2.right*35});
            Assert.Greater(stick.Value.sqrMagnitude,0);
            game.Player.SetCommand(new RunnerCommand{Move=Vector2.one,Jump=true,Dash=true});
            // Backgrounding can cancel a touch without delivering PointerUp.
            game.SendMessage("OnApplicationPause",true);game.SendMessage("OnApplicationPause",false);
            Assert.AreEqual(Vector2.zero,stick.Value);
            var command=game.Player.TakeCommand();Assert.AreEqual(Vector2.zero,command.Move);Assert.IsFalse(command.Jump);Assert.IsFalse(command.Dash);
            stick.OnPointerDown(new UnityEngine.EventSystems.PointerEventData(events){pointerId=22,position=center+Vector2.left*35});
            Assert.Less(stick.Value.x,0,"A new finger must be accepted after resume without the original PointerUp.");
        }
        [UnityTest] public IEnumerator OrbitalArenaStaysInFrameWhenTheSpectatedRunnerJumpsAtTheEdge()
        {
            game.StartMatch(PlayMode.Practice,3,7);
            var update=typeof(MatchDirector).GetMethod("LateUpdate",Private);
            update.Invoke(game,null);var position=game.Camera.transform.position;
            game.CameraTarget.Teleport(new Vector3(7,6,7));update.Invoke(game,null);
            Assert.Less(Vector3.Distance(position,game.Camera.transform.position),.01f,"Arena framing must not ride the runner's jump.");
            foreach(var point in new[]{new Vector3(-9,0,0),new Vector3(9,0,0),new Vector3(0,0,-9),new Vector3(0,0,9)})
            {
                var screen=game.Camera.WorldToViewportPoint(point);
                Assert.Greater(screen.z,0);Assert.That(screen.x,Is.InRange(.02f,.98f));Assert.That(screen.y,Is.InRange(.02f,.98f));
            }
            yield return null;
        }
    }
}

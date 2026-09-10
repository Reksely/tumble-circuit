using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TumbleCircuit.Tests
{
    public sealed class LobbyFlowTests
    {
        static Button FindButton(string name)=>Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(b=>b.name==name);
        [UnityTest] public IEnumerator LobbyCentersTheCharacterAndRoutesPracticeThroughTheModeHub()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Lobby Test Game").AddComponent<MatchDirector>();
            yield return null;game.GoHome();yield return null;
            var center=game.Camera.WorldToViewportPoint(new Vector3(2.3f,1.5f,0));
            Assert.AreEqual(.5f,center.x,.01f);
            foreach(string name in new[]{"Profile","Shop","Skins","Friends","Missions","Party","Featured event","Progress","PLAY"})Assert.IsNotNull(FindButton(name));
            Assert.IsFalse(Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(t=>t.text.Contains("TINY FEET.")));
            var mode=Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(b=>b.name.StartsWith("CLASSIC · ONLINE"));
            mode.onClick.Invoke();yield return null;
            FindButton("TEAMS").onClick.Invoke();yield return null;
            Assert.AreEqual(MatchPhase.Home,game.Phase,"Selecting online Teams must not start a local practice match.");
            Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.name.StartsWith("TEAMS · ONLINE")).onClick.Invoke();yield return null;
            FindButton("PRACTICE").onClick.Invoke();yield return null;
            FindButton("PRACTICE →").onClick.Invoke();yield return null;
            Assert.AreEqual(MatchPhase.Countdown,game.Phase);Assert.IsNotNull(game.Player);
            game.GoHome();yield return null;
            FindButton("SETTINGS").onClick.Invoke();yield return null;
            FindButton("HOW TO PLAY").onClick.Invoke();yield return null;
            Assert.IsTrue(Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(t=>t.text=="JUMP + DIVE"));
            game.GoHome();yield return null;
        }

        // The Play screen asks for the lineup whenever it has none, and a failed fetch redraws the
        // Play screen. Without a backoff those two call each other forever — and synchronously,
        // whenever the fetch fails before ever awaiting — so the screen must respect the interval
        // the refresh claims and only retry once it has elapsed.
        [UnityTest] public IEnumerator AnUnreachableLineupRetriesOnItsBackoffInsteadOfRebuildingThePlayScreen()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Lineup Backoff Test").AddComponent<MatchDirector>();
            yield return null;game.GoHome();yield return null;
            var hud=game.Hud;var type=typeof(GameHud);
            const System.Reflection.BindingFlags Private=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
            var window=type.GetField("nextRotationRefresh",Private);
            var modeHub=type.GetMethod("ModeHub",Private);
            var rotation=type.GetField("rotation",Private);
            Assert.IsNotNull(window);Assert.IsNotNull(modeHub);Assert.IsNotNull(rotation);
            rotation.SetValue(hud,null);

            // A refresh that is not yet due must be left alone, however often the screen is drawn.
            float held=Time.unscaledTime+900;
            window.SetValue(hud,held);
            for(int i=0;i<3;i++){modeHub.Invoke(hud,null);yield return null;}
            Assert.AreEqual(held,(float)window.GetValue(hud),.001f,
                "Drawing the Play screen must not restart a refresh that is still backed off.");

            // Once the window has passed the screen is allowed to ask again, and claims a new one.
            window.SetValue(hud,Time.unscaledTime-1);
            modeHub.Invoke(hud,null);yield return null;
            Assert.Greater((float)window.GetValue(hud),Time.unscaledTime,
                "An elapsed backoff must let the lineup be requested again and claim a fresh window.");
            game.GoHome();yield return null;
        }
    }
}

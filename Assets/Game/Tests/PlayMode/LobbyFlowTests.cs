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
            foreach(string name in new[]{"Profile","Shop","Customize","Friends","Missions","Party","Featured event","Progress","PLAY"})Assert.IsNotNull(FindButton(name));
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
            Assert.IsTrue(Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(t=>t.text=="02 / JUMP + DIVE"));
            game.GoHome();yield return null;
        }
    }
}

using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace TumbleCircuit.Tests
{
    public sealed class FriendsUiTests
    {
        [UnityTest] public IEnumerator LargeFriendListsStayPagedAndRefreshingSearchPreservesTyping()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Friends UI game").AddComponent<MatchDirector>();
            yield return null;game.GoHome();yield return null;
            var hud=game.Hud;while(hud.IsLobbyLoading)yield return null;
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;var type=typeof(GameHud);
            var serviceField=type.GetField("service",flags);var busyField=type.GetField("serviceBusy",flags);var socialField=type.GetField("socialSnapshot",flags);
            var previous=serviceField.GetValue(hud);var previousSocial=socialField.GetValue(hud);
            using(var client=new GameServiceClient("https://friends-ui.invalid",new DeviceCredentials())) {
                serviceField.SetValue(hud,client);busyField.SetValue(hud,true);
                try {
                    var snapshot=new SocialSnapshot{friend_code="123456789ABC",limit=500,friends=Enumerable.Range(0,500).Select(i=>new SocialPlayer{id=i.ToString(),name="Friend "+i.ToString("D3"),presence="offline",equipment=new EquippedSlots{body="body_cloud"}}).ToArray()};
                    socialField.SetValue(hud,snapshot);type.GetMethod("FriendsScreen",flags).Invoke(hud,null);yield return null;
                    Assert.AreEqual(6,Object.FindObjectsByType<RawImage>(FindObjectsSortMode.None).Count(i=>i.name=="Courier portrait"));
                    type.GetField("friendsPage",flags).SetValue(hud,82);
                    Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.name=="Next friends page").onClick.Invoke();yield return null;
                    Assert.AreEqual(2,Object.FindObjectsByType<RawImage>(FindObjectsSortMode.None).Count(i=>i.name=="Courier portrait"));
                    Assert.IsTrue(Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(t=>t.text=="Friend 499"));
                    snapshot.friends=snapshot.friends.Take(1).ToArray();type.GetMethod("DrawFriendsContent",flags).Invoke(hud,null);yield return null;
                    Assert.AreEqual(0,type.GetField("friendsPage",flags).GetValue(hud));
                    Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.name=="Friends tab Add").onClick.Invoke();yield return null;
                    var entry=Object.FindObjectsByType<InputField>(FindObjectsSortMode.None).Single();entry.text="Petal Pal";
                    type.GetMethod("DrawFriendsContent",flags).Invoke(hud,null);yield return null;
                    Assert.IsTrue(entry);Assert.AreEqual("Petal Pal",entry.text);
                    Assert.DoesNotThrow(()=>entry.onEndEdit.Invoke(entry.text),"Leaving search must use the configured Input System, not legacy Input.");
                }finally{serviceField.SetValue(hud,previous);socialField.SetValue(hud,previousSocial);busyField.SetValue(hud,false);game.GoHome();}
            }
            yield return null;
        }
    }
}

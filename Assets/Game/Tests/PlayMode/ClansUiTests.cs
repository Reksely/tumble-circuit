using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
namespace TumbleCircuit.Tests
{
    public sealed class ClansUiTests
    {
        [UnityTest] public IEnumerator FullClanRosterPagesAndShowsSharedPlayAction()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Clan UI test").AddComponent<MatchDirector>();
            yield return null;game.GoHome();var hud=game.Hud;while(hud.IsLobbyLoading)yield return null;
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;var type=typeof(GameHud);
            var serviceField=type.GetField("service",flags);var previous=serviceField.GetValue(hud);
            using(var client=new GameServiceClient("https://clans-ui.invalid",new DeviceCredentials())) {
                serviceField.SetValue(hud,client);type.GetField("serviceBusy",flags).SetValue(hud,true);
                type.GetField("clan",flags).SetValue(hud,new ClanInfo{id="clan",code="CLOUD123",name="Cloud Friends",leader_id="member0",limit=30,emblem=2,
                    members=Enumerable.Range(0,30).Select(i=>new ClanMember{id="member"+i,name="Courier "+i,xp=i*250,online=i%2==0,equipment=new EquippedSlots{body=i%2==0?"body_cloud":"body_mallow"}}).ToArray()});
                try {
                    type.GetField("clanPage",flags).SetValue(hud,0);type.GetMethod("ClansScreen",flags).Invoke(hud,null);yield return null;
                    Assert.AreEqual(5,Object.FindObjectsByType<LobbyPanel>(FindObjectsSortMode.None).Count(p=>p.name.StartsWith("Clan member ")));
                    Assert.IsTrue(Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b=>b.name=="CREATE CLAN PARTY"));
                    type.GetField("clanPage",flags).SetValue(hud,5);type.GetMethod("ClansScreen",flags).Invoke(hud,null);yield return null;
                    Assert.IsTrue(Object.FindObjectsByType<LobbyPanel>(FindObjectsSortMode.None).Any(p=>p.name=="Clan member member29"));
                    Assert.IsTrue(Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(t=>t.text=="6 / 6"));
                } finally {type.GetField("clan",flags).SetValue(hud,null);serviceField.SetValue(hud,previous);type.GetField("serviceBusy",flags).SetValue(hud,false);game.GoHome();}
            }
        }
    }
}

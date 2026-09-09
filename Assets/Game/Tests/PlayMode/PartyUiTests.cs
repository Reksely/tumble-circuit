using System.Collections;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TumbleCircuit.Tests
{
    public sealed class PartyUiTests
    {
        static Button Button(string name)=>Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.name==name);
        [UnityTest] public IEnumerator DelayedMatchTicketCannotJoinAfterNavigationOrAnotherAction()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Join navigation test").AddComponent<MatchDirector>();
            yield return null;game.GoHome();
            var hud=game.Hud;while(hud.IsLobbyLoading)yield return null;
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;var type=typeof(GameHud);
            var serviceField=type.GetField("service",flags);var busyField=type.GetField("serviceBusy",flags);
            var pageField=type.GetField("servicePage",flags);var previous=serviceField.GetValue(hud);
            using(var client=new GameServiceClient("https://party-ui.invalid",new DeviceCredentials())) {
                var room=new PartySnapshot{id="join-room",code="TEST88",host_id="host",state="playing",visibility="private",mode="knockout",max_players=8,playlist=new[]{0},members=new PartyMember[0],match=new MatchSummary{id="late-ticket"}};
                typeof(GameServiceClient).GetProperty("Party").SetValue(client,room);
                serviceField.SetValue(hud,client);busyField.SetValue(hud,true);
                try {
                    for(int scenario=0;scenario<3;scenario++) {
                        pageField.SetValue(hud,System.Enum.Parse(pageField.FieldType,"Party"));
                        var ticket=new TaskCompletionSource<MatchConnection>();
                        var join=(Task)type.GetMethod("JoinWhenReady",flags).Invoke(hud,new object[]{ticket.Task,"late-ticket",type.GetField("navigationVersion",flags).GetValue(hud),type.GetField("serviceActionVersion",flags).GetValue(hud)});
                        TaskCompletionSource<bool> otherAction=null;
                        if(scenario==0) {
                            game.GoHome();
                            // Returning to the same kind of page must not revive its old request.
                            pageField.SetValue(hud,System.Enum.Parse(pageField.FieldType,"Party"));
                        } else if(scenario==1) {
                            busyField.SetValue(hud,false);otherAction=new TaskCompletionSource<bool>();
                            type.GetMethod("ServiceAction",flags).Invoke(hud,new object[]{(System.Func<Task>)(()=>otherAction.Task),(System.Action)(()=>{}),false});
                        } else {
                            // A poll can refresh the roster while a valid ticket is pending.
                            // Suppress a second automatic HTTP request in this fixture.
                            type.GetField("joiningRace",flags).SetValue(hud,true);
                            try {type.GetMethod("PartyScreen",flags).Invoke(hud,null);}
                            finally {type.GetField("joiningRace",flags).SetValue(hud,false);}
                        }
                        // Deliberately invalid connection: consuming it would fault the task.
                        ticket.SetResult(new MatchConnection{id="late-ticket"});
                        while(!join.IsCompleted)yield return null;
                        if(scenario<2)Assert.IsFalse(join.IsFaulted,"A stale ticket was passed into Connect.");
                        else {
                            Assert.IsTrue(join.IsFaulted,"A same-page refresh discarded the pending ticket.");
                            Assert.AreEqual("MATCH_CONNECTION_INVALID",(join.Exception.InnerException as ServiceException)?.Code,"The live ticket should reach connection validation after a roster refresh.");
                        }
                        Assert.IsFalse(game.NetworkRace.IsActive);
                        if(otherAction!=null){otherAction.SetResult(true);yield return null;}
                    }
                } finally {serviceField.SetValue(hud,previous);busyField.SetValue(hud,false);game.GoHome();}
            }
        }
        [UnityTest] public IEnumerator NinthCourseIsReachableAndStartsTwoTeamsOfFour()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Course browser test").AddComponent<MatchDirector>();
            yield return null;game.GoHome();game.Hud.CourseSelect();yield return null;
            Button("›").onClick.Invoke();yield return null;Button("Local course 8").onClick.Invoke();yield return null;
            Assert.IsFalse(Button("PRACTICE →").interactable);Assert.IsFalse(Button("GRAND PRIX →").interactable);
            Assert.IsFalse(Button("BOTS: 7").interactable);Assert.IsFalse(Button("ROUNDS: 1").interactable);
            Assert.IsNotNull(Object.FindObjectsByType<RawImage>(FindObjectsSortMode.None).Single(i=>i.name=="Course picture 8").texture);
            Button("TEAM PRACTICE →").onClick.Invoke();yield return null;
            Assert.IsTrue(game.IsBattle);Assert.AreEqual(8,game.Runners.Count);Assert.AreEqual(4,game.Runners.Count(r=>game.TeamOf(r.Id)==0));
            foreach(var r in game.Runners)Assert.Less(Mathf.Abs(r.transform.position.x-BloomBattle.Origin(game.TeamOf(r.Id)).x),8);
            game.GoHome();yield return null;
        }
        [UnityTest] public IEnumerator RosterPagesExposeAll32MembersAndClampAfterDepartures()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Roster UI game").AddComponent<MatchDirector>();
            yield return null;game.GoHome();yield return null;
            var hud=game.Hud;
            while(hud.IsLobbyLoading)yield return null;
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var serviceField=typeof(GameHud).GetField("service",flags);var busyField=typeof(GameHud).GetField("serviceBusy",flags);
            var previous=serviceField.GetValue(hud);
            using(var client=new GameServiceClient("https://party-ui.invalid",new DeviceCredentials())) {
                var room=new PartySnapshot{code="TEST32",visibility="private",host_id="0",state="waiting",mode="teams",max_players=32,playlist=new[]{0,4},members=Enumerable.Range(0,32).Select(i=>new PartyMember{id=i.ToString(),name="Courier "+i,team_id=i%2,equipment=new EquippedSlots{body=i%2==0?"body_cloud":"body_mallow"}}).ToArray()};
                typeof(GameServiceClient).GetProperty("Party").SetValue(client,room);
                serviceField.SetValue(hud,client);busyField.SetValue(hud,true);
                try {
                    typeof(GameHud).GetMethod("PartyScreen",flags).Invoke(hud,null);yield return null;
                    for(int page=0;page<4;page++) {
                        var portraits=Object.FindObjectsByType<RawImage>(FindObjectsSortMode.None).Where(i=>i.name=="Courier portrait").ToArray();Assert.AreEqual(8,portraits.Length);
                        foreach(int id in Enumerable.Range(page*8,8))Assert.IsTrue(Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(t=>t.text=="Courier "+id));
                        Assert.AreEqual(page>0,Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.name=="‹"&&b.GetComponent<RectTransform>().anchoredPosition.y < -600).interactable);
                        Assert.AreEqual(page<3,Button("›").interactable);
                        if(page<3){Button("›").onClick.Invoke();yield return null;}
                    }
                    room.members=room.members.Take(1).ToArray();typeof(GameHud).GetMethod("PartyScreen",flags).Invoke(hud,null);yield return null;
                    Assert.AreEqual(1,Object.FindObjectsByType<RawImage>(FindObjectsSortMode.None).Count(i=>i.name=="Courier portrait"));
                    Assert.IsFalse(Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b=>b.name=="›"));
                    room.visibility="public";room.host_id=client.PlayerId;room.max_players=16;room.team_count=4;
                    typeof(GameHud).GetMethod("PartyScreen",flags).Invoke(hud,null);yield return null;
                    Assert.IsFalse(Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b=>b.name.StartsWith("Change team ")||b.name=="READY UP"||b.name=="START RACE"||b.name=="EDIT RULES & MAPS"));
                    Assert.IsNotNull(Button("CANCEL"));
                    Assert.IsTrue(Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(t=>t.text=="SEARCHING…"));
                }finally{serviceField.SetValue(hud,previous);busyField.SetValue(hud,false);game.GoHome();}
            }
            yield return null;
        }
        [UnityTest] public IEnumerator RoutePickerSelectsNamedMapsAndEnforcesModeRoundLimits()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Party UI game").AddComponent<MatchDirector>();
            yield return null;game.GoHome();yield return null;
            var hud=game.Hud;var draft=new PartyOptions{playlist=new[]{0,3},maxPlayers=2};
            typeof(GameHud).GetField("draft",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(hud,draft);
            typeof(GameHud).GetMethod("RouteDraftScreen",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(hud,null);
            yield return null;
            Button("Round 2").onClick.Invoke();yield return null;
            Assert.AreEqual(6,Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Count(b=>b.name.StartsWith("Choose map ")));
            Assert.IsFalse(Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b=>b.name=="Choose map 8"),"Battle requires team mode.");
            Button("Choose map 5").onClick.Invoke();yield return null;
            CollectionAssert.AreEquivalent(new[]{3,5},draft.mapPools[1].maps);
            Button("Choose map 3").onClick.Invoke();yield return null;
            CollectionAssert.AreEqual(new[]{0,5},draft.playlist);
            Button("DONE").onClick.Invoke();yield return null;
            Button("TEAMS").onClick.Invoke();yield return null;
            Assert.GreaterOrEqual(draft.maxPlayers,4);
            Button("Round 1").onClick.Invoke();yield return null;
            Assert.IsFalse(Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b=>b.name=="Choose map 3"),"Orbital Sweep is not a team map.");
            Button("›").onClick.Invoke();yield return null;
            Button("Choose map 8").onClick.Invoke();yield return null;
            Button("DONE").onClick.Invoke();yield return null;
            Assert.AreEqual(8,draft.maxPlayers);Assert.AreEqual(2,draft.teamCount);
            Assert.IsFalse(Button("PLAYERS / 8").interactable);Assert.IsFalse(Button("TEAMS / 2").interactable);
            Button("ENDLESS").onClick.Invoke();yield return null;
            CollectionAssert.AreEqual(new[]{4},draft.playlist);
            Assert.IsFalse(Button("Round 1").interactable);Assert.IsFalse(Button("+ ROUND").interactable);Assert.IsFalse(Button("− ROUND").interactable);
            Button("GRAND PRIX").onClick.Invoke();yield return null;
            Assert.IsFalse(Button("− ROUND").interactable);
            for(int i=1;i<10;i++){Button("+ ROUND").onClick.Invoke();yield return null;}
            Assert.AreEqual(10,draft.playlist.Length);Assert.IsFalse(Button("+ ROUND").interactable);
            Button("− ROUND").onClick.Invoke();yield return null;Assert.AreEqual(9,draft.playlist.Length);
            game.GoHome();yield return null;
        }
    }
}

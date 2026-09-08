using System;
using System.Linq;
using System.Threading.Tasks;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace TumbleCircuit
{
    public sealed partial class GameHud
    {
        enum FriendsTab { Friends, Requests, Invitations, Add, Blocked }
        FriendsTab friendsTab;
        SocialSnapshot socialSnapshot;
        SocialPlayer[] friendSearch=Array.Empty<SocialPlayer>();
        RectTransform friendsList;
        Text friendsBadge,friendsPageLabel;
        Text[] friendsTabLabels;
        InputField friendsSearchInput;
        int friendsPage;
        bool friendsBackToParty,socialPolling,searchedFriends;
        float nextSocialPoll,nextPresence;
        string friendsQuery="";

        void OpenFriends()
        {
            friendsBackToParty=servicePage==ServicePage.Party;
            ServiceAction(async()=>{await service.CurrentParty();await service.SocialPresence();socialSnapshot=await service.Social();},()=>{friendsTab=FriendsTab.Friends;friendsPage=0;FriendsScreen();});
        }
        void FriendsScreen()
        {
            PartyHeader("FRIENDS",()=>{if(friendsBackToParty&&service.Party!=null)PartyScreen();else Home();});servicePage=ServicePage.Friends;
            var identity=LobbyPlate(page,40,133,1520,85,lobbyPurple,"Your friend code");
            LobbyText(identity,"YOUR FRIEND CODE",22,9,355,27,18,TextAnchor.MiddleLeft,tint:mint);
            LobbyText(identity,socialSnapshot?.friend_code??"…",20,33,420,42,31,TextAnchor.MiddleLeft);
            LobbyText(identity,"Share your code to find each other.",478,20,590,48,23,TextAnchor.MiddleLeft);
            LobbyButton(identity,"COPY CODE",1130,15,364,55,lobbyBlue,()=>{GUIUtility.systemCopyBuffer=socialSnapshot.friend_code;Toast("Friend code copied.");},24);
            friendsTabLabels=new Text[5];
            for(int i=0;i<5;i++) {
                var tab=(FriendsTab)i;
                var button=LobbyButton(page,"",40,249+i*99,278,83,friendsTab==tab?lobbyYellow:lobbyBlue,()=>{friendsTab=tab;friendsPage=0;FriendsScreen();});button.name="Friends tab "+tab;
                friendsTabLabels[i]=LobbyText(button.transform,"",14,0,250,83,23);
            }
            if(friendsTab==FriendsTab.Add) {
                friendsSearchInput=ServiceInput(page,friendsQuery,"NAME OR FRIEND CODE",355,250,868,20);
                LobbyButton(page,"SEARCH",1243,250,317,65,lobbyYellow,SearchForFriends,25);
                friendsSearchInput.onEndEdit.AddListener(_=>{if(Keyboard.current?.enterKey.wasPressedThisFrame==true||Keyboard.current?.numpadEnterKey.wasPressedThisFrame==true)SearchForFriends();});
            }
            friendsList=Rect(page,355,friendsTab==FriendsTab.Add?333:249,1205,friendsTab==FriendsTab.Add?440:530,"Friends list");
            LobbyButton(page,"‹",355,798,85,61,lobbyBlue,()=>{friendsPage=Mathf.Max(0,friendsPage-1);DrawFriendsContent();},31).name="Previous friends page";
            friendsPageLabel=LobbyText(page,"",455,805,540,46,22,TextAnchor.MiddleLeft);
            LobbyButton(page,"›",1015,798,85,61,lobbyBlue,()=>{friendsPage++;DrawFriendsContent();},31).name="Next friends page";
            LobbyButton(page,"REFRESH",1130,798,430,61,lobbyBlue,()=>SocialAction(()=>Task.CompletedTask,"Friends refreshed."),25);
            LobbyButton(page,service.Party!=null?"OPEN PARTY":"CREATE PARTY",40,798,278,61,lobbyPurple,()=>ServiceAction(async()=>{await service.CurrentParty();},()=>{if(service.Party!=null)PartyScreen();else ClubScreen();}),23);
            DrawFriendsContent();
        }
        void SearchForFriends()
        {
            string query=friendsSearchInput.text.Trim();if(query.Length<3){Toast("Enter at least 3 characters.");return;}
            ServiceAction(async()=>{var result=await service.SearchFriends(query);friendSearch=result.players??Array.Empty<SocialPlayer>();friendsQuery=query;searchedFriends=true;},()=>{friendsPage=0;DrawFriendsContent();},false);
        }
        void SocialAction(Func<Task> action,string message)
        {
            ServiceAction(async()=>{await action();socialSnapshot=await service.Social();},()=>{DrawFriendsContent();Toast(message);},false);
        }
        string Relationship(SocialPlayer p)
        {
            if(socialSnapshot?.friends?.Any(x=>x.id==p.id)==true)return "friend";
            if(socialSnapshot?.incoming?.Any(x=>x.id==p.id)==true)return "incoming";
            if(socialSnapshot?.outgoing?.Any(x=>x.id==p.id)==true)return "outgoing";
            if(socialSnapshot?.blocked?.Any(x=>x.id==p.id)==true)return "blocked";
            return "none";
        }
        void DrawFriendsContent()
        {
            if(servicePage!=ServicePage.Friends||!friendsList)return;
            foreach(Transform child in friendsList) {child.gameObject.SetActive(false);Destroy(child.gameObject);}
            var s=socialSnapshot;var friends=s?.friends??Array.Empty<SocialPlayer>();
            string[] labels={"FRIENDS  "+friends.Length+" / 500","REQUESTS  "+((s?.incoming?.Length??0)+(s?.outgoing?.Length??0)),"INVITES  "+(s?.invites?.Length??0),"ADD FRIENDS","BLOCKED  "+(s?.blocked?.Length??0)};
            for(int i=0;i<5;i++)if(friendsTabLabels[i])friendsTabLabels[i].text=labels[i];
            if(friendsTab==FriendsTab.Invitations) {
                var invites=s?.invites??Array.Empty<PartyInvitation>();SetFriendsPage(invites.Length,6);
                for(int i=0;i<6&&friendsPage*6+i<invites.Length;i++)DrawInvitation(invites[friendsPage*6+i],i*88);
                if(invites.Length==0)FriendsEmpty("NO PARTY INVITES","Invitations from your friends will appear here.\nThey last five minutes, so join while the party is open.");
                return;
            }
            SocialPlayer[] entries=friendsTab==FriendsTab.Friends?friends.OrderBy(p=>p.presence=="offline").ThenBy(p=>p.name).ToArray():
                friendsTab==FriendsTab.Requests?(s?.incoming??Array.Empty<SocialPlayer>()).Concat(s?.outgoing??Array.Empty<SocialPlayer>()).ToArray():
                friendsTab==FriendsTab.Blocked?s?.blocked??Array.Empty<SocialPlayer>():friendSearch.Where(p=>Relationship(p)!="blocked").ToArray();
            int perPage=friendsTab==FriendsTab.Add?5:6;SetFriendsPage(entries.Length,perPage);
            for(int i=0;i<perPage&&friendsPage*perPage+i<entries.Length;i++)DrawSocialPlayer(entries[friendsPage*perPage+i],i*88);
            if(entries.Length==0) {
                string title=friendsTab==FriendsTab.Friends?"YOUR NEXT CREW STARTS HERE":friendsTab==FriendsTab.Requests?"NO PENDING REQUESTS":friendsTab==FriendsTab.Blocked?"NO BLOCKED PLAYERS":searchedFriends?"NO PLAYERS FOUND":"FIND YOUR FRIENDS";
                string detail=friendsTab==FriendsTab.Friends?"Choose Add Friends to search by name or friend code.\nAccept a request to add each other to your lists.":friendsTab==FriendsTab.Add?"Use an exact friend code for the best match.\nName searches show up to 20 players.":friendsTab==FriendsTab.Blocked?"Blocked players cannot send you friend requests or party invites.":"Incoming requests and requests you've sent appear here.";
                FriendsEmpty(title,detail);
            }
        }
        void SetFriendsPage(int count,int perPage)
        {
            int total=Mathf.Max(1,Mathf.CeilToInt(count/(float)perPage));friendsPage=Mathf.Clamp(friendsPage,0,total-1);
            if(friendsPageLabel)friendsPageLabel.text="PAGE "+(friendsPage+1)+" / "+total+"    ·    "+count+" TOTAL";
        }
        void FriendsEmpty(string title,string detail)
        {
            LobbyIcon(friendsList,2,500,55,150);
            LobbyText(friendsList,title,25,225,1150,54,32);
            LobbyText(friendsList,detail,45,296,1110,110,22);
        }
        void DrawSocialPlayer(SocialPlayer p,float y)
        {
            string relation=Relationship(p);
            var tile=LobbyPlate(friendsList,0,y,1205,78,lobbyBlue,"Social player "+p.id);
            if(relation!="blocked")PartyPortrait(tile,p.equipment,5,-1,80);
            var name=LobbyText(tile,p.name,99,5,570,35,25,TextAnchor.MiddleLeft);name.resizeTextForBestFit=true;name.resizeTextMinSize=17;name.resizeTextMaxSize=25;
            string status=relation=="incoming"?"WANTS TO BE YOUR FRIEND":relation=="outgoing"?"REQUEST SENT":relation=="blocked"?"BLOCKED":
                relation=="friend"?(p.presence=="in_match"?"IN A MATCH":p.presence=="in_party"?"IN A PARTY":p.presence=="online"?"ONLINE":"OFFLINE"):"LEVEL "+(1+p.xp/250)+"  ·  "+p.wins+" WINS";
            LobbyText(tile,status,101,43,570,26,17,TextAnchor.MiddleLeft,tint:relation=="friend"&&p.presence!="offline"?mint:Color.white);
            if(relation=="friend") {
                var invite=LobbyButton(tile,"INVITE",700,12,305,52,lobbyYellow,()=>SocialAction(()=>service.InviteFriend(p.id),"Party invitation sent."),23);
                invite.interactable=service.Party?.visibility=="private"&&service.Party.state=="waiting";
            }else if(relation=="incoming")LobbyButton(tile,"ACCEPT",700,12,305,52,lobbyYellow,()=>SocialAction(()=>service.AcceptFriend(p.id),p.name+" is now your friend."),23);
            else if(relation=="outgoing")LobbyButton(tile,"CANCEL",700,12,305,52,lobbyPurple,()=>SocialAction(()=>service.RemoveFriend(p.id),"Request cancelled."),23);
            else if(relation=="blocked")LobbyButton(tile,"UNBLOCK",700,12,475,52,lobbyYellow,()=>SocialAction(()=>service.UnblockPlayer(p.id),"Player unblocked."),23);
            else LobbyButton(tile,"ADD FRIEND",700,12,305,52,lobbyYellow,()=>SocialAction(()=>service.RequestFriend(p.id),"Friend request sent."),23);
            if(relation!="blocked")LobbyButton(tile,"MORE",1023,12,153,52,lobbyPurple,()=>FriendOptions(p),20);
        }
        void FriendOptions(SocialPlayer p)
        {
            PartyHeader(p.name,FriendsScreen); // A separate view prevents background polling from replacing a confirmation.
            PartyPortrait(page,p.equipment,660,145,280);
            LobbyText(page,p.name,200,447,1200,55,38);
            string relation=Relationship(p);
            LobbyText(page,"Blocking removes your friendship and prevents new requests and invitations.\nUnblocking does not automatically add the player back.",200,523,1200,90,24);
            if(relation=="friend"||relation=="incoming"||relation=="outgoing")LobbyButton(page,relation=="friend"?"REMOVE FRIEND":relation=="incoming"?"DECLINE REQUEST":"CANCEL REQUEST",280,663,500,72,lobbyBlue,
                ()=>ServiceAction(async()=>{await service.RemoveFriend(p.id);socialSnapshot=await service.Social();},FriendsScreen,false),26);
            LobbyButton(page,"BLOCK PLAYER",820,663,500,72,lobbyPurple,()=>ServiceAction(async()=>{await service.BlockPlayer(p.id);friendSearchRemove(p.id);socialSnapshot=await service.Social();},FriendsScreen,false),26);
        }
        void friendSearchRemove(string id) {friendSearch=friendSearch.Where(p=>p.id!=id).ToArray();}
        void DrawInvitation(PartyInvitation invite,float y)
        {
            var tile=LobbyPlate(friendsList,0,y,1205,78,lobbyBlue,"Party invitation "+invite.id);
            LobbyIcon(tile,3,11,3,70);
            LobbyText(tile,invite.sender_name,101,4,565,35,25,TextAnchor.MiddleLeft);
            LobbyText(tile,PartyModeName(invite.mode)+"  ·  "+invite.players+" / "+invite.max_players+" PLAYERS",102,43,563,26,17,TextAnchor.MiddleLeft,tint:mint);
            LobbyButton(tile,"JOIN PARTY",700,12,305,52,lobbyYellow,()=>{
                if(service.Party!=null){Toast("Leave your current party before accepting this invite.",5);return;}
                ServiceAction(async()=>{await service.AcceptInvitation(invite.id);socialSnapshot=await service.Social();},PartyScreen,false);
            },23);
            LobbyButton(tile,"DECLINE",1023,12,153,52,lobbyPurple,()=>SocialAction(()=>service.DeclineInvitation(invite.id),"Invitation declined."),19);
        }
        async void TickSocial()
        {
            if(service?.Profile==null||serviceBusy||socialPolling||Time.unscaledTime<nextSocialPoll)return;
            int actionVersion=serviceActionVersion;socialPolling=true;nextSocialPoll=Time.unscaledTime+10;
            try {
                if(Time.unscaledTime>=nextPresence){await service.SocialPresence();nextPresence=Time.unscaledTime+20;}
                var next=await service.Social();if(destroyed||serviceBusy||actionVersion!=serviceActionVersion)return;
                bool changed=JsonUtility.ToJson(socialSnapshot)!=JsonUtility.ToJson(next);socialSnapshot=next;
                if(friendsBadge){friendsBadge.text=next.Notifications>0?next.Notifications.ToString():"";friendsBadge.gameObject.SetActive(next.Notifications>0);}
                if(changed&&servicePage==ServicePage.Friends)DrawFriendsContent();
            }catch(OperationCanceledException){}
            catch(Exception){nextSocialPoll=Time.unscaledTime+20;}
            finally{socialPolling=false;}
        }
    }
}

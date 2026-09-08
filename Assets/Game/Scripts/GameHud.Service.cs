using System;
using System.Linq;
using System.Threading.Tasks;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.UI;

namespace TumbleCircuit
{
    public sealed partial class GameHud
    {
        enum ServicePage { None, Club, Party, Garage, Events, Playlist, Lobby, Friends }
        ServicePage servicePage;
        GameServiceClient service;
        CatalogResponse serviceCatalog;
        EventsResponse serviceEvents;
        bool serviceBusy, polling, destroyed, joiningRace;
        int navigationVersion, rosterPage, serviceActionVersion;
        float nextPoll, nextHeartbeat;
        Text connectionLabel;
        string connectionStatus = "CONNECTED";
        PartyOptions draft;
        DateTime eventServerTime;
        double eventsReceivedAt, nextEventBoundary=double.PositiveInfinity;
        public GameServiceClient OnlineService => service;

        async Task ConnectService()
        {
            if (service == null) service=new GameServiceClient(GameServiceClient.ConfiguredEndpoint(),new DeviceCredentials(),Environment.GetEnvironmentVariable("TC_CLIENT_PROFILE") ?? "default");
            await service.Connect(game.Profile.playerName);
            game.RefreshPaint();
        }
        async void ServiceAction(Func<Task> action, Action completed, bool connect=true)
        {
            if (serviceBusy) {Toast("Connecting…",2);return;}
            serviceBusy=true; serviceActionVersion++; int view=navigationVersion; Toast("Connecting…",20);
            try
            {
                if (connect) await ConnectService(); await action();
                if (!destroyed && view==navigationVersion) { connectionStatus="CONNECTED"; Toast("",.01f); completed(); }
            }
            catch (OperationCanceledException) { }
            catch (Exception error) {
                if (!destroyed && view==navigationVersion) {
                    if (service?.NeedsSessionRecovery==true) { connectionStatus="SESSION UNAVAILABLE"; SessionRecoveryScreen(); }
                    else {
                        if (error is ServiceException failure && (failure.Status==0 || failure.Status==401 || failure.Status>=500)) connectionStatus="CONNECTION UNAVAILABLE";
                        if(connectionLabel)connectionLabel.text=connectionStatus;
                        Toast(ServiceMessage(error),6);
                    }
                }
            }
            finally { serviceBusy=false; }
        }
        void SessionRecoveryScreen()
        {
            FullPage("SAVED SESSION UNAVAILABLE","Your saved guest session expired or could not be read.");
            Label(page,"You can start a new guest to reconnect. Your previous guest's progress\nwill not transfer. Account recovery is not available in this playtest.\nGoing back keeps the saved session on this device.",65,310,1420,200,28,cream);
            Button(page,"START NEW GUEST",960,650,560,75,orange,()=>ServiceAction(async()=> {
                await service.ResetInvalidSession(); await ConnectService(); await service.CurrentParty();
            },ClubScreen,false),24);
        }
        static string ServiceMessage(Exception error)
        {
            if (error is DllNotFoundException || error is EntryPointNotFoundException) return "Secure storage could not open on this device.";
            switch ((error as ServiceException)?.Code)
            {
                case "SERVICE_NOT_CONFIGURED": return "The online service isn't available in this build yet.";
                case "HTTPS_REQUIRED": return "This build requires a secure online service.";
                case "SECURE_STORAGE_ACCESS_DENIED": return "This build needs permission to access its saved sign-in in Keychain Access.";
                case "SECURE_STORAGE_UNAVAILABLE": return "Unlock your device to access your saved session.";
                case "SESSION_EXPIRED": case "SAVED_SESSION_INVALID": return "Your saved session is no longer available.";
                case "PARTY_NOT_FOUND": return "That party code isn't available. Check the code and try again.";
                case "TEAM_FULL": return "That team is full. The host can swap teammates.";
                case "ENDLESS_SETUP_INVALID": return "Endless uses one Parcel Panic round.";
                case "MORE_TEAMS_REQUIRED": return "Place couriers on at least two teams, or enable bot fill.";
                case "BATTLE_SETUP_INVALID": return "Bloom Battle needs Teams, two teams and eight player slots.";
                case "TEAM_SETUP_INVALID": return "Choose a race or Parcel Panic, and check your team count and slots.";
                case "PLAYER_NOT_FOUND": return "That player isn't available.";
                case "CANNOT_ADD_SELF": return "That's your own profile.";
                case "REQUEST_NOT_FOUND": return "That friend request is no longer available. Refresh your list.";
                case "FRIEND_REQUIRED": return "Add each other as friends before sending a party invite.";
                case "FRIEND_LIMIT": return "One of these friend lists has reached the 500-friend limit.";
                case "REQUEST_LIMIT": return "There are too many pending requests. Clear some before trying again.";
                case "BLOCK_LIMIT": return "Your blocked list has reached its limit.";
                case "INVITE_LIMIT": return "There are too many pending invitations. Try again shortly.";
                case "INVITE_NOT_FOUND": return "That invitation expired or is no longer available. Refresh your list.";
                case "PARTY_LOCKED": return "That party has already started or is no longer open.";
                case "PARTY_FULL": return "That party is full.";
                case "PARTY_CHANGED": return "The party changed. Open the settings again.";
                case "ALREADY_IN_PARTY": return "You're already in a party. Open it from the club.";
                case "PLAYERS_NOT_READY": return "Every courier needs to be ready first.";
                case "HOST_REQUIRED": return "Only the party host can do that.";
                case "INSUFFICIENT_BOLTS": return "You need more bolts for that cosmetic.";
                case "EVENT_INCOMPLETE": return "Complete the event goal to claim this reward.";
                case "EVENT_NOT_CLAIMABLE": return "That event reward isn't available.";
                case "MATCH_IN_PROGRESS": return "Wait for this match to finish before leaving the party.";
                case "RATE_LIMITED": return "A moment, courier. Try again shortly.";
                case "INVALID_INPUT": return "Check your entry and try again.";
                case "CONNECTION_FAILED": return "Couldn't reach the club. Check your connection and retry.";
                default: return "The club couldn't complete that request. Please try again.";
            }
        }
        void ServiceHeader(string title,string subtitle)
        {
            FullPage(title,subtitle);
            Box(page,1040,12,530,70,ink);
            Button(page,service.Profile.name+"  /  "+service.Profile.bolts+" BOLTS",1040,15,530,65,ink,NicknameScreen,23);
            connectionLabel=Label(page,connectionStatus,1070,790,460,35,16,mint,TextAnchor.MiddleRight);
        }
        InputField ServiceInput(Transform parent,string initial,string placeholder,float x,float y,float width,int maxLength)
        {
            var panel=Box(parent,x,y,width,65,cream); panel.GetComponent<Image>().raycastTarget=true;
            var input=panel.gameObject.AddComponent<InputField>();
            input.textComponent=Label(panel,"",16,0,width-32,65,26,ink,TextAnchor.MiddleLeft);
            input.placeholder=Label(panel,placeholder,16,0,width-32,65,23,new Color(.3f,.4f,.5f),TextAnchor.MiddleLeft);
            input.characterLimit=maxLength; input.text=initial; input.lineType=InputField.LineType.SingleLine;
            return input;
        }
        public void OpenClub() => ServiceAction(async () => { await service.CurrentParty(); }, ClubScreen);
        void NicknameScreen()=>NicknameScreen(ClubScreen);
        void NicknameScreen(Action destination)
        {
            ServiceHeader("YOUR COURIER NAME","Choose 2–20 letters, numbers, spaces, hyphens or underscores.");
            var entry=ServiceInput(page,service.Profile.name,"COURIER NAME",65,355,1000,20);
            Button(page,"SAVE NAME",1110,355,410,65,mint,()=>ServiceAction(async()=>{await service.Rename(entry.text);},destination));
        }
        static Color PaintColor(string id)
        {
            int index=Array.IndexOf(GameCatalog.PaintIds,id); return GameCatalog.Paints[Mathf.Max(0,index)];
        }
        bool wardrobeShop;
        void OpenOnlineGarage() {wardrobeShop=false;ServiceAction(async()=>{serviceCatalog=await service.Catalog();},OnlineGarageScreen);}
        void OpenShop() {wardrobeShop=true;ServiceAction(async()=>{serviceCatalog=await service.Catalog();},OnlineGarageScreen);}
        string wardrobeSlot="body",previewCosmetic;
        async Task LoadEvents()
        {
            serviceEvents=await service.Events();
            if (!DateTime.TryParse(serviceEvents.serverTime,null,System.Globalization.DateTimeStyles.RoundtripKind,out eventServerTime))
                throw new ServiceException("INVALID_SERVICE_RESPONSE",0);
            eventServerTime=eventServerTime.ToUniversalTime(); eventsReceivedAt=Time.realtimeSinceStartupAsDouble;
        }
        void OpenEvents() => ServiceAction(LoadEvents,EventsScreen);
        void EventsScreen()
        {
            ServiceHeader("THE EVENT BOARD","Fresh routes and delivery goals. Check the board for the next drop."); servicePage=ServicePage.Events;
            var events=serviceEvents?.events ?? Array.Empty<EventItem>();
            var now=eventServerTime.AddSeconds(Time.realtimeSinceStartupAsDouble-eventsReceivedAt);
            nextEventBoundary=double.PositiveInfinity;
            if(events.Length==0) {
                Label(page,"THE NEXT DROP IS ON ITS WAY",65,335,1400,80,43,cream);
                Label(page,"No events are scheduled right now. Check back for new delivery goals.",67,440,1300,70,26,mint);
            }
            for(int i=0;i<Math.Min(3,events.Length);i++) {
                var e=events[i]; float x=65+i*493; var tile=Box(page,x,298,468,405,new Color(.13f,.23f,.33f));
                DateTime.TryParse(e.starts_at,null,System.Globalization.DateTimeStyles.RoundtripKind,out var start);
                DateTime.TryParse(e.ends_at,null,System.Globalization.DateTimeStyles.RoundtripKind,out var end);
                foreach(var boundary in new[]{start,end}) if(boundary>now)
                    nextEventBoundary=Math.Min(nextEventBoundary,Time.realtimeSinceStartupAsDouble+(boundary-now).TotalSeconds);
                bool upcoming=start>now,claimed=!string.IsNullOrEmpty(e.claimed_at);
                Label(tile,upcoming?"UP NEXT":"FEATURED DELIVERY",25,22,420,34,17,mint);
                Label(tile,e.title,23,70,420,80,35,cream);
                Label(tile,e.description,25,162,416,93,22,cream);
                int rewardPaint=Array.IndexOf(GameCatalog.PaintIds,e.reward_cosmetic);
                string reward=e.reward_bolts+" BOLTS"+(rewardPaint>=0?" + "+GameCatalog.PaintNames[rewardPaint]:"");
                Label(tile,upcoming?"STARTS "+start.ToString("MMM d HH:mm")+" UTC":Math.Min(e.progress,e.target)+" / "+e.target+"  ·  "+reward,25,265,416,55,18,orange);
                var claim=Button(tile,claimed?"CLAIMED":upcoming?"COMING SOON":end<=now?"EVENT ENDED":"CLAIM REWARD",25,335,416,56,mint,()=>ServiceAction(async()=>{await service.Claim(e.id);await LoadEvents();},EventsScreen),21);
                claim.interactable=!claimed&&!upcoming&&e.progress>=e.target&&end>now;
            }
            Button(page,"BACK TO CLUB",1160,728,360,58,mint,ClubScreen,22);
            Footer("EVENT REWARDS  /  Progress comes from verified online match results. Private practice does not award event progress.");
        }
        async void TickServices()
        {
            TickSocial();
            if(servicePage==ServicePage.Lobby)RefreshLobbyData();
            if (!serviceBusy && servicePage==ServicePage.Events && Time.realtimeSinceStartupAsDouble>=nextEventBoundary) EventsScreen();
            if(service==null||service.Party==null||serviceBusy||polling||Time.unscaledTime<nextPoll) return;
            polling=true;nextPoll=Time.unscaledTime+2;
            try {
                if(Time.unscaledTime>=nextHeartbeat) {await service.Heartbeat();nextHeartbeat=Time.unscaledTime+10;}
                if(serviceBusy || service.Party==null) return;
                string previous=JsonUtility.ToJson(service.Party);await service.PollParty();connectionStatus="CONNECTED";
                if(!destroyed&&servicePage==ServicePage.Party&&JsonUtility.ToJson(service.Party)!=previous)PartyScreen();
                if(!destroyed)JoinAllocatedRace();
            }
            catch(OperationCanceledException) { }
            catch(Exception e) {
                connectionStatus="RECONNECTING…";
                if(e is ServiceException failure && (failure.Code=="NOT_IN_PARTY"||failure.Code=="PARTY_NOT_FOUND")) {
                    try {await service.CurrentParty(); if(!destroyed&&servicePage==ServicePage.Party)ClubScreen();} catch { }
                }
            }
            finally {polling=false;if(connectionLabel)connectionLabel.text=connectionStatus;}
        }
        async void JoinAllocatedRace(bool manual=false)
        {
            string id=service?.Party?.match?.id;
            if(destroyed||joiningRace||service?.Party?.state!="playing"||string.IsNullOrEmpty(id)||game.NetworkRace.IsActive||Time.unscaledTime<game.NetworkRace.RetryAfter||(!manual&&game.NetworkRace.IgnoredMatchId==id))return;
            joiningRace=true;
            try {
                var connection=await service.Match(id);
                if(!destroyed&&service.Party?.match?.id==id&&!game.NetworkRace.IsActive)game.NetworkRace.Connect(connection);
            }catch(Exception e){if(!destroyed)Toast(ServiceMessage(e),5);}
            finally{joiningRace=false;}
        }
        void OnDestroy() {destroyed=true;service?.Dispose();if(lobbyIcons!=null)foreach(var sprite in lobbyIcons)if(sprite)Destroy(sprite);}
    }
}

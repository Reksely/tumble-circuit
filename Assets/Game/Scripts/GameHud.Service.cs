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
        enum ServicePage { None, Club, Party, Garage, Events, Playlist, Lobby, Friends, Missions, Pass, Play }
        ServicePage servicePage;
        GameServiceClient service;
        CatalogResponse serviceCatalog;
        EventsResponse serviceEvents;
        RotationResponse rotation;
        bool serviceBusy, polling, destroyed, joiningRace;
        int navigationVersion, rosterPage, serviceActionVersion;
        float nextPoll, nextHeartbeat;
        Text connectionLabel;
        string connectionStatus = "CONNECTED";
        PartyOptions draft;
        DateTime eventServerTime;
        double eventsReceivedAt, nextEventBoundary=double.PositiveInfinity;
        public GameServiceClient OnlineService => service;

        static GameServiceClient NewClient()=>new GameServiceClient(GameServiceClient.ConfiguredEndpoint(),new DeviceCredentials(),Environment.GetEnvironmentVariable("TC_CLIENT_PROFILE") ?? "default");
        // Every online action passes through here. Nothing is created on the player's behalf:
        // without a saved session OpenSession draws welcome and cancels the action.
        async Task ConnectService()
        {
            if (service == null) service=NewClient();
            if (!service.SignedIn) await OpenSession();
            await service.RefreshProfile();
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
            catch (ServiceException error) when (error.Code=="ALREADY_IN_PARTY") {
                // A stale screen or a second device can leave membership unknown locally.
                // Recover the actual room instead of sending the player to hunt for it.
                try {
                    await service.CurrentParty();
                    if(!destroyed&&view==navigationVersion) {
                        Toast("",.01f);
                        if(service.Party!=null)PartyScreen();else Toast("Party ended. Try Play again.",4);
                    }
                } catch(Exception recovery) {if(!destroyed&&view==navigationVersion)Toast(ServiceMessage(recovery),5);}
            }
            // Welcome took over (no session, expired session, nickname step): the action simply stops.
            catch (OperationCanceledException) { if(!destroyed)Toast("",.01f); }
            catch (Exception error) {
                if (!destroyed && view==navigationVersion) {
                    if (service?.NeedsSessionRecovery==true) { connectionStatus="SIGNED OUT"; WelcomeScreen(ExpiredSessionNote); }
                    else if (error is ServiceException required && required.Code=="SIGN_IN_REQUIRED") WelcomeScreen();
                    else {
                        if (error is ServiceException failure && (failure.Status==0 || failure.Status==401 || failure.Status>=500)) connectionStatus="CONNECTION UNAVAILABLE";
                        if(connectionLabel)connectionLabel.text=connectionStatus;
                        Toast(ServiceMessage(error),6);
                    }
                }
            }
            finally { serviceBusy=false; }
        }
        static string ServiceMessage(Exception error)
        {
            if (error is DllNotFoundException || error is EntryPointNotFoundException) return "Secure storage could not open on this device.";
            if (error is SupabaseAuthException auth) return CodeMessage(auth.Code,"Sign-in couldn't finish. Please try again.");
            return CodeMessage((error as ServiceException)?.Code,"The club couldn't complete that request. Please try again.");
        }
        static string CodeMessage(string code,string fallback)
        {
            switch (code)
            {
                case "APPLE_SIGN_IN_CANCELLED": return "Sign-in cancelled.";
                case "APPLE_SIGN_IN_TIMEOUT": case "SIGN_IN_TIMEOUT": return "Sign-in timed out. Please try again.";
                case "APPLE_DEVICE_REQUIRED": return "Sign in with Apple on your iPhone or iPad.";
                case "APPLE_SIGN_IN_FAILED": return "Apple sign-in couldn't finish. Please try again.";
                case "APPLE_AUTH_FAILED": case "SUPABASE_AUTH_FAILED": return "Your sign-in couldn't be verified. Please try again.";
                case "APPLE_ACCOUNT_ALREADY_LINKED": case "ACCOUNT_ALREADY_LINKED": return "This courier is already linked to a different account with that provider.";
                case "SIGN_IN_BUSY": return "Finish the sign-in that is already open before trying again.";
                case "SIGN_IN_REQUIRED": return "Sign in to continue.";
                case "ALREADY_ONBOARDED": return "Your courier already has a name.";
                case "PROVIDER_UNAVAILABLE": return "That sign-in option isn't available on this device.";
                case "AUTH_NOT_CONFIGURED": case "SUPABASE_NOT_CONFIGURED": return "Sign-in isn't set up on this build yet.";
                case "STATE_MISMATCH": case "CALLBACK_INVALID": return "That sign-in reply didn't match this attempt. Please try again.";
                case "PROVIDER_ERROR": case "TOKEN_EXCHANGE_FAILED": case "INVALID_AUTH_RESPONSE": return "The sign-in provider couldn't finish. Please try again.";
                case "WEB_AUTH_FAILED": case "WEB_AUTH_UNAVAILABLE": return "Couldn't open the sign-in window on this device.";
                case "ALREADY_IN_CLAN": return "Leave your current clan before joining another.";
                case "CLAN_NOT_FOUND": return "Check the clan code and try again.";
                case "CLAN_FULL": return "This clan is full. Find another little crew.";
                case "CLAN_LEADER_REQUIRED": return "Only the clan leader can manage members.";
                case "NOT_IN_CLAN": case "CLAN_MEMBER_NOT_FOUND": return "The clan changed. Refresh to see its members.";
                case "CLAN_PARTY_NOT_READY": return "Create a waiting private party to share with your clan.";
                case "CLAN_UNAVAILABLE": return "This clan is not available to join.";
                case "SERVICE_NOT_CONFIGURED": return "The online service isn't available in this build yet.";
                case "HTTPS_REQUIRED": return "This build requires a secure online service.";
                case "SECURE_STORAGE_ACCESS_DENIED": return "This build needs permission to access its saved sign-in in Keychain Access.";
                case "SECURE_STORAGE_UNAVAILABLE": return "Unlock your device to access your saved session.";
                case "SESSION_EXPIRED": case "SAVED_SESSION_INVALID": return "Your saved session is no longer available.";
                case "PARTY_NOT_FOUND": return "That party code isn't available. Check the code and try again.";
                case "TEAM_FULL": return "That team is full. The host can swap teammates.";
                case "ENDLESS_SETUP_INVALID": return "Endless uses one Parcel Panic round.";
                case "MORE_TEAMS_REQUIRED": return "Place couriers on at least two teams, or enable bot fill.";
                case "MAP_CAPACITY_EXCEEDED": return "Too many players for these maps. Edit the party rules.";
                case "CAPACITY_BELOW_ROSTER": return "Choose a larger map or reduce the party roster.";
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
                case "RESULT_PENDING": return "Saving your match. Try again in a moment.";
                case "ALREADY_IN_PARTY": return "Your party is already open.";
                case "PLAYERS_NOT_READY": return "Every courier needs to be ready first.";
                case "HOST_REQUIRED": return "Only the party host can do that.";
                case "INSUFFICIENT_BOLTS": return "You need more bolts for that cosmetic.";
                case "SKIN_LOCKED": return "Keep playing to unlock this skin.";
                case "EVENT_NOT_AVAILABLE": return "That event has ended. Choose another event.";
                case "MODE_NOT_IN_ROTATION": return "Today's lineup changed. Pick a mode from the new lineup.";
                case "REWARD_LOCKED": return "Keep playing to unlock this reward.";
                case "PASS_REQUIRED": return "Unlock the premium pass to claim this reward.";
                case "SEASON_CHANGED": case "MISSION_EXPIRED": return "The rewards have refreshed. Open this page again.";
                case "EVENT_INCOMPLETE": return "Complete the event goal to claim this reward.";
                case "EVENT_NOT_CLAIMABLE": return "That event reward isn't available.";
                case "MATCH_IN_PROGRESS": return "Wait for this match to finish before leaving the party.";
                case "RATE_LIMITED": return "A moment, courier. Try again shortly.";
                case "INVALID_INPUT": return "Check your entry and try again.";
                case "CONNECTION_FAILED": return "Couldn't reach the club. Check your connection and retry.";
                default: return fallback;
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
            Button(page,"SAVE NAME",1110,355,410,65,mint,()=>{
                if(!ValidName(entry.text)){Toast(NameRule,4);return;}
                ServiceAction(async()=>{await service.Rename(entry.text.Trim());},destination);
            });
        }
        static Color PaintColor(string id)
        {
            int index=Array.IndexOf(GameCatalog.PaintIds,id); return GameCatalog.Paints[Mathf.Max(0,index)];
        }
        bool wardrobeShop;
        void OpenOnlineGarage() {wardrobeShop=false;wardrobeSlot="body";wardrobePage=0;previewCosmetic=null;ServiceAction(async()=>{serviceCatalog=await service.Catalog();},OnlineGarageScreen);}
        void OpenShop() {wardrobeShop=true;wardrobeSlot="featured";wardrobePage=0;previewCosmetic=null;ServiceAction(async()=>{serviceCatalog=await service.Catalog();},OnlineGarageScreen);}
        string wardrobeSlot="body",previewCosmetic;
        async Task LoadEvents()
        {
            serviceEvents=await service.Events();
            AnchorServerClock(serviceEvents.serverTime);
        }
        // Every countdown ticks from the last server time seen, so device clocks never disagree with the service.
        void AnchorServerClock(string serverTime)
        {
            if (!DateTime.TryParse(serverTime,null,System.Globalization.DateTimeStyles.RoundtripKind,out eventServerTime))
                throw new ServiceException("INVALID_SERVICE_RESPONSE",0);
            eventServerTime=eventServerTime.ToUniversalTime(); eventsReceivedAt=Time.realtimeSinceStartupAsDouble;
        }
        DateTime ServerNow()=>eventServerTime.AddSeconds(Time.realtimeSinceStartupAsDouble-eventsReceivedAt);
        async Task LoadRotation()
        {
            rotation=await service.Playlists();
            AnchorServerClock(rotation.serverTime);
            // Yesterday's pick may have rotated out. Classic leads every lineup, so it is always safe.
            if(Array.IndexOf(onlineModes,lobbyMode)>=0&&!Lineup().Any(m=>m.key==QueueKey(lobbyMode)))lobbyMode=LobbyMode.Classic;
        }
        void OpenEvents() => ServiceAction(async()=>{await LoadEvents();serviceCatalog=await service.Catalog();},EventsScreen);
        // Backgrounding freezes unscaled time, so the poll and heartbeat gates resume
        // exactly where they stopped while the server kept counting real seconds against
        // a 45s roster timeout. Re-sync at once instead of up to ten seconds later, so a
        // membership dropped while away is noticed and recovered on the first tick back.
        public void ResumeServices(){ nextPoll=0; nextHeartbeat=0; nextLobbyRefresh=0; }
        async void TickServices()
        {
            TickSocial();TickPublicQueue();
            if(servicePage==ServicePage.Lobby)RefreshLobbyData();
            if(servicePage==ServicePage.Play)TickPlay();
            if(servicePage==ServicePage.Events)TickEvents();
            // An event edge is usually the daily reset: fetch the new set rather than redraw the old one.
            if (!serviceBusy && servicePage==ServicePage.Events && Time.realtimeSinceStartupAsDouble>=nextEventBoundary) {nextEventBoundary=double.PositiveInfinity;OpenEvents();}
            if(service==null||service.Party==null||serviceBusy||polling||Time.unscaledTime<nextPoll) return;
            polling=true;nextPoll=Time.unscaledTime+(service.Party.state=="allocating"?.5f:2);
            try {
                if(Time.unscaledTime>=nextHeartbeat) {await service.Heartbeat();nextHeartbeat=Time.unscaledTime+10;}
                if(serviceBusy || service.Party==null) return;
                string previous=JsonUtility.ToJson(service.Party);await service.PollParty();connectionStatus="CONNECTED";
                if(!destroyed&&servicePage==ServicePage.Party&&JsonUtility.ToJson(service.Party)!=previous)PartyScreen();
                if(!destroyed&&servicePage==ServicePage.Party)JoinAllocatedRace();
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
        void LeaveCurrentMatch()
        {
            if(!game.IsOnline){game.GoHome();return;}
            ServiceAction(async()=> {
                await service.CurrentParty();
                if(service.Party?.visibility=="public")await service.LeaveParty();
            },game.GoHome);
        }
        public void RaceConnectionLost()
        {
            if(destroyed)return;
            game.GoHome();
            if(service?.Party!=null)PartyScreen();
            Toast("Connection interrupted. Reconnecting…",5);
        }
        public void RaceLoadFailed()
        {
            if(destroyed)return;
            game.GoHome();
            PartyHeader("COULDN’T JOIN",Home);servicePage=ServicePage.None;
            LobbyText(page,"LET’S FIND ANOTHER MATCH",200,265,1200,90,44);
            LobbyText(page,"The match could not be loaded. Your progress is saved.",200,380,1200,65,27);
            LobbyButton(page,"FIND NEW MATCH",440,550,720,100,lobbyYellow,
                ()=>ServiceAction(async()=>{await service.Queue();},PartyScreen),34);
            LobbyButton(page,"HOME",590,685,420,72,lobbyBlue,Home,27);
        }
        async void JoinAllocatedRace(bool manual=false)
        {
            string id=service?.Party?.match?.id;
            if(destroyed||servicePage!=ServicePage.Party||joiningRace||service?.Party?.state!="playing"||string.IsNullOrEmpty(id)||game.NetworkRace.IsActive||Time.unscaledTime<game.NetworkRace.RetryAfter||(!manual&&game.NetworkRace.IgnoredMatchId==id))return;
            joiningRace=true;
            int view=navigationVersion,action=serviceActionVersion;
            try {
                await JoinWhenReady(service.Match(id),id,view,action);
            }catch(Exception e){if(!destroyed&&view==navigationVersion&&action==serviceActionVersion&&servicePage==ServicePage.Party)Toast(ServiceMessage(e),5);}
            finally{joiningRace=false;}
        }
        async Task JoinWhenReady(Task<MatchConnection> pending,string id,int view,int action)
        {
            var connection=await pending;
            // Back, cancel, or another queue action invalidates the outstanding ticket.
            if(!destroyed&&view==navigationVersion&&action==serviceActionVersion&&servicePage==ServicePage.Party&&service.Party?.match?.id==id&&!game.NetworkRace.IsActive)
                game.NetworkRace.Connect(connection);
        }
        void OnDestroy() {destroyed=true;service?.Dispose();if(lobbyIcons!=null)foreach(var sprite in lobbyIcons)if(sprite)Destroy(sprite);}
    }
}

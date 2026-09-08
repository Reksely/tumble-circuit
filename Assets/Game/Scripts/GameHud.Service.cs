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
        enum ServicePage { None, Club, Party, Garage, Events, Playlist, Lobby }
        ServicePage servicePage;
        GameServiceClient service;
        CatalogResponse serviceCatalog;
        EventsResponse serviceEvents;
        bool serviceBusy, polling, destroyed, joiningRace;
        int navigationVersion, rosterPage;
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
            serviceBusy=true; int view=navigationVersion; Toast("Connecting…",20);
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
                case "MORE_TEAMS_REQUIRED": return "Place couriers on at least two teams, or enable bot fill.";
                case "TEAM_SETUP_INVALID": return "Choose a race or Parcel Panic, and check your team count and slots.";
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
        void ClubScreen()
        {
            ServiceHeader("COURIER CLUB","Bring your crew. Pick a route. Get ready for the next delivery."); servicePage=ServicePage.Club;
            var privateCard=Box(page,65,290,700,395,new Color(.13f,.23f,.33f));
            Label(privateCard,"YOUR CREW, YOUR ROUTE",28,27,630,38,25,mint);
            Label(privateCard,"PRIVATE PARTY",26,85,640,60,45,cream);
            Label(privateCard,"Share a code and get everyone ready.\nChoose the playlist, abilities and bot fill.",30,160,625,90,24,cream);
            Button(privateCard,service.Party!=null ? "OPEN YOUR PARTY →" : "CREATE PARTY →",28,290,640,73,mint,()=> {
                if (service.Party!=null) PartyScreen(); else ServiceAction(async()=>{ await service.CreateParty(new PartyOptions()); },PartyScreen);
            });
            var join=Box(page,800,290,720,235,new Color(.13f,.23f,.33f));
            Label(join,"GOT AN INVITE?",28,24,665,42,31,cream);
            var code=ServiceInput(join,"","6-LETTER CODE",28,100,350,6);
            Button(join,"JOIN →",405,100,280,65,orange,()=>ServiceAction(async()=>{await service.JoinParty(code.text);},PartyScreen));
            Button(page,"ONLINE GARAGE",800,557,345,68,cream,OpenOnlineGarage,22);
            Button(page,"EVENT BOARD",1170,557,350,68,orange,OpenEvents,22);
            Button(page,"FIND PUBLIC RACE",800,650,720,65,mint,()=>ServiceAction(async()=>{await service.Queue();},PartyScreen),23);
            Footer("ONLINE CLUB PLAYTEST  /  Parties, inventory and event progress are saved online. Race servers must be running to play.");
        }
        void PartyScreen()
        {
            var room=service.Party; if (room==null) { ClubScreen(); return; }
            var members=room.members ?? Array.Empty<PartyMember>();
            bool host=room.host_id==service.PlayerId, waiting=room.state=="waiting", isPrivate=room.visibility=="private";
            ServiceHeader(isPrivate ? "YOUR DELIVERY CREW" : "FINDING A CREW",members.Length+" / "+room.max_players+" COURIERS  ·  "+room.mode.Replace('_',' ').ToUpperInvariant()+"  ·  "+room.playlist.Length+" ROUNDS");
            servicePage=ServicePage.Party;
            if (isPrivate) {
                Label(page,"PARTY CODE  /  "+room.code,65,253,880,45,30,mint);
                Button(page,"COPY CODE",1220,248,300,52,cream,()=> { GUIUtility.systemCopyBuffer=room.code; Toast("Party code copied."); },20);
            }
            rosterPage=Mathf.Clamp(rosterPage,0,Mathf.Max(0,(members.Length-1)/8));
            for (int slot=0;slot<8;slot++)
            {
                int index=rosterPage*8+slot; float x=65+(slot%4)*369,y=322+(slot/4)*161;
                var tile=Box(page,x,y,345,139,new Color(.13f,.23f,.33f));
                if(index>=members.Length) { Label(tile,"WAITING FOR A COURIER",15,52,315,40,17,new Color(.5f,.62f,.7f),TextAnchor.MiddleCenter); continue; }
                var member=members[index]; Color paint=room.mode=="teams"?MatchDirector.TeamColors[member.team_id]:PaintColor(member.equipment?.paint);
                var badge=Box(tile,18,22,60,70,paint); Label(badge,room.mode=="teams"?(member.team_id+1).ToString():"TC",0,0,60,70,24,ink,TextAnchor.MiddleCenter);
                if(room.mode=="teams"&&waiting&&(host||member.id==service.PlayerId))Button(tile,"TEAM ›",18,100,65,30,mint,()=>ServiceAction(async()=>{await service.SelectTeam(member.id,(member.team_id+1)%room.team_count);},PartyScreen),10);
                Label(tile,member.name+(member.id==service.PlayerId ? " / YOU" : ""),94,22,237,57,23,cream);
                Label(tile,(member.id==room.host_id ? "HOST · " : "")+(member.ready ? "READY" : "GETTING READY"),94,88,237,32,15,member.ready?mint:orange);
            }
            if(members.Length>8) {
                Button(page,"‹",650,650,75,45,cream,()=>{rosterPage=Mathf.Max(0,rosterPage-1);PartyScreen();});
                Label(page,(rosterPage+1)+" / "+Mathf.CeilToInt(members.Length/8f),737,650,125,45,19,cream,TextAnchor.MiddleCenter);
                Button(page,"›",875,650,75,45,cream,()=>{rosterPage++;PartyScreen();});
            }
            if(waiting && isPrivate) {
                var me=members.FirstOrDefault(x=>x.id==service.PlayerId);
                Button(page,me!=null&&me.ready?"NOT READY":"READY UP",1160,711,360,66,mint,()=>ServiceAction(async()=>{await service.Ready(me==null||!me.ready);},PartyScreen));
                if(host) {
                    Button(page,"EDIT ROUTE",800,711,335,66,orange,EditRouteScreen,23);
                    var launch=Button(page,"START RACE",395,711,380,66,mint,()=>ServiceAction(async()=>{await service.StartMatch();},PartyScreen),23);
                    launch.interactable=(members.Length>=2||room.bot_fill)&&members.All(m=>m.ready);
                }
            }
            if(waiting || room.state=="finished") Button(page,"LEAVE PARTY",65,711,305,66,cream,()=>ServiceAction(async()=>{await service.LeaveParty();},ClubScreen),22);
            if(room.state=="playing")Button(page,"JOIN RACE",1160,711,360,66,mint,()=>JoinAllocatedRace(true),23);
            if(room.state=="finished"&&host&&isPrivate)Button(page,"PLAY AGAIN",1160,711,360,66,mint,()=>ServiceAction(async()=>{await service.ReopenParty();},PartyScreen),23);
            Label(page,waiting ? (isPrivate ? "Get your crew ready. The host starts when everyone is ready." : "Finding couriers… The race starts automatically when a crew is ready.") : "MATCH STATUS / "+room.state.ToUpperInvariant(),390,790,650,40,16,mint);
            Footer("ONLINE RACE PLAYTEST  /  Host edits reset readiness. The race server controls movement, qualification and results.");
        }
        static Color PaintColor(string id)
        {
            int index=Array.IndexOf(GameCatalog.PaintIds,id); return GameCatalog.Paints[Mathf.Max(0,index)];
        }
        void EditRouteScreen()
        {
            var p=service.Party;
            draft=new PartyOptions { mode=p.mode,maxPlayers=p.max_players,teamCount=p.team_count,playlist=(int[])p.playlist.Clone(),botFill=p.bot_fill,abilities=p.abilities };
            RouteDraftScreen();
        }
        void RouteDraftScreen()
        {
            ServiceHeader("PLAN THE DELIVERY","Tap a round to change its course. Saving asks everyone to ready up again."); servicePage=ServicePage.Playlist;
            for(int i=0;i<draft.playlist.Length;i++) {
                int index=i; float x=65+i%5*293,y=290+i/5*156; var course=GameCatalog.Courses[draft.playlist[i]];
                Button(page,(i+1).ToString("00")+"\n"+course.Name,x,y,273,133,course.Color,()=>{do{draft.playlist[index]=(draft.playlist[index]+1)%GameCatalog.Courses.Length;}while(draft.mode=="teams"&&!MatchDirector.SupportsTeams(draft.playlist[index]));RouteDraftScreen();},21);
            }
            Button(page,"− ROUND",65,622,205,55,cream,()=>{if(draft.playlist.Length>1)draft.playlist=draft.playlist.Take(draft.playlist.Length-1).ToArray();RouteDraftScreen();},19);
            Button(page,"+ ROUND",290,622,205,55,cream,()=>{if(draft.playlist.Length<10)draft.playlist=draft.playlist.Concat(new[]{draft.mode=="teams"?4:0}).ToArray();RouteDraftScreen();},19);
            Button(page,"SLOTS / "+draft.maxPlayers,520,622,285,55,cream,()=>{int[] values=draft.mode=="teams"?new[]{4,8,12,16,24,32}:new[]{2,8,16,32};draft.maxPlayers=values[(Array.IndexOf(values,draft.maxPlayers)+1)%values.Length];draft.teamCount=Mathf.Min(draft.teamCount,draft.maxPlayers);RouteDraftScreen();},20);
            Button(page,"BOTS / "+(draft.botFill?"FILL":"OFF"),830,622,315,55,cream,()=>{draft.botFill=!draft.botFill;RouteDraftScreen();},20);
            Button(page,"ABILITIES / "+(draft.abilities?"ON":"OFF"),1170,622,350,55,cream,()=>{draft.abilities=!draft.abilities;RouteDraftScreen();},20);
            Button(page,draft.mode=="teams"?"TEAMS":draft.mode=="knockout"?"KNOCKOUT":"GRAND PRIX",65,704,430,58,orange,()=>{draft.mode=draft.mode=="knockout"?"grand_prix":draft.mode=="grand_prix"?"teams":"knockout";if(draft.mode=="teams"){draft.playlist=draft.playlist.Select(i=>MatchDirector.SupportsTeams(i)?i:4).ToArray();draft.maxPlayers=Mathf.Max(4,draft.maxPlayers);}RouteDraftScreen();},23);
            if(draft.mode=="teams")Button(page,"TEAMS / "+draft.teamCount,520,704,285,58,mint,()=>{draft.teamCount=draft.teamCount>=Mathf.Min(6,draft.maxPlayers)?2:draft.teamCount+1;RouteDraftScreen();},20);
            Button(page,"CANCEL",830,704,315,58,cream,PartyScreen,22);
            Button(page,"SAVE ROUTE",1170,704,350,58,mint,()=>ServiceAction(async()=>{await service.EditParty(draft);},PartyScreen),22);
        }
        bool wardrobeShop;
        void OpenOnlineGarage() {wardrobeShop=false;ServiceAction(async()=>{serviceCatalog=await service.Catalog();},OnlineGarageScreen);}
        void OpenShop() {wardrobeShop=true;ServiceAction(async()=>{serviceCatalog=await service.Catalog();},OnlineGarageScreen);}
        string wardrobeSlot="body",previewCosmetic;
        void OnlineGarageScreen()
        {
            game.FrameShowcase(false);Clear();Header(wardrobeShop?"SHOP":"CUSTOMIZE");servicePage=ServicePage.Garage;
            Box(page,30,118,880,692,ink);
            Label(page,"MAKE IT YOURS",65,145,810,65,45,cream);
            Label(page,"Try a look. Keep your skills.",67,213,805,40,23,mint);
            string[] slots={"body","paint","head","back"},names={"CHARACTER","PAINT","HEADWEAR","BACKPACKS"};
            for(int i=0;i<slots.Length;i++) {
                string slot=slots[i];Button(page,names[i],65+i*205,275,193,54,wardrobeSlot==slot?mint:cream,()=>{wardrobeSlot=slot;previewCosmetic=null;OnlineGarageScreen();},21);
            }
            var catalog=(serviceCatalog?.cosmetics??Array.Empty<CosmeticItem>()).Where(c=>c.slot==wardrobeSlot&&(wardrobeShop||service.Profile.inventory.Contains(c.id))).ToArray();
            var selected=catalog.FirstOrDefault(c=>c.id==previewCosmetic)??catalog.FirstOrDefault(c=>service.Profile.equipment.Any(e=>e.cosmetic_id==c.id))??catalog.FirstOrDefault();
            if(selected!=null){previewCosmetic=selected.id;game.PreviewCosmetic(selected);}
            for(int i=0;i<catalog.Length&&i<6;i++) {
                var item=catalog[i];float x=65+i%2*405,y=354+i/2*132;
                bool owned=service.Profile.inventory.Contains(item.id),equipped=service.Profile.equipment.Any(e=>e.cosmetic_id==item.id),active=selected?.id==item.id;
                var tile=Button(page,"",x,y,385,113,active?mint:new Color(.21f,.34f,.44f),()=>{previewCosmetic=item.id;OnlineGarageScreen();});
                Label(tile.transform,item.name.ToUpperInvariant(),20,15,345,42,24,active?ink:cream);
                Label(tile.transform,equipped?"EQUIPPED":owned?"OWNED":item.price==0?"FREE":item.price+" BOLTS",20,66,345,27,17,active?ink:cream);
            }
            if(selected!=null) {
                var card=Box(page,995,650,510,145,ink);
                Label(card,selected.name.ToUpperInvariant(),20,12,470,44,29,cream,TextAnchor.MiddleCenter);
                bool equipped=service.Profile.equipment.Any(e=>e.cosmetic_id==selected.id),owned=service.Profile.inventory.Contains(selected.id);
                var choice=selected;
                var action=Button(card,equipped?"EQUIPPED":owned?"EQUIP LOOK":selected.price==0?"GET FREE LOOK": "UNLOCK / "+selected.price+" BOLTS",20,70,470,57,mint,()=>ServiceAction(async()=>{
                    if(!service.Profile.inventory.Contains(choice.id))await service.Buy(choice.id);
                    await service.Equip(choice.id);game.RefreshPaint();
                },OnlineGarageScreen),23);action.interactable=!equipped;
            }
            Button(page,"↶ TURN",1070,565,355,55,cream,()=>game.TurnShowcase(45),21);
            Button(page,"← BACK",65,751,210,52,cream,Home,21);
            Footer("COURIER GARAGE  /  Preview before unlocking. Owned looks follow you into online races. Cosmetics never change your stats.");
        }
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

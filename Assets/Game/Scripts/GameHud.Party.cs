using System;
using System.Linq;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.UI;

namespace TumbleCircuit
{
    public sealed partial class GameHud
    {
        static string PartyModeName(string mode)=>mode=="teams"?"TEAMS":mode=="grand_prix"?"GRAND PRIX":mode=="endless"?"ENDLESS":"KNOCKOUT";
        static string PartyModeDescription(string mode)=>mode=="teams"?"Qualify together. Win as a team.":mode=="grand_prix"?"Score points across every round.":mode=="endless"?"Survive the blocks. Beat your time.":"Make the cut. Be the last courier standing.";
        void PartyHeader(string title,Action back)
        {
            game.FrameShowcase(true);Clear();ShowcaseSurface();
            if(menuBackdrop)menuBackdrop.gameObject.SetActive(true);
            LobbyButton(page,"‹",30,24,100,76,lobbyBlue,back,45);
            LobbyText(page,title,153,24,920,76,43,TextAnchor.MiddleLeft);
            connectionLabel=LobbyText(page,connectionStatus,1140,37,410,50,19,TextAnchor.MiddleRight,tint:mint);
        }
        void PartyPortrait(Transform parent,EquippedSlots outfit,float x,float y,float size,CourierPose pose=CourierPose.Idle)
        {
            if(!thumbnails)thumbnails=gameObject.AddComponent<CosmeticThumbnails>();
            var picture=Rect(parent,x,y,size,size,"Courier portrait").gameObject.AddComponent<RawImage>();picture.raycastTarget=false;
            thumbnails.Show(outfit,picture,false,pose);
        }
        void ClubScreen()
        {
            PartyHeader("PLAY WITH FRIENDS",Home);servicePage=ServicePage.Club;
            var create=LobbyPlate(page,50,150,725,592,lobbyPurple,"Create a party");
            LobbyText(create,"YOUR CREW. YOUR RULES.",25,24,675,59,37);
            PartyPortrait(create,CourierWardrobe.FromProfile(service.Profile),245,92,230);
            LobbyText(create,"PRIVATE PARTY",30,326,665,51,34);
            LobbyText(create,"Choose maps, teams and abilities.\nInvite up to 32 couriers with a party code.",38,389,649,80,23);
            LobbyButton(create,service.Party!=null?"OPEN YOUR PARTY":"CREATE PARTY",40,489,645,73,lobbyYellow,()=>{
                if(service.Party!=null)PartyScreen();else ServiceAction(async()=>{await service.CreateParty(new PartyOptions());},PartyScreen);
            },31);
            var join=LobbyPlate(page,815,150,735,402,lobbyBlue,"Join a party");
            LobbyIcon(join,3,300,13,126);
            LobbyText(join,"GOT A PARTY CODE?",30,145,675,60,36);
            var code=ServiceInput(join,"","6-CHARACTER CODE",40,222,382,6);code.characterValidation=InputField.CharacterValidation.Alphanumeric;
            LobbyButton(join,"JOIN",449,222,246,65,lobbyYellow,()=>ServiceAction(async()=>{await service.JoinParty(code.text.Trim().ToUpperInvariant());},PartyScreen),28);
            LobbyText(join,"Ask your friend for the code shown in their party.",35,319,665,49,20);
            LobbyButton(page,"FIND A PUBLIC RACE",815,590,735,83,lobbyBlue,()=>ServiceAction(async()=>{await service.Queue();},PartyScreen),30);
            LobbyText(page,"Meet a new crew in online matchmaking.",840,691,685,44,22);
            LobbyText(page,"Private parties are for fun and practice. Online rewards come from public races.",70,805,1460,50,22);
        }
        void PartyScreen()
        {
            var room=service.Party;if(room==null){ClubScreen();return;}
            // A roster refresh redraws this view but is not navigation away from it.
            bool refreshing=servicePage==ServicePage.Party;int view=navigationVersion;
            if(room.visibility=="public"){PublicQueueScreen();if(refreshing)navigationVersion=view;JoinAllocatedRace();return;}
            var members=room.members??Array.Empty<PartyMember>();
            bool host=room.host_id==service.PlayerId,waiting=room.state=="waiting",isPrivate=room.visibility=="private";
            PartyHeader(isPrivate?"YOUR PARTY":waiting?"FINDING A CREW":"MATCH LOBBY",ClubScreen);servicePage=ServicePage.Party;
            if(refreshing)navigationVersion=view;
            int pages=Mathf.Max(1,Mathf.CeilToInt(members.Length/8f));rosterPage=Mathf.Clamp(rosterPage,0,pages-1);
            LobbyText(page,members.Length+" / "+room.max_players+" COURIERS",50,115,620,44,27,TextAnchor.MiddleLeft);
            LobbyText(page,isPrivate?members.Count(m=>m.ready)+" READY":waiting?"MATCHMAKING":room.state=="finished"?"MATCH COMPLETE":"MATCH STARTING",700,115,345,44,23,TextAnchor.MiddleRight,tint:mint);
            int visible=Mathf.Min(8,Mathf.Max(members.Length,room.max_players)-rosterPage*8);
            for(int slot=0;slot<visible;slot++) {
                int index=rosterPage*8+slot;float x=50+slot%4*251,y=181+slot/4*259;
                var member=index<members.Length?members[index]:null;
                var color=member==null?new Color(.16f,.29f,.47f):new Color(.22f,.44f,.68f);
                var tile=LobbyPlate(page,x,y,234,241,color,member==null?"Open party slot":"Member "+member.id);
                if(member==null){LobbyText(tile,"+",0,35,234,102,65,tint:new Color(.55f,.71f,.85f));LobbyText(tile,room.bot_fill?"BOT FILL":"OPEN SLOT",8,172,218,42,22);continue;}
                bool self=member.id==service.PlayerId;
                tile.GetComponent<LobbyPanel>().Border=self?lobbyYellow:new Color(.09f,.19f,.35f);
                if(room.mode=="teams") {
                    var team=LobbyPlate(tile,8,8,218,30,MatchDirector.TeamColors[Mathf.Clamp(member.team_id,0,MatchDirector.TeamColors.Length-1)],"Team stripe");
                    LobbyText(team,"TEAM "+(member.team_id+1)+(member.id==room.host_id?" · HOST":""),0,0,218,30,18);
                }else LobbyText(tile,member.id==room.host_id?"HOST":self?"YOU":"COURIER",9,5,216,32,17,tint:member.id==room.host_id?lobbyYellow:Color.white);
                PartyPortrait(tile,member.equipment,43,32,148);
                var name=LobbyText(tile,member.name+(self?" · YOU":""),10,174,214,30,22);name.resizeTextForBestFit=true;name.resizeTextMinSize=13;name.resizeTextMaxSize=22;
                LobbyText(tile,member.ready?"READY":"GETTING READY",8,208,218,27,17,tint:member.ready?mint:lobbyYellow);
                if(room.mode=="teams"&&isPrivate&&waiting&&(host||self))LobbyButton(tile,"›",192,43,33,42,lobbyBlue,()=>ServiceAction(async()=>{await service.SelectTeam(member.id,(member.team_id+1)%room.team_count);},PartyScreen),25).name="Change team "+member.id;
            }
            if(pages>1){
                LobbyButton(page,"‹",55,711,80,45,lobbyBlue,()=>{rosterPage--;PartyScreen();},28).interactable=rosterPage>0;
                LobbyText(page,(rosterPage+1)+" / "+pages,379,711,315,45,22);
                LobbyButton(page,"›",963,711,80,45,lobbyBlue,()=>{rosterPage++;PartyScreen();},28).interactable=rosterPage<pages-1;
            }
            var rules=LobbyPlate(page,1095,125,455,634,lobbyPurple,"Party details");
            LobbyText(rules,isPrivate?"SHARE YOUR CODE":"PUBLIC RACE",20,19,415,36,22);
            LobbyText(rules,isPrivate?room.code:waiting?"FINDING CREW":"PUBLIC LOBBY",18,59,419,66,isPrivate?48:30,tint:lobbyYellow);
            if(isPrivate){
                LobbyButton(rules,"COPY CODE",20,137,195,54,lobbyBlue,()=>{GUIUtility.systemCopyBuffer=room.code;Toast("Party code copied.");},20);
                LobbyButton(rules,"INVITE FRIENDS",230,137,205,54,lobbyYellow,OpenFriends,18).interactable=waiting;
            }
            LobbyText(rules,PartyModeName(room.mode),20,220,415,50,31);
            LobbyText(rules,room.playlist.Length+" ROUND"+(room.playlist.Length==1?"":"S")+"  ·  "+(room.bot_fill?"BOTS ON":"BOTS OFF"),15,283,425,40,20);
            LobbyText(rules,"ABILITIES "+(room.abilities?"ON":"OFF")+(room.mode=="teams"?"  ·  "+room.team_count+" TEAMS":""),15,329,425,38,20);
            string route=string.Join("  →  ",room.playlist.Select((id,i)=>room.map_pools!=null&&i<room.map_pools.Length&&room.map_pools[i].maps.Length>1?"RANDOM · "+room.map_pools[i].maps.Length+" MAPS":GameCatalog.Courses[id].Name));
            var routeText=LobbyText(rules,route,25,389,405,107,20);routeText.resizeTextForBestFit=true;routeText.resizeTextMinSize=13;routeText.resizeTextMaxSize=20;
            if(host&&waiting&&isPrivate)LobbyButton(rules,"EDIT RULES & MAPS",25,548,405,62,lobbyYellow,EditRouteScreen,24);
            else LobbyText(rules,waiting?(isPrivate?"Waiting for the host":members.Length<2?"Waiting for more players":"Starting automatically"):room.state.ToUpperInvariant(),25,548,405,62,24);
            if(waiting||room.state=="finished")LobbyButton(page,isPrivate?"LEAVE PARTY":waiting?"CANCEL SEARCH":"LEAVE LOBBY",50,805,280,65,lobbyBlue,()=>ServiceAction(async()=>{await service.LeaveParty();},isPrivate?(Action)ClubScreen:Home),24);
            if(waiting&&!isPrivate)LobbyText(page,room.mode=="teams"?"4 squads · Teams balance before launch · Empty slots use bots":"The race starts automatically with at least 2 players.",355,805,1195,65,22);
            if(waiting&&isPrivate){
                var me=members.FirstOrDefault(m=>m.id==service.PlayerId);
                LobbyButton(page,me!=null&&me.ready?"NOT READY":"READY UP",1200,805,350,65,me!=null&&me.ready?lobbyBlue:lobbyYellow,()=>ServiceAction(async()=>{await service.Ready(me==null||!me.ready);},PartyScreen),29);
                if(host){var launch=LobbyButton(page,"START RACE",835,805,340,65,lobbyYellow,()=>ServiceAction(async()=>{await service.StartMatch();},PartyScreen),29);launch.interactable=(members.Length>=2||room.bot_fill||room.mode=="endless")&&members.All(m=>m.ready);}
                LobbyText(page,host?"Everyone ready? Start the race!":"Ready up to let your host know.",355,805,455,65,20);
            }
            if(room.state=="playing")LobbyButton(page,"JOIN RACE",1185,805,365,65,lobbyYellow,()=>JoinAllocatedRace(true),29);
            if(room.state=="finished"&&host&&isPrivate)LobbyButton(page,"PLAY AGAIN",1185,805,365,65,lobbyYellow,()=>ServiceAction(async()=>{await service.ReopenParty();},PartyScreen),29);
            JoinAllocatedRace();
        }
        void EditRouteScreen()
        {
            var p=service.Party;draft=new PartyOptions{mode=p.mode,maxPlayers=p.max_players,teamCount=p.team_count,playlist=(int[])p.playlist.Clone(),botFill=p.bot_fill,abilities=p.abilities,mapPools=p.map_pools?.Select(pool=>new RoundMapPool{maps=(int[])pool.maps.Clone()}).ToArray()??Array.Empty<RoundMapPool>()};RouteDraftScreen();
        }
        void SelectPartyMode(string mode)
        {
            draft.mode=mode;
            if(mode!="teams")draft.playlist=draft.playlist.Select(i=>i==8?4:i).ToArray();
            if(mode=="endless")draft.playlist=new[]{4};
            if(mode=="teams"){draft.playlist=draft.playlist.Select(i=>MatchDirector.SupportsTeams(i)?i:4).ToArray();draft.maxPlayers=Mathf.Max(4,draft.maxPlayers);}
            // Teams and endless constrain every pooled map, so their pools are rebuilt from
            // the resulting route. Ordinary modes keep the host's configured pools, losing
            // only a round whose own map the mode change substituted away.
            if(mode=="teams"||mode=="endless")draft.mapPools=Array.Empty<RoundMapPool>();
            else if(draft.mapPools!=null)
                draft.mapPools=draft.mapPools.Select((pool,i)=>i<draft.playlist.Length&&pool?.maps!=null&&pool.maps.Contains(draft.playlist[i])?pool:null).ToArray();
            NormalizeDraftPools();
            RouteDraftScreen();
        }
        void RouteDraftScreen()
        {
            NormalizeDraftPools();
            var limitedPools=draft.mode=="knockout"?draft.mapPools.Take(1):draft.mapPools.AsEnumerable();
            int mapLimit=limitedPools.SelectMany(pool=>pool.maps).Min(id=>GameCatalog.Courses[id].MaxPlayers);
            draft.maxPlayers=Mathf.Min(draft.maxPlayers,mapLimit);draft.teamCount=Mathf.Min(draft.teamCount,draft.maxPlayers);
            int roster=service?.Party?.members?.Length??0;
            PartyHeader("PARTY RULES & MAPS",PartyScreen);servicePage=ServicePage.Playlist;
            string[] modes={"knockout","grand_prix","teams","endless"};
            for(int i=0;i<modes.Length;i++){string mode=modes[i];LobbyButton(page,PartyModeName(mode),50+i*379,130,363,66,draft.mode==mode?lobbyYellow:lobbyBlue,()=>SelectPartyMode(mode),29);}
            LobbyText(page,PartyModeDescription(draft.mode),60,209,1470,45,25);
            var options=LobbyPlate(page,50,284,350,475,lobbyPurple,"Match options");
            bool battle=draft.mapPools.Any(pool=>pool.maps.Contains(8));
            LobbyText(options,"MATCH SETUP",15,14,320,52,29);
            LobbyButton(options,"PLAYERS / "+draft.maxPlayers,20,85,310,63,lobbyBlue,()=>{int[] values=new[]{2,4,8,12,16,24,32}.Where(n=>n<=mapLimit&&n>=Mathf.Max(roster,draft.mode=="teams"?draft.teamCount:2)).ToArray();if(values.Length==0)return;draft.maxPlayers=values[(Array.IndexOf(values,draft.maxPlayers)+1)%values.Length];draft.teamCount=Mathf.Min(draft.teamCount,draft.maxPlayers);RouteDraftScreen();},24).interactable=!battle;
            LobbyButton(options,"BOT FILL / "+(draft.botFill?"ON":"OFF"),20,171,310,63,draft.botFill?lobbyBlue:new Color(.24f,.30f,.45f),()=>{draft.botFill=!draft.botFill;RouteDraftScreen();},24);
            LobbyButton(options,"ABILITIES / "+(draft.abilities?"ON":"OFF"),20,257,310,63,draft.abilities?lobbyBlue:new Color(.24f,.30f,.45f),()=>{draft.abilities=!draft.abilities;RouteDraftScreen();},24);
            if(draft.mode=="teams")LobbyButton(options,"TEAMS / "+draft.teamCount,20,343,310,63,lobbyBlue,()=>{draft.teamCount=draft.teamCount>=Mathf.Min(6,draft.maxPlayers)?2:draft.teamCount+1;RouteDraftScreen();},24).interactable=!battle;
            LobbyText(options,battle?"BLOOM BATTLE · 2 TEAMS OF 4":"MAP LIMIT · "+mapLimit,12,413,326,42,17,tint:mint);
            LobbyText(page,"YOUR ROUNDS",445,280,635,47,29,TextAnchor.MiddleLeft);
            LobbyText(page,draft.mode=="endless"?"ENDLESS USES PARCEL PANIC":"SELECT A ROUND TO CHOOSE ITS MAP",830,290,710,31,18,TextAnchor.MiddleRight,tint:mint);
            for(int i=0;i<draft.playlist.Length;i++){
                int round=i;var course=GameCatalog.Courses[draft.playlist[i]];
                var card=CourseCard(page,draft.playlist[i],440+i%5*224,348+i/5*179,210,162,()=>PartyMapPicker(round),false,"ROUND "+(i+1)+(draft.mapPools[i].maps.Length>1?" · RANDOM":""));card.name="Round "+(i+1);card.interactable=draft.mode!="endless";
            }
            LobbyButton(page,"− ROUND",440,719,240,51,lobbyBlue,()=>{draft.playlist=draft.playlist.Take(draft.playlist.Length-1).ToArray();draft.mapPools=draft.mapPools.Take(draft.playlist.Length).ToArray();RouteDraftScreen();},22).interactable=draft.mode!="endless"&&draft.playlist.Length>1;
            LobbyButton(page,"+ ROUND",700,719,240,51,lobbyBlue,()=>{draft.playlist=draft.playlist.Concat(new[]{draft.mode=="teams"?4:0}).ToArray();RouteDraftScreen();},22).interactable=draft.mode!="endless"&&draft.playlist.Length<10;
            LobbyText(page,draft.playlist.Length+" / "+(draft.mode=="endless"?1:10)+" ROUNDS",1010,719,520,51,23,TextAnchor.MiddleRight);
            LobbyText(page,roster>draft.maxPlayers?"Too many members for this route. Choose a larger map.":"Saving changes asks everyone to ready up again.",55,815,980,52,23,TextAnchor.MiddleLeft);
            LobbyButton(page,"SAVE RULES",1140,810,410,65,lobbyYellow,()=>ServiceAction(async()=>{await service.EditParty(draft);},PartyScreen),29).interactable=roster<=draft.maxPlayers;
        }
        void NormalizeDraftPools()
        {
            var previous=draft.mapPools??Array.Empty<RoundMapPool>();
            draft.mapPools=draft.playlist.Select((id,i)=>i<previous.Length&&previous[i]?.maps?.Length>0?previous[i]:new RoundMapPool{maps=new[]{id}}).ToArray();
        }
        int partyMapPage,partyMapFilter;
        static bool FavoriteMap(int id)=>PlayerPrefs.GetInt("tc.favorite-map."+id,0)==1;
        void PartyMapPicker(int round)
        {
            PartyHeader("CHOOSE MAP · ROUND "+(round+1),RouteDraftScreen);servicePage=ServicePage.Playlist;
            string[] filters={"ALL MAPS","FAVORITES","RACE","SURVIVAL","COLLECT"};
            for(int i=0;i<filters.Length;i++) {
                int filter=i;
                LobbyButton(page,filters[i],40,177+i*82,275,66,partyMapFilter==i?lobbyYellow:lobbyBlue,
                    ()=>{partyMapFilter=filter;partyMapPage=0;PartyMapPicker(round);},25);
            }
            var courses=Enumerable.Range(0,GameCatalog.ReleasedCourses)
                .Where(i=>draft.mode=="teams"?MatchDirector.SupportsTeams(i):i!=8)
                .Where(i=>partyMapFilter==0||partyMapFilter==1&&FavoriteMap(i)||
                    partyMapFilter==2&&GameCatalog.Courses[i].Kind==CourseKind.Race||
                    partyMapFilter==3&&GameCatalog.Courses[i].Kind==CourseKind.Survival||
                    partyMapFilter==4&&GameCatalog.Courses[i].Kind==CourseKind.Collection).ToArray();
            int pages=Mathf.Max(1,Mathf.CeilToInt(courses.Length/6f));partyMapPage=Mathf.Clamp(partyMapPage,0,pages-1);
            LobbyText(page,courses.Length+" MAP"+(courses.Length==1?"":"S"),355,117,600,43,25,TextAnchor.MiddleLeft,tint:mint);
            for(int n=0;n<6&&partyMapPage*6+n<courses.Length;n++) {
                int id=courses[partyMapPage*6+n];var course=GameCatalog.Courses[id];bool selected=draft.mapPools[round].maps.Contains(id);
                float x=355+n%3*399,y=177+n/3*295;
                var tile=CourseCard(page,id,x,y,380,271,()=>{
                    var pool=draft.mapPools[round];
                    if(selected&&pool.maps.Length==1)return;
                    pool.maps=selected?pool.maps.Where(map=>map!=id).ToArray():pool.maps.Concat(new[]{id}).ToArray();
                    draft.playlist[round]=pool.maps[0];
                    if(id==8){draft.maxPlayers=8;draft.teamCount=2;}
                    PartyMapPicker(round);
                },selected,course.MaxPlayers+" PLAYERS");
                tile.name="Choose map "+id;
                LobbyButton(tile.transform,FavoriteMap(id)?"♥":"♡",315,57,48,48,FavoriteMap(id)?lobbyPurple:lobbyBlue,()=>{
                    PlayerPrefs.SetInt("tc.favorite-map."+id,FavoriteMap(id)?0:1);PlayerPrefs.Save();PartyMapPicker(round);
                },28).name="Favorite map "+id;
            }
            if(courses.Length==0)LobbyText(page,partyMapFilter==1?"TAP A HEART TO SAVE A MAP":"NO MAPS IN THIS CATEGORY",385,359,1115,100,32);
            LobbyText(page,draft.mapPools[round].maps.Length+" SELECTED",40,701,275,42,23,tint:mint);
            LobbyButton(page,"DONE",40,810,275,61,lobbyYellow,RouteDraftScreen,27);
            LobbyText(page,"SELECT ONE OR MORE · RANDOM DRAW EACH GAME",355,765,1187,33,20,tint:mint);
            LobbyButton(page,"‹",1025,810,92,61,lobbyBlue,()=>{partyMapPage--;PartyMapPicker(round);},31).interactable=partyMapPage>0;
            LobbyText(page,(partyMapPage+1)+" / "+pages,1138,810,275,61,24);
            LobbyButton(page,"›",1450,810,92,61,lobbyBlue,()=>{partyMapPage++;PartyMapPicker(round);},31).interactable=partyMapPage<pages-1;
        }
    }
}

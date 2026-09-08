using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace TumbleCircuit
{
    public sealed partial class GameHud
    {
        enum LobbyMode { Classic, Practice, GrandPrix, Party, Endless, Teams }
        LobbyMode lobbyMode;
        Font lobbyFont;
        Sprite[] lobbyIcons;
        float nextLobbyRefresh;
        string lobbyStatus="CONNECTING…";
        public bool IsLobbyLoading=>serviceBusy;
        static readonly Color lobbyBlue=new Color(.16f,.48f,.83f), lobbyYellow=new Color(1,.72f,.07f), lobbyPurple=new Color(.50f,.25f,.82f);

        Text LobbyText(Transform parent,string value,float x,float y,float w,float h,int size,TextAnchor anchor=TextAnchor.MiddleCenter,Color? tint=null)
        {
            var text=Label(parent,value,x,y,w,h,size,tint??Color.white,anchor);
            if(!lobbyFont)lobbyFont=Resources.Load<Font>("Fonts/LilitaOne-Regular");
            if(lobbyFont)text.font=lobbyFont;
            text.fontStyle=FontStyle.Normal;
            var outline=text.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.06f,.12f,.26f,.94f);outline.effectDistance=new Vector2(1.8f,-1.8f);
            return text;
        }
        RectTransform LobbyPlate(Transform parent,float x,float y,float w,float h,Color color,string name)
        {
            var shadow=Box(parent,x,y+6,w,h,new Color(.03f,.13f,.28f,.55f));shadow.name=name+" shadow";
            var rect=Rect(parent,x,y,w,h,name);
            var panel=rect.gameObject.AddComponent<LobbyPanel>();panel.color=Color.white;
            panel.Top=Color.Lerp(color,Color.white,.17f);panel.Bottom=color;panel.raycastTarget=false;
            return rect;
        }
        Button LobbyButton(Transform parent,string title,float x,float y,float w,float h,Color color,Action action,int size=28)
        {
            var rect=LobbyPlate(parent,x,y,w,h,color,title);
            var graphic=rect.GetComponent<Image>();graphic.raycastTarget=true;
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=graphic;
            var colors=button.colors;colors.highlightedColor=new Color(1,.98f,.90f);colors.pressedColor=new Color(.78f,.85f,.92f);button.colors=colors;
            if(!string.IsNullOrEmpty(title))LobbyText(rect,title,8,0,w-16,h,size);
            button.onClick.AddListener(()=>{game.Sound.Play(SoundCue.Click);action();});return button;
        }
        void LobbyIcon(Transform parent,int index,float x,float y,float size)
        {
            if(lobbyIcons==null)
            {
                var texture=Resources.Load<Texture2D>("Lobby/LobbyIcons");if(!texture)return;
                lobbyIcons=new Sprite[8];float w=texture.width/4f,h=texture.height/2f;
                for(int i=0;i<8;i++)lobbyIcons[i]=Sprite.Create(texture,new Rect(i%4*w,(1-i/4)*h,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            }
            var image=Rect(parent,x,y,size,size,"Lobby icon "+index).gameObject.AddComponent<Image>();image.sprite=lobbyIcons[index];image.preserveAspect=true;image.raycastTarget=false;
        }
        void LobbyNav(string title,int icon,float x,float y,Action action)
        {
            var button=LobbyButton(page,"",x,y,136,126,lobbyBlue,action);
            button.name=title;LobbyIcon(button.transform,icon,22,-8,92);LobbyText(button.transform,title,0,81,136,43,title.Length>8?22:25);
        }
        void LobbyPortrait(Transform parent,float x,float y)
        {
            var face=Box(parent,x,y,70,70,GameCatalog.Paints[game.AppearancePaint]);face.GetComponent<RoundedPanel>().Radius=35;
            foreach(int side in new[]{0,1}) {
                var eye=Box(face,21+side*23,22,8,17,ink);eye.GetComponent<RoundedPanel>().Radius=4;
                Box(face,23+side*23,23,3,6,Color.white);
                Box(face,12+side*39,43,11,6,new Color(1,.46f,.65f));
            }
        }
        public void Home()
        {
            if(Application.isBatchMode&&Environment.GetEnvironmentVariable("TC_LOBBY_CONNECT")!="1")lobbyStatus="LOCAL PREVIEW";
            game.RefreshPaint();game.FrameShowcase(true);Clear();servicePage=ServicePage.Lobby;
            var account=service?.Profile;
            var profile=LobbyButton(page,"",30,22,420,98,lobbyBlue,OpenLobbyProfile);profile.name="Profile";
            LobbyPortrait(profile.transform,12,11);
            LobbyText(profile.transform,account?.name??game.Profile.playerName,98,8,310,38,27,TextAnchor.MiddleLeft);
            LobbyText(profile.transform,account!=null?"LEVEL "+(1+account.xp/250):lobbyStatus,98,49,300,28,17,TextAnchor.MiddleLeft);
            if(account!=null) {
                Box(profile.transform,99,82,292,6,new Color(.05f,.22f,.46f));
                Box(profile.transform,99,82,Mathf.Max(3,292*(account.xp%250/250f)),6,new Color(.55f,.95f,.30f));
            }
            LobbyText(page,"TUMBLE\nCIRCUIT",604,15,390,108,45);
            var wallet=LobbyButton(page,"",1100,28,204,70,lobbyBlue,OpenShop);wallet.name="Wallet";
            LobbyText(wallet.transform,"B",8,6,48,55,34,tint:lobbyYellow);
            LobbyText(wallet.transform,account!=null?account.bolts.ToString("N0"):"—",58,7,135,49,29);
            var wins=LobbyPlate(page,1320,28,112,70,lobbyBlue,"Wins");LobbyIcon(wins,4,5,8,47);LobbyText(wins,account?.wins.ToString()??"—",53,5,53,56,26);
            LobbyButton(page,"SETTINGS",1448,28,122,70,lobbyBlue,Settings,17);

            LobbyNav("Shop",0,32,229,OpenShop);
            LobbyNav("Customize",1,32,383,OpenOnlineGarage);
            LobbyNav("Friends",2,32,537,OpenFriends);
            friendsBadge=LobbyText(page,"",131,534,44,37,22,tint:lobbyYellow);
            friendsBadge.text=(socialSnapshot?.Notifications??0)>0?socialSnapshot.Notifications.ToString():"";
            LobbyNav("Missions",6,1268,153,OpenEvents);
            LobbyNav("Party",3,1428,153,OpenClub);

            var now=eventServerTime.AddSeconds(Time.realtimeSinceStartupAsDouble-eventsReceivedAt);
            var featured=serviceEvents?.events?.FirstOrDefault(e=>DateTime.TryParse(e.ends_at,out var end)&&end.ToUniversalTime()>now);
            var eventCard=LobbyButton(page,"",1205,351,360,256,lobbyPurple,OpenEvents);eventCard.name="Featured event";
            LobbyIcon(eventCard.transform,5,12,14,126);
            LobbyText(eventCard.transform,"EVENTS",143,20,197,37,28,TextAnchor.MiddleLeft);
            LobbyText(eventCard.transform,featured?.title??(account!=null?"NO ACTIVE EVENTS":"EVENT BOARD"),23,126,314,66,29);
            string eventTime="EXPLORE THE EVENT BOARD";
            if(featured!=null&&DateTime.TryParse(featured.ends_at,out var finish)) {
                bool upcoming=DateTime.TryParse(featured.starts_at,out var start)&&start.ToUniversalTime()>now;
                var remaining=(upcoming?start.ToUniversalTime():finish.ToUniversalTime())-now;
                string prefix=upcoming?"STARTS IN ":"ENDS IN ";
                eventTime=remaining.TotalDays>=1?prefix+Mathf.CeilToInt((float)remaining.TotalDays)+" DAYS":prefix+Mathf.Max(1,Mathf.CeilToInt((float)remaining.TotalHours))+" HOURS";
            }
            LobbyText(eventCard.transform,eventTime,17,202,326,36,18,tint:new Color(1,.88f,.33f));

            LobbyText(page,(game.OutfitFor(game.LocalPlayerId)?.body=="body_mallow"?"MALLOW":"CLOUD")+" · "+GameCatalog.PaintNames[game.AppearancePaint],552,663,496,38,24);
            var progress=LobbyButton(page,"",30,749,393,117,lobbyPurple,OpenLobbyProfile);progress.name="Progress";
            LobbyIcon(progress.transform,7,7,6,110);LobbyText(progress.transform,"COURIER ROAD",116,12,260,35,25);
            LobbyText(progress.transform,account!=null?"LEVEL "+(1+account.xp/250)+"  ·  "+(account.xp%250)+" / 250 XP":"YOUR ADVENTURE STARTS HERE",119,52,252,24,15);
            Box(progress.transform,123,89,244,10,new Color(.19f,.11f,.40f));
            if(account!=null)Box(progress.transform,123,89,Mathf.Max(3,244*(account.xp%250/250f)),10,lobbyYellow);
            LobbyBottom("EVENTS",5,455,OpenEvents);
            LobbyBottom("GRAND PRIX",4,694,()=>{lobbyMode=LobbyMode.GrandPrix;CourseSelect();});
            LobbyBottom("CUSTOM",3,933,OpenClub);
            string mode=lobbyMode==LobbyMode.Teams?"TEAMS · ONLINE":lobbyMode==LobbyMode.Endless?"ENDLESS BLOCKS":lobbyMode==LobbyMode.Classic?"CLASSIC · ONLINE":lobbyMode==LobbyMode.Practice?"PRACTICE":lobbyMode==LobbyMode.GrandPrix?"GRAND PRIX":"PRIVATE PARTY";
            LobbyButton(page,mode+"  ›",1193,686,374,53,lobbyBlue,ModeHub,22);
            LobbyButton(page,"PLAY",1193,755,374,112,lobbyYellow,PlayLobbyMode,60);
            RefreshLobbyData();
        }
        void LobbyBottom(string title,int icon,float x,Action action)
        {
            var button=LobbyButton(page,"",x,776,215,89,lobbyBlue,action);button.name=title;
            LobbyIcon(button.transform,icon,69,-49,83);LobbyText(button.transform,title,7,35,201,43,25);
        }
        void PlayLobbyMode()
        {
            if(lobbyMode==LobbyMode.Endless)EndlessSetup();
            else if(lobbyMode==LobbyMode.Classic||lobbyMode==LobbyMode.Teams)ServiceAction(async()=>{await service.Queue(lobbyMode==LobbyMode.Teams?"teams":"knockout");},PartyScreen);
            else if(lobbyMode==LobbyMode.Party)OpenClub();
            else if(lobbyMode==LobbyMode.GrandPrix)game.StartMatch(PlayMode.GrandPrix,selectedCourse,selectedBots,selectedRounds);
            else game.StartMatch(PlayMode.Practice,selectedCourse,selectedBots);
        }
        void ModeHub()
        {
            Clear();Box(page,0,0,1600,900,new Color(.06f,.23f,.45f));
            LobbyButton(page,"‹ BACK",35,30,175,65,lobbyBlue,Home,25);LobbyText(page,"LET’S PLAY!",455,38,690,72,52);
            string[] titles={"CLASSIC","TEAMS","PRIVATE PARTY","PRACTICE","GRAND PRIX","ENDLESS BLOCKS"};
            string[] details={"Online knockout rounds.\nRace, qualify, and be the last one standing.","Online · 4 squads of 4.\nQualify in a team race, then survive the blocks together.","Create or join with a party code.\nChoose maps, abilities, and bot fill.","Pick a course and learn every shortcut.\nPlay solo or add bots.","Score points across a playlist.\nChoose rounds and bot opponents.","Keep dodging waves until you fall.\nBeat your survival time."};
            var modes=new[]{LobbyMode.Classic,LobbyMode.Teams,LobbyMode.Party,LobbyMode.Practice,LobbyMode.GrandPrix,LobbyMode.Endless};
            int[] icons={4,2,3,1,7,5};
            for(int i=0;i<modes.Length;i++) {
                var choice=modes[i];float x=50+(i%3)*505,y=156+(i/3)*347;
                var card=LobbyButton(page,"",x,y,485,315,i<2?lobbyPurple:lobbyBlue,()=>{
                    lobbyMode=choice;
                    if(choice==LobbyMode.Practice||choice==LobbyMode.GrandPrix)CourseSelect();
                    else if(choice==LobbyMode.Endless)EndlessSetup();else Home();
                });
                card.name=titles[i];LobbyIcon(card.transform,icons[i],17,18,100);
                LobbyText(card.transform,titles[i],125,32,340,61,32,TextAnchor.MiddleLeft);
                var detail=Label(card.transform,details[i],28,136,429,108,25,Color.white);detail.alignment=TextAnchor.UpperLeft;
                LobbyText(card.transform,lobbyMode==choice?"SELECTED":"SELECT  ›",28,261,429,39,24,TextAnchor.MiddleLeft,tint:lobbyYellow);
            }
        }

        int endlessBots;
        void EndlessSetup() {
            Clear();game.FrameShowcase(false);
            LobbyButton(page,"‹ BACK",35,30,175,65,lobbyBlue,ModeHub,25);
            LobbyText(page,"PARCEL PANIC ENDLESS",45,155,860,90,48);
            LobbyText(page,"HOW LONG CAN YOU LAST?",60,261,830,50,30,tint:lobbyYellow);
            var info=LobbyPlate(page,65,345,800,270,lobbyBlue,"Endless rules");
            Label(info,"Dodge, jump, and dive through endless block waves.\n\nThe last survivor keeps playing. Your timer stops when you fall.",32,30,736,205,28,Color.white);
            LobbyText(page,"PERSONAL BEST ON THIS DEVICE  /  "+MatchDirector.SurvivalTime(game.Profile.endlessBestTicks),65,648,800,48,23);
            LobbyButton(page,"BOTS / "+endlessBots,65,740,285,80,lobbyBlue,()=>{endlessBots=endlessBots==0?7:endlessBots==7?15:endlessBots==15?31:0;EndlessSetup();},27);
            LobbyButton(page,"START RUN",380,740,485,80,lobbyYellow,()=>{lobbyMode=LobbyMode.Endless;game.StartMatch(PlayMode.Endless,4,endlessBots);},35);
            LobbyText(page,"Play together: Private Party → Route → Endless",65,845,850,35,20);
        }
        void EndlessPodium() {
            Clear();var panel=LobbyPlate(page,230,120,1140,660,lobbyBlue,"Endless results");
            LobbyText(panel,"ENDLESS RUN COMPLETE",35,32,1070,75,49);
            LobbyText(panel,MatchDirector.SurvivalTime(game.SurvivalTicks(game.LocalPlayerId)),35,130,1070,105,75,tint:lobbyYellow);
            LobbyText(panel,"YOUR SURVIVAL TIME",35,238,1070,40,24);
            string board=string.Join("\n",game.EndlessOrder().Take(3).Select((id,i)=>(i+1)+". "+game.NameOf(id)+"  /  "+MatchDirector.SurvivalTime(game.SurvivalTicks(id))));
            Label(panel,board,90,300,960,130,27,Color.white,TextAnchor.MiddleCenter);
            LobbyText(panel,game.IsOnline?"PRIVATE PARTY · NO ONLINE REWARDS":"DEVICE BEST  /  "+MatchDirector.SurvivalTime(game.Profile.endlessBestTicks),35,450,1070,50,24);
            LobbyButton(panel,"HOME",70,542,340,75,lobbyBlue,game.GoHome,29);
            if(!game.IsOnline)LobbyButton(panel,"TRY AGAIN",455,542,615,75,lobbyYellow,()=>game.StartMatch(PlayMode.Endless,4,endlessBots),32);
            else LobbyText(panel,"Return to your party to play again.",455,542,615,75,24);
        }
        void OpenLobbyProfile()=>ServiceAction(()=>System.Threading.Tasks.Task.CompletedTask,LobbyProfileScreen);
        void LobbyProfileScreen()
        {
            FullPage("YOUR ADVENTURE","Your progress comes from verified online matches.");
            var p=service.Profile;
            LobbyText(page,p.name,75,298,1370,78,55,TextAnchor.MiddleLeft);
            LobbyText(page,"LEVEL "+(1+p.xp/250),75,410,450,65,38,TextAnchor.MiddleLeft);
            Label(page,p.xp+" XP TOTAL\n"+(250-p.xp%250)+" XP TO THE NEXT LEVEL",78,495,470,110,25,cream);
            LobbyText(page,p.matches+" MATCHES",660,410,720,65,37,TextAnchor.MiddleLeft);
            LobbyText(page,p.wins+" WINS",660,497,720,65,37,TextAnchor.MiddleLeft);
            LobbyButton(page,"CHANGE NAME",1050,730,445,65,lobbyBlue,()=>NicknameScreen(LobbyProfileScreen),26);
        }
        async void RefreshLobbyData()
        {
            if(Application.isBatchMode&&Environment.GetEnvironmentVariable("TC_LOBBY_CONNECT")!="1")return;
            if(serviceBusy||Time.unscaledTime<nextLobbyRefresh)return;
            nextLobbyRefresh=Time.unscaledTime+60;serviceBusy=true;int view=navigationVersion;
            try { await ConnectService();await LoadEvents();lobbyStatus="CONNECTED"; }
            catch(OperationCanceledException) { }
            catch(Exception) {lobbyStatus=service?.NeedsSessionRecovery==true?"SIGN IN TO CONTINUE":"TAP TO CONNECT";}
            finally {
                serviceBusy=false;
                if(!destroyed&&view==navigationVersion&&servicePage==ServicePage.Lobby)Home();
            }
        }
    }
}

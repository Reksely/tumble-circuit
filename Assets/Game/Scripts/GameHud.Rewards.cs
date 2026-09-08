using System;
using System.Linq;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.UI;

namespace TumbleCircuit
{
    public sealed partial class GameHud
    {
        PassResponse seasonPass;
        MissionsResponse missions;
        int passPage,eventPage;
        string missionPeriod="daily";
        static string TimeLeft(string value,DateTime now)
        {
            if(!DateTime.TryParse(value,null,System.Globalization.DateTimeStyles.RoundtripKind,out var end))return "";
            var delta=end.ToUniversalTime()-now.ToUniversalTime();
            return delta.TotalSeconds<=0?"ENDED":delta.TotalDays>=1?Mathf.CeilToInt((float)delta.TotalDays)+"d":delta.TotalHours>=1?Mathf.CeilToInt((float)delta.TotalHours)+"h":Mathf.Max(1,Mathf.CeilToInt((float)delta.TotalMinutes))+"m";
        }
        void RewardBar(Transform parent,float x,float y,float width,int value,int target)
        {
            Box(parent,x,y,width,14,new Color(.07f,.18f,.35f));
            if(value>0)Box(parent,x,y,width*Mathf.Clamp01(value/(float)Mathf.Max(1,target)),14,mint);
        }
        void RewardPicture(Transform parent,string cosmetic,float x,float y,float size)
        {
            var item=serviceCatalog?.cosmetics?.FirstOrDefault(c=>c.id==cosmetic);
            if(item==null){
                var coin=Box(parent,x+size*.16f,y+size*.14f,size*.68f,size*.68f,new Color(.95f,.55f,.03f));coin.GetComponent<RoundedPanel>().Radius=size;
                var face=Box(coin,size*.045f,size*.035f,size*.59f,size*.59f,lobbyYellow);face.GetComponent<RoundedPanel>().Radius=size;
                LobbyText(face,"B",0,-size*.01f,size*.59f,size*.59f,Mathf.RoundToInt(size*.40f),tint:new Color(1,.95f,.6f));return;
            }
            if(!thumbnails)thumbnails=gameObject.AddComponent<CosmeticThumbnails>();
            var image=Rect(parent,x,y,size,size,"Reward "+cosmetic).gameObject.AddComponent<RawImage>();image.raycastTarget=false;
            thumbnails.Show(item,CourierWardrobe.FromProfile(service.Profile),image);
        }
        void OpenPass()=>ServiceAction(async()=>{seasonPass=await service.Pass();serviceCatalog=await service.Catalog();passPage=Mathf.Clamp(seasonPass.level/4,0,2);},PassScreen);
        void PassScreen()
        {
            PartyHeader("GARDEN PASS",Home);servicePage=ServicePage.Pass;
            var p=seasonPass;if(p==null)return;
            var hero=LobbyPlate(page,40,128,1520,158,lobbyPurple,"Season progress");
            PartyPortrait(hero,CourierWardrobe.FromProfile(service.Profile),13,-4,160);
            LobbyText(hero,"LEVEL "+p.level,181,16,490,55,38,TextAnchor.MiddleLeft);
            LobbyText(hero,p.xp+" / 1800 XP",186,78,440,35,22,TextAnchor.MiddleLeft);
            RewardBar(hero,185,125,650,p.xp,1800);
            DateTime.TryParse(p.serverTime,out var now);
            LobbyText(hero,"ENDS IN "+TimeLeft(p.endsAt,now),1005,15,475,37,22,TextAnchor.MiddleRight);
            if(p.premium)LobbyText(hero,"PREMIUM UNLOCKED",950,74,530,61,29,tint:lobbyYellow);
            else LobbyButton(hero,"UNLOCK · "+p.cost+" BOLTS",974,76,506,59,lobbyYellow,PassUnlockScreen,25);
            LobbyText(page,"FREE",43,341,165,47,28,tint:mint);
            LobbyText(page,"PREMIUM",43,582,169,47,25,tint:lobbyYellow);
            for(int i=0;i<4&&passPage*4+i<p.tiers.Length;i++) {
                var tier=p.tiers[passPage*4+i];float x=228+i*330;
                LobbyText(page,"LEVEL "+tier.tier,x,297,305,43,25,tint:p.xp>=tier.xp?lobbyYellow:Color.white);
                PassReward(tier,false,x,346,305,181);
                PassReward(tier,true,x,550,305,252);
            }
            LobbyButton(page,"‹",230,816,83,58,lobbyBlue,()=>{passPage--;PassScreen();},32).interactable=passPage>0;
            LobbyText(page,(passPage+1)+" / 3",342,822,320,47,23);
            LobbyButton(page,"›",685,816,83,58,lobbyBlue,()=>{passPage++;PassScreen();},32).interactable=passPage<2;
            LobbyButton(page,"MISSIONS",1175,816,373,58,lobbyBlue,OpenMissions,26);
        }
        void PassReward(PassTier tier,bool premium,float x,float y,float width,float height)
        {
            bool earned=seasonPass.xp>=tier.xp,claimed=premium?tier.premiumClaimed:tier.freeClaimed;
            var panel=LobbyPlate(page,x,y,width,height,premium?new Color(.48f,.24f,.70f):new Color(.15f,.43f,.69f),"Tier "+tier.tier+(premium?" premium":" free"));
            var frame=panel.GetComponent<LobbyPanel>();
            frame.Border=premium?new Color(.94f,.68f,.27f):new Color(.39f,.79f,.88f);frame.BorderWidth=3;
            if(claimed)LobbyText(panel,"✓",width-54,7,43,39,29,tint:mint);
            string item=premium?tier.cosmetic:null;
            float size=premium?143:111;
            RewardPicture(panel,item,(width-size)/2,0,size);
            string itemName=serviceCatalog?.cosmetics?.FirstOrDefault(c=>c.id==item)?.name;
            if(!string.IsNullOrEmpty(itemName))LobbyText(panel,itemName.ToUpperInvariant(),8,143,width-16,29,20);
            LobbyText(panel,(premium?tier.premiumBolts:tier.freeBolts)+" BOLTS",8,premium?170:98,width-16,25,23,tint:lobbyYellow);
            string status=claimed?"CLAIMED":!earned?tier.xp+" XP":premium&&!seasonPass.premium?"PREMIUM":"CLAIM";
            var button=LobbyButton(panel,status,13,height-54,width-26,43,claimed?lobbyBlue:earned&&(!premium||seasonPass.premium)?lobbyYellow:lobbyBlue,()=>ServiceAction(async()=>{
                await service.ClaimPass(seasonPass.season,tier.tier,premium?"premium":"free");seasonPass=await service.Pass();
            },PassScreen),22);
            button.interactable=!claimed&&earned&&(!premium||seasonPass.premium);
        }
        void PassUnlockScreen()
        {
            PartyHeader("PREMIUM PASS",PassScreen);servicePage=ServicePage.Pass;
            var card=LobbyPlate(page,310,154,980,618,lobbyPurple,"Premium preview");
            LobbyText(card,"MAKE IT A GARDEN PARTY",40,29,900,65,39);
            string[] items={"paint_lilac","head_orbit","back_jets","head_crown"};
            for(int i=0;i<4;i++)RewardPicture(card,items[i],38+i*238,126,190);
            LobbyText(card,"12 REWARDS · COSMETICS + BOLTS",35,330,910,55,29,tint:lobbyYellow);
            LobbyText(card,"Play to unlock each level. Owned cosmetics give 80 extra bolts.",45,408,890,57,22);
            LobbyButton(card,"UNLOCK · "+seasonPass.cost+" BOLTS",215,505,550,73,lobbyYellow,()=>ServiceAction(async()=>{
                await service.UnlockPass(seasonPass.season);seasonPass=await service.Pass();
            },PassScreen),29);
        }
        void OpenMissions()=>ServiceAction(async()=>{missions=await service.Missions();},MissionsScreen);
        void MissionsScreen()
        {
            PartyHeader("MISSIONS",Home);servicePage=ServicePage.Missions;
            LobbyButton(page,"DAILY",50,129,330,67,missionPeriod=="daily"?lobbyYellow:lobbyBlue,()=>{missionPeriod="daily";MissionsScreen();},28);
            LobbyButton(page,"WEEKLY",400,129,330,67,missionPeriod=="weekly"?lobbyYellow:lobbyBlue,()=>{missionPeriod="weekly";MissionsScreen();},28);
            var rows=(missions?.missions??Array.Empty<MissionItem>()).Where(m=>m.period==missionPeriod).ToArray();
            DateTime.TryParse(missions?.serverTime,out var now);
            LobbyText(page,rows.Length>0?"REFRESHES IN "+TimeLeft(rows[0].endsAt,now):"",1025,140,515,46,22,TextAnchor.MiddleRight,tint:mint);
            for(int i=0;i<rows.Length;i++) {
                var m=rows[i];var card=LobbyPlate(page,50,226+i*184,1500,165,lobbyBlue,"Mission "+m.id);
                var emblem=LobbyPlate(card,17,17,127,126,m.metric=="wins"?lobbyPurple:new Color(.11f,.57f,.66f),"Mission emblem");
                LobbyIcon(emblem,m.metric=="wins"?4:m.metric=="matches"?3:7,2,1,122);
                LobbyText(card,m.title.ToUpperInvariant(),166,14,690,52,31,TextAnchor.MiddleLeft);
                RewardBar(card,172,89,610,m.progress,m.target);
                LobbyText(card,m.progress+" / "+m.target,797,72,120,41,23);
                RewardPicture(card,null,933,22,66);
                LobbyText(card,m.bolts.ToString(),1007,25,165,43,30,TextAnchor.MiddleLeft,tint:lobbyYellow);
                LobbyText(card,"+"+m.xp+" XP",944,88,226,33,22);
                var claim=LobbyButton(card,m.claimed?"CLAIMED":m.progress>=m.target?"CLAIM":"PLAY",1204,53,269,65,m.claimed?lobbyBlue:lobbyYellow,()=>{
                    if(m.progress<m.target){lobbyMode=LobbyMode.Classic;PlayLobbyMode();return;}
                    ServiceAction(async()=>{await service.ClaimMission(m.key);missions=await service.Missions();},MissionsScreen);
                },26);claim.interactable=!m.claimed;
            }
            LobbyText(page,"ONLINE MATCHES",56,816,750,54,21,TextAnchor.MiddleLeft,tint:mint);
            LobbyButton(page,"GARDEN PASS",1150,815,400,62,lobbyPurple,OpenPass,27);
        }
        void EventsScreen()
        {
            PartyHeader("EVENTS",Home);servicePage=ServicePage.Events;
            var events=serviceEvents?.events??Array.Empty<EventItem>();
            var now=eventServerTime.AddSeconds(Time.realtimeSinceStartupAsDouble-eventsReceivedAt);
            nextEventBoundary=double.PositiveInfinity;
            foreach(var e in events)foreach(var raw in new[]{e.starts_at,e.ends_at})if(DateTime.TryParse(raw,out var date)&&date.ToUniversalTime()>now)
                nextEventBoundary=Math.Min(nextEventBoundary,Time.realtimeSinceStartupAsDouble+(date.ToUniversalTime()-now).TotalSeconds);
            eventPage=Mathf.Clamp(eventPage,0,Mathf.Max(0,(events.Length-1)/3));
            for(int i=0;i<3&&eventPage*3+i<events.Length;i++) {
                var e=events[eventPage*3+i];var card=LobbyPlate(page,50+i*506,146,482,623,lobbyPurple,"Event "+e.id);
                var art=Rect(card,12,12,458,258,"Event course").gameObject.AddComponent<RawImage>();art.raycastTarget=false;
                int map=e.playlist!=null&&e.playlist.Length>0?Mathf.Clamp(e.playlist[0],0,GameCatalog.Courses.Length-1):0;
                art.texture=Resources.Load<Texture2D>("CourseCards/Course"+map);
                // Character-led key art uses the actual original game models and outfits.
                // Portraits share the thumbnail cache rather than adding live scene cameras.
                art.color=new Color(.80f,.87f,.96f);
                var wash=Rect(card,12,145,458,125,"Event art shade").gameObject.AddComponent<LobbyPanel>();
                wash.Top=new Color(.13f,.15f,.39f,0);wash.Bottom=new Color(.13f,.15f,.39f,.75f);wash.BorderWidth=0;wash.Radius=0;wash.raycastTarget=false;
                PartyPortrait(card,new EquippedSlots{body="body_cloud",paint="paint_lilac",head="head_orbit"},12,80,185,CourierPose.Jump);
                PartyPortrait(card,new EquippedSlots{body="body_mallow",paint="paint_tangerine",head="head_captain"},283,77,185,CourierPose.Celebrate);
                PartyPortrait(card,CourierWardrobe.FromProfile(service.Profile),111,35,254,CourierPose.Celebrate);
                DateTime.TryParse(e.starts_at,out var start);DateTime.TryParse(e.ends_at,out var end);
                bool upcoming=start.ToUniversalTime()>now,ended=end.ToUniversalTime()<=now,claimed=!string.IsNullOrEmpty(e.claimed_at);
                var badge=LobbyPlate(card,23,24,230,38,lobbyBlue,"Event countdown");
                LobbyText(badge,(upcoming?"STARTS IN ":"ENDS IN ")+TimeLeft(upcoming?e.starts_at:e.ends_at,now),3,0,224,38,19);
                LobbyText(card,e.title.ToUpperInvariant(),18,285,446,60,31);
                string objective=e.metric=="wins"?"WIN ":e.metric=="finishes"?"FINISH ":"PLAY ";
                LobbyText(card,objective+e.target+" MATCH"+(e.target==1?"":"ES"),21,355,440,37,23);
                RewardBar(card,30,419,332,e.progress,e.target);
                LobbyText(card,Math.Min(e.progress,e.target)+" / "+e.target,365,402,89,40,20);
                RewardPicture(card,e.reward_cosmetic,35,446,78);
                string rewardName=serviceCatalog?.cosmetics?.FirstOrDefault(c=>c.id==e.reward_cosmetic)?.name;
                LobbyText(card,e.reward_bolts+" BOLTS",126,448,328,38,25,tint:lobbyYellow);
                if(!string.IsNullOrEmpty(rewardName))LobbyText(card,rewardName.ToUpperInvariant(),126,484,328,31,18);
                var action=LobbyButton(card,upcoming?"COMING SOON":ended?"ENDED":!claimed&&e.progress>=e.target?"CLAIM":"PLAY",25,541,432,62,lobbyYellow,()=>{
                    if(!claimed&&e.progress>=e.target)ServiceAction(async()=>{await service.Claim(e.id);await LoadEvents();},EventsScreen);
                    else ServiceAction(async()=>{await service.QueueEvent(e.id);},PartyScreen);
                },29);action.interactable=!upcoming&&!ended;
                if(claimed)LobbyText(card,"REWARD CLAIMED",23,505,436,29,16,tint:mint);
            }
            if(events.Length==0){LobbyText(page,"MORE EVENTS SOON",290,345,1020,85,48);LobbyButton(page,"LET’S PLAY",535,509,530,83,lobbyYellow,ModeHub,35);}
            if(events.Length>3) {
                LobbyButton(page,"‹",50,815,100,60,lobbyBlue,()=>{eventPage--;EventsScreen();},30).interactable=eventPage>0;
                LobbyText(page,(eventPage+1)+" / "+Mathf.CeilToInt(events.Length/3f),168,815,280,60,25);
                LobbyButton(page,"›",464,815,100,60,lobbyBlue,()=>{eventPage++;EventsScreen();},30).interactable=(eventPage+1)*3<events.Length;
            }
            LobbyButton(page,"MISSIONS",1160,815,388,60,lobbyBlue,OpenMissions,27);
        }
    }
}

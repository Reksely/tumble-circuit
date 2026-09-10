using System;
using System.Collections.Generic;
using System.Linq;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.UI;

namespace TumbleCircuit
{
    public sealed partial class GameHud
    {
        ClaimSummary lastClaim;
        // Never claim everything was collected when some of it was not. A partial batch
        // keeps what it granted, so the message reports that honestly.
        string ClaimMessage(string what)
        {
            if(lastClaim==null)return what+" collected!";
            if(lastClaim.complete)return lastClaim.claimed>0?what+" collected!":what+" were already collected.";
            return lastClaim.claimed>0
                ? what+" partly collected. "+lastClaim.claimed+" granted, "+lastClaim.failed+" could not be claimed yet."
                : what+" could not be collected. Please try again.";
        }
        PassResponse seasonPass;
        MissionsResponse missions;
        int passPage,eventPage;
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
            int ready=p.tiers.Count(t=>p.xp>=t.xp&&(!t.freeClaimed||!t.premiumClaimed));
            var next=p.tiers.FirstOrDefault(t=>t.xp>p.xp);
            var hero=LobbyPlate(page,40,128,1520,158,lobbyPurple,"Season progress");
            var featured=p.tiers.FirstOrDefault(t=>!string.IsNullOrEmpty(t.cosmetic)&&!t.premiumClaimed)??p.tiers.LastOrDefault(t=>!string.IsNullOrEmpty(t.cosmetic));
            RewardPicture(hero,featured?.cosmetic,8,-3,160);
            LobbyText(hero,next==null?"GARDEN COMPLETE":"LEVEL "+p.level,181,16,650,55,38,TextAnchor.MiddleLeft);
            LobbyText(hero,next==null?"ALL 12 LEVELS EARNED":(next.xp-p.xp)+" XP TO LEVEL "+next.tier,186,78,650,35,22,TextAnchor.MiddleLeft);
            RewardBar(hero,185,125,650,next==null?150:p.xp-(next.xp-150),150);
            DateTime.TryParse(p.serverTime,out var now);
            LobbyText(hero,"ENDS IN "+TimeLeft(p.endsAt,now),1005,15,475,37,22,TextAnchor.MiddleRight);
            LobbyText(hero,"ALL REWARDS · PLAY TO EARN",894,85,590,44,24,tint:lobbyYellow);
            RewardBar(page,218,329,1155,Mathf.Clamp(p.xp-passPage*600-150,0,450),450);
            for(int i=0;i<4&&passPage*4+i<p.tiers.Length;i++) {
                var tier=p.tiers[passPage*4+i];
                var marker=Box(page,195+i*385,310,54,54,p.xp>=tier.xp?lobbyYellow:lobbyBlue);marker.GetComponent<RoundedPanel>().Radius=27;
                LobbyText(marker,tier.tier.ToString(),0,0,54,54,25);
                PassReward(tier,40+i*385,385,365,391);
            }
            LobbyButton(page,"‹",42,812,85,62,lobbyBlue,()=>{passPage--;PassScreen();},32).interactable=passPage>0;
            LobbyText(page,(passPage+1)+" / 3",146,819,220,47,23);
            LobbyButton(page,"›",383,812,85,62,lobbyBlue,()=>{passPage++;PassScreen();},32).interactable=passPage<2;
            LobbyButton(page,ready>0?"COLLECT "+ready+" REWARD"+(ready==1?"":"S"):"KEEP GROWING",533,812,570,62,ready>0?lobbyYellow:lobbyBlue,
                ()=>ServiceAction(async()=>{lastClaim=await service.ClaimReadyPass();seasonPass=await service.Pass();},()=>{PassScreen();Toast(ClaimMessage("Garden rewards"));}),25).interactable=ready>0;
            LobbyButton(page,"MISSIONS",1175,812,373,62,lobbyYellow,OpenMissions,26);
        }
        void PassReward(PassTier tier,float x,float y,float width,float height)
        {
            bool earned=seasonPass.xp>=tier.xp,claimed=tier.freeClaimed&&tier.premiumClaimed;
            bool cosmetic=!string.IsNullOrEmpty(tier.cosmetic);
            var panel=LobbyPlate(page,x,y,width,height,cosmetic?lobbyPurple:lobbyBlue,"Garden reward "+tier.tier);
            var frame=panel.GetComponent<LobbyPanel>();
            frame.Border=claimed?mint:earned?lobbyYellow:new Color(.39f,.79f,.88f);frame.BorderWidth=3;
            LobbyText(panel,"LEVEL "+tier.tier,14,12,width-28,46,28,tint:earned?lobbyYellow:Color.white);
            RewardPicture(panel,tier.cosmetic,(width-170)/2,51,170);
            string itemName=serviceCatalog?.cosmetics?.FirstOrDefault(c=>c.id==tier.cosmetic)?.name;
            LobbyText(panel,cosmetic?(itemName??"NEW LOOK").ToUpperInvariant():"GARDEN REWARD",12,224,width-24,38,23);
            int bolts=(tier.freeClaimed?0:tier.freeBolts)+(tier.premiumClaimed?0:tier.premiumBolts);
            LobbyText(panel,claimed?"COLLECTED":"+"+bolts+" BOLTS",12,269,width-24,34,25,tint:claimed?mint:lobbyYellow);
            var button=LobbyButton(panel,claimed?"CLAIMED":earned?"CLAIM":tier.xp+" XP",18,height-79,width-36,59,
                claimed?lobbyBlue:earned?lobbyYellow:lobbyBlue,()=>ServiceAction(async()=>{
                    // Keep the two existing idempotent ledger claims, presented as one
                    // free reward. A retry safely resumes if a request was interrupted.
                    string season=seasonPass.season;
                    if(!tier.freeClaimed)await service.ClaimPass(season,tier.tier,"free");
                    if(!tier.premiumClaimed)await service.ClaimPass(season,tier.tier,"premium");
                    seasonPass=await service.Pass();
                },PassScreen),25);
            button.interactable=earned&&!claimed;
        }
        void OpenMissions()=>ServiceAction(async()=>{missions=await service.Missions();},MissionsScreen);
        void MissionsScreen()
        {
            PartyHeader("MISSIONS",Home);servicePage=ServicePage.Missions;
            DateTime.TryParse(missions?.serverTime,out var now);
            for(int section=0;section<2;section++) {
                string period=section==0?"daily":"weekly";
                var rows=(missions?.missions??Array.Empty<MissionItem>()).Where(m=>m.period==period).ToArray();
                float x=40+section*790;
                LobbyText(page,(section==0?"DAILY":"WEEKLY")+"  "+rows.Count(m=>m.claimed)+" / "+rows.Length,x+5,131,365,53,30,TextAnchor.MiddleLeft);
                LobbyText(page,rows.Length>0?TimeLeft(rows[0].endsAt,now)+" LEFT":"",x+390,141,360,37,21,TextAnchor.MiddleRight,tint:mint);
                for(int i=0;i<rows.Length;i++)MissionRow(rows[i],x,211+i*173,750);
            }
            LobbyButton(page,"PLAY",40,812,360,65,lobbyYellow,PlayLobbyMode,32);
            int ready=(missions?.missions??Array.Empty<MissionItem>()).Count(m=>!m.claimed&&m.progress>=m.target);
            LobbyButton(page,ready>0?"COLLECT "+ready+" REWARD"+(ready==1?"":"S"):"PLAY TO MAKE PROGRESS",449,812,623,65,ready>0?lobbyYellow:lobbyBlue,
                ()=>ServiceAction(async()=>{lastClaim=await service.ClaimReadyMissions();missions=await service.Missions();},()=>{MissionsScreen();Toast(ClaimMessage("Mission rewards"));}),24).interactable=ready>0;
            LobbyButton(page,"GARDEN PASS",1125,812,425,65,lobbyPurple,OpenPass,28);
        }
        void MissionRow(MissionItem m,float x,float y,float width)
        {
            bool ready=m.progress>=m.target;
            var card=LobbyPlate(page,x,y,width,151,m.claimed?new Color(.16f,.36f,.48f):ready?new Color(.24f,.57f,.55f):lobbyBlue,"Mission "+m.id);
            if(ready&&!m.claimed){card.GetComponent<LobbyPanel>().Border=lobbyYellow;card.GetComponent<LobbyPanel>().BorderWidth=3;}
            LobbyIcon(card,m.metric=="wins"?4:m.metric=="matches"?3:7,12,25,84);
            LobbyText(card,m.title.ToUpperInvariant(),112,14,435,40,27,TextAnchor.MiddleLeft);
            RewardBar(card,115,82,350,m.progress,m.target);
            LobbyText(card,m.progress+" / "+m.target,120,105,340,27,18);
            LobbyText(card,"+"+m.xp+" XP",548,13,187,35,25,tint:lobbyYellow);
            LobbyText(card,"+"+m.bolts+" BOLTS",548,47,187,28,18);
            if(m.claimed)LobbyText(card,"✓",579,81,124,50,35,tint:mint);
            else if(ready)LobbyButton(card,"CLAIM",543,88,189,47,lobbyYellow,()=>ServiceAction(async()=>{
                await service.ClaimMission(m.key);missions=await service.Missions();
            },MissionsScreen),23);
        }
        // Countdown badges tick every second from the server-anchored clock, as the Play lineup does.
        readonly List<(Text clock,string prefix,string until)> eventClocks=new List<(Text,string,string)>();
        float nextEventTick;
        static string Countdown(string value,DateTime now)
        {
            if(!DateTime.TryParse(value,null,System.Globalization.DateTimeStyles.RoundtripKind,out var end))return "";
            var delta=end.ToUniversalTime()-now.ToUniversalTime();
            if(delta.TotalSeconds<=0)return "ENDED";
            return delta.TotalDays>=1?(int)delta.TotalDays+"d "+delta.Hours+"h":delta.TotalHours>=1?delta.Hours+"h "+delta.Minutes+"m":delta.Minutes+"m "+delta.Seconds+"s";
        }
        Text EventClock(Transform parent,string prefix,string until,DateTime now,float x,float y,float w,float h,int size)
        {
            var clock=LobbyText(parent,prefix+Countdown(until,now),x,y,w,h,size);eventClocks.Add((clock,prefix,until));return clock;
        }
        void TickEvents()
        {
            if(Time.unscaledTime<nextEventTick)return;nextEventTick=Time.unscaledTime+1;
            var now=ServerNow();
            foreach(var c in eventClocks)if(c.clock)c.clock.text=c.prefix+Countdown(c.until,now);
        }
        static string EventObjective(EventItem e)=>(e.metric=="wins"?"WIN ":e.metric=="finishes"?"FINISH ":"PLAY ")+e.target+" MATCH"+(e.target==1?"":"ES");
        void EventsScreen()
        {
            PartyHeader("EVENTS",Home);servicePage=ServicePage.Events;eventClocks.Clear();
            var all=serviceEvents?.events??Array.Empty<EventItem>();
            // Today's set leads; longer one-off events still running follow, as the server orders them.
            var events=all.Where(e=>e.daily).Concat(all.Where(e=>!e.daily)).ToArray();
            var now=ServerNow();
            nextEventBoundary=double.PositiveInfinity;
            foreach(var e in events)foreach(var raw in new[]{e.starts_at,e.ends_at})if(DateTime.TryParse(raw,out var date)&&date.ToUniversalTime()>now)
                nextEventBoundary=Math.Min(nextEventBoundary,Time.realtimeSinceStartupAsDouble+(date.ToUniversalTime()-now).TotalSeconds);
            const int cardsPerPage=2;
            eventPage=Mathf.Clamp(eventPage,0,Mathf.Max(0,(events.Length-1)/cardsPerPage));
            int visible=Mathf.Min(cardsPerPage,Mathf.Max(0,events.Length-eventPage*cardsPerPage));
            NextRewardPanel(events,now);
            const float cardWidth=590, gap=30, railLeft=350, railWidth=1210;
            float eventStart=railLeft+(railWidth-(visible*cardWidth+Mathf.Max(0,visible-1)*gap))/2f;
            for(int i=0;i<visible;i++)EventCard(events[eventPage*cardsPerPage+i],eventStart+i*(cardWidth+gap),now);
            if(events.Length==0){LobbyText(page,"NEW EVENTS EVERY DAY",railLeft,345,railWidth,85,44);LobbyButton(page,"LET’S PLAY",690,509,530,83,lobbyYellow,ModeHub,35);}
            if(events.Length>cardsPerPage) {
                LobbyButton(page,"‹",railLeft,815,100,60,lobbyBlue,()=>{eventPage--;EventsScreen();},30).interactable=eventPage>0;
                LobbyText(page,(eventPage+1)+" / "+Mathf.CeilToInt(events.Length/(float)cardsPerPage),468,815,280,60,25);
                LobbyButton(page,"›",764,815,100,60,lobbyBlue,()=>{eventPage++;EventsScreen();},30).interactable=(eventPage+1)*cardsPerPage<events.Length;
            }
            LobbyButton(page,"MISSIONS",1160,815,388,60,lobbyBlue,OpenMissions,27);
        }
        void EventCard(EventItem e,float x,DateTime now)
        {
            const float width=590, height=638;
            DateTime.TryParse(e.starts_at,out var start);DateTime.TryParse(e.ends_at,out var end);
            bool upcoming=start.ToUniversalTime()>now,ended=end.ToUniversalTime()<=now,claimed=!string.IsNullOrEmpty(e.claimed_at),ready=!claimed&&e.progress>=e.target;
            var card=LobbyPlate(page,x,142,width,height,upcoming?new Color(.30f,.31f,.57f):e.daily?lobbyPurple:new Color(.47f,.23f,.72f),"Event "+e.id);
            var art=Rect(card,12,12,566,214,"Event course").gameObject.AddComponent<RawImage>();art.raycastTarget=false;
            int map=e.playlist!=null&&e.playlist.Length>0?Mathf.Clamp(e.playlist[0],0,GameCatalog.Courses.Length-1):0;
            art.texture=Resources.Load<Texture2D>("CourseCards/Course"+map);
            // Crop the wide course image rather than stretching the landscape.
            if(art.texture) {
                float source=(float)art.texture.width/art.texture.height, target=566f/214;
                art.uvRect=source>target?new Rect((1-target/source)*.5f,0,target/source,1):new Rect(0,(1-source/target)*.5f,1,source/target);
            }
            art.color=upcoming?new Color(.71f,.78f,.90f):new Color(.91f,.95f,1);
            var wash=Rect(card,12,120,566,106,"Event art shade").gameObject.AddComponent<LobbyPanel>();
            wash.Top=new Color(.13f,.15f,.39f,0);wash.Bottom=new Color(.13f,.15f,.39f,.7f);wash.BorderWidth=0;wash.Radius=0;wash.raycastTarget=false;
            string featuredSkin=serviceCatalog?.cosmetics?.FirstOrDefault(c=>c.id==e.reward_cosmetic)?.slot=="body"?e.reward_cosmetic:e.daily?"skin_star":"skin_petaldream";
            PartyPortrait(card,new EquippedSlots{body=featuredSkin},346,-4,232,CourierPose.Celebrate);
            var badge=LobbyPlate(card,24,24,236,42,claimed?new Color(.19f,.52f,.47f):ended?new Color(.25f,.27f,.40f):lobbyBlue,"Event countdown");
            if(claimed||ended)LobbyText(badge,claimed?"COLLECTED":"ENDED",4,0,228,42,22);
            else EventClock(badge,upcoming?"IN ":"ENDS IN ",upcoming?e.starts_at:e.ends_at,now,4,0,228,42,22);
            var tag=Box(card,462,24,104,42,new Color(.07f,.15f,.30f,.92f));
            LobbyText(tag,e.daily?"TODAY":"LIMITED",3,0,98,42,18,tint:lobbyYellow);
            LobbyText(card,(e.title??"").ToUpperInvariant(),24,236,542,50,32,TextAnchor.MiddleLeft);
            LobbyText(card,EventObjective(e),24,290,380,38,26,TextAnchor.MiddleLeft);
            LobbyText(card,Math.Min(e.progress,e.target)+" / "+e.target,410,290,156,38,24,TextAnchor.MiddleRight,tint:ready?mint:Color.white);
            RewardBar(card,24,334,542,e.progress,e.target);
            var reward=LobbyPlate(card,24,360,542,104,new Color(.27f,.16f,.46f),"Event reward");
            RewardPicture(reward,e.reward_cosmetic,8,8,88);
            string rewardName=serviceCatalog?.cosmetics?.FirstOrDefault(c=>c.id==e.reward_cosmetic)?.name;
            LobbyText(reward,"+"+e.reward_bolts+" BOLTS",108,10,424,44,30,TextAnchor.MiddleLeft,tint:lobbyYellow);
            LobbyText(reward,string.IsNullOrEmpty(rewardName)?"PLAY TO EARN":"+ "+rewardName.ToUpperInvariant(),108,56,424,36,21,TextAnchor.MiddleLeft);
            var rounds=e.playlist??Array.Empty<int>();int shown=Mathf.Min(3,rounds.Length);
            float chipWidth=shown>0?(542-(shown-1)*8)/shown:542;
            for(int r=0;r<shown;r++) {
                var chip=Box(card,24+r*(chipWidth+8),476,chipWidth,56,new Color(.07f,.15f,.30f,.92f));
                int course=Mathf.Clamp(rounds[r],0,GameCatalog.Courses.Length-1);
                LobbyText(chip,"ROUND "+(r+1),4,3,chipWidth-8,20,14,tint:lobbyYellow);
                LobbyText(chip,GameCatalog.Courses[course].Name,4,22,chipWidth-8,30,17);
            }
            var action=LobbyButton(card,upcoming?"COMING SOON":ended?"ENDED":ready?"CLAIM":"ENTER",24,548,542,72,claimed?lobbyBlue:lobbyYellow,()=>{
                if(ready)ServiceAction(async()=>{await service.Claim(e.id);await LoadEvents();},EventsScreen);
                else ServiceAction(async()=>{await service.QueueEvent(e.id);},PartyScreen);
            },34);action.interactable=!upcoming&&!ended;
        }
        void NextRewardPanel(EventItem[] events,DateTime now)
        {
            var panel=LobbyPlate(page,40,142,280,638,lobbyBlue,"Next reward");
            LobbyText(panel,"NEXT REWARD",12,14,256,40,24);
            bool Open(EventItem e)=>string.IsNullOrEmpty(e.claimed_at)&&DateTime.TryParse(e.ends_at,out var end)&&end.ToUniversalTime()>now&&DateTime.TryParse(e.starts_at,out var start)&&start.ToUniversalTime()<=now;
            // The reward closest to being earned: one already complete first, then by progress.
            var next=events.Where(Open).OrderByDescending(e=>e.progress>=e.target).ThenByDescending(e=>e.progress/(float)Mathf.Max(1,e.target)).FirstOrDefault();
            var frame=Box(panel,40,64,200,200,new Color(.27f,.16f,.46f));frame.GetComponent<RoundedPanel>().Radius=24;
            if(next==null) {
                RewardPicture(frame,null,20,20,160);
                LobbyText(panel,"PLAY TO EARN",12,278,256,40,26,tint:lobbyYellow);
                LobbyText(panel,"EVERY REWARD IS EARNED BY PLAYING",16,322,248,60,18,tint:cream);
            } else {
                bool ready=next.progress>=next.target;
                RewardPicture(frame,next.reward_cosmetic,20,20,160);
                string rewardName=serviceCatalog?.cosmetics?.FirstOrDefault(c=>c.id==next.reward_cosmetic)?.name;
                LobbyText(panel,"+"+next.reward_bolts+" BOLTS",12,278,256,40,26,tint:lobbyYellow);
                LobbyText(panel,string.IsNullOrEmpty(rewardName)?(next.title??"").ToUpperInvariant():"+ "+rewardName.ToUpperInvariant(),16,320,248,34,19);
                RewardBar(panel,30,368,220,next.progress,next.target);
                LobbyText(panel,Math.Min(next.progress,next.target)+" / "+next.target,12,388,256,34,22,tint:ready?mint:Color.white);
                LobbyText(panel,EventObjective(next),12,424,256,32,17,tint:mint);
                if(ready)LobbyButton(panel,"CLAIM",24,468,232,56,lobbyYellow,()=>ServiceAction(async()=>{await service.Claim(next.id);await LoadEvents();},EventsScreen),24);
            }
            string reset=serviceEvents?.resetsAt;
            if(string.IsNullOrEmpty(reset))reset=events.FirstOrDefault(e=>e.daily)?.ends_at;
            LobbyText(panel,"TODAY’S EVENTS",12,556,256,30,18,tint:lobbyYellow);
            if(!string.IsNullOrEmpty(reset))EventClock(panel,"RESET IN ",reset,now,12,586,256,36,22);
            else LobbyText(panel,"NEW SET EVERY DAY",12,586,256,36,20);
        }
    }
}

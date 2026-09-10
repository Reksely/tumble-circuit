using System;
using UnityEngine;
using TumbleCircuit.Services;
using UnityEngine.UI;

namespace TumbleCircuit
{
    public sealed partial class GameHud
    {
        RawImage queuePicture;
        Text queueCaption,queueStatusLabel,queueRoster;
        Image[] queueSteps;
        // Fixed dolly (near==far) so the searching portrait spins but never zooms.
        CameraOrbit queueSpin;
        float nextQueuePicture;
        RectTransform roundSelection;
        RawImage[] selectionPictures;
        Text[] selectionNames;
        RectTransform[] selectionCards;
        void CreateRoundSelection()
        {
            roundSelection=Box(page,0,0,1600,900,new Color(.07f,.23f,.46f));roundSelection.name="Round selection";
            LobbyText(roundSelection,"NEXT UP…",370,154,860,96,62);
            var viewport=Rect(roundSelection,300,280,1000,420,"Map carousel viewport");
            viewport.gameObject.AddComponent<RectMask2D>();
            selectionPictures=new RawImage[3];selectionNames=new Text[3];selectionCards=new RectTransform[3];
            for(int i=0;i<3;i++) {
                var frame=Rect(viewport,0,0,467,344,"Moving selection card "+i);
                frame.pivot=new Vector2(.5f,.5f);selectionCards[i]=frame;
                var card=LobbyPlate(frame,0,0,467,344,lobbyBlue,"Selection card "+i);
                selectionPictures[i]=Rect(card,13,13,441,248,"Selection image").gameObject.AddComponent<RawImage>();selectionPictures[i].raycastTarget=false;
                selectionNames[i]=LobbyText(card,"",14,277,439,51,28);
            }
            LobbyText(roundSelection,"▼",681,243,238,70,54,tint:lobbyYellow);
        }
        void UpdateRoundSelection()
        {
            if(!roundSelection)return;
            bool show=game.Phase==MatchPhase.Countdown&&game.Countdown>MatchDirector.CoursePreviewStart;
            roundSelection.gameObject.SetActive(show);if(!show)return;
            int[] pool=game.IsBattle?new[]{8}:game.IsEndless?new[]{4}:game.IsTeamRace?new[]{0,1,2,4,5,6}:new[]{0,1,2,3,4,5,6,7,9,10};
            // Travel four card widths with cubic deceleration, then hold the selected
            // map briefly. Deriving positions from countdown also handles late joins.
            float duration=MatchDirector.RoundIntroLength-MatchDirector.CoursePreviewStart;
            float t=Mathf.Clamp01((MatchDirector.RoundIntroLength-game.Countdown)/(duration*.8f));
            float travel=game.Profile.reducedMotion?4:4*(1-Mathf.Pow(1-t,3));
            for(int i=0;i<3;i++) {
                float unwrapped=i-1-travel;
                float slot=Mathf.Repeat(unwrapped+1.5f,3)-1.5f;
                int sequence=i+3*Mathf.RoundToInt((slot-unwrapped)/3);
                // The actual map rides into the middle instead of replacing an
                // unrelated card at the last frame. Recycling occurs outside the mask.
                int id=sequence==5?game.Course.Index:pool[(sequence+game.RoundNumber)%pool.Length];
                float focus=1-Mathf.Clamp01(Mathf.Abs(slot));
                selectionCards[i].anchoredPosition=new Vector2(500+slot*492,-210);
                selectionCards[i].localScale=Vector3.one*Mathf.Lerp(.9f,1.07f,focus);
                var border=selectionCards[i].GetComponentInChildren<LobbyPanel>();
                float borderWidth=focus>.75f?6:3;
                if(border.BorderWidth!=borderWidth){border.Border=focus>.75f?lobbyYellow:new Color(.08f,.17f,.32f);border.BorderWidth=borderWidth;border.SetVerticesDirty();}
                selectionPictures[i].texture=Resources.Load<Texture2D>("CourseCards/Course"+id);selectionNames[i].text=GameCatalog.Courses[id].Name;
            }
        }
        void PublicQueueScreen()
        {
            var room=service.Party;
            PartyHeader(room.state=="finished"?"MATCH COMPLETE":room.state=="playing"?"MATCH IN PROGRESS":"FINDING A MATCH",
                ()=>ServiceAction(async()=>{await service.LeaveParty();},Home));
            servicePage=ServicePage.Party;
            // ResultStage renders a square 768x768 texture, and RawImage has no aspect preservation,
            // so the old 690x590 rect stretched the courier wide. A square rect keeps the portrait
            // at the same narrow scale the lobby and results screens already use.
            var heroRect=Rect(page,110,160,590,590,"Searching courier");
            var hero=heroRect.gameObject.AddComponent<RawImage>();
            // The portrait is now the turntable itself, so it takes the gesture rather than letting
            // it fall through to the hidden lobby showcase surface underneath.
            hero.raycastTarget=true;
            queueSpin=new CameraOrbit(ResultStage.RestHeading,6,1,1,1);
            heroRect.gameObject.AddComponent<OrbitSurface>().Orbit=queueSpin;
            var portrait=heroRect.gameObject.AddComponent<ResultStage>();portrait.Orbit=queueSpin;
            portrait.Show(hero,CourierWardrobe.FromProfile(service.Profile),GameCatalog.Cream,
                room.state=="finished"?CourierPose.Celebrate:CourierPose.Run,game.Profile.reducedMotion,false);
            queueStatusLabel=LobbyText(page,QueueStatus(),770,242,730,95,43,tint:lobbyYellow);
            queueRoster=LobbyText(page,"",794,343,677,45,25);
            string[] steps={"FIND","PREPARE","JOIN"};queueSteps=new Image[3];
            for(int i=0;i<3;i++) {
                queueSteps[i]=Box(page,816+i*220,421,188,8,lobbyBlue).GetComponent<Image>();
                LobbyText(page,steps[i],816+i*220,440,188,42,21);
            }
            var stage=Box(page,812,548,656,155,lobbyBlue);stage.name="Selected course";
            queuePicture=Rect(stage,10,10,238,134,"Selected course picture").gameObject.AddComponent<RawImage>();queuePicture.raycastTarget=false;
            queueCaption=LobbyText(stage,"",261,29,380,94,27);
            nextQueuePicture=0;TickPublicQueue();
            if(room.state=="waiting"||room.state=="allocating"||room.state=="finished")
                LobbyButton(page,room.state=="finished"?"HOME":"CANCEL",590,819,420,60,lobbyBlue,()=>ServiceAction(async()=>{await service.LeaveParty();},Home),27);
            if(room.state=="finished")LobbyButton(page,"PLAY AGAIN",1070,819,430,60,lobbyYellow,ReplayPublicMatch,27);
            if(room.state=="playing") {
                LobbyButton(page,"REJOIN",360,819,420,60,lobbyBlue,()=>JoinAllocatedRace(true),27);
                LobbyButton(page,"NEW MATCH",815,819,420,60,lobbyYellow,()=>ServiceAction(async()=> {
                    string queue=room.queue_key??"knockout";
                    if(queue.StartsWith("event:"))await service.QueueEvent(queue.Substring(6));else await service.Queue(queue);
                },PartyScreen),27);
            }
        }
        void TickPublicQueue()
        {
            if(servicePage!=ServicePage.Party||service?.Party?.visibility!="public"||!queuePicture||Time.unscaledTime<nextQueuePicture)return;
            nextQueuePicture=Time.unscaledTime+.25f;
            var room=service.Party;
            queueStatusLabel.text=QueueStatus();
            queueRoster.text=room.state=="waiting"?Mathf.Clamp(Mathf.Max(room.members?.Length??1,room.queued_slots),1,room.max_players)+" / "+room.max_players+" COURIERS":"YOUR COURSE IS READY";
            int step=room.state=="waiting"?0:room.state=="allocating"?1:2;
            for(int i=0;i<queueSteps.Length;i++)queueSteps[i].color=i<=step?lobbyYellow:lobbyBlue;
            // Course selection is shown once the server has frozen its playlist.
            // Searching does not pretend that decorative roulette frames are matches.
            bool selected=room.state!="waiting";
            queuePicture.transform.parent.gameObject.SetActive(selected);
            if(selected&&room.playlist!=null&&room.playlist.Length>0) {
                int map=Mathf.Clamp(room.playlist[0],0,GameCatalog.Courses.Length-1);
                queuePicture.texture=Resources.Load<Texture2D>("CourseCards/Course"+map);
                queueCaption.text=GameCatalog.Courses[map].Name;
            }
        }
        string QueueStatus()
        {
            switch(service.Party.state) {
                case "waiting":return "SEARCHING…";
                case "allocating":return "PREPARING COURSE…";
                case "finished":return "SEE YOU NEXT ROUND!";
                default:return Time.unscaledTime<game.NetworkRace.RetryAfter?"RECONNECTING…":"JOINING MATCH…";
            }
        }
    }
}

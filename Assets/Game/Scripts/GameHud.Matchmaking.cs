using System;
using UnityEngine;
using UnityEngine.UI;

namespace TumbleCircuit
{
    public sealed partial class GameHud
    {
        RawImage queuePicture;
        Text queueCaption,queueStatusLabel;
        float nextQueuePicture;
        int queueFrame;
        RectTransform roundSelection;
        RawImage[] selectionPictures;
        Text[] selectionNames;
        void CreateRoundSelection()
        {
            if(!game.IsOnline)return;
            roundSelection=Box(page,0,0,1600,900,new Color(.07f,.23f,.46f));roundSelection.name="Round selection";
            LobbyText(roundSelection,"NEXT UP…",370,154,860,96,62);
            selectionPictures=new RawImage[3];selectionNames=new Text[3];
            for(int i=0;i<3;i++) {
                var card=LobbyPlate(roundSelection,74+i*492,313,467,344,lobbyBlue,"Selection card "+i);
                if(i==1){var border=card.GetComponent<LobbyPanel>();border.Border=lobbyYellow;border.BorderWidth=6;}
                selectionPictures[i]=Rect(card,13,13,441,248,"Selection image").gameObject.AddComponent<RawImage>();selectionPictures[i].raycastTarget=false;
                selectionNames[i]=LobbyText(card,"",14,277,439,51,28);
            }
            LobbyText(roundSelection,"▼",681,243,238,70,54,tint:lobbyYellow);
        }
        void UpdateRoundSelection()
        {
            if(!roundSelection)return;
            bool show=game.Phase==MatchPhase.Countdown&&game.Countdown>3.5f;
            roundSelection.gameObject.SetActive(show);if(!show)return;
            int[] pool=game.IsBattle?new[]{8}:game.IsEndless?new[]{4}:game.IsTeamRace?new[]{0,1,2,4,5,6}:new[]{0,1,2,3,4,5,6,7,9,10};
            int frame=Mathf.FloorToInt((5.5f-game.Countdown)*8);
            for(int i=0;i<3;i++) {
                int id=game.Countdown<3.85f&&i==1?game.Course.Index:pool[(Mathf.Max(0,frame)+i)%pool.Length];
                selectionPictures[i].texture=Resources.Load<Texture2D>("CourseCards/Course"+id);selectionNames[i].text=GameCatalog.Courses[id].Name;
            }
        }
        void PublicQueueScreen()
        {
            var room=service.Party;
            PartyHeader(room.state=="finished"?"MATCH COMPLETE":room.state=="playing"?"MATCH IN PROGRESS":"FINDING A MATCH",
                ()=>ServiceAction(async()=>{await service.LeaveParty();},Home));
            servicePage=ServicePage.Party;
            var stage=LobbyPlate(page,296,151,1008,568,lobbyPurple,"Match preview");
            queuePicture=Rect(stage,14,14,980,460,"Map roulette").gameObject.AddComponent<RawImage>();
            queuePicture.raycastTarget=false;
            queueCaption=LobbyText(stage,"",20,480,968,62,32);
            nextQueuePicture=0;TickPublicQueue();
            queueStatusLabel=LobbyText(page,QueueStatus(),400,740,800,59,32,tint:lobbyYellow);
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
            nextQueuePicture=Time.unscaledTime+.22f;
            var room=service.Party;
            if(queueStatusLabel)queueStatusLabel.text=QueueStatus();
            // The server's frozen playlist is authoritative; the carousel is a search
            // preview, and stops on that playlist's first map when allocation begins.
            int map=room.playlist[0];
            if(room.state=="waiting") {
                int[] pool=room.queue_key=="battle"?new[]{8}:room.queue_key=="endless"?new[]{4}:
                    room.queue_key=="survival"?new[]{3,4,9,10}:room.queue_key=="teams"?new[]{0,1,2,4,5,6}:
                    room.queue_key?.StartsWith("event:")==true?room.playlist:new[]{0,1,2,3,4,5,6,7,9,10};
                map=pool[queueFrame++%pool.Length];
            }
            queuePicture.texture=Resources.Load<Texture2D>("CourseCards/Course"+map);
            queueCaption.text=GameCatalog.Courses[map].Name;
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

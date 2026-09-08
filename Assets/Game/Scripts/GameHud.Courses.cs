using System;
using UnityEngine;
using UnityEngine.UI;

namespace TumbleCircuit
{
    public sealed partial class GameHud
    {
        Button CourseCard(Transform parent,int id,float x,float y,float width,float height,Action action,bool selected=false,string badge=null)
        {
            var course=GameCatalog.Courses[id];
            var card=LobbyButton(parent,"",x,y,width,height,lobbyBlue,action);
            if(selected){var panel=card.GetComponent<LobbyPanel>();panel.Border=lobbyYellow;panel.BorderWidth=5;}
            float imageHeight=(width-20)*9f/16;
            var image=Rect(card.transform,10,10,width-20,imageHeight,"Course picture "+id).gameObject.AddComponent<RawImage>();
            image.texture=Resources.Load<Texture2D>("CourseCards/Course"+id);image.raycastTarget=false;
            float badgeWidth=width<250?110:128;
            var label=Box(card.transform,16,16,badgeWidth,28,new Color(.07f,.15f,.30f,.92f));
            LobbyText(label,badge??(course.Kind==CourseKind.Collection?"COLLECT":course.Kind==CourseKind.Race?"RACE":"SURVIVAL"),3,0,badgeWidth-6,28,width<250?15:18,tint:lobbyYellow);
            if(selected&&width>=250){var mark=Box(card.transform,width-125,16,109,28,new Color(.07f,.15f,.30f,.92f));LobbyText(mark,"SELECTED",3,0,103,28,16,tint:mint);}
            var name=LobbyText(card.transform,course.Name,12,imageHeight+16,width-24,height-imageHeight-23,width<250?19:26);
            name.resizeTextForBestFit=true;name.resizeTextMinSize=width<250?15:21;name.resizeTextMaxSize=width<250?19:26;
            return card;
        }
        public void CourseSelect()
        {
            PartyHeader("CHOOSE YOUR COURSE",Home);
            for(int i=0;i<GameCatalog.Courses.Length;i++){
                int course=i;var card=CourseCard(page,i,50+i%4*379,130+i/4*281,360,263,()=>{selectedCourse=course;CourseSelect();},selectedCourse==i);card.name="Local course "+i;
            }
            LobbyButton(page,"BOTS: "+selectedBots,50,710,270,58,lobbyBlue,()=>{selectedBots=selectedBots==0?7:selectedBots==7?15:selectedBots==15?31:0;CourseSelect();},24);
            LobbyButton(page,"ROUNDS: "+selectedRounds,340,710,270,58,lobbyBlue,()=>{selectedRounds=selectedRounds%3+1;CourseSelect();},24);
            LobbyText(page,GameCatalog.Courses[selectedCourse].Subtitle,642,710,906,58,24,TextAnchor.MiddleLeft);
            LobbyButton(page,"PRACTICE →",50,807,465,65,lobbyYellow,()=>game.StartMatch(PlayMode.Practice,selectedCourse,selectedBots),29);
            LobbyButton(page,"GRAND PRIX →",535,807,465,65,lobbyYellow,()=>game.StartMatch(PlayMode.GrandPrix,selectedCourse,selectedBots,selectedRounds),29);
            var team=LobbyButton(page,"TEAM PRACTICE →",1020,807,530,65,lobbyBlue,()=>game.StartMatch(PlayMode.Teams,selectedCourse,Mathf.Max(3,selectedBots),1),27);
            team.interactable=MatchDirector.SupportsTeams(selectedCourse);
        }
    }
}

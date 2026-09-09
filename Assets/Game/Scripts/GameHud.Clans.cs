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
        ClanInfo clan;
        ClanSummary[] clanDirectory=Array.Empty<ClanSummary>();
        int clanPage,clanEmblem;
        string clanSearch="",clanDraftName="";
        readonly int[] clanIcons={5,4,1,2,7,3};
        async Task LoadClan(){clan=(await service.Clan()).clan;if(string.IsNullOrEmpty(clan?.id))clan=null;}
        void OpenClans()=>ServiceAction(async()=>{await LoadClan();if(clan==null)clanDirectory=(await service.FindClans()).clans??Array.Empty<ClanSummary>();},()=>{clanPage=0;ClansScreen();});
        void ClanAction(Func<Task> action)=>ServiceAction(async()=>{await action();await LoadClan();if(clan==null)clanDirectory=(await service.FindClans(clanSearch)).clans??Array.Empty<ClanSummary>();},ClansScreen);
        void ClansScreen()
        {
            if(clan==null){DiscoverClans();return;}
            PartyHeader("YOUR CLAN",Home);
            var hero=LobbyPlate(page,40,132,1520,154,lobbyPurple,"Clan banner");
            LobbyIcon(hero,clanIcons[Mathf.Clamp(clan.emblem,0,5)],14,9,136);
            LobbyText(hero,clan.name.ToUpperInvariant(),176,13,710,58,39,TextAnchor.MiddleLeft);
            var members=clan.members??Array.Empty<ClanMember>();
            LobbyText(hero,members.Length+" / "+clan.limit+" FRIENDS  ·  "+members.Count(m=>m.online)+" ONLINE",180,88,695,40,22,TextAnchor.MiddleLeft,tint:mint);
            LobbyText(hero,clan.code,1000,14,485,52,31,tint:lobbyYellow);
            LobbyButton(hero,"COPY CLAN CODE",1032,83,430,49,lobbyBlue,()=>{GUIUtility.systemCopyBuffer=clan.code;Toast("Clan code copied.");},22);
            bool leader=clan.leader_id==service.PlayerId;
            clanPage=Mathf.Clamp(clanPage,0,Mathf.Max(0,(members.Length-1)/5));
            foreach(var row in members.Skip(clanPage*5).Take(5).Select((member,index)=>new{member,index})) {
                var m=row.member;var card=LobbyPlate(page,40,316+row.index*91,1030,79,m.id==service.PlayerId?new Color(.21f,.52f,.62f):lobbyBlue,"Clan member "+m.id);
                PartyPortrait(card,m.equipment,0,-12,90);
                LobbyText(card,m.name,100,5,475,37,26,TextAnchor.MiddleLeft);
                LobbyText(card,m.id==clan.leader_id?"LEADER":m.online?"ONLINE":"MEMBER",104,45,430,25,16,TextAnchor.MiddleLeft,tint:m.online?mint:Color.white);
                LobbyText(card,"LV "+(1+m.xp/250),565,15,145,45,23);
                if(leader&&m.id!=service.PlayerId)LobbyButton(card,"MANAGE",779,16,229,47,lobbyPurple,()=>ClanMemberScreen(m),21);
                else LobbyText(card,m.wins+" WINS",768,17,245,42,19,tint:lobbyYellow);
            }
            var play=LobbyPlate(page,1100,316,460,443,lobbyBlue,"Clan play together");
            LobbyIcon(play,3,161,18,130);LobbyText(play,"PLAY TOGETHER",18,156,424,48,30);
            bool party=!string.IsNullOrEmpty(clan.party?.id);
            LobbyText(play,party?clan.party.players+" / "+clan.party.max_players+" IN PARTY":"Make a party for your clan.",20,221,420,62,23);
            LobbyButton(play,party?"JOIN CLAN PARTY":"CREATE CLAN PARTY",22,324,416,74,lobbyYellow,()=>ServiceAction(async()=>{
                await service.CurrentParty();
                if(party) {
                    if(service.Party?.id!=clan.party.id){if(service.Party!=null)await service.LeaveParty();await service.JoinParty(clan.party.code);}
                } else {
                    if(service.Party!=null&&(service.Party.host_id!=service.PlayerId||service.Party.visibility!="private"||service.Party.state!="waiting"))await service.LeaveParty();
                    if(service.Party==null)await service.CreateParty(new PartyOptions{maxPlayers=30,playlist=new[]{0}});
                    await service.ShareClanParty(service.Party.id);
                }
            },PartyScreen),25);
            LobbyButton(page,"‹",43,806,83,61,lobbyBlue,()=>{clanPage--;ClansScreen();},30).interactable=clanPage>0;
            LobbyText(page,(clanPage+1)+" / "+Mathf.Max(1,Mathf.CeilToInt(members.Length/5f)),143,812,229,48,23);
            LobbyButton(page,"›",390,806,83,61,lobbyBlue,()=>{clanPage++;ClansScreen();},30).interactable=(clanPage+1)*5<members.Length;
            LobbyButton(page,"REFRESH",505,806,333,61,lobbyBlue,()=>ClanAction(()=>Task.CompletedTask),24);
            LobbyButton(page,"LEAVE CLAN",1190,806,365,61,lobbyPurple,LeaveClanScreen,24);
        }
        void DiscoverClans()
        {
            PartyHeader("CLANS",Home);
            LobbyText(page,"FIND YOUR LITTLE CREW",42,126,1120,71,39,TextAnchor.MiddleLeft);
            var search=ServiceInput(page,clanSearch,"CLAN NAME OR CODE",42,215,1025,24);
            LobbyButton(page,"SEARCH",1095,215,460,65,lobbyYellow,()=>ServiceAction(async()=>{clanSearch=search.text.Trim();clanDirectory=(await service.FindClans(clanSearch)).clans??Array.Empty<ClanSummary>();},()=>{clanPage=0;DiscoverClans();}),27);
            var groups=clanDirectory.Skip(clanPage*6).Take(6).ToArray();
            for(int i=0;i<groups.Length;i++) {
                var item=groups[i];var card=LobbyPlate(page,42+i%3*510,320+i/3*218,485,193,lobbyBlue,"Discover clan "+item.code);
                LobbyIcon(card,clanIcons[Mathf.Clamp(item.emblem,0,5)],8,13,110);
                LobbyText(card,item.name,123,14,348,67,28,TextAnchor.MiddleLeft);
                LobbyText(card,item.members+" / 30 FRIENDS",127,88,326,31,18,TextAnchor.MiddleLeft,tint:mint);
                LobbyButton(card,"JOIN",125,132,328,46,lobbyYellow,()=>ClanAction(async()=>{await service.JoinClan(item.code);}),24);
            }
            if(groups.Length==0)LobbyText(page,"NO CLANS FOUND\nStart a little crew of your own.",240,420,1120,140,34);
            LobbyButton(page,"‹",42,814,82,58,lobbyBlue,()=>{clanPage--;DiscoverClans();},30).interactable=clanPage>0;
            LobbyButton(page,"›",152,814,82,58,lobbyBlue,()=>{clanPage++;DiscoverClans();},30).interactable=(clanPage+1)*6<clanDirectory.Length;
            LobbyButton(page,"CREATE A CLAN",1055,804,500,73,lobbyPurple,CreateClanScreen,28);
        }
        void CreateClanScreen()
        {
            PartyHeader("A NEW LITTLE CREW",DiscoverClans);
            LobbyText(page,"CHOOSE YOUR EMBLEM",240,162,1120,62,36);
            for(int i=0;i<6;i++){int emblem=i;var button=LobbyButton(page,"",218+i*196,267,168,150,clanEmblem==i?lobbyYellow:lobbyBlue,()=>{clanEmblem=emblem;CreateClanScreen();});LobbyIcon(button.transform,clanIcons[i],19,9,130);}
            var name=ServiceInput(page,clanDraftName,"CLAN NAME",350,478,900,24);name.onValueChanged.AddListener(value=>clanDraftName=value);
            LobbyText(page,"A shared home for up to 30 friends.",300,587,1000,54,25);
            LobbyButton(page,"CREATE · FREE",445,707,710,85,lobbyYellow,()=>ClanAction(async()=>{await service.CreateClan(name.text.Trim(),clanEmblem);}),31);
        }
        void ClanMemberScreen(ClanMember member)
        {
            PartyHeader("CLAN MEMBER",ClansScreen);PartyPortrait(page,member.equipment,590,136,420,CourierPose.Idle);
            LobbyText(page,member.name,300,528,1000,64,39);
            LobbyButton(page,"MAKE LEADER",218,686,550,83,lobbyYellow,()=>ClanConfirm("MAKE "+member.name.ToUpperInvariant()+" LEADER?","They will manage the clan. You stay a member.",()=>ClanAction(async()=>{await service.TransferClan(member.id);})),26);
            LobbyButton(page,"REMOVE MEMBER",832,686,550,83,lobbyPurple,()=>ClanConfirm("REMOVE THIS MEMBER?","They can join an open clan again later.",()=>ClanAction(async()=>{await service.RemoveClanMember(member.id);})),26);
        }
        void LeaveClanScreen()=>ClanConfirm("LEAVE YOUR CLAN?",clan.leader_id==service.PlayerId?"Leadership passes to the longest-standing member.":"Your skins and rewards stay with you.",()=>ClanAction(()=>service.LeaveClan()));
        void ClanConfirm(string title,string detail,Action confirm)
        {
            PartyHeader(title,ClansScreen);LobbyText(page,detail,200,338,1200,118,31);
            LobbyButton(page,"KEEP MY CLAN",245,600,520,87,lobbyBlue,ClansScreen,29);
            LobbyButton(page,"CONFIRM",835,600,520,87,lobbyYellow,confirm,29);
        }
    }
}

using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace TumbleCircuit
{
    public sealed partial class GameHud
    {
        CosmeticThumbnails thumbnails;
        int wardrobePage;
        static Color CosmeticRarityColor(string rarity)=>rarity=="epic"?new Color(.65f,.31f,.89f):rarity=="rare"?new Color(.20f,.64f,.95f):new Color(.32f,.68f,.65f);
        void OnlineGarageScreen()
        {
            game.FrameShowcase(false);Clear();ShowcaseSurface();servicePage=ServicePage.Garage;
            LobbyButton(page,"‹",30,24,100,76,lobbyBlue,Home,45);
            LobbyText(page,wardrobeShop?"SKIN REWARDS":"MY SKINS",151,23,650,77,43,TextAnchor.MiddleLeft);
            var wallet=LobbyPlate(page,1255,28,305,70,lobbyBlue,"Wardrobe wallet");
            LobbyText(wallet,wardrobeShop?"B":"XP",12,7,55,54,28,tint:lobbyYellow);LobbyText(wallet,(wardrobeShop?service.Profile.bolts:service.Profile.xp).ToString("N0"),80,7,205,54,30,TextAnchor.MiddleRight);
            LobbyPlate(page,30,125,885,687,new Color(.15f,.34f,.60f),"Collection");
            var all=(serviceCatalog?.cosmetics??Array.Empty<TumbleCircuit.Services.CosmeticItem>()).Where(c=>c.slot=="body").ToArray();
            LobbyText(page,"PLAY TO COLLECT",63,141,570,45,31,TextAnchor.MiddleLeft);
            LobbyText(page,all.Count(c=>service.Profile.inventory.Contains(c.id))+" / "+all.Length+" OWNED",645,149,232,30,18,TextAnchor.MiddleRight);
            if(wardrobeSlot=="body"||wardrobeSlot=="featured")wardrobeSlot=wardrobeShop?"all":"owned";
            string[] slots={"all","owned","ready"};string[] names={"ALL SKINS","OWNED","READY"};
            for(int i=0;i<slots.Length;i++) {
                string slot=slots[i];LobbyButton(page,names[i],62+i*276,204,264,60,wardrobeSlot==slot?lobbyYellow:lobbyBlue,()=>{wardrobeSlot=slot;wardrobePage=0;previewCosmetic=null;OnlineGarageScreen();},22);
            }
            var catalog=all.Where(c=>wardrobeSlot=="all"||wardrobeSlot=="owned"&&service.Profile.inventory.Contains(c.id)||wardrobeSlot=="ready"&&!service.Profile.inventory.Contains(c.id)&&SkinReady(c))
                .OrderBy(c=>c.unlock_target).ThenBy(c=>c.id).ToArray();
            var selected=catalog.FirstOrDefault(c=>c.id==previewCosmetic)??(wardrobeShop?catalog.FirstOrDefault(c=>!service.Profile.inventory.Contains(c.id)):catalog.FirstOrDefault(c=>service.Profile.equipment.Any(e=>e.cosmetic_id==c.id)))??catalog.FirstOrDefault();
            if(selected!=null){previewCosmetic=selected.id;game.PreviewCosmetic(selected);game.FaceShowcase(selected.slot=="back");}
            if(!thumbnails)thumbnails=gameObject.AddComponent<CosmeticThumbnails>();
            wardrobePage=Mathf.Clamp(wardrobePage,0,Mathf.Max(0,(catalog.Length-1)/6));
            foreach(var indexed in catalog.Skip(wardrobePage*6).Take(6).Select((item,index)=>new{item,index})) {
                var item=indexed.item;int i=indexed.index;bool equipped=service.Profile.equipment.Any(e=>e.cosmetic_id==item.id),owned=service.Profile.inventory.Contains(item.id),active=selected?.id==item.id;
                var tile=LobbyButton(page,"",62+i%3*277,285+i/3*227,260,210,active?new Color(.20f,.65f,.73f):new Color(.23f,.46f,.72f),()=>{previewCosmetic=item.id;OnlineGarageScreen();});tile.name="Cosmetic "+item.id;
                var panel=tile.GetComponent<LobbyPanel>();panel.Border=active?lobbyYellow:panel.Border;panel.BorderWidth=active?5:3;
                var rarity=CosmeticRarityColor(item.rarity);
                var glow=Box(tile.transform,38,8,184,142,new Color(rarity.r,rarity.g,rarity.b,.42f));glow.GetComponent<RoundedPanel>().Radius=62;
                Box(tile.transform,16,148,228,3,rarity);
                var picture=Rect(tile.transform,45,-8,170,170,"Item preview").gameObject.AddComponent<RawImage>();picture.raycastTarget=false;
                thumbnails.Show(item,CourierWardrobe.FromProfile(service.Profile),picture);
                LobbyText(tile.transform,item.name.ToUpperInvariant(),9,150,242,30,19);
                LobbyText(tile.transform,equipped?"EQUIPPED":owned?"OWNED":SkinReady(item)?"READY TO CLAIM":SkinProgressLabel(item),9,181,242,24,16,tint:equipped?new Color(.72f,1,.61f):owned?Color.white:lobbyYellow);
            }
            if(catalog.Length==0) {
                LobbyText(page,"MORE FRIENDS TO MEET",100,348,745,70,30);
                LobbyText(page,"Matches and missions unlock new skins.",120,426,705,48,22);
                LobbyButton(page,"ALL SKINS",240,511,460,70,lobbyYellow,()=>{wardrobeShop=true;wardrobeSlot="all";wardrobePage=0;OnlineGarageScreen();},27);
            }
            if(catalog.Length>6) {
                LobbyButton(page,"‹",65,755,90,43,lobbyBlue,()=>{wardrobePage--;OnlineGarageScreen();},29).interactable=wardrobePage>0;
                LobbyText(page,(wardrobePage+1)+" / "+Mathf.CeilToInt(catalog.Length/6f),333,755,280,40,20);
                LobbyButton(page,"›",785,755,90,43,lobbyBlue,()=>{wardrobePage++;OnlineGarageScreen();},29).interactable=(wardrobePage+1)*6<catalog.Length;
            }
            if(selected!=null) {
                LobbyText(page,selected.name.ToUpperInvariant(),960,143,585,70,36);
                var rarityTag=LobbyPlate(page,1115,219,275,38,CosmeticRarityColor(selected.rarity),"Selected rarity");
                LobbyText(rarityTag,selected.rarity.ToUpperInvariant(),4,0,267,38,20);
                LobbyButton(page,"↶ TURN",1070,581,355,51,lobbyBlue,()=>game.TurnShowcase(45),22);
                var card=LobbyPlate(page,995,666,510,137,new Color(.15f,.34f,.60f),"Equip look");
                bool equipped=service.Profile.equipment.Any(e=>e.cosmetic_id==selected.id),owned=service.Profile.inventory.Contains(selected.id);var choice=selected;
                bool ready=SkinReady(choice);
                LobbyText(card,equipped?"EQUIPPED":owned?"READY TO WEAR":ready?"NEW FRIEND!":SkinProgressLabel(choice),14,9,482,35,19);
                var action=LobbyButton(card,equipped?"EQUIPPED":owned?"EQUIP":ready?(choice.price>0?"REDEEM · "+choice.price+" B":"CLAIM SKIN"):"MISSIONS",20,54,470,62,equipped?new Color(.26f,.61f,.53f):lobbyYellow,()=>{
                    if(!owned&&!ready){OpenMissions();return;}
                    ServiceAction(async()=>{
                        if(!service.Profile.inventory.Contains(choice.id))await service.Buy(choice.id);
                        await service.Equip(choice.id);game.RefreshPaint();
                    },OnlineGarageScreen);
                },24);action.interactable=!equipped;

            }
            LobbyText(page,"Every skin is earned by playing.",65,839,825,34,19,TextAnchor.MiddleLeft);
            LobbyButton(page,"MISSIONS",1100,829,425,48,lobbyBlue,OpenMissions,21);
        }
        int SkinProgress(TumbleCircuit.Services.CosmeticItem skin)=>skin.unlock_metric=="matches"?service.Profile.matches:skin.unlock_metric=="wins"?service.Profile.wins:service.Profile.xp;
        bool SkinReady(TumbleCircuit.Services.CosmeticItem skin)=>string.IsNullOrEmpty(skin.unlock_metric)?service.Profile.bolts>=skin.price:SkinProgress(skin)>=skin.unlock_target;
        string SkinProgressLabel(TumbleCircuit.Services.CosmeticItem skin)=>string.IsNullOrEmpty(skin.unlock_metric)?skin.price+" BOLTS":Mathf.Min(SkinProgress(skin),skin.unlock_target)+" / "+skin.unlock_target+" "+(skin.unlock_metric=="matches"?"MATCHES":skin.unlock_metric=="wins"?"WINS":"XP");
    }
}

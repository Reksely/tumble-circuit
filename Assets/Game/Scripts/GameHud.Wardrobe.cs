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
        CosmeticThumbnails thumbnails;
        int wardrobePage;
        static Color CosmeticRarityColor(string rarity)=>rarity=="epic"?new Color(.65f,.31f,.89f):rarity=="rare"?new Color(.20f,.64f,.95f):new Color(.32f,.68f,.65f);
        static int CosmeticRarityRank(string rarity)=>rarity=="epic"?2:rarity=="rare"?1:0;
        static string CosmeticSlotLabel(string slot,bool plural)=>slot=="body"?(plural?"SKINS":"SKIN"):slot=="head"?"HEADWEAR":slot=="back"?(plural?"BACKPACKS":"BACKPACK"):slot=="paint"?(plural?"PAINTS":"PAINT"):slot.ToUpperInvariant();
        void OnlineGarageScreen()
        {
            if(wardrobeShop){ShopScreen();return;}
            game.FrameShowcase(false);Clear();ShowcaseSurface();servicePage=ServicePage.Garage;
            LobbyButton(page,"‹",30,24,100,76,lobbyBlue,Home,45);
            LobbyText(page,"MY SKINS",151,23,650,77,43,TextAnchor.MiddleLeft);
            var wallet=LobbyPlate(page,1255,28,305,70,lobbyBlue,"Wardrobe wallet");
            LobbyText(wallet,"XP",12,7,55,54,28,tint:lobbyYellow);LobbyText(wallet,service.Profile.xp.ToString("N0"),80,7,205,54,30,TextAnchor.MiddleRight);
            LobbyPlate(page,30,125,885,687,new Color(.15f,.34f,.60f),"Collection");
            var all=(serviceCatalog?.cosmetics??Array.Empty<CosmeticItem>()).Where(c=>c.slot=="body").ToArray();
            LobbyText(page,"PLAY TO COLLECT",63,141,570,45,31,TextAnchor.MiddleLeft);
            LobbyText(page,all.Count(c=>service.Profile.inventory.Contains(c.id))+" / "+all.Length+" OWNED",645,149,232,30,18,TextAnchor.MiddleRight);
            if(wardrobeSlot=="body"||wardrobeSlot=="featured")wardrobeSlot="owned";
            string[] slots={"all","owned","ready"};string[] names={"ALL SKINS","OWNED","READY"};
            for(int i=0;i<slots.Length;i++) {
                string slot=slots[i];LobbyButton(page,names[i],62+i*276,204,264,60,wardrobeSlot==slot?lobbyYellow:lobbyBlue,()=>{wardrobeSlot=slot;wardrobePage=0;previewCosmetic=null;OnlineGarageScreen();},22);
            }
            var catalog=all.Where(c=>wardrobeSlot=="all"||wardrobeSlot=="owned"&&service.Profile.inventory.Contains(c.id)||wardrobeSlot=="ready"&&!service.Profile.inventory.Contains(c.id)&&SkinReady(c))
                .OrderBy(c=>c.unlock_target).ThenBy(c=>c.id).ToArray();
            var selected=catalog.FirstOrDefault(c=>c.id==previewCosmetic)??catalog.FirstOrDefault(c=>service.Profile.equipment.Any(e=>e.cosmetic_id==c.id))??catalog.FirstOrDefault();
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
                LobbyButton(page,"ALL SKINS",240,511,460,70,lobbyYellow,()=>{wardrobeShop=true;wardrobeSlot="body";wardrobePage=0;OnlineGarageScreen();},27);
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
        // Reward shop: a category rail, one dominant featured card and a grid of clear cards.
        // Nothing here is bought — every entry is claimed with bolts or unlocked by playing,
        // so the featured badge counts progress toward an unlock where a store would count down a sale.
        void ShopScreen()
        {
            game.FrameShowcase(false);Clear();servicePage=ServicePage.Garage;
            LobbyButton(page,"‹",30,24,100,76,lobbyBlue,Home,45);
            LobbyText(page,"REWARD SHOP",151,23,650,77,43,TextAnchor.MiddleLeft);
            var wallet=LobbyPlate(page,1255,28,305,70,lobbyBlue,"Wardrobe wallet");
            LobbyText(wallet,"B",12,7,55,54,28,tint:lobbyYellow);LobbyText(wallet,service.Profile.bolts.ToString("N0"),80,7,205,54,30,TextAnchor.MiddleRight);
            if(!thumbnails)thumbnails=gameObject.AddComponent<CosmeticThumbnails>();
            var look=CourierWardrobe.FromProfile(service.Profile);
            // "No headwear" style defaults are placeholders, not rewards, so they never take a card.
            var all=(serviceCatalog?.cosmetics??Array.Empty<CosmeticItem>()).Where(c=>c.asset_key!="none").ToArray();
            var keys=new List<string>{"featured"};keys.AddRange(new[]{"body","head","back","paint"}.Where(s=>all.Any(c=>c.slot==s)));keys.Add("ready");
            if(!keys.Contains(wardrobeSlot))wardrobeSlot="featured";
            int readyCount=all.Count(c=>!service.Profile.inventory.Contains(c.id)&&SkinReady(c));
            LobbyPlate(page,30,125,220,687,new Color(.15f,.34f,.60f),"Shop rail");
            float railTop=125+(699-keys.Count*106)/2f;
            for(int i=0;i<keys.Count;i++) {
                string key=keys[i];string label=key=="featured"?"FEATURED":key=="ready"?"READY":CosmeticSlotLabel(key,true);
                var entry=LobbyButton(page,"",42,railTop+i*106,196,94,wardrobeSlot==key?lobbyYellow:lobbyBlue,()=>{wardrobeSlot=key;wardrobePage=0;previewCosmetic=null;ShopScreen();},20);entry.name="Shop "+label;
                if(key=="featured"||key=="ready")LobbyIcon(entry.transform,key=="featured"?0:4,10,8,78);
                else {var icon=Rect(entry.transform,2,-2,98,98,"Category icon").gameObject.AddComponent<RawImage>();icon.raycastTarget=false;thumbnails.Show(FeaturedSkin(all.Where(c=>c.slot==key))??all.First(c=>c.slot==key),look,icon);}
                LobbyText(entry.transform,label,96,0,96,94,label.Length>8?17:20,TextAnchor.MiddleLeft);
                if(key=="ready"&&readyCount>0){var badge=Box(entry.transform,158,6,32,32,lobbyPurple);badge.GetComponent<RoundedPanel>().Radius=16;LobbyText(badge,readyCount.ToString(),0,0,32,32,18);}
            }
            // Owned rewards sink to the end: the shop leads with what is still there to earn.
            var catalog=(wardrobeSlot=="featured"?all:wardrobeSlot=="ready"?all.Where(c=>!service.Profile.inventory.Contains(c.id)&&SkinReady(c)):all.Where(c=>c.slot==wardrobeSlot))
                .OrderBy(c=>service.Profile.inventory.Contains(c.id)).ThenByDescending(c=>SkinReady(c)).ThenByDescending(c=>SkinFraction(c)).ThenBy(c=>c.unlock_target).ThenBy(c=>c.id).ToArray();
            var featured=FeaturedSkin(catalog);
            var selected=catalog.FirstOrDefault(c=>c.id==previewCosmetic)??featured??catalog.FirstOrDefault();
            if(selected!=null)previewCosmetic=selected.id;
            var hero=LobbyPlate(page,270,125,635,687,new Color(.15f,.34f,.60f),"Featured reward");
            if(selected==null) {
                LobbyText(hero,"NEW REWARDS AHEAD",24,200,587,70,40);
                LobbyText(hero,"Nothing to claim here yet. Matches and missions unlock every reward.",44,280,547,80,22);
                LobbyButton(hero,"EARN IN MISSIONS",88,400,459,62,lobbyYellow,OpenMissions,24);
            } else {
                var choice=selected;var rarity=CosmeticRarityColor(choice.rarity);
                var heroPanel=hero.GetComponent<LobbyPanel>();heroPanel.Border=rarity;heroPanel.BorderWidth=5;
                bool equipped=service.Profile.equipment.Any(e=>e.cosmetic_id==choice.id),owned=service.Profile.inventory.Contains(choice.id),ready=SkinReady(choice);
                LobbyText(hero,choice.id==featured?.id?"FEATURED REWARD":"SELECTED REWARD",24,14,330,36,20,TextAnchor.MiddleLeft,lobbyYellow);
                var badge=LobbyPlate(hero,395,14,220,40,ready||owned?lobbyYellow:lobbyPurple,"Reward badge");
                LobbyText(badge,equipped?"EQUIPPED":owned?"OWNED":ready?"CLAIM NOW":SkinRemainingLabel(choice),4,0,212,40,18);
                LobbyText(hero,choice.name.ToUpperInvariant(),24,56,591,80,46,TextAnchor.MiddleLeft);
                var tag=LobbyPlate(hero,24,140,190,36,rarity,"Featured rarity");LobbyText(tag,choice.rarity.ToUpperInvariant(),4,0,182,36,19);
                LobbyText(hero,CosmeticSlotLabel(choice.slot,false)+" · EARNED BY PLAYING",228,140,387,36,19,TextAnchor.MiddleLeft);
                var glow=Box(hero,167,198,300,300,new Color(rarity.r,rarity.g,rarity.b,.42f));glow.GetComponent<RoundedPanel>().Radius=150;
                var art=Rect(hero,147,178,340,340,"Featured art").gameObject.AddComponent<RawImage>();art.raycastTarget=false;
                thumbnails.Show(choice,look,art);
                var bar=LobbyPlate(hero,20,528,595,150,new Color(.23f,.46f,.72f),"Reward action");
                LobbyText(bar,equipped?"EQUIPPED":owned?"IN YOUR WARDROBE":string.IsNullOrEmpty(choice.unlock_metric)?choice.price+" BOLTS · YOU HAVE "+service.Profile.bolts.ToString("N0"):(ready?"EARNED · ":"")+SkinProgressLabel(choice),18,10,559,36,21,TextAnchor.MiddleLeft);
                Box(bar,18,54,559,12,new Color(.03f,.13f,.28f,.55f)).GetComponent<RoundedPanel>().Radius=6;
                float fraction=owned?1:SkinFraction(choice);
                if(fraction>0)Box(bar,18,54,Mathf.Max(12,559*fraction),12,lobbyYellow).GetComponent<RoundedPanel>().Radius=6;
                var action=LobbyButton(bar,equipped?"EQUIPPED":owned?"EQUIP":ready?(choice.price>0?"REDEEM · "+choice.price+" B":"CLAIM REWARD"):"EARN IN MISSIONS",18,76,559,62,equipped?new Color(.26f,.61f,.53f):lobbyYellow,()=>{
                    if(!owned&&!ready){OpenMissions();return;}
                    ServiceAction(async()=>{
                        if(!service.Profile.inventory.Contains(choice.id))await service.Buy(choice.id);
                        await service.Equip(choice.id);game.RefreshPaint();
                    },OnlineGarageScreen);
                },24);action.interactable=!equipped;
            }
            LobbyPlate(page,925,125,635,687,new Color(.15f,.34f,.60f),"Collection");
            LobbyText(page,wardrobeSlot=="featured"?"ALL REWARDS":wardrobeSlot=="ready"?"READY TO CLAIM":CosmeticSlotLabel(wardrobeSlot,true),945,141,330,45,31,TextAnchor.MiddleLeft);
            LobbyText(page,catalog.Count(c=>service.Profile.inventory.Contains(c.id))+" / "+catalog.Length+" OWNED",1275,149,266,30,18,TextAnchor.MiddleRight);
            wardrobePage=Mathf.Clamp(wardrobePage,0,Mathf.Max(0,(catalog.Length-1)/6));
            foreach(var indexed in catalog.Skip(wardrobePage*6).Take(6).Select((item,index)=>new{item,index})) {
                var item=indexed.item;int i=indexed.index;bool equipped=service.Profile.equipment.Any(e=>e.cosmetic_id==item.id),owned=service.Profile.inventory.Contains(item.id),active=selected?.id==item.id;
                var rarity=CosmeticRarityColor(item.rarity);
                var tile=LobbyButton(page,"",943+i%2*308,195+i/2*188,296,180,active?new Color(.20f,.65f,.73f):new Color(.23f,.46f,.72f),()=>{previewCosmetic=item.id;ShopScreen();});tile.name="Cosmetic "+item.id;
                var panel=tile.GetComponent<LobbyPanel>();panel.Border=active?lobbyYellow:rarity;panel.BorderWidth=active?5:3;
                var glow=Box(tile.transform,16,22,128,128,new Color(rarity.r,rarity.g,rarity.b,.42f));glow.GetComponent<RoundedPanel>().Radius=64;
                var picture=Rect(tile.transform,4,10,152,152,"Item preview").gameObject.AddComponent<RawImage>();picture.raycastTarget=false;
                thumbnails.Show(item,look,picture);
                var tag=LobbyPlate(tile.transform,160,16,122,26,rarity,"Card rarity");LobbyText(tag,item.rarity.ToUpperInvariant(),2,0,118,26,14);
                LobbyText(tile.transform,item.name.ToUpperInvariant(),158,48,130,62,20,TextAnchor.MiddleLeft);
                LobbyText(tile.transform,equipped?"EQUIPPED":owned?"OWNED":SkinReady(item)?"READY TO CLAIM":SkinProgressLabel(item),158,114,130,50,15,TextAnchor.MiddleLeft,equipped?new Color(.72f,1,.61f):owned?Color.white:lobbyYellow);
            }
            if(catalog.Length==0) {
                LobbyText(page,"NOTHING HERE YET",945,348,595,70,30);
                LobbyText(page,"Matches and missions unlock new rewards.",965,426,555,48,22);
                LobbyButton(page,"FEATURED",1005,511,475,70,lobbyYellow,()=>{wardrobeSlot="featured";wardrobePage=0;previewCosmetic=null;ShopScreen();},27);
            }
            if(catalog.Length>6) {
                LobbyButton(page,"‹",943,762,90,43,lobbyBlue,()=>{wardrobePage--;ShopScreen();},29).interactable=wardrobePage>0;
                LobbyText(page,(wardrobePage+1)+" / "+Mathf.CeilToInt(catalog.Length/6f),1103,762,280,40,20);
                LobbyButton(page,"›",1451,762,90,43,lobbyBlue,()=>{wardrobePage++;ShopScreen();},29).interactable=(wardrobePage+1)*6<catalog.Length;
            }
            LobbyText(page,"Every reward is earned by playing. No purchases, no ads, ever.",65,839,825,34,19,TextAnchor.MiddleLeft);
            LobbyButton(page,"MISSIONS",1100,829,425,48,lobbyBlue,OpenMissions,21);
        }
        // A reward claimable right now is the strongest call to action; otherwise the rarest
        // unowned item is the standout, with nearest-to-unlock breaking ties.
        CosmeticItem FeaturedSkin(IEnumerable<CosmeticItem> items)=>items.Where(c=>!service.Profile.inventory.Contains(c.id)).OrderByDescending(c=>SkinReady(c)).ThenByDescending(c=>CosmeticRarityRank(c.rarity)).ThenByDescending(c=>SkinFraction(c)).ThenBy(c=>c.id).FirstOrDefault();
        int SkinProgress(CosmeticItem skin)=>skin.unlock_metric=="matches"?service.Profile.matches:skin.unlock_metric=="wins"?service.Profile.wins:service.Profile.xp;
        float SkinFraction(CosmeticItem skin)=>string.IsNullOrEmpty(skin.unlock_metric)?(skin.price>0?Mathf.Clamp01(service.Profile.bolts/(float)skin.price):1):Mathf.Clamp01(SkinProgress(skin)/(float)Mathf.Max(1,skin.unlock_target));
        bool SkinReady(CosmeticItem skin)=>string.IsNullOrEmpty(skin.unlock_metric)?service.Profile.bolts>=skin.price:SkinProgress(skin)>=skin.unlock_target;
        static string SkinMetricName(CosmeticItem skin)=>skin.unlock_metric=="matches"?"MATCHES":skin.unlock_metric=="wins"?"WINS":"XP";
        string SkinProgressLabel(CosmeticItem skin)=>string.IsNullOrEmpty(skin.unlock_metric)?skin.price+" BOLTS":Mathf.Min(SkinProgress(skin),skin.unlock_target)+" / "+skin.unlock_target+" "+SkinMetricName(skin);
        string SkinRemainingLabel(CosmeticItem skin)=>string.IsNullOrEmpty(skin.unlock_metric)?Mathf.Max(0,skin.price-service.Profile.bolts).ToString("N0")+" B TO GO":Mathf.Max(0,skin.unlock_target-SkinProgress(skin))+" "+SkinMetricName(skin)+" TO GO";
    }
}

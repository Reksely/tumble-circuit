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
        void OnlineGarageScreen()
        {
            game.FrameShowcase(false);Clear();servicePage=ServicePage.Garage;
            LobbyButton(page,"‹",30,24,100,76,lobbyBlue,Home,45);
            LobbyText(page,wardrobeShop?"SHOP":"CUSTOMIZE",151,23,650,77,43,TextAnchor.MiddleLeft);
            var wallet=LobbyPlate(page,1255,28,305,70,lobbyBlue,"Wardrobe wallet");
            LobbyText(wallet,"B",12,7,45,54,33,tint:lobbyYellow);LobbyText(wallet,service.Profile.bolts.ToString("N0"),70,7,215,54,30,TextAnchor.MiddleRight);
            LobbyPlate(page,30,125,885,687,new Color(.15f,.34f,.60f),"Collection");
            var all=(serviceCatalog?.cosmetics??Array.Empty<TumbleCircuit.Services.CosmeticItem>()).Where(c=>c.slot==wardrobeSlot).ToArray();
            LobbyText(page,"YOUR LOOK, YOUR WAY",63,141,570,45,31,TextAnchor.MiddleLeft);
            LobbyText(page,all.Count(c=>service.Profile.inventory.Contains(c.id))+" / "+all.Length+" OWNED",645,149,232,30,18,TextAnchor.MiddleRight);
            string[] slots={"body","paint","head","back"},names={"CHARACTER","PAINT","HEADWEAR","BACKPACKS"};
            for(int i=0;i<slots.Length;i++) {
                string slot=slots[i];LobbyButton(page,names[i],62+i*207,204,195,60,wardrobeSlot==slot?lobbyYellow:lobbyBlue,()=>{wardrobeSlot=slot;wardrobePage=0;previewCosmetic=null;OnlineGarageScreen();},21);
            }
            var catalog=all.Where(c=>wardrobeShop||service.Profile.inventory.Contains(c.id)).ToArray();
            var selected=catalog.FirstOrDefault(c=>c.id==previewCosmetic)??catalog.FirstOrDefault(c=>service.Profile.equipment.Any(e=>e.cosmetic_id==c.id))??catalog.FirstOrDefault();
            if(selected!=null){previewCosmetic=selected.id;game.PreviewCosmetic(selected);game.FaceShowcase(wardrobeSlot=="back");}
            if(!thumbnails)thumbnails=gameObject.AddComponent<CosmeticThumbnails>();
            wardrobePage=Mathf.Clamp(wardrobePage,0,Mathf.Max(0,(catalog.Length-1)/6));
            foreach(var indexed in catalog.Skip(wardrobePage*6).Take(6).Select((item,index)=>new{item,index})) {
                var item=indexed.item;int i=indexed.index;bool equipped=service.Profile.equipment.Any(e=>e.cosmetic_id==item.id),owned=service.Profile.inventory.Contains(item.id),active=selected?.id==item.id;
                var tile=LobbyButton(page,"",62+i%3*277,285+i/3*227,260,210,active?new Color(.20f,.65f,.73f):new Color(.23f,.46f,.72f),()=>{previewCosmetic=item.id;OnlineGarageScreen();});tile.name="Cosmetic "+item.id;
                var panel=tile.GetComponent<LobbyPanel>();panel.Border=active?lobbyYellow:panel.Border;panel.BorderWidth=active?5:3;
                var picture=Rect(tile.transform,57,6,146,146,"Item preview").gameObject.AddComponent<RawImage>();picture.raycastTarget=false;
                thumbnails.Show(item,CourierWardrobe.FromProfile(service.Profile),picture);
                LobbyText(tile.transform,item.name.ToUpperInvariant(),9,150,242,30,19);
                LobbyText(tile.transform,equipped?"EQUIPPED":owned?"OWNED":item.price==0?"FREE":item.price+" BOLTS",9,181,242,24,16,tint:equipped?new Color(.72f,1,.61f):owned?Color.white:lobbyYellow);
            }
            if(catalog.Length==0) {
                LobbyText(page,"YOUR COLLECTION STARTS HERE",100,348,745,70,30);
                LobbyText(page,"Find a look you love in the shop.",120,426,705,48,22);
                LobbyButton(page,"BROWSE SHOP",240,511,460,70,lobbyYellow,()=>{wardrobeShop=true;wardrobePage=0;OnlineGarageScreen();},27);
            }
            if(catalog.Length>6) {
                LobbyButton(page,"‹",65,755,90,43,lobbyBlue,()=>{wardrobePage--;OnlineGarageScreen();},29).interactable=wardrobePage>0;
                LobbyText(page,(wardrobePage+1)+" / "+Mathf.CeilToInt(catalog.Length/6f),333,755,280,40,20);
                LobbyButton(page,"›",785,755,90,43,lobbyBlue,()=>{wardrobePage++;OnlineGarageScreen();},29).interactable=(wardrobePage+1)*6<catalog.Length;
            }
            if(selected!=null) {
                LobbyText(page,selected.name.ToUpperInvariant(),960,143,585,70,36);
                LobbyText(page,"PREVIEW YOUR LOOK",980,213,545,36,18);
                LobbyButton(page,"↶ TURN",1070,581,355,51,lobbyBlue,()=>game.TurnShowcase(45),22);
                var card=LobbyPlate(page,995,666,510,137,new Color(.15f,.34f,.60f),"Equip look");
                bool equipped=service.Profile.equipment.Any(e=>e.cosmetic_id==selected.id),owned=service.Profile.inventory.Contains(selected.id);var choice=selected;
                LobbyText(card,equipped?"READY FOR YOUR NEXT RACE":owned?"THIS LOOK IS IN YOUR COLLECTION":"PREVIEW BEFORE YOU UNLOCK",14,9,482,35,17);
                var action=LobbyButton(card,equipped?"EQUIPPED":owned?"EQUIP LOOK":selected.price==0?"GET FREE LOOK":"UNLOCK / "+selected.price+" BOLTS",20,54,470,62,equipped?new Color(.26f,.61f,.53f):lobbyYellow,()=>ServiceAction(async()=>{
                    if(!service.Profile.inventory.Contains(choice.id))await service.Buy(choice.id);
                    await service.Equip(choice.id);game.RefreshPaint();
                },OnlineGarageScreen),24);action.interactable=!equipped;
            }
            LobbyText(page,"ALL LOOKS. SAME SKILLS.",65,839,825,34,19,TextAnchor.MiddleLeft);
            LobbyButton(page,wardrobeShop?"MY COLLECTION":"VISIT SHOP",1100,829,425,48,lobbyBlue,()=>{wardrobeShop=!wardrobeShop;wardrobePage=0;previewCosmetic=null;OnlineGarageScreen();},21);
        }
    }
}

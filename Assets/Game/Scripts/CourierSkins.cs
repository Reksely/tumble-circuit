using TumbleCircuit.Services;
using UnityEngine;

namespace TumbleCircuit
{
    // A skin is one authored character look. Its pieces are not editable in v1.
    public static class CourierSkins
    {
        public static readonly string[] Ids={"body_cloud","body_mallow","skin_picnic","skin_bubble","skin_petaldream","skin_mintpost","skin_star","skin_dewdrop"};
        public static string DisplayName(string id)
        {
            int index=System.Array.IndexOf(Ids,id);
            string[] names={"Cloud","Mallow","Picnic Captain","Bubble Beats","Petal Dream","Mint Post","Star Courier","Dewdrop Royal"};
            return index>=0?names[index]:"Courier";
        }
        public static bool Resolve(EquippedSlots selected, out EquippedSlots outfit, out Color paint)
        {
            outfit=null;paint=Color.white;
            string id=selected?.body;
            // Only a skin_* entry is a complete authored look, and only those own every
            // slot. body_cloud and body_mallow are plain bodies: they must keep the head,
            // back and paint the player equipped. Treating them as skins silently discarded
            // every hat and backpack a player owned and made the paint slot inert on them.
            if(id==null||!id.StartsWith("skin_",System.StringComparison.Ordinal))return false;
            bool mallow=id=="skin_bubble"||id=="skin_petaldream"||id=="skin_dewdrop";
            outfit=new EquippedSlots{body=mallow?"body_mallow":"body_cloud",head="head_none",back="back_none",
                emote=selected.emote,trail=selected.trail};
            switch(id) {
                case "skin_picnic":paint=GameCatalog.Hex("F9BC87");outfit.head="head_captain";outfit.back="back_parcel";break;
                case "skin_bubble":paint=GameCatalog.Hex("A8E2EC");outfit.head="head_orbit";break;
                case "skin_petaldream":paint=GameCatalog.Hex("EFAACB");break;
                case "skin_mintpost":paint=GameCatalog.Hex("ABE6BC");outfit.back="back_parcel";break;
                case "skin_star":paint=GameCatalog.Hex("F5D57D");outfit.back="back_jets";break;
                case "skin_dewdrop":paint=GameCatalog.Hex("C7AFF0");outfit.head="head_crown";break;
                default:paint=GameCatalog.Hex("F3B28B");break;
            }
            return true;
        }
    }
}

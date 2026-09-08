using System;
using System.Linq;
using UnityEngine;
using TumbleCircuit.Services;

namespace TumbleCircuit
{
    public static class CourierWardrobe
    {
        public static EquippedSlots FromProfile(ServiceProfile profile) => new EquippedSlots {
            body=profile?.equipment?.FirstOrDefault(e=>e.slot=="body")?.cosmetic_id,
            paint=profile?.equipment?.FirstOrDefault(e=>e.slot=="paint")?.cosmetic_id,
            head=profile?.equipment?.FirstOrDefault(e=>e.slot=="head")?.cosmetic_id,
            back=profile?.equipment?.FirstOrDefault(e=>e.slot=="back")?.cosmetic_id
        };
        public static void Apply(Transform robot,EquippedSlots outfit)
        {
            if(outfit==null)return;
            Attach(robot,"Head",outfit.head);
            Attach(robot,"Body",outfit.back);
            if(!string.IsNullOrEmpty(outfit.head)&&outfit.head!="head_none")
                foreach(var part in robot.GetComponentsInChildren<Transform>())if((part.name.StartsWith("Antenna_",StringComparison.Ordinal)||part.name.StartsWith("EarPetal_",StringComparison.Ordinal)))part.gameObject.SetActive(false);
            if(!string.IsNullOrEmpty(outfit.back)&&outfit.back!="back_none")
                foreach(var part in robot.GetComponentsInChildren<Transform>())if(part.name=="Courier_Backpack"||part.name=="Backpack_Seal"||part.name=="MallowTail")part.gameObject.SetActive(false);
        }
        static void Attach(Transform robot,string pivot,string id)
        {
            string asset=id=="head_captain"?"CaptainCap":id=="head_crown"?"SignalCrown":id=="head_orbit"?"OrbitHeadphones":id=="back_parcel"?"ParcelPack":id=="back_jets"?"TwinJetPack":null;
            if(asset==null)return;
            var parent=robot.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name==pivot);
            var prefab=Resources.Load<GameObject>(asset);if(!parent||!prefab)return;
            var item=UnityEngine.Object.Instantiate(prefab,parent).transform;
            // Both FBXs use Blender-native pivot axes. The robot root already applies the axis conversion.
            item.localPosition=Vector3.zero;item.localRotation=Quaternion.identity;item.localScale=Vector3.one;
            // The round body is deeper and wider than the retired separate head/torso model.
            // FBX native child units are compensated by the imported root scale (currently 100).
            float nativeUnit=1f/Mathf.Abs(robot.localScale.z);
            if(id=="head_orbit") { item.localPosition=new Vector3(0,0,-.3f*nativeUnit);item.localScale=Vector3.one*1.6f; }
            if(pivot=="Body") item.localPosition=new Vector3(0,.34f*nativeUnit,0);
        }
    }
}

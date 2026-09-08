using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TumbleCircuit.Editor
{
    public static class PierArtImport
    {
        static readonly Dictionary<string,string> Colors=new Dictionary<string,string>{
            {"Wood","D2AB7D"},{"DarkWood","806452"},{"Teal","42ACB5"},{"Coral","EF867D"},
            {"Cream","FFF2D4"},{"Glow","FFE6A0"},{"Sand","ECCD94"},{"Leaf","64B984"},{"Water","258FAF"}
        };
        public static void ApplyPalette(GameObject source)
        {
            foreach(var renderer in source.GetComponentsInChildren<MeshRenderer>()) {
                var pieces=renderer.name.Split('_');
                if(pieces.Length<3||!Colors.TryGetValue(pieces[1],out string hex))throw new InvalidOperationException("Unknown pier material group: "+renderer.name);
                string kind=pieces[1],name="Pier_"+kind,path="Assets/Game/Art/Materials/"+name+".mat";
                bool surface=kind=="Wood"||kind=="DarkWood"||kind=="Sand"||kind=="Leaf";
                var shader=kind=="Water"?Resources.Load<Shader>("GardenWater"):surface?Resources.Load<Shader>("GardenSurface"):Shader.Find("Universal Render Pipeline/Lit");
                if(!shader)throw new InvalidOperationException("Missing pier shader for "+kind);
                var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!material){material=new Material(shader){name=name};AssetDatabase.CreateAsset(material,path);}
                material.shader=shader;material.SetColor("_BaseColor",GameCatalog.Hex(hex));
                if(surface){material.SetColor("_AccentColor",Color.Lerp(GameCatalog.Hex(hex),Color.white,.16f));material.SetFloat("_Kind",kind=="Leaf"?3:kind=="Sand"?5:4);material.SetFloat("_Wrap",.45f);}
                if(kind=="Water") {
                    material.SetColor("_ShallowColor",GameCatalog.Hex("72D5C4"));material.SetVector("_ShoreFade",new Vector4(0,65,130,190));
                    renderer.shadowCastingMode=ShadowCastingMode.Off;
                }
                if(kind=="Glow"){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",GameCatalog.Hex(hex)*.28f);}
                material.enableInstancing=true;EditorUtility.SetDirty(material);renderer.sharedMaterial=material;
            }
        }
    }
}

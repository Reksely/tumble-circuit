using System;
using UnityEditor;
using UnityEngine;

namespace TumbleCircuit.Editor
{
    public static class PierRollerImport
    {
        [MenuItem("Tumble Circuit/Import Blender Pier Roller")]
        public static void Bake()
        {
            BakeAsset("PierRoller",5.4f);
            BakeAsset("CloudCrossing",6);
        }
        static void BakeAsset(string asset,float width)
        {
            string sourcePath="Assets/Game/Art/Models/"+asset+".fbx";
            AssetDatabase.Refresh();
            var importer=AssetImporter.GetAtPath(sourcePath) as ModelImporter;
            if(!importer)throw new InvalidOperationException("Missing Blender pier roller export.");
            importer.isReadable=asset=="CloudCrossing";
            importer.importCameras=false;importer.importLights=false;importer.importAnimation=false;importer.SaveAndReimport();
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            var root=new GameObject(asset);
            try {
                var model=UnityEngine.Object.Instantiate(source,root.transform,false);
                var renderers=model.GetComponentsInChildren<Renderer>();
                if(renderers.Length==0)throw new InvalidOperationException("Pier roller has no mesh.");
                var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                float scale=width/bounds.size.x;
                model.transform.localScale*=scale;model.transform.localPosition-=bounds.center*scale;
                foreach(var renderer in renderers) {
                    bool cream=renderer.name.Contains("Cream");string name=cream?asset+"_Cream":asset+"_Coral";
                    string path="Assets/Game/Art/Materials/"+name+".mat";
                    var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                    if(!material){material=new Material(Resources.Load<Shader>("CloudCharacter"));AssetDatabase.CreateAsset(material,path);}
                    material.color=GameCatalog.Hex(cream?"FFF2D5":asset=="CloudCrossing"?"8ACFC4":"ED9DAD");EditorUtility.SetDirty(material);
                    renderer.sharedMaterial=material;
                }
                PrefabUtility.SaveAsPrefabAsset(root,"Assets/Game/Resources/"+asset+".prefab");AssetDatabase.SaveAssets();
                bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                Debug.Log(asset+"_IMPORTED parts="+renderers.Length+" bounds="+bounds.size);
            } finally {UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}

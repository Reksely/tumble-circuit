using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TumbleCircuit.Editor
{
    public static class SculptedGardenImport
    {
        public static void Bake()
        {
            BakeAsset("MeadowShrubSculpt","MeadowShrub","MeadowShrub","9ACCB0");
            BakeAsset("GardenIslet","GardenIslet","CloudCrossing","FFF0D8");
        }
        static Bounds BoundsOf(GameObject model)
        {
            var renderers=model.GetComponentsInChildren<Renderer>();
            if(renderers.Length==0)throw new System.InvalidOperationException(model.name+" has no rendered geometry.");
            var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
            return bounds;
        }
        static void BakeAsset(string sourceName,string resourceName,string referenceName,string hex)
        {
            string sourcePath="Assets/Game/Art/Models/"+sourceName+".fbx";
            if(!File.Exists(sourcePath))return;
            var importer=AssetImporter.GetAtPath(sourcePath) as ModelImporter;
            if(!importer)throw new System.InvalidOperationException("Cannot import "+sourcePath);
            importer.isReadable=true;importer.importCameras=false;importer.importLights=false;importer.importAnimation=false;
            importer.importNormals=ModelImporterNormals.Import;importer.meshCompression=ModelImporterMeshCompression.Off;importer.SaveAndReimport();
            var reference=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Resources/"+referenceName+".prefab");
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            if(!reference||!source)throw new System.InvalidOperationException("Missing sculpt or normalization reference: "+sourceName);
            var model=Object.Instantiate(source);var target=Object.Instantiate(reference);var root=new GameObject(resourceName);
            try {
                var original=BoundsOf(model);var desired=BoundsOf(target);
                var scale=new Vector3(desired.size.x/Mathf.Max(.001f,original.size.x),desired.size.y/Mathf.Max(.001f,original.size.y),desired.size.z/Mathf.Max(.001f,original.size.z));
                Vector3 pivot=original.center,destination=desired.center;
                if(sourceName=="MeadowShrubSculpt") {
                    scale=Vector3.one*Mathf.Min(scale.x,scale.z);
                    pivot.y=original.min.y;destination.y=desired.min.y;
                }
                var fit=Matrix4x4.TRS(destination,Quaternion.identity,scale)*Matrix4x4.Translate(-pivot);
                var pieces=new List<CombineInstance>();
                foreach(var filter in model.GetComponentsInChildren<MeshFilter>()) {
                    if(!filter.sharedMesh)continue;
                    for(int sub=0;sub<filter.sharedMesh.subMeshCount;sub++)pieces.Add(new CombineInstance{mesh=filter.sharedMesh,subMeshIndex=sub,transform=fit*filter.transform.localToWorldMatrix});
                }
                var mesh=new Mesh{name=sourceName,indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(pieces.ToArray(),true,true);mesh.RecalculateBounds();
                Directory.CreateDirectory("Assets/Game/Art/Meshes");
                string meshPath="Assets/Game/Art/Meshes/"+sourceName+".asset";
                var saved=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if(saved){EditorUtility.CopySerialized(mesh,saved);Object.DestroyImmediate(mesh);mesh=saved;EditorUtility.SetDirty(mesh);}
                else AssetDatabase.CreateAsset(mesh,meshPath);
                string materialPath="Assets/Game/Art/Materials/"+sourceName+".mat";
                var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if(!material){material=new Material(Resources.Load<Shader>("CloudCharacter"));AssetDatabase.CreateAsset(material,materialPath);}
                material.shader=Resources.Load<Shader>("CloudCharacter");material.color=GameCatalog.Hex(hex);material.enableInstancing=true;EditorUtility.SetDirty(material);
                root.AddComponent<MeshFilter>().sharedMesh=mesh;root.AddComponent<MeshRenderer>().sharedMaterial=material;
                PrefabUtility.SaveAsPrefabAsset(root,"Assets/Game/Resources/"+resourceName+".prefab");
                Debug.Log("SCULPT_IMPORTED "+sourceName+" bounds="+mesh.bounds+" vertices="+mesh.vertexCount);
            } finally {Object.DestroyImmediate(model);Object.DestroyImmediate(target);Object.DestroyImmediate(root);}
        }
    }
}

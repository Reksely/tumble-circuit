using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TumbleCircuit.Editor
{
    public static class GardenArtImport
    {
        public static bool IsGardenSet(string name) => name=="GardenRaceSet"||name=="CloudHopSet"||name=="MeadowLobby";

        // Keep the Blender source editable while shipping one static mesh per material.
        // World matrices bake the FBX axis conversion into an identity-root Unity prefab.
        static void RestoreAuthoredX(Mesh mesh)
        {
            // Blender +X imports as Unity -X with this FBX convention. Garden source
            // coordinates are explicitly defined in gameplay metres, so restore X,
            // including triangle winding and tangent handedness after the reflection.
            var vertices=mesh.vertices;var normals=mesh.normals;var tangents=mesh.tangents;
            for(int i=0;i<vertices.Length;i++)vertices[i].x=-vertices[i].x;
            for(int i=0;i<normals.Length;i++)normals[i].x=-normals[i].x;
            for(int i=0;i<tangents.Length;i++){tangents[i].x=-tangents[i].x;tangents[i].w=-tangents[i].w;}
            var triangles=mesh.triangles;
            for(int i=0;i<triangles.Length;i+=3){int swap=triangles[i+1];triangles[i+1]=triangles[i+2];triangles[i+2]=swap;}
            mesh.vertices=vertices;mesh.normals=normals;mesh.tangents=tangents;mesh.triangles=triangles;
        }
        public static GameObject BuildPrefabSource(GameObject source,string name)
        {
            var groups=new Dictionary<Material,List<CombineInstance>>();
            foreach(var filter in source.GetComponentsInChildren<MeshFilter>())
            {
                var renderer=filter.GetComponent<MeshRenderer>();
                if(!renderer||!filter.sharedMesh)continue;
                for(int i=0;i<filter.sharedMesh.subMeshCount;i++)
                {
                    var material=renderer.sharedMaterials[i];
                    if(!groups.TryGetValue(material,out var list))groups[material]=list=new List<CombineInstance>();
                    list.Add(new CombineInstance{mesh=filter.sharedMesh,subMeshIndex=i,transform=filter.transform.localToWorldMatrix});
                }
            }
            string directory="Assets/Game/Art/Meshes/"+name;Directory.CreateDirectory(directory);
            var root=new GameObject(name);
            foreach(var group in groups)
            {
                var mesh=new Mesh{name=name+"_"+group.Key.name,indexFormat=IndexFormat.UInt32};
                mesh.CombineMeshes(group.Value.ToArray(),true,true);
                RestoreAuthoredX(mesh);mesh.RecalculateBounds();
                string path=directory+"/"+group.Key.name+".asset";
                var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(existing){EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;mesh.UploadMeshData(false);EditorUtility.SetDirty(mesh);}
                else AssetDatabase.CreateAsset(mesh,path);
                var part=new GameObject(group.Key.name);part.transform.SetParent(root.transform,false);
                part.AddComponent<MeshFilter>().sharedMesh=mesh;
                part.AddComponent<MeshRenderer>().sharedMaterial=group.Key;
            }
            return root;
        }
    }
}

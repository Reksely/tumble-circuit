using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TumbleCircuit.Editor
{
    public static class GardenArtImport
    {
        public static bool IsGardenSet(string name) => name=="GardenRaceSet"||name=="CloudHopSet"||name=="GardenRaceSetSurround"||name=="CloudHopSetSurround"||name=="MeadowLobby"||name=="PierSet";

        // Preserve the authored geometry, but give its palette the same soft
        // lighting and material detail as the newer pond environments.
        public static void ApplyPalette(GameObject source)
        {
            foreach(var renderer in source.GetComponentsInChildren<MeshRenderer>())foreach(var material in renderer.sharedMaterials) {
                if(!material||!material.name.StartsWith("Garden_"))continue;
                string kind=material.name.Substring(7);
                bool turf=kind=="Mint"||kind=="Lime",wood=kind=="Wood",earth=kind=="Biscuit";
                Color color=material.color;
                if(kind=="Mint")color=GameCatalog.Hex("62B65C");
                if(kind=="Lime")color=GameCatalog.Hex("AED576");
                material.shader=Resources.Load<Shader>("GardenSurface");
                material.color=color;
                material.SetColor("_AccentColor",Color.Lerp(color,Color.white,turf?.19f:.09f));
                material.SetColor("_CliffColor",color*.82f);
                material.SetColor("_ShadeColor",new Color(.82f,.87f,.97f,1));
                material.SetFloat("_Kind",turf?0:wood?4:earth?2:5);
                material.SetFloat("_DetailStrength",turf?.48f:.2f);
                material.SetFloat("_Wrap",.35f);material.SetFloat("_Rim",.035f);
                material.enableInstancing=true;EditorUtility.SetDirty(material);
            }
        }

        public static bool IsFeatureProp(string name)=>name=="SeedCannon"||name=="SeedBomb"||name=="TippingPlank";

        // Keep authored geometry and orientation, normalizing only the prefab's
        // dimensions and pivot to the collision geometry's units.
        public static GameObject PrepareFeatureProp(GameObject model,string name)
        {
            var root=new GameObject(name);model.transform.SetParent(root.transform,false);
            var renderers=model.GetComponentsInChildren<Renderer>();
            if(renderers.Length==0){Object.DestroyImmediate(root);throw new System.InvalidOperationException(name+" has no rendered geometry.");}
            var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
            Vector3 scale;
            if(name=="TippingPlank")scale=new Vector3(8/Mathf.Max(.01f,bounds.size.x),.6f/Mathf.Max(.01f,bounds.size.y),14/Mathf.Max(.01f,bounds.size.z));
            else {float amount=(name=="SeedBomb"?.9f:2.4f)/Mathf.Max(.01f,name=="SeedBomb"?Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z):bounds.size.x);scale=Vector3.one*amount;}
            model.transform.localScale=Vector3.Scale(model.transform.localScale,scale);
            Vector3 pivot=new Vector3(bounds.center.x,name=="TippingPlank"?bounds.max.y:name=="SeedCannon"?bounds.min.y:bounds.center.y,bounds.center.z);
            model.transform.localPosition-=Vector3.Scale(pivot,scale);
            foreach(var renderer in renderers) {
                string part=renderer.name.ToLowerInvariant();string hex;
                if(name=="SeedCannon")hex=part.Contains("mouth")?"493752":part.Contains("rim")?"FFD0DB":part.Contains("base")?"A6DCC8":"EBA6B7";
                else if(name=="SeedBomb")hex=part.Contains("leaf")||part.Contains("stem")?"9ED9BC":"EFA4BC";
                else hex=part.Contains("cream")||part.Contains("rim")?"FFF0D6":"EBA6B7";
                string path="Assets/Game/Art/Materials/"+name+"_"+hex+".mat";
                var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!material){material=new Material(Resources.Load<Shader>("CloudCharacter"));AssetDatabase.CreateAsset(material,path);}
                material.shader=Resources.Load<Shader>("CloudCharacter");material.color=GameCatalog.Hex(hex);material.enableInstancing=true;EditorUtility.SetDirty(material);
                var materials=renderer.sharedMaterials;for(int m=0;m<materials.Length;m++)materials[m]=material;renderer.sharedMaterials=materials;
            }
            return root;
        }

        // Keep the Blender source editable while shipping one static mesh per material.
        // World matrices bake the FBX axis conversion into an identity-root Unity prefab.
        static void RestoreAuthoredAxes(Mesh mesh,bool positiveSourceY)
        {
            // Legacy garden sources run along -Y; the GUI-authored pier runs along +Y.
            // Restore Blender X for both, and pier Y to gameplay +Z. Winding and
            // tangent handedness must follow the determinant of that conversion.
            float depth=positiveSourceY?-1:1;
            var vertices=mesh.vertices;var normals=mesh.normals;var tangents=mesh.tangents;
            for(int i=0;i<vertices.Length;i++){vertices[i].x=-vertices[i].x;vertices[i].z*=depth;}
            for(int i=0;i<normals.Length;i++){normals[i].x=-normals[i].x;normals[i].z*=depth;}
            for(int i=0;i<tangents.Length;i++){tangents[i].x=-tangents[i].x;tangents[i].z*=depth;tangents[i].w*=-depth;}
            var triangles=mesh.triangles;
            if(!positiveSourceY)for(int i=0;i<triangles.Length;i+=3){int swap=triangles[i+1];triangles[i+1]=triangles[i+2];triangles[i+2]=swap;}
            mesh.vertices=vertices;mesh.normals=normals;mesh.tangents=tangents;mesh.triangles=triangles;
        }
        // Reuse a crown already authored in Blender as a low rounded bank shrub.
        // This creates a reusable prop from the original asset, without new procedural modeling.
        public static void ExtractMeadowShrub(GameObject source)
        {
            MeshFilter crown=null;
            foreach(var f in source.GetComponentsInChildren<MeshFilter>())if(f.name.StartsWith("Rounded tree crown")){crown=f;break;}
            if(!crown)return;
            var mesh=new Mesh{name="Meadow shrub"};
            mesh.CombineMeshes(new[]{new CombineInstance{mesh=crown.sharedMesh,transform=crown.transform.localToWorldMatrix}},true,true);
            var bounds=mesh.bounds;var vertices=mesh.vertices;
            float scale=1/Mathf.Max(.01f,bounds.size.y);
            for(int i=0;i<vertices.Length;i++)vertices[i]=(vertices[i]-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z))*scale;
            mesh.vertices=vertices;mesh.RecalculateBounds();
            const string path="Assets/Game/Art/Meshes/MeadowShrub.asset";
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved){EditorUtility.CopySerialized(mesh,saved);Object.DestroyImmediate(mesh);mesh=saved;EditorUtility.SetDirty(saved);}
            else AssetDatabase.CreateAsset(mesh,path);
            var prop=new GameObject("MeadowShrub");prop.AddComponent<MeshFilter>().sharedMesh=mesh;
            prop.AddComponent<MeshRenderer>().sharedMaterial=crown.GetComponent<MeshRenderer>().sharedMaterial;
            PrefabUtility.SaveAsPrefabAsset(prop,"Assets/Game/Resources/MeadowShrub.prefab");Object.DestroyImmediate(prop);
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
                RestoreAuthoredAxes(mesh,name=="PierSet");mesh.RecalculateBounds();
                string path=directory+"/"+group.Key.name+".asset";
                var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(existing){
                    if(name=="PierSet") {
                        // CopySerialized updates CPU bounds but can leave a loaded GPU buffer stale.
                        // Explicit mesh setters invalidate that buffer for same-session art previews.
                        existing.Clear();existing.indexFormat=mesh.indexFormat;
                        existing.vertices=mesh.vertices;existing.normals=mesh.normals;existing.tangents=mesh.tangents;
                        existing.uv=mesh.uv;existing.triangles=mesh.triangles;existing.bounds=mesh.bounds;
                    }else EditorUtility.CopySerialized(mesh,existing);
                    Object.DestroyImmediate(mesh);mesh=existing;mesh.UploadMeshData(false);EditorUtility.SetDirty(mesh);
                }
                else AssetDatabase.CreateAsset(mesh,path);
                var part=new GameObject(group.Key.name);part.transform.SetParent(root.transform,false);
                part.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=part.AddComponent<MeshRenderer>();renderer.sharedMaterial=group.Key;
                if(group.Key.name=="Pier_Water")renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
            return root;
        }
    }
}

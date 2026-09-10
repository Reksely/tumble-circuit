using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TumbleCircuit
{
    public static class PondGarden
    {
        static Material grass,stone,foundation,leaves,lightLeaves,water,blossoms,flowerCenters;
        static Material Surface(string name,Color color,Color accent,float kind)
        {
            var m=new Material(Resources.Load<Shader>("GardenSurface")){name=name,color=color};
            m.SetColor("_AccentColor",accent);m.SetFloat("_Kind",kind);return m;
        }
        static void Materials()
        {
            if(grass)return;
            grass=Surface("Meadow grass",new Color(.38f,.61f,.30f),new Color(.59f,.77f,.40f),0);
            grass.SetFloat("_DetailStrength",.6f);grass.SetColor("_CliffColor",new Color(.76f,.65f,.51f));
            stone=Surface("Garden paving",new Color(.76f,.79f,.65f),new Color(.87f,.85f,.73f),1);
            foundation=Surface("River stone",new Color(.42f,.38f,.56f),new Color(.60f,.56f,.70f),2);
            leaves=Surface("Pond leaves",new Color(.30f,.52f,.35f),new Color(.42f,.66f,.38f),3);
            lightLeaves=Surface("Sunlit pond leaves",new Color(.47f,.66f,.42f),new Color(.65f,.78f,.47f),3);
            leaves.SetFloat("_DetailStrength",.25f);lightLeaves.SetFloat("_DetailStrength",.25f);
            blossoms=WorldArt.Material(new Color(1,.69f,.74f));flowerCenters=WorldArt.Material(new Color(1,.85f,.39f));
            water=new Material(Resources.Load<Shader>("GardenWater")){name="Pond water"};
            water.SetColor("_BaseColor",new Color(.045f,.49f,.57f));water.SetColor("_ShallowColor",new Color(.26f,.73f,.72f));
        }
        public static bool Build(Transform root,Camera camera)
        {
            var prefab=Resources.Load<GameObject>("PondGarden");if(!prefab)return false;
            Materials();
            var scene=Object.Instantiate(prefab,root,false);scene.name="Pond garden";
            // This FBX's -Z-forward convention reverses both horizontal source axes.
            scene.transform.localRotation=Quaternion.Euler(0,180,0)*scene.transform.localRotation;
            foreach(var r in scene.GetComponentsInChildren<Renderer>()) {
                bool pond=r.name.StartsWith("PondWater");r.sharedMaterial=pond?water:grass;
                if(pond)r.shadowCastingMode=ShadowCastingMode.Off;
            }
            camera.GetUniversalAdditionalCameraData().requiresDepthTexture=true;
            var triangles=new List<Vector3>();
            foreach(var f in scene.GetComponentsInChildren<MeshFilter>().Where(f=>!f.name.StartsWith("PondWater"))) {
                var vertices=f.sharedMesh.vertices;
                foreach(int i in f.sharedMesh.triangles)triangles.Add(root.InverseTransformPoint(f.transform.TransformPoint(vertices[i])));
            }
            // Deliberate repeated beds replace evenly scattered isolated plants.
            Scatter(root,triangles,"MeadowShrub",leaves,487,34,2.1f,3.3f);
            Scatter(root,triangles,"MeadowShrub",lightLeaves,541,25,1.5f,2.5f);
            Scatter(root,triangles,"SoftBlock",foundation,719,36,.8f,1.4f);
            Scatter(root,triangles,"BloomPickup",blossoms,811,94,1.0f,1.6f,"BloomPetals","Pink shoreline flower beds");
            Scatter(root,triangles,"BloomPickup",flowerCenters,811,94,1.0f,1.6f,"BloomCenter","Warm flower centers");
            BuildGardenLandmarks(root,triangles);
            return true;
        }
        static void BuildGardenLandmarks(Transform root,List<Vector3> terrain)
        {
            // Authored plump cloud-islands and blossoms form three shore focal points.
            // The near shore stays low so it cannot cover the arena or the player.
            var island=Resources.Load<GameObject>("GardenIslet")??Resources.Load<GameObject>("CloudCrossing");
            var bloom=Resources.Load<GameObject>("BloomPickup");
            if(!island||!bloom)return;
            foreach(var point in new[]{new Vector2(-23,9),new Vector2(23,13),new Vector2(0,31)}) {
                if(!Height(terrain,point.x,point.y,out float y))continue;
                var garden=new GameObject("Blossom shore landmark").transform;garden.SetParent(root,false);
                garden.localPosition=new Vector3(point.x,y-.18f,point.y);
                var bed=Object.Instantiate(island,garden,false);bed.transform.localScale=new Vector3(.7f,.75f,.65f);
                for(int i=0;i<5;i++) {
                    var flower=Object.Instantiate(bloom,garden,false);
                    float angle=i*Mathf.PI*.4f;
                    flower.transform.localPosition=new Vector3(Mathf.Sin(angle)*1.05f,.28f,Mathf.Cos(angle)*.8f);
                    flower.transform.localScale=Vector3.one*(i%2==0?2.2f:1.6f);
                    foreach(var renderer in flower.GetComponentsInChildren<Renderer>())renderer.sharedMaterial=renderer.name=="BloomCenter"?flowerCenters:blossoms;
                }
                foreach(var collider in garden.GetComponentsInChildren<Collider>()){collider.enabled=false;Object.Destroy(collider);}
            }
        }
        static Material orbital;
        public static void ApplyOrbital(Transform arena)
        {
            Materials();
            if(!orbital)orbital=Surface("Orbital sun court",GameCatalog.Hex("E8B845"),GameCatalog.Hex("F6D77B"),6);
            arena.Find("Arena surface").GetComponent<Renderer>().sharedMaterial=orbital;
            arena.Find("Arena foundation").GetComponent<Renderer>().sharedMaterial=foundation;
            ArenaPresentation.Build(arena,true);
        }
        public static void ApplyArena(Transform arena)
        {
            if(!arena)return;
            Materials();
            foreach(var r in arena.GetComponentsInChildren<Renderer>()) {
                if(r.name=="Block arena floor")r.sharedMaterial=stone;
                if(r.name=="Block arena foundation")r.sharedMaterial=foundation;
                if(r.name=="Lane seam"||r.name=="Tile seam")r.enabled=false;
            }
            if(arena.name=="Fixed block arena")ArenaPresentation.Build(arena,false);
        }
        // Sample the authored triangles without installing decorative physics colliders.
        static bool Height(List<Vector3> triangles,float x,float z,out float y)
        {
            y=float.NegativeInfinity;
            for(int i=0;i<triangles.Count;i+=3) {
                var a=triangles[i];var b=triangles[i+1];var c=triangles[i+2];
                float denominator=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z);
                if(Mathf.Abs(denominator)<.00001f)continue;
                float u=((b.z-c.z)*(x-c.x)+(c.x-b.x)*(z-c.z))/denominator;
                float v=((c.z-a.z)*(x-c.x)+(a.x-c.x)*(z-c.z))/denominator;
                if(u<0||v<0||u+v>1)continue;
                y=Mathf.Max(y,u*a.y+v*b.y+(1-u-v)*c.y);
            }
            return y> -3.9f;
        }
        static void Scatter(Transform root,List<Vector3> terrain,string asset,Material material,int seed,int count,float min,float max,string partName=null,string label=null)
        {
            var prefab=Resources.Load<GameObject>(asset);if(!prefab)return;
            var filters=prefab.GetComponentsInChildren<MeshFilter>().Where(f=>partName==null||f.name==partName).ToArray();
            var pieces=new List<CombineInstance>();var random=new System.Random(seed);
            for(int i=0,attempt=0;i<count&&attempt<count*8;attempt++) {
                // Eight broad planting pockets, with visible open shoreline between.
                int bed=attempt%8;
                float angle=bed*Mathf.PI*.25f+((float)random.NextDouble()-.5f)*.30f;
                float radius=20+(float)random.NextDouble()*7;
                float x=Mathf.Cos(angle)*radius*1.25f,z=8+Mathf.Sin(angle)*radius;
                if(!Height(terrain,x,z,out float y))continue;
                float size=Mathf.Lerp(min,max,(float)random.NextDouble());
                var scale=asset=="SoftBlock"?new Vector3(size,size*.6f,size):Vector3.one*size;
                var matrix=Matrix4x4.TRS(new Vector3(x,y+(asset=="BloomPickup"?.12f:-.14f),z),Quaternion.Euler(0,(float)random.NextDouble()*360,0),scale);
                if(asset=="MeadowShrub") {
                    // Compose low overlapping clumps from the retained Blender crown.
                    // The broad silhouette reads as planting instead of isolated upright balls.
                    for(int lobe=0;lobe<3;lobe++) {
                        var offset=new Vector3((lobe-1)*.36f,0,lobe==1?.16f:0);
                        var shape=new Vector3(lobe==1?1.05f:.82f,lobe==1?.68f:.46f,.86f);
                        var cluster=Matrix4x4.TRS(offset,Quaternion.identity,shape);
                        foreach(var f in filters)pieces.Add(new CombineInstance{mesh=f.sharedMesh,transform=matrix*cluster*f.transform.localToWorldMatrix});
                    }
                }else foreach(var f in filters)pieces.Add(new CombineInstance{mesh=f.sharedMesh,transform=matrix*f.transform.localToWorldMatrix});
                i++;
            }
            var mesh=new Mesh{name=material.name+" authored foliage batch",indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(pieces.ToArray(),true,true);
            var part=new GameObject(label??material.name);part.transform.SetParent(root,false);
            part.AddComponent<MeshFilter>().sharedMesh=mesh;part.AddComponent<MeshRenderer>().sharedMaterial=material;
            part.AddComponent<OwnedPresentationMesh>().Value=mesh;
        }
    }
}

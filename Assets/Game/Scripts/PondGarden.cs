using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TumbleCircuit
{
    public static class PondGarden
    {
        static Material grass,stone,foundation,leaves,lightLeaves,water;
        static Material Surface(string name,Color color,Color accent,float kind)
        {
            var m=new Material(Resources.Load<Shader>("GardenSurface")){name=name,color=color};
            m.SetColor("_AccentColor",accent);m.SetFloat("_Kind",kind);return m;
        }
        static void Materials()
        {
            if(grass)return;
            grass=Surface("Meadow grass",new Color(.28f,.52f,.14f),new Color(.48f,.69f,.24f),0);
            stone=Surface("Garden paving",new Color(.72f,.76f,.59f),new Color(.83f,.83f,.69f),1);
            foundation=Surface("River stone",new Color(.38f,.47f,.44f),new Color(.55f,.62f,.53f),2);
            leaves=Surface("Pond leaves",new Color(.16f,.42f,.16f),new Color(.36f,.62f,.18f),3);
            lightLeaves=Surface("Sunlit pond leaves",new Color(.34f,.52f,.13f),new Color(.61f,.73f,.24f),3);
            water=new Material(Resources.Load<Shader>("GardenWater")){name="Pond water"};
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
            Scatter(root,triangles,"GardenPlant",leaves,241,310,.65f,1.7f);
            Scatter(root,triangles,"GardenPlant",lightLeaves,359,120,.5f,1.2f);
            Scatter(root,triangles,"SoftBlock",foundation,719,48,.45f,1.0f);
            return true;
        }
        public static void ApplyArena(Transform arena)
        {
            Materials();
            foreach(var r in arena.GetComponentsInChildren<Renderer>()) {
                if(r.name=="Block arena floor")r.sharedMaterial=stone;
                if(r.name=="Block arena foundation")r.sharedMaterial=foundation;
                if(r.name=="Lane seam"||r.name=="Tile seam")r.enabled=false;
            }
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
        static void Scatter(Transform root,List<Vector3> terrain,string asset,Material material,int seed,int count,float min,float max)
        {
            var prefab=Resources.Load<GameObject>(asset);if(!prefab)return;
            var filters=prefab.GetComponentsInChildren<MeshFilter>();
            var pieces=new List<CombineInstance>();var random=new System.Random(seed);
            for(int i=0,attempt=0;i<count&&attempt<count*8;attempt++) {
                float angle=(float)random.NextDouble()*Mathf.PI*2;
                float radius=18+(float)random.NextDouble()*13;
                float x=Mathf.Cos(angle)*radius*1.25f,z=8+Mathf.Sin(angle)*radius;
                if(!Height(terrain,x,z,out float y))continue;
                float size=Mathf.Lerp(min,max,(float)random.NextDouble());
                var scale=asset=="SoftBlock"?new Vector3(size,size*.6f,size):Vector3.one*size;
                var matrix=Matrix4x4.TRS(new Vector3(x,y-.14f,z),Quaternion.Euler(0,(float)random.NextDouble()*360,0),scale);
                foreach(var f in filters)pieces.Add(new CombineInstance{mesh=f.sharedMesh,transform=matrix*f.transform.localToWorldMatrix});
                i++;
            }
            var mesh=new Mesh{name=material.name+" authored foliage batch",indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(pieces.ToArray(),true,true);
            var part=new GameObject(material.name);part.transform.SetParent(root,false);
            part.AddComponent<MeshFilter>().sharedMesh=mesh;part.AddComponent<MeshRenderer>().sharedMaterial=material;
            part.AddComponent<OwnedPresentationMesh>().Value=mesh;
        }
    }
}

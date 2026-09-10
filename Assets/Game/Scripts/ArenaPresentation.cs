using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TumbleCircuit
{
    // An authored soft-block facade below the existing floor: visual dressing only.
    public static class ArenaPresentation
    {
        public static void Build(Transform arena,bool round)
        {
            if(!arena||arena.Find("Sculpted garden foundation")||(MatchDirector.Instance?.NetworkRace?.IsServer??false))return;
            var source=Resources.Load<GameObject>("SoftBlock");if(!source)return;
            var filters=source.GetComponentsInChildren<MeshFilter>();
            var bounds=new Bounds();bool initialized=false;
            foreach(var filter in filters)foreach(var vertex in filter.sharedMesh.vertices) {
                var point=filter.transform.localToWorldMatrix.MultiplyPoint3x4(vertex);
                if(!initialized){bounds=new Bounds(point,Vector3.zero);initialized=true;}else bounds.Encapsulate(point);
            }
            if(!initialized)return;
            var size=bounds.size;
            var normalize=Matrix4x4.Scale(new Vector3(1/Mathf.Max(.001f,size.x),1/Mathf.Max(.001f,size.y),1/Mathf.Max(.001f,size.z)))*Matrix4x4.Translate(-bounds.center);
            var cream=new List<CombineInstance>();var pink=new List<CombineInstance>();
            void Add(Vector3 position,Vector3 scale,float yaw,bool accent) {
                var matrix=Matrix4x4.TRS(position,Quaternion.Euler(0,yaw,0),scale)*normalize;
                foreach(var filter in filters)(accent?pink:cream).Add(new CombineInstance{mesh=filter.sharedMesh,transform=matrix*filter.transform.localToWorldMatrix});
            }
            if(round) {
                for(int i=0;i<40;i++) {
                    float angle=i*Mathf.PI*2/40;
                    Add(new Vector3(Mathf.Sin(angle)*9.12f,-.54f,Mathf.Cos(angle)*9.12f),new Vector3(1.24f,.74f,.6f),angle*Mathf.Rad2Deg,i%5==0);
                }
            }else {
                for(int side=-1;side<=1;side+=2) {
                    for(int i=0;i<15;i++)Add(new Vector3(side*8.25f,-.66f,-8.5f+i*17f/14),new Vector3(.65f,.88f,1.05f),0,i%4==0);
                    for(int i=0;i<13;i++)Add(new Vector3(-7.65f+i*15.3f/12,-.66f,side*9.25f),new Vector3(1.05f,.88f,.65f),0,i%4==0);
                }
            }
            var root=new GameObject("Sculpted garden foundation").transform;root.SetParent(arena,false);
            Batch(root,"Vanilla scalloped border",cream,GameCatalog.Hex("FFF0D8"));
            Batch(root,"Rose corner accents",pink,GameCatalog.Hex("EFA6C5"));
        }
        static void Batch(Transform parent,string name,List<CombineInstance> pieces,Color color)
        {
            var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(pieces.ToArray(),true,true);
            var part=new GameObject(name);part.transform.SetParent(parent,false);
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=part.AddComponent<MeshRenderer>();renderer.sharedMaterial=WorldArt.SoftMaterial(color);
            // Small under-floor details don't need another shadow-caster workload.
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            part.AddComponent<OwnedPresentationMesh>().Value=mesh;
        }
    }
}

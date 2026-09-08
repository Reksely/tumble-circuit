using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TumbleCircuit
{
    public sealed partial class PrismPond
    {
        sealed class PrismVisual { public Transform Root;public Renderer[] Outer;public Renderer[] Panels; }
        static Material warning,ribbon,wall,ring,white,veil,paving,stone;
        static Material Surface(string name,Color color,Color accent,float kind)
        {
            var material=new Material(Resources.Load<Shader>("GardenSurface")){name=name,color=color};
            material.SetColor("_AccentColor",accent);material.SetFloat("_Kind",kind);return material;
        }
        static Material Glow(string name,Color color,float amount=.35f)
        {
            var material=new Material(Resources.Load<Shader>("PrismLight")){name=name};material.SetColor("_BaseColor",color);material.SetFloat("_Glow",amount);return material;
        }
        static void EnsureMaterials()
        {
            if(warning)return;
            warning=Glow("Prism warning",GameCatalog.Hex("FFE295"),.1f);
            ribbon=Glow("Prism ribbon",GameCatalog.Hex("FF7BA9"));wall=Glow("Prism wall",GameCatalog.Hex("65D9C5"));ring=Glow("Prism ring",GameCatalog.Hex("C6A0F5"));white=Glow("Prism core",new Color(1,.98f,.91f),.2f);
            // The core shares the ribbon plane; draw it after the outer transparent line.
            white.renderQueue=3010;
            veil=Glow("Prism wall veil",new Color(.4f,.88f,.76f,.16f),.1f);
            paving=Surface("Prism slate paving",new Color(.38f,.51f,.55f),new Color(.49f,.63f,.63f),1);
            stone=Surface("Prism foundation stone",new Color(.32f,.36f,.51f),new Color(.43f,.48f,.60f),2);
        }
        static LineRenderer Line(Transform parent,string name,Vector3[] points,float width,Material material,bool loop=false)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);var line=go.AddComponent<LineRenderer>();
            line.useWorldSpace=false;line.loop=loop;line.positionCount=points.Length;line.SetPositions(points);line.startWidth=line.endWidth=width;
            line.numCapVertices=4;line.numCornerVertices=4;line.sharedMaterial=material;line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;return line;
        }
        void BuildGarden()
        {
            EnsureMaterials();
            var floorRoot=new GameObject("Prism fixed court").transform;floorRoot.SetParent(transform,false);
            var foundation=new GameObject("Prism court foundation");foundation.transform.SetParent(floorRoot,false);
            foundation.transform.localPosition=new Vector3(0,-.45f,0);var box=foundation.AddComponent<BoxCollider>();box.size=new Vector3(18,.9f,18);
            RoundedBlockVisual.Build(foundation.transform,new Vector3(18.6f,.85f,18.6f),GameCatalog.Hex("8290B8"));
            foreach(var renderer in foundation.GetComponentsInChildren<Renderer>())renderer.sharedMaterial=stone;
            var court=new GameObject("Prism slate court").transform;court.SetParent(floorRoot,false);
            RoundedBlockVisual.Build(court,new Vector3(18,.12f,18),GameCatalog.Hex("D9E7D7"),new Vector3(0,-.06f,0));
            foreach(var renderer in court.GetComponentsInChildren<Renderer>())renderer.sharedMaterial=paving;
            Line(floorRoot,"Luminous court edge",new[]{new Vector3(-8.75f,.1f,-8.75f),new Vector3(8.75f,.1f,-8.75f),new Vector3(8.75f,.1f,8.75f),new Vector3(-8.75f,.1f,8.75f)},.12f,white,true);
            var emitter=Resources.Load<GameObject>("PrismEmitter");
            if(!emitter){Debug.LogError("PrismEmitter asset is missing");return;}
            Color[] colors={GameCatalog.Hex("B3A0EF"),GameCatalog.Hex("90DDD0"),GameCatalog.Hex("F6B5D4")};
            for(int i=0;i<8;i++) {
                float angle=i*Mathf.PI/4;var crystal=Instantiate(emitter,transform,false);crystal.name="Crystal emitter "+i;
                crystal.transform.localPosition=new Vector3(Mathf.Sin(angle)*13,0,Mathf.Cos(angle)*13);crystal.transform.localRotation=Quaternion.Euler(0,i*45+180,0);
                foreach(var renderer in crystal.GetComponentsInChildren<Renderer>())renderer.sharedMaterial=WorldArt.Material(renderer.name.Contains("Base")?GameCatalog.Hex("E6D4B1"):colors[i%colors.Length]);
            }
        }
        PrismVisual CreateVisual(PrismWave wave)
        {
            var visual=new PrismVisual{Root=new GameObject("Prism "+wave.Pattern+" "+wave.Id).transform};visual.Root.SetParent(transform,false);
            var outer=new List<Renderer>();var panels=new List<Renderer>();
            void Beam(Vector3 a,Vector3 b) {
                outer.Add(Line(visual.Root,"Light ribbon",new[]{a,b},.32f,warning));Line(visual.Root,"Light core",new[]{a,b},.07f,white);
            }
            if(wave.Pattern==PrismPattern.Ribbon)Beam(new Vector3(-9,0,0),new Vector3(9,0,0));
            else if(wave.Pattern==PrismPattern.Ring) {
                var points=new Vector3[96];for(int i=0;i<points.Length;i++){float angle=i*Mathf.PI*2/points.Length;points[i]=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));}
                outer.Add(Line(visual.Root,"Pulse ring",points,.32f,warning,true));Line(visual.Root,"Pulse core",points,.07f,white,true);
            }else {
                foreach(int side in new[]{-1,1}) {
                    float left=side<0?-9:wave.Gap+GapHalfWidth,right=side<0?wave.Gap-GapHalfWidth:9;
                    var panel=WorldArt.Shape("Light curtain",PrimitiveType.Cube,new Vector3((left+right)/2,2.1f,0),new Vector3(right-left,4.2f,.06f),Color.white,visual.Root,false);
                    panel.GetComponent<Renderer>().sharedMaterial=veil;panels.Add(panel.GetComponent<Renderer>());
                    Beam(new Vector3(left,0,0),new Vector3(left,4.2f,0));Beam(new Vector3(right,0,0),new Vector3(right,4.2f,0));
                    for(int row=0;row<=3;row++)Beam(new Vector3(left,row*1.35f+.1f,0),new Vector3(right,row*1.35f+.1f,0));
                }
            }
            visual.Outer=outer.ToArray();visual.Panels=panels.ToArray();return visual;
        }
        void PoseVisual(PrismVisual visual,PrismWave wave,float time)
        {
            bool active=time>=wave.ActiveStart;var material=active?(wave.Pattern==PrismPattern.Wall?wall:wave.Pattern==PrismPattern.Ring?ring:ribbon):warning;
            foreach(var renderer in visual.Outer)renderer.sharedMaterial=material;
            foreach(var renderer in visual.Panels)renderer.enabled=active;
            if(wave.Pattern==PrismPattern.Ring) {
                float radius=wave.Radius(time);visual.Root.localScale=new Vector3(radius,1,radius);
                visual.Root.localPosition=new Vector3(0,active?.65f:Mathf.Lerp(3,.65f,Mathf.Clamp01((time-wave.Start)/WarningSeconds)),0);
            }else {
                float position=wave.Position(time);visual.Root.localPosition=wave.Axis==0?new Vector3(0,wave.Pattern==PrismPattern.Ribbon?.65f:0,position):new Vector3(position,wave.Pattern==PrismPattern.Ribbon?.65f:0,0);
                if(wave.Axis==1){visual.Root.localRotation=Quaternion.Euler(0,90,0);visual.Root.localScale=new Vector3(-1,1,1);}
            }
        }
    }
}

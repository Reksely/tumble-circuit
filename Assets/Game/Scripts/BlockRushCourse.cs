using System;
using UnityEngine;

namespace TumbleCircuit
{
    // Timers belong to the authority; replicas animate the same remaining lifetime.
    public sealed class BlockRushCourse : MonoBehaviour
    {
        public const int TileCount=14;
        public const float CollapseDelay=.95f, RecoveryDelay=4.95f;
        readonly Transform[] tiles=new Transform[TileCount];
        readonly BoxCollider[] floors=new BoxCollider[TileCount];
        readonly Renderer[][] tileRenderers=new Renderer[TileCount][];
        readonly float[] activated=new float[TileCount];
        readonly Transform[] lasers=new Transform[2];
        MatchDirector match;
        float previousTime;
        public void Initialize(MatchDirector director)
        {
            match=director;
            for(int i=0;i<TileCount;i++) {
                var tile=new GameObject("Crumbling bridge "+i).transform;tile.SetParent(transform,false);
                tile.localPosition=new Vector3(-6+(i%7)*2,-.12f,i<7?41.5f:84.5f);
                floors[i]=tile.gameObject.AddComponent<BoxCollider>();floors[i].size=new Vector3(1.98f,.3f,3);
                RoundedBlockVisual.Build(tile,new Vector3(1.96f,.3f,3),GameCatalog.Hex("CEACEF"));
                WorldArt.Shape("Bridge warning stripe",PrimitiveType.Cube,new Vector3(0,.16f,0),new Vector3(.12f,.015f,2.7f),GameCatalog.Cream,tile,false);
                tiles[i]=tile;tileRenderers[i]=tile.GetComponentsInChildren<Renderer>();
            }
            for(int i=0;i<2;i++) {
                var root=new GameObject("Ribbon laser "+i).transform;root.SetParent(transform,false);
                root.localPosition=new Vector3(0,.65f,i==0?65:115);lasers[i]=root;
                RoundedBlockVisual.Build(root,new Vector3(4,.22f,.22f),GameCatalog.Hex("FF497C"));
                WorldArt.Shape("Ribbon core",PrimitiveType.Cube,Vector3.zero,new Vector3(3.9f,.06f,.25f),GameCatalog.Cream,root,false);
                foreach(int side in new[]{-1,1})RoundedBlockVisual.Build(root,new Vector3(.38f,.7f,.5f),GameCatalog.Mint,new Vector3(side*2.15f,0,0));
            }
            Advance(0,false);
        }
        public void Advance(float elapsed,bool collide)
        {
            bool authority=collide&&match.HasSimulationAuthority&&match.Phase==MatchPhase.Playing;
            for(int i=0;i<TileCount;i++) {
                if(activated[i]>0&&elapsed-activated[i]>=RecoveryDelay)activated[i]=0;
                if(authority&&activated[i]==0)foreach(var runner in match.Runners) {
                    var p=runner.transform.position;var center=tiles[i].position;
                    if(runner.Active&&runner.Grounded&&Mathf.Abs(p.y-.03f)<.15f&&Mathf.Abs(p.x-center.x)<1.3f&&Mathf.Abs(p.z-center.z)<1.7f) {
                        activated[i]=Mathf.Max(.001f,elapsed);break;
                    }
                }
                float age=activated[i]>0?elapsed-activated[i]:-1;
                bool gone=age>=CollapseDelay;
                floors[i].enabled=!gone;
                float drop=gone?Mathf.Min(6,(age-CollapseDelay)*12):0;
                var pos=tiles[i].localPosition;pos.y=-.12f-drop;tiles[i].localPosition=pos;
                tiles[i].localRotation=age>=0&&!gone?Quaternion.Euler(0,0,Mathf.Sin(age*60)*3):Quaternion.identity;
                foreach(var r in tileRenderers[i])r.enabled=drop<6;
            }
            for(int i=0;i<lasers.Length;i++) {
                float x=LaserX(i,elapsed),old=LaserX(i,previousTime);
                var pos=lasers[i].localPosition;pos.x=x;lasers[i].localPosition=pos;
                if(authority)foreach(var runner in match.Runners) {
                    var p=runner.transform.position;
                    if(runner.Active&&p.y<.79f&&p.y+1.7f>.5f&&Mathf.Abs(p.z-pos.z)<.5f&&p.x>=Mathf.Min(x,old)-2.45f&&p.x<=Mathf.Max(x,old)+2.45f)match.Fall(runner);
                }
            }
            previousTime=elapsed;
        }
        static float LaserX(int i,float t)=>Mathf.Sin(t*(i==0?.64f:.96f)+i)*4;
        public bool NearLaser(Vector3 p,float distance)
        {
            foreach(var laser in lasers)if(laser.position.z>p.z&&laser.position.z-p.z<distance&&Mathf.Abs(laser.position.x-p.x)<3)return true;
            return false;
        }
        public float[] Capture(float elapsed)
        {
            var result=new float[TileCount];for(int i=0;i<TileCount;i++)result[i]=activated[i]>0?Mathf.Clamp(RecoveryDelay-(elapsed-activated[i]),0,RecoveryDelay):0;return result;
        }
        public void Apply(float elapsed,float[] timers)
        {
            if(match.HasSimulationAuthority)return;
            for(int i=0;i<TileCount;i++)activated[i]=timers!=null&&i<timers.Length&&timers[i]>0?elapsed-RecoveryDelay+timers[i]:0;
            Advance(elapsed,false);
        }
        void Update(){if(match&&!match.HasSimulationAuthority&&match.Phase==MatchPhase.Playing)Advance(match.Elapsed,false);}
    }
}

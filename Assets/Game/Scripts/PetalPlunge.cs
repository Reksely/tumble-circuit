using System;
using System.Collections.Generic;
using UnityEngine;

namespace TumbleCircuit
{
    public sealed class PetalTileContact:MonoBehaviour
    {
        public PetalPlunge Arena;public int Index;
        public void Touch(RunnerMotor runner,Vector3 normal)=>Arena.Touch(Index,runner,normal);
    }
    public sealed partial class PetalPlunge:MonoBehaviour
    {
        public const int Layers=3,HexRings=8,TilesPerLayer=1+3*HexRings*(HexRings+1),TileCount=Layers*TilesPerLayer,PackedBytes=(TileCount+1)/2;
        public const float Radius=1.4f,LayerGap=4.5f,WarningSeconds=2,RoundSeconds=105,StateQuantum=.15625f;
        public int PlayableRings{get;private set;}
        public int PlayableTiles=>1+3*PlayableRings*(PlayableRings+1);
        const float Spacing=1.46f;
        static readonly Vector2Int[] cells=MakeCells();
        static readonly int[][] neighbors=MakeNeighbors();
        static int[][] MakeNeighbors()
        {
            var result=new int[TilesPerLayer][];
            for(int i=0;i<TilesPerLayer;i++) {
                var adjacent=new List<int>(6);
                for(int j=0;j<TilesPerLayer;j++)if(i!=j&&(Center(i)-Center(j)).sqrMagnitude<8)adjacent.Add(j);
                result[i]=adjacent.ToArray();
            }
            return result;
        }
        int OnwardOptions(int index)
        {
            int count=0,offset=index/TilesPerLayer*TilesPerLayer;
            foreach(int next in neighbors[index%TilesPerLayer])if(Untouched(offset+next))count++;
            return count;
        }
        readonly float[] deadlines=new float[TileCount];
        readonly Dictionary<int,int> targets=new Dictionary<int,int>();
        MatchDirector match;
        float clock,lastAppliedTime=-1;
        public int ViewLayer{get;private set;}
        static Vector2Int[] MakeCells()
        {
            var list=new List<Vector2Int>();
            for(int q=-HexRings;q<=HexRings;q++)for(int r=-HexRings;r<=HexRings;r++)if(Mathf.Abs(q+r)<=HexRings)list.Add(new Vector2Int(q,r));
            // Spawn in a spread across the arena, including its center.
            list.Sort((a,b)=>{int da=Mathf.Max(Mathf.Abs(a.x),Mathf.Abs(a.y),Mathf.Abs(a.x+a.y)),db=Mathf.Max(Mathf.Abs(b.x),Mathf.Abs(b.y),Mathf.Abs(b.x+b.y));return da!=db?da.CompareTo(db):a.x!=b.x?a.x.CompareTo(b.x):a.y.CompareTo(b.y);});
            return list.ToArray();
        }
        public static int LayerAt(float y)=>Mathf.Clamp(Mathf.RoundToInt((9-y)/LayerGap),0,Layers-1);
        public static Vector3 Center(int index)
        {
            var cell=cells[index%TilesPerLayer];return new Vector3(Mathf.Sqrt(3)*Spacing*(cell.x+cell.y*.5f),(Layers-1-index/TilesPerLayer)*LayerGap,1.5f*Spacing*cell.y);
        }
        public static bool Contains(int index,Vector3 point,float inset=0)
        {
            var d=point-Center(index);float x=Mathf.Abs(d.x),z=Mathf.Abs(d.z),r=Radius-inset;
            return x<=Mathf.Sqrt(3)*r*.5f&&z<=r&&Mathf.Sqrt(3)*z+x<=Mathf.Sqrt(3)*r;
        }
        public Vector3 Spawn(int order)=>Center((order*17)%PlayableTiles)+Vector3.up*.12f;
        public bool Gone(int index,float time)=>deadlines[index]<0||(deadlines[index]>0&&time>=deadlines[index]);
        public bool Untouched(int index)=>deadlines[index]==0;
        public float Remaining(int index,float time)=>deadlines[index]==0?float.PositiveInfinity:Mathf.Max(0,deadlines[index]-time);
        public void Initialize(MatchDirector director,int population=32)
        {
            match=director;PlayableRings=population<=8?5:population<=16?6:8;
            for(int i=0;i<TileCount;i++)if(i%TilesPerLayer>=PlayableTiles)deadlines[i]=-1;
            BuildTiles();Advance(0);
        }
        public void Touch(int index,RunnerMotor runner,Vector3 normal)
        {
            if(!match.HasSimulationAuthority||match.Phase!=MatchPhase.Playing||!runner.Active||normal.y<.5f||deadlines[index]!=0)return;
            // Side/underside contacts and airborne flyovers do not consume the floor.
            if(Mathf.Abs(runner.transform.position.y-Center(index).y)>.25f||runner.Velocity.y>1)return;
            deadlines[index]=match.Elapsed+WarningSeconds;
        }
        public void Advance(float time)
        {
            if(!Online.RaceInputGate.Finite(time)||time<0)return;clock=time;
            for(int i=0;i<TileCount;i++) {
                bool gone=Gone(i,time);if(gone)deadlines[i]=-1;
                bool collide=match.HasSimulationAuthority&&!gone;if(colliders[i].enabled!=collide)colliders[i].enabled=collide;
                PoseTile(i,time,gone);
            }
        }
        public byte[] Capture(float time)
        {
            var packed=new byte[PackedBytes];
            for(int i=0;i<TileCount;i++) {
                int value=Gone(i,time)?15:deadlines[i]==0?0:Mathf.Clamp(Mathf.CeilToInt((deadlines[i]-time)/StateQuantum),1,14);
                packed[i/2]|=(byte)(value<<((i%2)*4));
            }
            return packed;
        }
        public static bool ValidState(byte[] packed)=>packed!=null&&packed.Length==PackedBytes&&(packed[PackedBytes-1]&0xf0)==0;
        public void Apply(float time,byte[] packed)
        {
            if(!ValidState(packed)||!Online.RaceInputGate.Finite(time)||time<0)throw new ArgumentException("Invalid petal state");
            if(time<lastAppliedTime)return;
            lastAppliedTime=time;
            for(int i=0;i<TileCount;i++) {
                int value=(packed[i/2]>>((i%2)*4))&15;
                // Collapse is permanent. Quantized remaining times must not rewind
                // the warning animation or restore a hole between snapshots.
                if(deadlines[i]<0||value==15){deadlines[i]=-1;continue;}
                if(value==0)continue;
                float deadline=time+value*StateQuantum;
                deadlines[i]=deadlines[i]>0?Mathf.Min(deadlines[i],deadline):deadline;
            }
            Advance(Mathf.Max(clock,time));
        }
        void Update(){if(match&&!match.HasSimulationAuthority&&match.Phase==MatchPhase.Playing)Advance(match.Elapsed);}
        int CurrentTile(Vector3 point)
        {
            int tier=LayerAt(point.y);
            for(int i=tier*TilesPerLayer;i<(tier+1)*TilesPerLayer;i++)if(Contains(i,point))return i;
            return -1;
        }
        int NearestSafe(Vector3 point,int layer,int runnerId)
        {
            int best=-1;float cost=float.PositiveInfinity;
            for(int i=layer*TilesPerLayer;i<(layer+1)*TilesPerLayer;i++) {
                if(Gone(i,clock)||Remaining(i,clock)<.4f)continue;
                var d=Center(i)-point;d.y=0;float value=d.sqrMagnitude+(Untouched(i)?0:5)+(i+runnerId*13)%7*.08f;
                if(value<cost){cost=value;best=i;}
            }
            return best;
        }
        public RunnerCommand Assist(RunnerMotor runner)
        {
            var point=runner.transform.position;int here=CurrentTile(point),layer=LayerAt(point.y);
            if(!targets.TryGetValue(runner.Id,out int target)||target<0||target/TilesPerLayer!=layer||Gone(target,match.Elapsed)||target==here||Remaining(target,match.Elapsed)<.3f) {
                target=-1;float best=float.NegativeInfinity;
                // Prefer an unused adjacent cell with onward options. No privileged movement.
                if(here>=0)for(int i=layer*TilesPerLayer;i<(layer+1)*TilesPerLayer;i++) {
                    float distance=(Center(i)-Center(here)).sqrMagnitude;if(i==here||distance>8||!Untouched(i))continue;
                    int onward=OnwardOptions(i);
                    float value=onward+(i+runner.Id*11)%13*.07f;if(value>best){best=value;target=i;}
                }
                if(target<0)target=NearestSafe(point,layer,runner.Id);
                if(target==here&&layer<Layers-1)target=NearestSafe(point,layer+1,runner.Id);
                targets[runner.Id]=target;
            }
            if(target<0)return new RunnerCommand{Move=Vector2.right};
            var delta=Center(target)-point;
            return new RunnerCommand{Move=Vector2.ClampMagnitude(new Vector2(delta.x,delta.z)*2,1)};
        }
    }
}

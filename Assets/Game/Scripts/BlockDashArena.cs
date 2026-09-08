using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TumbleCircuit
{
    public enum DashBlockKind : byte { Empty, Solid, Fragile, Danger }
    public struct BlockWaveState { public int Id; public uint Broken; }

    // A fixed floor and deterministic wave schedule. Only the authority changes broken masks.
    public sealed class BlockDashArena : MonoBehaviour
    {
        public const int Columns=8, Rows=3, MaxActiveWaves=3;
        public const float CellWidth=2, CellHeight=1.3f, Front=15, Back=-12, HalfWidth=8, HalfDepth=9;
        public const int RushMaxActiveWaves=6;
        public bool IsRush {get;private set;}
        public int TeamFilter {get;private set;}=-1;
        public const uint ValidMask=(1u<<(Columns*Rows))-1;
        sealed class Wave {
            public int Id; public float Start,Z; public uint Broken;
            public Transform Root; public readonly DashBlock[] Cells=new DashBlock[Columns*Rows];
        }
        readonly List<Wave> waves=new List<Wave>();
        MatchDirector match;
        public int WaveNumber {get;private set;}
        public IReadOnlyList<DashBlock> ActiveBlocks=>waves.SelectMany(w=>w.Cells).Where(b=>b&&b.gameObject.activeSelf).ToArray();
        public void Initialize(MatchDirector director,bool rush=false,int team=-1) {match=director;IsRush=rush;TeamFilter=team;}
        public static float RushStart(int id)=>2+(id/3)*5.5f+(id%3)*.7f;
        public static float RushSpeed(int id)=>4+(id%3)*.9f;
        public static float RushFront(int id)=>id%3==0?36:id%3==1?78:132;
        public static float RushBack(int id)=>id%3==0?8:id%3==1?51:96;
        public static DashBlockKind RushKind(int id,int column,int row)=>CellKind((id/3+id%3)%6,(id*3+2)%5+1,column,row);
        DashBlockKind Cell(int id,int column,int row)=>IsRush?RushKind(id,column,row):Kind(id,column,row);
        public static float Interval(int id)=>Mathf.Max(2.8f,5.2f-id*.13f);
        public static float Speed(int id)=>Mathf.Min(8,3.7f+id*.19f);
        // Closed-form ramp plus constant spacing: late joins never scan the entire run.
        public static float StartTime(int id) {int ramp=Mathf.Min(19,Mathf.Max(0,id));return 2+ramp*5.2f-.13f*ramp*(ramp-1)/2+Mathf.Max(0,id-19)*2.8f;}
        public static int WaveAtTime(float elapsed) {
            if(elapsed<2)return -1;
            if(elapsed<StartTime(19)){int id=0;while(id<18&&StartTime(id+1)<=elapsed)id++;return id;}
            int latest=19+Mathf.FloorToInt((elapsed-StartTime(19))/2.8f);
            if(StartTime(latest)>elapsed)latest--;else if(StartTime(latest+1)<=elapsed)latest++;
            return latest;
        }
        float WaveSpeed(int id)=>!IsRush&&match.IsEndless?Mathf.Min(12,Speed(id)+Mathf.Max(0,id-24)*.025f):IsRush?RushSpeed(id):Speed(id);
        public static int Pattern(int id)=>id%6;
        public static float LaneX(int column)=>(column-3.5f)*CellWidth;
        public static DashBlockKind Kind(int id,int column,int row)
        {
            return CellKind(Pattern(id),(id*3+2)%7,column,row);
        }
        static DashBlockKind CellKind(int pattern,int gap,int column,int row)
        {
            bool open=column==gap||column==gap+1;
            switch(pattern) {
                case 0: return open?DashBlockKind.Empty:DashBlockKind.Solid;
                case 1: return row==0&&!open?DashBlockKind.Solid:DashBlockKind.Empty;
                case 2: return open?(row==2?DashBlockKind.Solid:DashBlockKind.Empty):DashBlockKind.Solid;
                case 3: return row<Mathf.Min(3,Mathf.Abs(column-gap))?DashBlockKind.Solid:DashBlockKind.Empty;
                case 4: return open?DashBlockKind.Empty:row<2?DashBlockKind.Fragile:DashBlockKind.Empty;
                default: return open?DashBlockKind.Empty:row==0&&column%2==0?DashBlockKind.Danger:DashBlockKind.Solid;
            }
        }
        public static string Instruction(int id)
        {
            string[] tips={"FIND THE GAP","JUMP THE LOW BLOCKS","THROUGH THE WINDOWS","CLIMB OR FIND THE GAP","DIVE THROUGH CRACKED BLOCKS","AVOID THE CORAL HAZARDS"};
            return tips[Pattern(id)];
        }
        Wave Create(int id,float start)
        {
            var w=new Wave{Id=id,Start=start,Z=IsRush?RushFront(id):Front,Root=new GameObject("Block wave "+(id+1)).transform};w.Root.SetParent(transform,false);
            for(int row=0;row<Rows;row++)for(int col=0;col<Columns;col++) {
                var kind=Cell(id,col,row);if(kind==DashBlockKind.Empty)continue;
                int bit=row*Columns+col;
                var go=new GameObject(kind+" block "+col+","+row);go.transform.SetParent(w.Root,false);
                go.transform.localPosition=new Vector3(LaneX(col),(row+.5f)*CellHeight+.03f,0);
                var cell=go.AddComponent<DashBlock>();cell.Arena=this;cell.WaveId=id;cell.Bit=bit;cell.Kind=kind;w.Cells[bit]=cell;
                var collider=go.AddComponent<BoxCollider>();collider.size=new Vector3(CellWidth,CellHeight,1.1f);
                Color color=kind==DashBlockKind.Fragile?new Color(.68f,.45f,.94f):kind==DashBlockKind.Danger?new Color(1,.26f,.38f):new Color(1,.73f,.22f);
                RoundedBlockVisual.Build(go.transform,new Vector3(1.97f,1.27f,1.07f),color);
                if(kind==DashBlockKind.Fragile)Stripe(go.transform,new[]{new Vector3(-.32f,.52f,-.555f),new Vector3(.06f,.2f,-.555f),new Vector3(-.12f,-.02f,-.555f),new Vector3(.3f,-.53f,-.555f)},GameCatalog.Cream,.07f);
                if(kind==DashBlockKind.Danger) {
                    Stripe(go.transform,new[]{new Vector3(-.32f,-.35f,-.56f),new Vector3(.32f,.35f,-.56f)},GameCatalog.Cream,.13f);
                    Stripe(go.transform,new[]{new Vector3(-.32f,.35f,-.56f),new Vector3(.32f,-.35f,-.56f)},GameCatalog.Cream,.13f);
                }
            }
            waves.Add(w);return w;
        }
        static void Stripe(Transform parent,Vector3[] points,Color color,float width)
        {
            var go=new GameObject("Block marking");go.transform.SetParent(parent,false);
            var line=go.AddComponent<LineRenderer>();line.useWorldSpace=false;line.positionCount=points.Length;line.SetPositions(points);
            line.startWidth=line.endWidth=width;line.numCapVertices=3;line.numCornerVertices=3;line.sharedMaterial=WorldArt.Material(color);
        }
        public void Advance(float elapsed,bool collide)
        {
            if(!RaceInputFinite(elapsed)||elapsed<0)return;
            var active=new HashSet<int>();int latest=IsRush?127:WaveAtTime(elapsed);
            for(int id=IsRush?0:Mathf.Max(0,latest-MaxActiveWaves);id<=latest;id++) {
                float start=IsRush?RushStart(id):StartTime(id);
                if(start>elapsed){if(IsRush)continue;break;}
                float z=(IsRush?RushFront(id):Front)-(elapsed-start)*WaveSpeed(id);
                if(z>=(IsRush?RushBack(id):Back)) {
                    active.Add(id);var w=waves.FirstOrDefault(x=>x.Id==id)??Create(id,start);
                    float oldZ=w.Z;w.Z=z;w.Root.localPosition=new Vector3(0,0,z);
                    if(collide&&match.HasSimulationAuthority&&match.Phase==MatchPhase.Playing){Physics.SyncTransforms();ResolveSweptContacts(w,oldZ,z);}
                    if(id+1>WaveNumber) {
                        WaveNumber=id+1;
                        if(!IsRush&&TeamFilter<0&&match.Phase==MatchPhase.Playing)match.Hud.Toast("WAVE "+WaveNumber+" · "+Instruction(id),3);
                    }
                }
            }
            for(int i=waves.Count-1;i>=0;i--)if(!active.Contains(waves[i].Id)){waves[i].Root.gameObject.SetActive(false);Destroy(waves[i].Root.gameObject);waves.RemoveAt(i);}
        }
        static bool RaceInputFinite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
        void ResolveSweptContacts(Wave w,float oldZ,float z)
        {
            foreach(var runner in match.Runners) {
                if(!runner.Active||(TeamFilter>=0&&match.TeamOf(runner.Id)!=TeamFilter))continue;
                bool carried=false;
                foreach(var cell in w.Cells) {
                    if(!cell||!cell.gameObject.activeSelf)continue;
                    var p=runner.transform.position;var center=cell.transform.position;
                    if(Mathf.Abs(p.x-center.x)>CellWidth*.5f+.34f)continue;
                    float top=center.y+CellHeight*.5f;
                    if(!carried&&Mathf.Abs(p.y-top)<.14f&&Mathf.Abs(p.z-oldZ)<.55f+.30f) {
                        runner.MoveWithObstacle(new Vector3(0,0,z-oldZ));carried=true;continue;
                    }
                    if(p.y>=top-.06f||p.y+1.7f<=center.y-CellHeight*.5f)continue;
                    if(p.z+.36f<z-.55f||p.z-.36f>oldZ+.55f)continue;
                    if(Touch(cell,runner))continue;
                    // Moving colliders do not reliably push CharacterControllers by themselves.
                    if(p.z<=oldZ+.15f)runner.MoveWithObstacle(new Vector3(0,0,Mathf.Min(0,z-.55f-.37f-p.z)));
                }
            }
        }
        public bool Touch(DashBlock cell,RunnerMotor runner)
        {
            if(!match.HasSimulationAuthority||match.Phase!=MatchPhase.Playing||!runner.Active||!cell.gameObject.activeSelf||(TeamFilter>=0&&match.TeamOf(runner.Id)!=TeamFilter))return false;
            if(cell.Kind==DashBlockKind.Danger){match.Fall(runner);return true;}
            if(cell.Kind==DashBlockKind.Fragile&&runner.IsBreaking&&Vector3.Dot(runner.transform.forward,Vector3.forward)>.2f) {
                var wave=waves.FirstOrDefault(w=>w.Id==cell.WaveId);if(wave==null)return false;
                wave.Broken|=1u<<cell.Bit;cell.gameObject.SetActive(false);
                if(runner.IsLocalHuman){match.Sound.Play(SoundCue.Hit);match.Hud.Toast("CRUNCH!",1);}
                return true;
            }
            return false;
        }
        public BlockWaveState[] Capture()=>waves.OrderBy(w=>w.Id).Select(w=>new BlockWaveState{Id=w.Id,Broken=w.Broken}).ToArray();
        public void Apply(float elapsed,BlockWaveState[] states)
        {
            if(match.HasSimulationAuthority)return;
            Advance(elapsed,false);
            foreach(var w in waves) {
                var state=(states??Array.Empty<BlockWaveState>()).FirstOrDefault(s=>s.Id==w.Id);
                w.Broken=state.Broken;
                for(int bit=0;bit<w.Cells.Length;bit++)if(w.Cells[bit])w.Cells[bit].gameObject.SetActive((w.Broken&(1u<<bit))==0);
            }
        }
        void Update(){if(match&&!match.HasSimulationAuthority&&match.Phase==MatchPhase.Playing)Advance(match.Elapsed,false);}
        public RunnerCommand Assist(RunnerMotor runner,Vector3? goal=null)
        {
            var p=transform.InverseTransformPoint(runner.transform.position);
            var wave=waves.Where(w=>w.Z>p.z-1&&(!IsRush||w.Z-p.z<15)).OrderBy(w=>w.Z).FirstOrDefault();
            float targetX=Mathf.Sin(runner.Id*2.7f)*4;
            bool jump=false;
            if(wave!=null) {
                float best=float.MaxValue;
                for(int col=IsRush?1:0;col<(IsRush?7:Columns);col++) {
                    int height=0;while(height<Rows&&Cell(wave.Id,col,height)!=DashBlockKind.Empty&&(wave.Broken&(1u<<(height*Columns+col)))==0)height++;
                    float cost=Mathf.Abs(LaneX(col)-p.x)+height*5;
                    if(cost<best){best=cost;targetX=LaneX(col);jump=height==1&&wave.Z-p.z<3.1f&&wave.Z-p.z>.5f;}
                }
            }
            if(IsRush) {
                if(wave==null)targetX=Mathf.Sin(runner.Id*2.7f)*3;
                bool gap=!Physics.Raycast(p+Vector3.up*.7f+Vector3.forward*2,Vector3.down,2,~0,QueryTriggerInteraction.Ignore);
                // Step off a crumbling bridge promptly, and jump low laser ribbons.
                bool laser=match.Course.Rush.NearLaser(p,3.2f);
                return new RunnerCommand{Move=Vector2.ClampMagnitude(new Vector2((targetX-p.x)*1.4f,1),1),Jump=runner.Grounded&&(jump||gap||laser)};
            }
            float targetZ=-2-runner.Id%3*.6f;
            if(match.Teams&&match.Teams.State.Active&&(wave==null||wave.Z-p.z>6)) {targetX=match.Teams.State.Position.x;targetZ=match.Teams.State.Position.z;}
            if(goal.HasValue&&(wave==null||wave.Z-p.z>6)){var local=transform.InverseTransformPoint(goal.Value);targetX=local.x;targetZ=local.z;}
            return new RunnerCommand{Move=Vector2.ClampMagnitude(new Vector2((targetX-p.x)*1.4f,(targetZ-p.z)*.65f),1),Jump=jump&&runner.Grounded};
        }
    }
    public sealed class DashBlock : MonoBehaviour
    {
        public BlockDashArena Arena;public int WaveId,Bit;public DashBlockKind Kind;
    }
}

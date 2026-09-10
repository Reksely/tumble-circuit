using System;
using System.Linq;
using UnityEngine;

namespace TumbleCircuit
{
    public enum BattleAttack : byte { None, PetalShower, Twister, PollenBombs, Sidewind, RibbonRing, FireflyBeam }
    public struct BattleSideState
    {
        public byte Charge,Collected;
        public ushort Total,Cycle,AttackSerial;
        public BattleAttack Attack;
        public float AttackStart;
        public Vector3 AttackPoint;
        public BlockWaveState[] Waves;
        public RevivalOrbState Orb;
    }
    public sealed partial class BloomBattle : MonoBehaviour
    {
        public const int PickupCount=4,AttackCost=8,MaxPlayers=8;
        public const float WarningTime=1.5f,AttackDuration=8,PickupInterval=6,RoundSeconds=180;
        readonly BattleSideState[] sides=new BattleSideState[2];
        readonly BlockDashArena[] courts=new BlockDashArena[2];
        readonly TeamSurvival[] revival=new TeamSurvival[2];
        MatchDirector match;float lastTick;
        public static Vector3 Origin(int team)=>new Vector3(team==0?-12:12,0,0);
        public static string AttackName(BattleAttack kind)=>new[]{"CALM","PETAL SHOWER","GARDEN TWISTER","POLLEN BOMBS","SIDEWIND","RIBBON RING","FIREFLY BEAM"}[Mathf.Clamp((int)kind,0,6)];
        public BattleSideState Side(int team)=>sides[Mathf.Clamp(team,0,1)];
        public BlockDashArena Court(int team)=>courts[Mathf.Clamp(team,0,1)];
        public TeamSurvival Revival(int team)=>revival[Mathf.Clamp(team,0,1)];
        public static int PickupValue(int id)=>id==3?3:1;
        public static Vector3 PickupPosition(int team,int id,int cycle)=>Origin(team)+new Vector3((id%2==0?-1:1)*(cycle%2==0?4.5f:2.5f),.75f,id<2?-4:4);
        public bool Available(int team,int id)=>team>=0&&team<2&&id>=0&&id<4&&(sides[team].Collected&(1<<id))==0;
        public void Initialize(MatchDirector director)
        {
            match=director;
            for(int team=0;team<2;team++) {
                var court=new GameObject("Team "+MatchDirector.TeamName(team)+" court").transform;court.SetParent(transform,false);court.localPosition=Origin(team);
                WorldArt.Shape("Block arena foundation",PrimitiveType.Cube,new Vector3(0,-.58f,0),new Vector3(16.5f,1,18.5f),GameCatalog.Ink,court);
                WorldArt.Shape("Block arena floor",PrimitiveType.Cube,new Vector3(0,-.12f,0),new Vector3(16,.3f,18),MatchDirector.TeamColors[team],court);
                PondGarden.ApplyArena(court);
                foreach(int edge in new[]{-1,1})WorldArt.Shape("Team border",PrimitiveType.Cube,new Vector3(edge*8.05f,.02f,0),new Vector3(.14f,.08f,18),MatchDirector.TeamColors[team],court,false);
                // A side is read from its colour, not from the word "TEAM" hanging over the court.
                // Same position and footprint the sign had, as a banner: cream backing so the team
                // colour reads against the sky, and no collider so it never blocks a bloom or a jump.
                var banner=Origin(team)+new Vector3(0,5.3f,12);
                WorldArt.Shape("Team banner backing",PrimitiveType.Cube,banner,new Vector3(6.4f,1.2f,.16f),GameCatalog.Cream,transform,false);
                WorldArt.Shape("Team banner",PrimitiveType.Cube,banner+new Vector3(0,0,-.1f),new Vector3(5.7f,.74f,.12f),MatchDirector.TeamColors[team],transform,false);
                courts[team]=court.gameObject.AddComponent<BlockDashArena>();courts[team].Initialize(match,false,team);
                revival[team]=court.gameObject.AddComponent<TeamSurvival>();revival[team].Initialize(match,team,Origin(team));
                sides[team].AttackPoint=Origin(team)+new Vector3(0,.2f,6);
            }
            BuildVisuals();
        }
        public Vector3 Spawn(int slot)
        {
            int team=match.TeamOf(slot),index=match.Scores.Keys.Count(id=>id<slot&&match.TeamOf(id)==team);
            return Origin(team)+new Vector3(-4.5f+(index%4)*3,.2f,-3);
        }
        public void RecordElimination(int slot){revival[match.TeamOf(slot)].RecordElimination(slot);}
        public bool Collect(int team,int id,RunnerMotor runner)
        {
            if(!match.HasSimulationAuthority||match.Phase!=MatchPhase.Playing||!runner||!runner.Active||match.TeamOf(runner.Id)!=team||!Available(team,id))return false;
            if((runner.transform.position+Vector3.up*.75f-PickupPosition(team,id,sides[team].Cycle)).sqrMagnitude>1.1f*1.1f)return false;
            sides[team].Collected|=(byte)(1<<id);
            sides[team].Charge=(byte)Mathf.Min(31,sides[team].Charge+PickupValue(id));sides[team].Total=(ushort)Mathf.Min(65535,sides[team].Total+PickupValue(id));
            if(runner.IsLocalHuman){match.Sound.Play(SoundCue.Checkpoint);match.Hud.Toast("+"+PickupValue(id)+" TEAM CHARGE",1);}
            return true;
        }
        public bool LaunchAttack(int source,BattleAttack kind)
        {
            if(!match.HasSimulationAuthority||match.Phase!=MatchPhase.Playing||source<0||source>1||kind<BattleAttack.PetalShower||kind>BattleAttack.FireflyBeam||sides[source].Charge<AttackCost)return false;
            int target=1-source;if(sides[target].Attack!=BattleAttack.None)return false;
            sides[source].Charge-=AttackCost;sides[target].Attack=kind;sides[target].AttackStart=match.Elapsed;sides[target].AttackSerial++;
            sides[target].AttackPoint=Origin(target)+new Vector3(0,.2f,6);
            match.Hud.Toast("TEAM "+MatchDirector.TeamName(source)+" SENT "+AttackName(kind)+"!",3);
            if(match.IsOnline)Debug.Log("TC_BATTLE_ATTACK source="+source+" target="+target+" kind="+kind+" serial="+sides[target].AttackSerial);
            return true;
        }
        public void AdvanceWaves(float elapsed,bool collide){for(int team=0;team<2;team++)courts[team].Advance(elapsed,collide);}
        public void Tick(float elapsed)
        {
            if(!match.HasSimulationAuthority||match.Phase!=MatchPhase.Playing)return;
            float dt=Mathf.Clamp(elapsed-lastTick,0,.1f);lastTick=elapsed;
            foreach(var r in match.Runners)if(r.Active&&Mathf.Abs(r.transform.position.x-Origin(match.TeamOf(r.Id)).x)>10)match.Fall(r);
            for(int team=0;team<2;team++) {
                int cycle=Mathf.FloorToInt(elapsed/PickupInterval);
                if(cycle>sides[team].Cycle){sides[team].Cycle=(ushort)cycle;sides[team].Collected=0;}
                for(int id=0;id<4;id++)if(Available(team,id)) {
                    var nearest=match.Runners.Where(r=>r.Active&&match.TeamOf(r.Id)==team).OrderBy(r=>(r.transform.position+Vector3.up*.75f-PickupPosition(team,id,cycle)).sqrMagnitude).ThenBy(r=>r.Id).FirstOrDefault();
                    if(nearest)Collect(team,id,nearest);
                }
                revival[team].Tick(elapsed);
                float age=elapsed-sides[team].AttackStart-WarningTime;
                if(sides[team].Attack!=BattleAttack.None&&age>=AttackDuration)sides[team].Attack=BattleAttack.None;
                if(sides[team].Attack!=BattleAttack.None&&age>=0)ApplyAttack(team,age,dt);
            }
            for(int source=0;source<2;source++)if(match.Runners.Any(r=>r.Active&&match.TeamOf(r.Id)==source))LaunchAttack(source,(BattleAttack)UnityEngine.Random.Range(1,7));
        }
        public static Vector3 ScatterPoint(int team,int serial,int index)
        {
            uint seed=unchecked((uint)(serial*1459+index*7919+team*37+1));seed=seed*1664525u+1013904223u;
            float x=(seed%1000)/999f*12-6;seed=seed*1664525u+1013904223u;
            return Origin(team)+new Vector3(x,.12f,(seed%1000)/999f*12-6);
        }
        public static Vector3 TwisterPoint(int team,float age)=>Origin(team)+new Vector3(Mathf.Sin(age*1.6f)*5.5f,.2f,7-age*1.8f);
        public static float RingZ(float age)=>13-age*3.4f;
        public static bool RingTouches(Vector3 local,float age)
        {
            if(Mathf.Abs(local.z-RingZ(age))>.55f)return false;
            for(float y=.2f;y<=1.6f;y+=.35f)if(Mathf.Abs(Mathf.Sqrt(local.x*local.x/42.25f+(local.y+y-2.1f)*(local.y+y-2.1f)/4.41f)-1)<.16f)return true;
            return false;
        }
        void ApplyAttack(int team,float age,float dt)
        {
            var state=sides[team];var active=match.Runners.Where(r=>r.Active&&match.TeamOf(r.Id)==team).ToArray();
            if(state.Attack==BattleAttack.FireflyBeam&&active.Length>0) {
                var nearest=active.OrderBy(r=>(r.transform.position-state.AttackPoint).sqrMagnitude).ThenBy(r=>r.Id).First();
                var destination=nearest.transform.position;destination.y=.2f;sides[team].AttackPoint=Vector3.MoveTowards(state.AttackPoint,destination,3.4f*dt);
            }
            foreach(var runner in active) {
                var p=runner.transform.position;var flat=new Vector3(p.x,.12f,p.z);
                switch(state.Attack) {
                    case BattleAttack.PetalShower:
                        if(age<1.3f)break;
                        for(int i=0;i<6;i++)if(p.y<1.1f&&(flat-ScatterPoint(team,state.AttackSerial,i)).sqrMagnitude<1.3f*1.3f)runner.Knock(new Vector3(Mathf.Sin(i*2.4f),0,Mathf.Cos(i*2.4f))*8);
                        break;
                    case BattleAttack.Twister:
                        var center=TwisterPoint(team,age);var delta=p-center;delta.y=0;
                        if(delta.sqrMagnitude<2.1f*2.1f)runner.Knock(delta.normalized*8+Vector3.up*8);break;
                    case BattleAttack.PollenBombs:
                        for(int i=0;i<3;i++) {float burst=2+i*2;
                            if(age>=burst&&age-dt<burst) {var d=flat-ScatterPoint(team,state.AttackSerial,i);if(d.sqrMagnitude<3.6f*3.6f)runner.Knock((d.sqrMagnitude>.01f?d.normalized:Vector3.right)*18);}
                        }break;
                    case BattleAttack.Sidewind: runner.MoveWithObstacle(Vector3.right*(2.7f*dt));break;
                    case BattleAttack.RibbonRing: if(RingTouches(p-Origin(team),age))match.Fall(runner);break;
                    case BattleAttack.FireflyBeam: if((flat-sides[team].AttackPoint).sqrMagnitude<1.2f*1.2f)runner.Knock(Vector3.back*5);break;
                }
            }
        }
        public RunnerCommand Assist(RunnerMotor runner)
        {
            int team=match.TeamOf(runner.Id);Vector3? target=null;
            if(revival[team].State.Active)target=revival[team].State.Position;
            else {
                int pickup=Enumerable.Range(0,4).Where(id=>Available(team,id)).OrderBy(id=>(PickupPosition(team,id,sides[team].Cycle)-runner.transform.position).sqrMagnitude).DefaultIfEmpty(-1).First();
                if(pickup>=0)target=PickupPosition(team,pickup,sides[team].Cycle);
            }
            return courts[team].Assist(runner,target);
        }
        public RunnerCommand Opponent(RunnerMotor runner)
        {
            int team=match.TeamOf(runner.Id);Vector3? target=null;
            var teammates=match.Runners.Where(r=>r.Active&&match.TeamOf(r.Id)==team).ToArray();
            if(revival[team].State.Active) {
                var point=revival[team].State.Position;
                if(teammates.OrderBy(r=>(r.transform.position-point).sqrMagnitude).ThenBy(r=>r.Id).FirstOrDefault()==runner)target=point;
            }
            if(!target.HasValue) {
                float best=float.PositiveInfinity;
                for(int id=0;id<4;id++)if(Available(team,id)) {
                    var point=PickupPosition(team,id,sides[team].Cycle);
                    float distance=Vector3.Distance(point,runner.transform.position),cost=distance;
                    // Prefer a pickup for which this courier is the nearest contender.
                    foreach(var other in teammates)if(other!=runner&&Vector3.Distance(point,other.transform.position)<distance)cost+=5;
                    cost+=(id+runner.Id)%4*.6f;
                    if(cost<best){best=cost;target=point;}
                }
            }
            return courts[team].Opponent(runner,target);
        }
        public BattleSideState[] Capture()
        {
            var result=(BattleSideState[])sides.Clone();
            for(int team=0;team<2;team++){result[team].Waves=courts[team].Capture();result[team].Orb=revival[team].State;}
            return result;
        }
        public void Apply(float elapsed,BattleSideState[] states)
        {
            if(match.HasSimulationAuthority||states==null||states.Length!=2)return;
            for(int team=0;team<2;team++){sides[team]=states[team];courts[team].Apply(elapsed,states[team].Waves);revival[team].Apply(states[team].Orb);}
        }
        void Update(){RefreshVisuals();}
    }
}

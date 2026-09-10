using System;
using System.Collections.Generic;
using UnityEngine;

namespace TumbleCircuit
{
    public enum PrismPattern { Ribbon, Wall, Ring }
    public struct PrismWave
    {
        public int Id,Axis;
        public PrismPattern Pattern;
        public float Start,Duration,Gap;
        public float ActiveStart=>Start+PrismPond.WarningSeconds;
        public float End=>ActiveStart+Duration;
        public float Progress(float time)=>Mathf.Clamp01((time-ActiveStart)/Duration);
        public float Position(float time)=>Mathf.Lerp(11,-11,Progress(time));
        public float Radius(float time)=>Mathf.Lerp(.65f,15.5f,Progress(time));
    }
    // Immutable time-based hazards. Only the server applies contacts; replicas reconstruct visuals.
    public sealed partial class PrismPond : MonoBehaviour
    {
        public const float WarningSeconds=1.65f,RoundSeconds=105,HalfWidth=9,GapHalfWidth=2;
        // A ring sweeps a contact band of one body radius plus one beam half width on
        // either side - 1.04 m wide - past a standing courier. A jump only holds a
        // courier above the beam ceiling for about .54 s, so under roughly 2.6 m/s the
        // band outlasts the whole arc and the wave cannot be jumped at all without
        // running. The first ring used to cross its 14.85 m at 1.95 m/s and clipped the
        // courier on the way down every time, so a ring's sweep is capped here rather
        // than inheriting the ribbon and wall pacing.
        public const float RingSweepSeconds=5.1f;
        const float BodyRadius=.36f,BodyHeight=1.7f,BeamHalfWidth=.16f;
        MatchDirector match;
        readonly Dictionary<int,Vector3> previousPositions=new Dictionary<int,Vector3>();
        readonly Dictionary<int,int> assistedJumpWave=new Dictionary<int,int>();
        readonly Dictionary<int,PrismVisual> visuals=new Dictionary<int,PrismVisual>();
        readonly List<int> expired=new List<int>();
        float previousTime;
        public int ActiveWaveCount=>visuals.Count;
        public static PrismWave Wave(int id)
        {
            int pattern=id<2?0:id%4;
            var shape=pattern==2?PrismPattern.Wall:pattern==3?PrismPattern.Ring:PrismPattern.Ribbon;
            float duration=Mathf.Max(4.25f,8-id*.125f);
            if(shape==PrismPattern.Ring)duration=Mathf.Min(duration,RingSweepSeconds);
            return new PrismWave{Id=id,Start=4+id*8.5f,Duration=duration,Pattern=shape,
                Axis=id%2==1?1:(id/4)%2,Gap=((id/4)%3-1)*5};
        }
        public static int Latest(float time)=>time<4?-1:Mathf.FloorToInt((time-4)/8.5f);
        public static string Instruction(PrismPattern pattern)=>pattern==PrismPattern.Wall?"THROUGH THE OPENING":pattern==PrismPattern.Ring?"JUMP THE EXPANDING RING":"JUMP THE LIGHT RIBBON";
        public void Initialize(MatchDirector director){match=director;BuildGarden();}
        public void Advance(float time,bool collide)
        {
            if(float.IsNaN(time)||float.IsInfinity(time)||time<0)return;
            int latest=Latest(time);
            for(int id=Mathf.Max(0,latest-2);id<=latest;id++) {
                var wave=Wave(id);if(time>=wave.End)continue;
                if(!visuals.TryGetValue(id,out var visual)){visual=CreateVisual(wave);visuals.Add(id,visual);}
                PoseVisual(visual,wave,time);
                if(collide&&match.HasSimulationAuthority&&match.Phase==MatchPhase.Playing)
                    foreach(var runner in match.Runners) {
                        var current=runner.transform.position;
                        if(runner.Active&&SweptHit(wave,previousTime,time,previousPositions.TryGetValue(runner.Id,out var old)?old:current,current))match.Fall(runner);
                    }
            }
            expired.Clear();foreach(var pair in visuals)if(time>=Wave(pair.Key).End||Wave(pair.Key).Start>time)expired.Add(pair.Key);
            foreach(int id in expired){visuals[id].Root.gameObject.SetActive(false);Destroy(visuals[id].Root.gameObject);visuals.Remove(id);}
            previousTime=time;foreach(var runner in match.Runners)previousPositions[runner.Id]=runner.transform.position;
        }
        void Update(){if(match&&!match.HasSimulationAuthority&&match.Phase==MatchPhase.Playing)Advance(match.Elapsed,false);}
        static Vector3 AxisPoint(Vector3 p,int axis)=>axis==0?p:new Vector3(p.z,p.y,p.x);
        // Intersect a swept point with a slab, retaining its time interval.
        static bool Slab(float a,float b,float low,float high,ref float begin,ref float end)
        {
            float d=b-a;
            if(Mathf.Abs(d)<.000001f)return a>=low&&a<=high;
            float x=(low-a)/d,y=(high-a)/d;
            begin=Mathf.Max(begin,Mathf.Min(x,y));end=Mathf.Min(end,Mathf.Max(x,y));return begin<=end;
        }
        static bool SegmentBox(Vector3 a,Vector3 b,Vector3 low,Vector3 high)
        {
            float begin=0,end=1;
            return Slab(a.x,b.x,low.x,high.x,ref begin,ref end)&&Slab(a.y,b.y,low.y,high.y,ref begin,ref end)&&Slab(a.z,b.z,low.z,high.z,ref begin,ref end);
        }
        static bool RootWithin(float a,float b,float c,float begin,float end)
        {
            if(Mathf.Abs(a)<.000001f){if(Mathf.Abs(b)<.000001f)return Mathf.Abs(c)<.00001f;float u=-c/b;return u>=begin&&u<=end;}
            float discriminant=b*b-4*a*c;if(discriminant<0)return false;
            float root=Mathf.Sqrt(discriminant),u1=(-b-root)/(2*a),u2=(-b+root)/(2*a);
            return (u1>=begin&&u1<=end)||(u2>=begin&&u2<=end);
        }
        static bool RingHit(Vector3 a,Vector3 b,float radiusA,float radiusB)
        {
            float begin=0,end=1;
            if(!Slab(a.y,b.y,.65f-BeamHalfWidth-BodyHeight,.65f+BeamHalfWidth,ref begin,ref end))return false;
            var p=new Vector2(a.x,a.z);var velocity=new Vector2(b.x-a.x,b.z-a.z);float dr=radiusB-radiusA,pad=BodyRadius+BeamHalfWidth;
            bool At(float u)=>Mathf.Abs((p+velocity*u).magnitude-(radiusA+dr*u))<=pad;
            if(At(begin)||At(end))return true;
            bool Boundary(float offset) {float r=radiusA+offset;return RootWithin(Vector2.Dot(velocity,velocity)-dr*dr,2*(Vector2.Dot(p,velocity)-r*dr),Vector2.Dot(p,p)-r*r,begin,end);}
            return Boundary(-pad)||Boundary(pad);
        }
        public static bool SweptHit(PrismWave wave,float from,float to,Vector3 previous,Vector3 current)
        {
            if(to<wave.ActiveStart||from>wave.End||to<from)return false;
            float aTime=Mathf.Max(from,wave.ActiveStart),bTime=Mathf.Min(to,wave.End);if(aTime>bTime)return false;
            float span=to-from;
            var a=Vector3.Lerp(previous,current,span>.000001f?(aTime-from)/span:1);
            var b=Vector3.Lerp(previous,current,span>.000001f?(bTime-from)/span:1);
            if(wave.Pattern==PrismPattern.Ring)return RingHit(a,b,wave.Radius(aTime),wave.Radius(bTime));
            a=AxisPoint(a,wave.Axis);b=AxisPoint(b,wave.Axis);a.z-=wave.Position(aTime);b.z-=wave.Position(bTime);
            float half=BodyRadius+BeamHalfWidth;
            if(wave.Pattern==PrismPattern.Ribbon)
                return SegmentBox(a,b,new Vector3(-HalfWidth-BodyRadius,.65f-BeamHalfWidth-BodyHeight,-half),new Vector3(HalfWidth+BodyRadius,.65f+BeamHalfWidth,half));
            return SegmentBox(a,b,new Vector3(-HalfWidth-BodyRadius,-BodyHeight,-half),new Vector3(wave.Gap-GapHalfWidth+BodyRadius,4.2f,half))||
                SegmentBox(a,b,new Vector3(wave.Gap+GapHalfWidth-BodyRadius,-BodyHeight,-half),new Vector3(HalfWidth+BodyRadius,4.2f,half));
        }
        const float JumpLead=.357f;
        public RunnerCommand Assist(RunnerMotor runner)
        {
            Vector3 p=runner.transform.position,target=new Vector3(Mathf.Sin(runner.Id*2.4f)*4.5f,0,Mathf.Cos(runner.Id*2.4f)*4.5f);
            bool jump=false;float time=match.Elapsed;int latest=Latest(time);
            for(int id=Mathf.Max(0,latest-1);id<=latest;id++) {
                var wave=Wave(id);if(time>=wave.End)continue;
                if(wave.Pattern==PrismPattern.Wall) {
                    if(wave.Axis==0)target.x=wave.Gap;else target.z=wave.Gap;
                }else if(time>=wave.ActiveStart-.35f) {
                    float gap=wave.Pattern==PrismPattern.Ring?new Vector2(p.x,p.z).magnitude-wave.Radius(time):wave.Position(time)-(wave.Axis==0?p.z:p.x);
                    float speed=(wave.Pattern==PrismPattern.Ring?14.85f:22)/wave.Duration;
                    // A replica can report grounded until the next snapshot arrives. Send
                    // one jump per wave so repeated packets cannot trigger an airborne dive.
                    // Center the jump arc on the contact. The courier rises past the beam
                    // ceiling .07 s after take-off and drops back through it .613 s later,
                    // so the clearance window is centred .34 s into the arc, not on the
                    // .374 s apex. Leading on the apex biased every assisted jump about
                    // 33 ms early and gave the trailing edge of a wave a free clip.
                    if(gap/speed<JumpLead&&gap>-.2f&&runner.Grounded&&(!assistedJumpWave.TryGetValue(runner.Id,out int used)||used<id)) {
                        jump=true;assistedJumpWave[runner.Id]=id;
                    }
                }
            }
            return new RunnerCommand{Move=Vector2.ClampMagnitude(new Vector2(target.x-p.x,target.z-p.z)*.8f,1),Jump=runner.Grounded&&jump};
        }
    }
}

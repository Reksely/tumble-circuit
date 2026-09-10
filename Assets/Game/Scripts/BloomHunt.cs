using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TumbleCircuit
{
    // Shared pickups are consumed once on the server, never by client trigger messages.
    public sealed class BloomHunt : MonoBehaviour
    {
        // Collection keeps the shorter round it was designed with. Survival pacing was
        // slowed to 90 in 92337c9 through the shared non-race branch, which swept this
        // mode along with it; every other special mode owns its own duration.
        public const float RoundSeconds=75;
        public const int CommonCount=24,PickupCount=29;
        public const uint CommonMask=(1u<<CommonCount)-1,StageMask=(1u<<28)-1,ValidMask=(1u<<PickupCount)-1;
        readonly Dictionary<int,int> points=new Dictionary<int,int>();
        readonly List<Transform> visuals=new List<Transform>();
        MatchDirector match;
        public uint Collected {get;private set;}
        public int Stage {get;private set;}=1;
        public int Points(int id)=>points.TryGetValue(id,out int value)?value:0;
        public bool BonusesOpen=>CountBits(Collected&CommonMask)>=CommonCount/2;
        static int CountBits(uint bits){int n=0;while(bits!=0){bits&=bits-1;n++;}return n;}
        public static int Value(int id)=>id<CommonCount?1:id<28?3:8;
        public static Vector3 Position(int id) {
            if(id<CommonCount)return new Vector3((id%6-2.5f)*2.45f,.7f,(id/6-1.5f)*4.2f);
            if(id<28)return new Vector3(id%2==0?-6.2f:6.2f,1.05f,id<26?-8:8);
            return new Vector3(0,1.15f,0);
        }
        public bool Available(int id)=>id>=0&&id<PickupCount&&(Collected&(1u<<id))==0&&(id<CommonCount||BonusesOpen);
        public int[] Order()=>match.Runners.OrderByDescending(r=>r.Active||r.Qualified).ThenByDescending(r=>Points(r.Id)).ThenBy(r=>r.Id).Select(r=>r.Id).ToArray();
        public void Initialize(MatchDirector director) {
            match=director;var prefab=Resources.Load<GameObject>("BloomPickup");
            for(int i=0;i<PickupCount;i++) {
                var root=new GameObject("Bloom "+i).transform;root.SetParent(transform,false);root.localPosition=Position(i);
                Color color=i<CommonCount?GameCatalog.Hex("F590B9"):i<28?GameCatalog.Hex("FFD45B"):GameCatalog.Hex("69DEC2");
                if(prefab) {
                    var model=Instantiate(prefab,root,false);model.transform.localScale=Vector3.one*(i==28?1.5f:1);
                    foreach(var r in model.GetComponentsInChildren<Renderer>())r.sharedMaterial=WorldArt.Material(r.name.Contains("Center")?GameCatalog.Cream:color);
                }else WorldArt.Shape("Bloom fallback",PrimitiveType.Sphere,Vector3.zero,Vector3.one*.65f,color,root,false);
                visuals.Add(root);
            }
            RefreshVisuals();
        }
        public bool Collect(int id,RunnerMotor runner) {
            if(!match.HasSimulationAuthority||match.Phase!=MatchPhase.Playing||!runner||!runner.Active||!Available(id))return false;
            Vector3 delta=runner.transform.position+Vector3.up*.75f-Position(id);
            if(delta.sqrMagnitude>1.05f*1.05f)return false;
            Collected|=1u<<id;points[runner.Id]=Math.Min(65535,Points(runner.Id)+Value(id));
            if(runner.IsLocalHuman){match.Sound.Play(SoundCue.Checkpoint);}
            if((Collected&StageMask)==StageMask){Stage++;Collected=0;}
            RefreshVisuals();return true;
        }
        public void Tick() {
            if(!match.HasSimulationAuthority||match.Phase!=MatchPhase.Playing)return;
            // Nearest courier wins a contested pickup, with slot as a deterministic tie-break.
            for(int id=0;id<PickupCount;id++)if(Available(id)) {
                RunnerMotor nearest=null;float distance=float.PositiveInfinity;
                foreach(var runner in match.Runners)if(runner.Active) {
                    float candidate=(runner.transform.position+Vector3.up*.75f-Position(id)).sqrMagnitude;
                    if(candidate<distance||(candidate==distance&&nearest&&runner.Id<nearest.Id)){nearest=runner;distance=candidate;}
                }
                if(nearest)Collect(id,nearest);
            }
        }
        public void PenalizeFall(int id){if(match.HasSimulationAuthority)points[id]=Math.Max(0,Points(id)-2);}
        public void Apply(uint collected,int stage,IEnumerable<Online.RaceRunnerState> runners) {
            if(match.HasSimulationAuthority)return;
            Collected=collected;Stage=stage;
            foreach(var runner in runners)points[runner.Slot]=runner.Blooms;
            RefreshVisuals();
        }
        void RefreshVisuals(){for(int i=0;i<visuals.Count;i++)visuals[i].gameObject.SetActive(Available(i));}
        void Update() {
            for(int i=0;i<visuals.Count;i++)if(visuals[i].gameObject.activeSelf) {
                visuals[i].localPosition=Position(i)+Vector3.up*(Mathf.Sin(match.Elapsed*3+i)*.10f);
                visuals[i].localRotation=Quaternion.Euler(0,Mathf.Sin(match.Elapsed*1.8f+i)*18,0);
            }
        }
        public RunnerCommand Assist(RunnerMotor runner) {
            var pos=runner.transform.position;
            int target=-1;float best=float.PositiveInfinity;
            for(int i=0;i<PickupCount;i++)if(Available(i)) {
                float cost=Vector3.Distance(pos,Position(i))/Mathf.Sqrt(Value(i))+(i+runner.Id*7)%5*.12f;
                if(cost<best){best=cost;target=i;}
            }
            if(target<0)return default;
            var delta=Position(target)-pos;
            return new RunnerCommand{Move=Vector2.ClampMagnitude(new Vector2(delta.x,delta.z)*1.2f,1),Jump=runner.Grounded&&Physics.SphereCast(pos+Vector3.up*.55f,.25f,new Vector3(delta.x,0,delta.z).normalized,out var hit,1.6f,~0,QueryTriggerInteraction.Ignore)&&hit.collider.GetComponentInParent<CourseHazard>()};
        }
    }
}

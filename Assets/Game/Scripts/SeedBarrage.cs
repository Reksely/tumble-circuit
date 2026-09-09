using System.Collections.Generic;
using UnityEngine;

namespace TumbleCircuit
{
    public sealed class SeedBarrage:MonoBehaviour
    {
        public const float Period=4.8f,ImpactAt=2.1f,BlastRadius=2.65f;
        const int Channels=4;
        MatchDirector game;
        readonly Transform[] markers=new Transform[Channels],bombs=new Transform[Channels];
        readonly int[] detonated={-1,-1,-1,-1};
        readonly float[] markerDiameters=new float[Channels];
        readonly Dictionary<int,Vector2> goals=new Dictionary<int,Vector2>();
        readonly Dictionary<int,float> decisions=new Dictionary<int,float>();
        public void Initialize(MatchDirector director)
        {
            game=director;
            if(!(game.NetworkRace&&game.NetworkRace.IsServer))for(int i=0;i<Channels;i++) {
                var ring=Resources.Load<GameObject>("SeedImpactRing")??Resources.Load<GameObject>("CloudCrossing");
                if(ring){markerDiameters[i]=ring.name=="SeedImpactRing"?5:6;markers[i]=Instantiate(ring,transform,false).transform;foreach(var renderer in markers[i].GetComponentsInChildren<Renderer>())renderer.sharedMaterial=WorldArt.SoftMaterial(GameCatalog.Hex("F6B08D"));}
                var seed=Resources.Load<GameObject>("SeedBomb")??Resources.Load<GameObject>("BloomPickup");
                if(seed)bombs[i]=Instantiate(seed,transform,false).transform;
            }
            Advance(0,false);
        }
        public static bool Wave(float time,int channel,out int cycle,out float age,out Vector3 target)
        {
            float start=6+channel*20;float elapsed=time-start;
            cycle=Mathf.FloorToInt(elapsed/Period);age=elapsed-cycle*Period;
            // Targets stay on the current shrinking garden, with independent phases.
            float angle=(cycle*137.51f+channel*83.7f)*Mathf.Deg2Rad;
            float radius=Mathf.Max(1,9*MatchDirector.SurvivalArenaScale(Mathf.Max(0,start+cycle*Period))-1.7f);
            float fraction=.22f+Mathf.Abs(Mathf.Sin(cycle*2.3f+channel*1.7f))*.74f;
            target=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*radius*fraction;
            return elapsed>=0;
        }
        public void Advance(float time,bool authority)
        {
            for(int i=0;i<Channels;i++) {
                bool active=Wave(time,i,out int cycle,out float age,out var target);
                bool warning=active&&age<ImpactAt;
                if(markers[i]) {
                    markers[i].gameObject.SetActive(active&&age<ImpactAt+.45f);
                    markers[i].position=target+Vector3.up*.09f;
                    float pulse=warning?.86f+Mathf.Sin(age*10)*.06f:1+(age-ImpactAt)*1.6f;
                    markers[i].localScale=new Vector3(BlastRadius*2/markerDiameters[i]*pulse,.035f,BlastRadius*2/markerDiameters[i]*pulse);
                }
                if(bombs[i]) {
                    bombs[i].gameObject.SetActive(warning);
                    float descent=Mathf.Clamp01((age-.7f)/(ImpactAt-.7f));bombs[i].position=target+Vector3.up*Mathf.Lerp(9,.35f,descent*descent);
                    bombs[i].rotation=Quaternion.Euler(age*80,i*55,age*40);
                }
                if(!active||age<ImpactAt||detonated[i]==cycle)continue;
                detonated[i]=cycle;
                if(!authority||game.Phase!=MatchPhase.Playing)continue;
                foreach(var runner in game.Runners)if(runner.Active) {
                    var delta=runner.transform.position-target;float height=delta.y;delta.y=0;
                    if(delta.magnitude<BlastRadius+.36f&&height<1.35f) {
                        if(delta.sqrMagnitude<.01f)delta=Quaternion.Euler(0,runner.Id*137,0)*Vector3.forward;
                        runner.Knock(delta.normalized*15);
                    }
                }
            }
        }
        public RunnerCommand Opponent(RunnerMotor runner)
        {
            float time=game.Elapsed;Vector2 here=new Vector2(runner.transform.position.x,runner.transform.position.z);
            if(!goals.TryGetValue(runner.Id,out var goal)||!decisions.TryGetValue(runner.Id,out float next)||time>=next) {
                float radius=Mathf.Max(1.5f,game.Course.ArenaRadius-1);float best=float.PositiveInfinity;goal=here;
                for(int n=0;n<18;n++) {
                    float angle=(runner.Id*137.5f+n*73.1f+Mathf.Floor(time)*11)*Mathf.Deg2Rad;
                    Vector2 candidate=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*radius*(.3f+(n%5)*.15f);
                    float score=Vector2.Distance(candidate,here)*.22f;
                    for(int i=0;i<Channels;i++)if(Wave(time,i,out _,out float age,out var target)&&age<ImpactAt+.15f) {
                        float distance=Vector2.Distance(candidate,new Vector2(target.x,target.z));score+=Mathf.Max(0,BlastRadius+1-distance)*5;
                    }
                    foreach(var other in game.Runners)if(other!=runner&&other.Active)score+=1.2f/Mathf.Max(.5f,Vector2.Distance(candidate,new Vector2(other.transform.position.x,other.transform.position.z)));
                    if(score<best){best=score;goal=candidate;}
                }
                goals[runner.Id]=goal;decisions[runner.Id]=time+.24f+(runner.Id%5)*.055f;
            }
            return new RunnerCommand{Move=Vector2.ClampMagnitude((goal-here)*1.4f,1)};
        }
    }
}

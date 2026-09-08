using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TumbleCircuit
{
    public struct RevivalOrbState {public bool Active;public Vector3 Position;public float NextSpawn;}
    public sealed class TeamSurvival : MonoBehaviour
    {
        MatchDirector match;GameObject orb;int teamFilter=-1;Vector3 origin;
        readonly List<int> eliminated=new List<int>();
        public RevivalOrbState State {get;private set;}
        public int ActiveTeams=>match.Runners.Where(r=>r.Active).Select(r=>match.TeamOf(r.Id)).Distinct().Count();
        public void Initialize(MatchDirector game,int team=-1,Vector3 offset=default)
        {
            match=game;teamFilter=team;origin=offset;State=new RevivalOrbState{NextSpawn=8};
            var prefab=Resources.Load<GameObject>("RevivalOrb");
            orb=prefab?Instantiate(prefab,transform):WorldArt.Shape("Revival orb",PrimitiveType.Sphere,Vector3.zero,Vector3.one*.85f,GameCatalog.Mint,transform,false);
            orb.name="Revival orb";
            if(prefab) {
                var renderers=orb.GetComponentsInChildren<Renderer>();Bounds b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);
                orb.transform.localScale*=1.1f/Mathf.Max(b.size.x,b.size.y,b.size.z);
                foreach(var r in renderers)r.sharedMaterial=WorldArt.Material(new Color(.48f,1,.72f));
            }
            foreach(var c in orb.GetComponentsInChildren<Collider>())Destroy(c);
            orb.SetActive(false);
        }
        public void RecordElimination(int id){if(!eliminated.Contains(id))eliminated.Add(id);}
        public void Tick(float elapsed)
        {
            if(!match.HasSimulationAuthority||match.Phase!=MatchPhase.Playing)return;
            if(!State.Active&&elapsed>=State.NextSpawn) {
                Vector3 point=SafePoint(origin+new Vector3(UnityEngine.Random.Range(-5.5f,5.5f),.1f,UnityEngine.Random.Range(-4,4)));
                State=new RevivalOrbState{Active=true,Position=point+Vector3.up*.95f,NextSpawn=State.NextSpawn};
            }
            if(State.Active)foreach(var runner in match.Runners)if(TryCollect(runner))break;
        }
        public bool TryCollect(RunnerMotor runner)
        {
            if(!match.HasSimulationAuthority||match.Phase!=MatchPhase.Playing||!State.Active||!runner.Active||(teamFilter>=0&&match.TeamOf(runner.Id)!=teamFilter)||Vector3.Distance(runner.transform.position+Vector3.up*.85f,State.Position)>1.1f)return false;
            State=new RevivalOrbState{NextSpawn=match.Elapsed+UnityEngine.Random.Range(6f,12f)};
            int id=eliminated.Where(i=>match.TeamOf(i)==match.TeamOf(runner.Id)&&match.CanRevive(i)).DefaultIfEmpty(-1).First();
            if(id>=0) {
                eliminated.Remove(id);match.ReviveTeammate(id,SafePoint(runner.transform.position+Vector3.right*1.2f));
                if(match.IsOnline)Debug.Log("TC_TEAM_REVIVE collector="+runner.Id+" revived="+id+" team="+match.TeamOf(id));
                match.Hud.Toast(match.NameOf(id)+" IS BACK!",3);
            } else {if(match.IsOnline)Debug.Log("TC_TEAM_ORB_DENIED collector="+runner.Id);if(runner.IsLocalHuman)match.Hud.Toast("ORB COLLECTED · TEAM STILL IN!",2);}
            return true;
        }
        Vector3 SafePoint(Vector3 preferred)
        {
            var local=preferred-origin;
            var candidates=new List<Vector3>{origin+new Vector3(Mathf.Clamp(local.x,-6.5f,6.5f),.1f,Mathf.Clamp(local.z,-6.5f,6.5f))};
            for(int z=-6;z<=6;z+=2)for(int x=-6;x<=6;x+=2)candidates.Add(origin+new Vector3(x,.1f,z));
            foreach(var point in candidates.OrderBy(v=>(v-preferred).sqrMagnitude))
                if(!Physics.OverlapBox(point+Vector3.up*.9f,new Vector3(.5f,.85f,.5f),Quaternion.identity,~0,QueryTriggerInteraction.Ignore).Any(c=>c.GetComponent<DashBlock>()||c.GetComponent<RunnerMotor>()))return point;
            return candidates[0];
        }
        public void Apply(RevivalOrbState state){if(!match.HasSimulationAuthority)State=state;}
        void Update()
        {
            if(!orb)return;orb.SetActive(State.Active);
            if(State.Active){orb.transform.position=State.Position+Vector3.up*(Mathf.Sin(Time.time*3)*.1f);orb.transform.Rotate(0,Time.deltaTime*55,0,Space.World);}
        }
    }
}

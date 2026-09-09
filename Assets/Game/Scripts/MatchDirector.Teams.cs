using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TumbleCircuit
{
    public sealed partial class MatchDirector
    {
        readonly Dictionary<int,int> teamAssignments=new Dictionary<int,int>();
        readonly Dictionary<int,float> teamLastAlive=new Dictionary<int,float>();
        public TeamSurvival Teams {get;private set;}
        public bool IsTeamMatch=>Mode==PlayMode.Teams;
        public int TeamOf(int slot)=>teamAssignments.TryGetValue(slot,out int team)?team:0;
        public int WinningTeam=>IsTeamMatch&&Winner>=0?TeamOf(Winner):-1;
        public static readonly Color[] TeamColors={new Color(.2f,.68f,1),new Color(1,.35f,.52f),new Color(.5f,.88f,.3f),new Color(1,.73f,.18f),new Color(.72f,.44f,1),new Color(.35f,1,.85f)};
        public static string TeamName(int team)=>new[]{"SKY","CORAL","LEAF","SUN","LILAC","MINT"}[Mathf.Clamp(team,0,5)];
        RunnerMotor AutoSpectatorTarget()=> (IsBattle?Runners.FirstOrDefault(r=>r.Active&&TeamOf(r.Id)==TeamOf(LocalPlayerId)):null)??Runners.FirstOrDefault(r=>r.Active)??Player;
        void AssignTeams(int count)
        {
            teamAssignments.Clear();teamLastAlive.Clear();
            int teams=IsOnline?onlineAllocation.teamCount:2;
            for(int id=0;id<count;id++) {
                int team=0;
                if(IsOnline&&id<onlineAllocation.players.Length)team=onlineAllocation.players[id].team;
                else if(IsOnline) {
                    for(int t=0;t<teams;t++)if(teamAssignments.Values.Count(v=>v==t)<count/teams+(t<count%teams?1:0)){team=t;break;}
                } else team=id%teams;
                teamAssignments[id]=team;teamLastAlive[team]=0;
            }
        }
        void StartTeamRound()
        {
            Teams=null;if(!IsTeamMatch||Course.Kind!=CourseKind.Survival||IsBattle)return;
            Teams=Course.Root.AddComponent<TeamSurvival>();Teams.Initialize(this);
        }
        public bool CanRevive(int id)=>IsTeamMatch&&Course.Kind==CourseKind.Survival&&!forfeited.Contains(id)&&Runners.Any(r=>r.Id==id&&r.Eliminated&&!r.Qualified);
        public bool ReviveTeammate(int id,Vector3 position)
        {
            if(!HasSimulationAuthority||Phase!=MatchPhase.Playing||!CanRevive(id)||!Standings.Revive(id))return false;
            var runner=Runners.First(r=>r.Id==id);runner.Eliminated=false;runner.Teleport(position);
            eliminatedOrder.Remove(id);if(runner.IsLocalHuman)CameraTarget=runner;return true;
        }
        void TickTeams()
        {
            foreach(var runner in Runners.Where(r=>r.Active))teamLastAlive[TeamOf(runner.Id)]=RoundNumber*1000+Elapsed;
            if(IsBattle)Course.Battle.Tick(Elapsed);else Teams.Tick(Elapsed);
            int count=Runners.Select(r=>TeamOf(r.Id)).Distinct().Count();
            int target=RoundNumber==RoundCount?1:Mathf.Max(1,count/2);
            if(Runners.Where(r=>r.Active).Select(r=>TeamOf(r.Id)).Distinct().Count()<=target)FinishTeamRound(target);
        }
        void FinishTeamRound(int target=1)
        {
            var winners=Runners.Where(r=>r.Active).GroupBy(r=>TeamOf(r.Id)).OrderByDescending(g=>g.Count()).ThenByDescending(g=>IsBattle?Course.Battle.Side(g.Key).Total:0).ThenBy(g=>g.Key).Take(target).Select(g=>g.Key).ToHashSet();
            foreach(var runner in Runners.Where(r=>winners.Contains(TeamOf(r.Id))&&!forfeited.Contains(r.Id))) {
                Standings.Revive(runner.Id);
                if(Standings.Qualify(runner.Id)){runner.Eliminated=false;runner.Qualified=true;nextEntrants.Add(runner.Id);Scores[runner.Id]+=100;}
            }
            EndRound();
        }
        public void AddTeamMarker(RunnerMotor runner)
        {
            if(!IsTeamMatch || (NetworkRace && NetworkRace.IsServer))return;
            var marker=new GameObject("Team outline");marker.transform.SetParent(runner.transform,false);
            var line=marker.AddComponent<LineRenderer>();line.useWorldSpace=false;line.loop=true;line.positionCount=48;
            line.widthMultiplier=.045f;line.sharedMaterial=WorldArt.SoftMaterial(TeamColors[TeamOf(runner.Id)]);
            for(int i=0;i<48;i++){float angle=i*Mathf.PI*2/48;line.SetPosition(i,new Vector3(Mathf.Cos(angle)*.61f,.045f,Mathf.Sin(angle)*.61f));}
            line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;
            runner.TeamMarker=marker.transform;marker.SetActive(!runner.Eliminated);
        }
    }
}

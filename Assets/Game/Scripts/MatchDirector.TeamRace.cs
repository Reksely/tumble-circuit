using System;
using System.Linq;

namespace TumbleCircuit
{
    public sealed partial class MatchDirector
    {
        public bool IsTeamRace=>IsTeamMatch&&Course!=null&&Course.Kind==CourseKind.Race;
        public static bool SupportsTeams(int course)=>course>=0&&course<GameCatalog.Courses.Length&&(course==4||course==8||GameCatalog.Courses[course].Kind==CourseKind.Race);
        // Finish order is replicated, so late clients derive exactly the same round points.
        public int TeamRacePoints(int team)=>Standings.FinishOrder.Select((id,index)=>TeamOf(id)==team?Runners.Count-index:0).Sum();
        public int[] TeamRaceOrder()=>Runners.Select(r=>TeamOf(r.Id)).Distinct()
            .OrderByDescending(TeamRacePoints)
            .ThenBy(t=>Standings.FinishOrder.FindIndex(id=>TeamOf(id)==t)<0?int.MaxValue:Standings.FinishOrder.FindIndex(id=>TeamOf(id)==t))
            .ThenBy(t=>t).ToArray();
        public string TeamRaceSummary()=>string.Join("   ·   ",TeamRaceOrder().Select(t=>TeamName(t)+" "+TeamRacePoints(t)));
        public bool TeamRaceDecided()
        {
            if(!IsTeamRace)return false;
            int[] ranked=TeamRaceOrder();int target=RoundNumber==RoundCount?1:Math.Max(1,ranked.Length/2);
            var leaders=ranked.Take(target).ToArray();
            if(leaders.Any(t=>TeamRacePoints(t)==0||!Runners.Any(r=>TeamOf(r.Id)==t&&!forfeited.Contains(r.Id))))return false;
            foreach(int challenger in ranked.Skip(target)) {
                int available=Runners.Count-Standings.FinishOrder.Count;
                int remaining=Runners.Count(r=>r.Active&&TeamOf(r.Id)==challenger);
                int maximum=TeamRacePoints(challenger)+remaining*(2*available-remaining+1)/2;
                // A tied challenger could win the earliest-finish tie-break: wait conservatively.
                if(leaders.Any(t=>maximum>=TeamRacePoints(t)))return false;
            }
            return true;
        }
        void FinishTeamRace()
        {
            if(!HasSimulationAuthority||Phase!=MatchPhase.Playing||!IsTeamRace)return;
            int[] ranked=TeamRaceOrder();int target=RoundNumber==RoundCount?1:Math.Max(1,ranked.Length/2);
            var winners=ranked.Where(t=>TeamRacePoints(t)>0&&Runners.Any(r=>TeamOf(r.Id)==t&&!forfeited.Contains(r.Id))).Take(target).ToArray();
            nextEntrants.Clear();
            foreach(var runner in Runners){runner.Qualified=false;runner.Eliminated=true;}
            foreach(int team in winners)foreach(var runner in Runners.Where(r=>TeamOf(r.Id)==team&&!forfeited.Contains(r.Id)).OrderBy(r=>r.Id)) {
                runner.Qualified=true;runner.Eliminated=false;nextEntrants.Add(runner.Id);
            }
            // Preserve physical finish order for scoring. Qualified flags represent team advancement.
            EndRound();
        }
    }
}

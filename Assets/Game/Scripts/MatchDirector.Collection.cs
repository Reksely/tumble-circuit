using System.Linq;

namespace TumbleCircuit
{
    public sealed partial class MatchDirector
    {
        public bool IsCollection=>Course!=null&&Course.Kind==CourseKind.Collection;
        public string CollectionSummary()=>string.Join("   ·   ",Course.Collection.Order().Take(4).Select(id=>NameOf(id)+" "+Course.Collection.Points(id)));
        void FinishCollection() {
            if(!HasSimulationAuthority||Phase!=MatchPhase.Playing||!IsCollection)return;
            var order=Course.Collection.Order().Where(id=>Runners.Any(r=>r.Id==id&&r.Active)&&Course.Collection.Points(id)>0).ToArray();
            // Record ranking points for every scorer, so lower placements and Grand Prix
            // totals reflect the collection round even if only the leading half qualifies.
            for(int i=0;i<order.Length;i++) {
                int id=order[i];Scores[id]+=(Runners.Count-i)*10;
                if(Standings.Qualify(id)) {Runners.Single(r=>r.Id==id).Qualified=true;nextEntrants.Add(id);}
            }
            EndRound();
        }
    }
}

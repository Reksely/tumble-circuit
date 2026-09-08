using System.Collections.Generic;
using UnityEngine;

namespace TumbleCircuit
{
    public sealed partial class PetalPlunge
    {
        sealed class PetalDecision {public int Target=-1;public float NextJump,LeaveWindow;}
        readonly Dictionary<int,PetalDecision> opponents=new Dictionary<int,PetalDecision>();
        float LandingCost(int index,Vector3 position,RunnerMotor runner)
        {
            var center=Center(index);var delta=center-position;delta.y=0;
            float cost=delta.magnitude*.6f+(Untouched(index)?0:4);
            foreach(var other in match.Runners)if(other!=runner&&other.Active&&LayerAt(other.transform.position.y)==index/TilesPerLayer) {
                var separation=center-other.transform.position;separation.y=0;
                cost+=3/Mathf.Max(.3f,separation.sqrMagnitude);
                if(opponents.TryGetValue(other.Id,out var choice)&&choice.Target==index)cost+=5;
            }
            int onward=0;
            for(int next=index/TilesPerLayer*TilesPerLayer;next<(index/TilesPerLayer+1)*TilesPerLayer;next++)
                if(next!=index&&Untouched(next)&&(Center(next)-center).sqrMagnitude<8)onward++;
            return cost-onward*.55f+(index+runner.Id*17)%19*.025f;
        }
        int Landing(Vector3 point,int layer,RunnerMotor runner,float reach,int except=-1)
        {
            int best=-1;float score=float.PositiveInfinity;
            for(int index=layer*TilesPerLayer;index<(layer+1)*TilesPerLayer;index++) {
                if(index==except||Gone(index,match.Elapsed)||Remaining(index,match.Elapsed)<.65f)continue;
                var delta=Center(index)-point;delta.y=0;if(delta.magnitude>reach)continue;
                float value=LandingCost(index,point,runner);if(value<score){score=value;best=index;}
            }
            return best;
        }
        public RunnerCommand Opponent(RunnerMotor runner)
        {
            if(!opponents.TryGetValue(runner.Id,out var decision)) {
                decision=new PetalDecision{LeaveWindow=Random.Range(.2f,.38f)};opponents.Add(runner.Id,decision);
            }
            var point=runner.transform.position;int layer=LayerAt(point.y),here=CurrentTile(point);float now=match.Elapsed;
            bool usable=decision.Target>=0&&!Gone(decision.Target,now)&&Remaining(decision.Target,now)>.18f;
            if(!runner.Grounded) {
                // Keep an airborne commitment; a falling runner can choose a visible
                // landing on the next tier, rather than steering toward a missing tile.
                if(!usable||decision.Target/TilesPerLayer!=layer)decision.Target=Landing(point,layer,runner,6);
                return TowardTile(decision.Target,point);
            }
            if(here>=0&&Remaining(here,now)>decision.LeaveWindow) {
                decision.Target=here;
                return TowardTile(here,point);
            }
            if(!usable||decision.Target==here||decision.Target/TilesPerLayer!=layer) {
                decision.Target=Landing(point,layer,runner,3.1f,here);
                if(decision.Target<0)decision.Target=Landing(point,layer,runner,5.1f,here);
                if(decision.Target<0&&layer<Layers-1)decision.Target=Landing(point,layer+1,runner,5.5f);
            }
            var command=TowardTile(decision.Target,point);
            if(decision.Target>=0&&decision.Target/TilesPerLayer==layer&&now>=decision.NextJump) {
                command.Jump=true;decision.NextJump=now+.82f;
            }
            return command;
        }
        static RunnerCommand TowardTile(int target,Vector3 point)
        {
            if(target<0)return default;
            var delta=Center(target)-point;
            return new RunnerCommand{Move=Vector2.ClampMagnitude(new Vector2(delta.x,delta.z)*2,1)};
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace TumbleCircuit
{
    public sealed partial class BlockDashArena
    {
        sealed class OpponentState
        {
            public float Depth,Offset,Lead,Reaction,NextThink,NextJump,NextSpace;
            public int Wave=-1,Lane=-1;
            public RunnerCommand Command;
        }
        readonly Dictionary<int,OpponentState> opponents=new Dictionary<int,OpponentState>();
        public RunnerCommand Opponent(RunnerMotor runner,Vector3? goal=null)
        {
            if(!opponents.TryGetValue(runner.Id,out var state)) {
                state=new OpponentState{Depth=Random.Range(-5.5f,4.5f),Offset=Random.Range(-.33f,.33f),Lead=Random.Range(.30f,.48f),Reaction=Random.Range(.14f,.26f),NextSpace=match.Elapsed+Random.Range(4,9)};
                opponents[runner.Id]=state;
            }
            state.Command.Jump=false;state.Command.Dash=false;
            if(match.Elapsed<state.NextThink)return state.Command;
            state.NextThink=match.Elapsed+state.Reaction;
            var p=transform.InverseTransformPoint(runner.transform.position);
            Wave wave=null;
            foreach(var candidate in waves)
                if(candidate.Z>p.z-1&&(!IsRush||candidate.Z-p.z<16)&&(wave==null||candidate.Z<wave.Z))wave=candidate;
            if(match.Elapsed>state.NextSpace&&wave==null){state.Depth=Random.Range(-5.5f,4.5f);state.NextSpace=match.Elapsed+Random.Range(4,9);}
            float targetX=state.Lane<0?state.Offset*15:LaneX(state.Lane)+state.Offset;
            int Height(int col) {
                int height=0;while(height<Rows&&Cell(wave.Id,col,height)!=DashBlockKind.Empty&&(wave.Broken&(1u<<(height*Columns+col)))==0)height++;
                return height;
            }
            if(wave!=null&&(state.Wave!=wave.Id||state.Lane<0||Height(state.Lane)>1)) {
                float best=float.PositiveInfinity;
                for(int col=IsRush?1:0;col<(IsRush?7:Columns);col++) {
                    float x=LaneX(col)+state.Offset;int height=Height(col);
                    float cost=Mathf.Abs(x-p.x)*.65f+height*7+Random.Range(0,.9f);
                    foreach(var other in match.Runners)if(other!=runner&&other.Active&&(TeamFilter<0||match.TeamOf(other.Id)==TeamFilter)) {
                        var op=transform.InverseTransformPoint(other.transform.position);
                        cost+=2.3f/Mathf.Max(.55f,Mathf.Abs(x-op.x));
                        if(opponents.TryGetValue(other.Id,out var reserved)&&reserved.Wave==wave.Id&&reserved.Lane==col)cost+=1.7f;
                    }
                    if(cost<best){best=cost;state.Lane=col;}
                }
                state.Wave=wave.Id;targetX=LaneX(state.Lane)+state.Offset;
            }
            float targetZ=state.Depth;
            // A rescue needs one nearby teammate, rather than the whole squad
            // collapsing onto the same orb and abandoning their safe lanes.
            if(!goal.HasValue&&match.Teams&&match.Teams.State.Active) {
                var orb=match.Teams.State.Position;
                RunnerMotor rescuer=null;float nearest=float.PositiveInfinity;
                foreach(var teammate in match.Runners)if(teammate.Active&&match.TeamOf(teammate.Id)==match.TeamOf(runner.Id)) {
                    float distance=(teammate.transform.position-orb).sqrMagnitude;
                    if(distance<nearest||(distance==nearest&&(!rescuer||teammate.Id<rescuer.Id))){rescuer=teammate;nearest=distance;}
                }
                if(rescuer==runner)goal=orb;
            }
            if(goal.HasValue&&(wave==null||wave.Z-p.z>6)){var local=transform.InverseTransformPoint(goal.Value);targetX=local.x;targetZ=local.z;}
            float forward=IsRush?1:Mathf.Clamp((targetZ-p.z)*.65f,-.8f,.8f);
            if(!IsRush&&wave!=null&&wave.Z-p.z<4&&wave.Z-p.z>-.8f)forward=0;
            var move=Vector2.ClampMagnitude(new Vector2((targetX-p.x)*1.4f,forward),1);
            bool jump=false;
            if(wave!=null&&state.Lane>=0) {
                float speed=WaveSpeed(wave.Id)+(IsRush?7.5f:0);
                jump=Height(state.Lane)==1&&wave.Z-p.z>0&&(wave.Z-p.z)/speed<state.Lead;
            }
            if(IsRush) {
                bool gap=!Physics.Raycast(runner.transform.position+Vector3.up*.7f+Vector3.forward*2,Vector3.down,2,~0,QueryTriggerInteraction.Ignore);
                jump|=gap||match.Course.Rush.NearLaser(runner.transform.position,3.2f);
            }
            if(jump&&runner.Grounded&&match.Elapsed>=state.NextJump){state.Command.Jump=true;state.NextJump=match.Elapsed+.8f;}
            state.Command.Move=move;return state.Command;
        }
    }
}

using System;
using UnityEngine;

namespace TumbleCircuit
{
    // Opponent decisions use the ordinary motor. RouteAssistCommand remains a separate
    // traversal fixture: its flawless timing and formations are not opponent behavior.
    public sealed partial class BotBrain
    {
        readonly MatchDirector game;
        readonly RunnerMotor runner;
        readonly System.Random random;
        readonly float reaction, jumpLead, preferredLane, personalSpace, personalPace;
        Vector2 destination, lastPosition;
        float nextThink, destinationUntil, nextJump, progressAt;
        int wall=-1, jumpedWave=-1;
        RunnerCommand command;
        public Vector2 Destination=>destination;
        public BotBrain(MatchDirector match,RunnerMotor motor)
        {
            game=match;runner=motor;random=new System.Random(UnityEngine.Random.Range(1,int.MaxValue));
            reaction=Range(.14f,.25f);jumpLead=Range(.30f,.48f);
            preferredLane=Range(-1,1);personalSpace=Range(.85f,1.3f);personalPace=Range(.92f,1.02f);
            nextThink=Range(0,.22f);lastPosition=Position;destination=Position;
        }
        float Range(float min,float max)=>Mathf.Lerp(min,max,(float)random.NextDouble());
        Vector2 Position=>new Vector2(runner.transform.position.x,runner.transform.position.z);
        public RunnerCommand Command()
        {
            // Course-specific objective planners are migrated independently.
            if(game.Course.Petal)return game.Course.Petal.Opponent(runner);
            if(game.IsBattle)return game.Course.Battle.Opponent(runner);
            if(game.Course.BlockDash&&(game.Course.Kind!=CourseKind.Race||runner.Progress<145))return game.Course.BlockDash.Opponent(runner);
            if(game.Course.Barrage)return game.Course.Barrage.Opponent(runner);
            command.Jump=false;command.Dash=false;
            float time=game.Elapsed;if(time<nextThink)return command;
            nextThink=time+reaction*Range(.85f,1.15f);
            var p=Position;
            if(time-progressAt>1.1f) {
                if((p-lastPosition).sqrMagnitude<.12f&&(destination-p).sqrMagnitude>1&&command.Move.sqrMagnitude>.25f) {
                    destinationUntil=0;
                    if(game.Course.Kind==CourseKind.Race&&runner.Grounded)BeginRaceRecovery(p,time);
                }
                lastPosition=p;progressAt=time;
            }
            if(game.Course.Prism)ThinkPrism(p,time);
            else if(game.Course.Collection)ThinkCollection(p,time);
            else if(game.Course.Kind==CourseKind.Race)ThinkRace(p,time);
            else ThinkSweeper(p,time);
            return command;
        }
        float CrowdCost(Vector2 candidate)
        {
            float cost=0;
            foreach(var other in game.Runners)if(other!=runner&&other.Active) {
                var delta=candidate-new Vector2(other.transform.position.x,other.transform.position.z);
                cost+=4f/Mathf.Max(.35f,delta.sqrMagnitude);
                var intent=other.OpponentBrain;
                if(intent!=null&&intent.destinationUntil>game.Elapsed&&(intent.destination-new Vector2(other.transform.position.x,other.transform.position.z)).sqrMagnitude>1)
                    cost+=3.5f/Mathf.Max(.7f,(candidate-intent.destination).sqrMagnitude);
                // Moving people also occupy the space they will reach shortly.
                var predicted=new Vector2(other.transform.position.x+other.Velocity.x*.28f,other.transform.position.z+other.Velocity.z*.28f);
                if(other.Velocity.sqrMagnitude>1)cost+=1.5f/Mathf.Max(.7f,(candidate-predicted).sqrMagnitude);
            }
            return cost;
        }
        Vector2 ChooseSpace(Vector2 p,float radius,bool circle,PrismWave? opening=null)
        {
            Vector2 best=p;float bestCost=float.PositiveInfinity;
            for(int i=0;i<24;i++) {
                var candidate=new Vector2(Range(-radius,radius),Range(-radius,radius));
                if(circle&&(candidate.magnitude>radius||candidate.magnitude<1.8f))continue;
                if(opening.HasValue) {
                    var wave=opening.Value;float lane=wave.Gap+Range(-1.2f,1.2f);
                    if(wave.Axis==0)candidate.x=lane;else candidate.y=lane;
                }
                float cost=CrowdCost(candidate)+Vector2.Distance(p,candidate)*.18f+Range(0,.55f);
                if(cost<bestCost){bestCost=cost;best=candidate;}
            }
            return best;
        }
        Vector2 Steer(Vector2 p,float limit,bool circle,PrismWave? opening=null)
        {
            var desired=Vector2.ClampMagnitude((destination-p)*.85f,1);
            Vector2 avoid=Vector2.zero;
            foreach(var other in game.Runners)if(other!=runner&&other.Active) {
                var delta=p-new Vector2(other.transform.position.x,other.transform.position.z);
                float distance=delta.magnitude;
                float space=1.35f*personalSpace;
                if(distance>.01f&&distance<space)avoid+=delta/distance*(space-distance)*.65f;
            }
            desired=Vector2.ClampMagnitude(desired+avoid,1);
            var future=p+desired*.8f;
            if(circle&&future.magnitude>limit)desired+=-future.normalized*(future.magnitude-limit)*2;
            if(!circle) {
                desired.x+=Mathf.Clamp(future.x,-limit,limit)-future.x;
                desired.y+=Mathf.Clamp(future.y,-limit,limit)-future.y;
            }
            if(opening.HasValue) {
                // Crowd avoidance must not push a runner out of the actual opening.
                var wave=opening.Value;
                if(wave.Axis==0)desired.x=Mathf.Clamp(desired.x,(wave.Gap-1.35f-p.x)*1.5f,(wave.Gap+1.35f-p.x)*1.5f);
                else desired.y=Mathf.Clamp(desired.y,(wave.Gap-1.35f-p.y)*1.5f,(wave.Gap+1.35f-p.y)*1.5f);
            }
            return Vector2.ClampMagnitude(desired,1);
        }
        void ThinkPrism(Vector2 p,float time)
        {
            int latest=PrismPond.Latest(time);PrismWave? opening=null;
            for(int id=Mathf.Max(0,latest-1);id<=latest;id++) {
                var wave=PrismPond.Wave(id);if(time>=wave.End)continue;
                if(wave.Pattern==PrismPattern.Wall&&wave.Position(time)>(wave.Axis==0?p.y:p.x)-.8f)opening=wave;
            }
            int visibleWall=opening.HasValue?opening.Value.Id:-1;
            if(time>=destinationUntil||visibleWall!=wall||(destination-p).sqrMagnitude<.16f) {
                destination=ChooseSpace(p,7.1f,false,opening);destinationUntil=time+Range(2.2f,4.8f);wall=visibleWall;
            }
            command.Move=Steer(p,7.7f,false,opening);
            for(int id=Mathf.Max(0,latest-1);id<=latest;id++) {
                var wave=PrismPond.Wave(id);
                if(wave.Pattern==PrismPattern.Wall||time<wave.ActiveStart||time>=wave.End)continue;
                float gap,speed;
                if(wave.Pattern==PrismPattern.Ring){gap=p.magnitude-wave.Radius(time);speed=14.85f/wave.Duration;}
                else {gap=wave.Position(time)-(wave.Axis==0?p.y:p.x);speed=22/wave.Duration;}
                // Plant the feet as the beam approaches, then finish the jump before
                // choosing another path. Mid-jump target changes used to recross it.
                if(gap>-1.5f&&gap/speed<.9f)command.Move=Vector2.zero;
                if(jumpedWave!=id&&gap>-.15f&&gap/speed<jumpLead&&runner.Grounded&&time>=nextJump) {
                    command.Jump=true;jumpedWave=id;nextJump=time+.75f;
                }
            }
        }
        void ThinkSweeper(Vector2 p,float time)
        {
            float radius=Mathf.Max(1.9f,game.Course.ArenaRadius-1);
            if(time>=destinationUntil||destination.magnitude>radius||(destination-p).sqrMagnitude<.2f) {
                destination=ChooseSpace(p,radius,true);destinationUntil=time+Range(1.8f,4.2f);
            }
            command.Move=Steer(p,radius,true);
            if(!runner.Grounded||time<nextJump)return;
            foreach(var hazard in game.Course.Hazards) {
                if(hazard.Pattern!=CourseHazard.Motion.Spin||hazard.transform.position.y>1.2f)continue;
                var relative=runner.transform.position-hazard.transform.position;relative.y=0;
                var now=Quaternion.Euler(0,-time*hazard.Speed,0)*relative;
                var soon=Quaternion.Euler(0,-(time+jumpLead)*hazard.Speed,0)*(relative+new Vector3(command.Move.x,0,command.Move.y)*7.5f*jumpLead);
                if(Mathf.Abs(now.z)>.55f&&(Mathf.Sign(now.z)!=Mathf.Sign(soon.z)||Mathf.Abs(soon.z)<.75f)) {
                    command.Jump=true;nextJump=time+.85f;break;
                }
            }
        }
    }
}

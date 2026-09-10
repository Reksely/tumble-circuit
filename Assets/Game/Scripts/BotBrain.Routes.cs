using UnityEngine;

namespace TumbleCircuit
{
    public sealed partial class BotBrain
    {
        int pickupTarget=-1;
        float raceLane,racePace=.95f,gateCommitUntil;
        Collider avoidedGate;
        Vector2 recoveryMove;
        float recoveryUntil;
        int gateSide;
        readonly RaycastHit[] sightHits=new RaycastHit[24];
        // Character capsules must never count as a safe landing surface or hide a gate.
        bool GroundAhead(Vector3 point)
        {
            int count=Physics.RaycastNonAlloc(point+Vector3.up*.7f,Vector3.down,sightHits,2,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++) {
                var hit=sightHits[i];
                var hazard=hit.collider.GetComponentInParent<CourseHazard>();
                if(hit.normal.y>.6f&&!hit.collider.GetComponentInParent<RunnerMotor>()&&(!hazard||hazard.WalkableMotion))return true;
            }
            return false;
        }
        bool HazardAhead(Vector3 point,Vector3 forward,float reach,out RaycastHit nearest)
        {
            nearest=default;float distance=float.PositiveInfinity;
            int count=Physics.SphereCastNonAlloc(point+Vector3.up*.55f,.25f,forward,sightHits,reach,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++) {
                var hazard=sightHits[i].collider.GetComponentInParent<CourseHazard>();
                if(sightHits[i].distance<distance&&hazard&&!hazard.WalkableMotion){nearest=sightHits[i];distance=nearest.distance;}
            }
            return !float.IsPositiveInfinity(distance);
        }
        void BeginRaceRecovery(Vector2 p,float time)
        {
            // A new lane alone cannot free a capsule already pressed into a gate.
            // Briefly step aside/back only where there is actual floor.
            float side=random.NextDouble()<.5?-1:1;
            for(int attempt=0;attempt<2;attempt++,side=-side) {
                var move=new Vector2(side,-.35f).normalized;
                var point=runner.transform.position+new Vector3(move.x,0,move.y)*1.2f;
                if(!GroundAhead(point))continue;
                recoveryMove=move;recoveryUntil=time+Range(.35f,.6f);
                avoidedGate=null;gateCommitUntil=0;return;
            }
            // Both side steps can be over open air on a narrow deck, in which case the
            // courier used to choose nothing at all and stay pressed into the obstacle for
            // another detection interval. Straight back is the one direction known to have
            // floor, because that is where it just came from.
            var retreat=new Vector2(0,-1);
            if(GroundAhead(runner.transform.position+new Vector3(0,0,-1.2f))) {
                recoveryMove=retreat;recoveryUntil=time+Range(.35f,.6f);
                avoidedGate=null;gateCommitUntil=0;
            }
        }
        void ThinkRace(Vector2 p,float time)
        {
            float limit=game.Course.Index==5?3.5f:game.Course.SafeWidth*.70f;
            if(time>=destinationUntil) {
                float best=float.PositiveInfinity;
                for(int i=0;i<12;i++) {
                    float lane=Range(-limit,limit);
                    float cost=CrowdCost(new Vector2(lane,p.y+4))+Mathf.Abs(lane-p.x)*.18f+Mathf.Abs(lane-preferredLane*limit)*.16f+Range(0,.7f);
                    if(cost<best){best=cost;raceLane=lane;}
                }
                destinationUntil=time+Range(2.4f,5.2f);racePace=personalPace*Range(.98f,1);
            }
            if(game.Course.Landings.Count>0) {
                float bestLanding=float.PositiveInfinity, chosenLane=0;bool found=false;
                foreach(var landing in game.Course.Landings) {
                    if(landing.Center.z+landing.Length*.5f<p.y+3||landing.Center.z-landing.Length*.5f>p.y+11)continue;
                    float targetX=Mathf.Clamp(raceLane,landing.Center.x-landing.Width*.35f,landing.Center.x+landing.Width*.35f);
                    float cost=Mathf.Abs(targetX-p.x)+Mathf.Max(0,landing.Center.z-p.y)*.07f+CrowdCost(new Vector2(targetX,p.y+5))*.3f;
                    if(cost<bestLanding){bestLanding=cost;chosenLane=targetX;found=true;}
                }
                if(found)raceLane=chosenLane;
            }
            destination=new Vector2(raceLane,p.y+6);
            Vector2 move=new Vector2(Mathf.Clamp((raceLane-p.x)*.55f,-.65f,.65f),1);
            foreach(var other in game.Runners)if(other!=runner&&other.Active) {
                var delta=runner.transform.position-other.transform.position;
                if(delta.z<0&&delta.z>-1.8f&&Mathf.Abs(delta.x)<1.2f)move.x+=(Mathf.Abs(delta.x)>.1f?Mathf.Sign(delta.x):runner.Id<other.Id?-1:1)*.35f;
            }
            if(Mathf.Abs(p.x)>limit)move.x=-Mathf.Sign(p.x)*.65f;
            // A slippery landing keeps carrying the courier after the stick returns, so
            // steer against the drift already in the velocity or the lane is overshot.
            float grip=game.Course.GroundGrip(runner.transform.position);
            if(grip<1)move.x=Mathf.Clamp((raceLane-p.x-runner.Velocity.x*(1-grip)*.30f)*(.55f/grip),-1,1);
            // Snowballs cross the route instead of following it. Waiting out the line is
            // cheaper than racing it and being knocked off the ice.
            foreach(var shot in game.Course.Projectiles)
                if(shot.Threatens(runner.transform.position+Vector3.forward*1.7f,jumpLead)||
                   shot.Threatens(runner.transform.position+Vector3.forward*1.7f,jumpLead+.35f))move.y=Mathf.Min(move.y,-.2f);
            command.Move=Vector2.ClampMagnitude(move,1)*racePace;
            var pos=runner.transform.position;var forward=new Vector3(command.Move.x,0,command.Move.y).normalized;
            bool gap=!GroundAhead(pos+forward*2);
            bool obstacle=HazardAhead(pos,forward,2.7f,out var hit);
            if(obstacle&&runner.Grounded&&hit.collider.bounds.max.y-pos.y>1.65f) {
                // Tall gates cannot be cleared by jumping. Commit to an open side,
                // reserving that route so followers can choose the other opening.
                var bounds=hit.collider.bounds;
                float left=bounds.min.x-.8f,right=bounds.max.x+.8f;
                bool canLeft=left>=-limit,canRight=right<=limit;
                if(canLeft||canRight) {
                    float leftCost=canLeft?CrowdCost(new Vector2(left,p.y+3))+Mathf.Abs(left-p.x):float.PositiveInfinity;
                    float rightCost=canRight?CrowdCost(new Vector2(right,p.y+3))+Mathf.Abs(right-p.x):float.PositiveInfinity;
                    if(avoidedGate!=hit.collider||time>=gateCommitUntil||(gateSide<0&&!canLeft)||(gateSide>0&&!canRight)) {
                        gateSide=leftCost<rightCost?-1:1;avoidedGate=hit.collider;gateCommitUntil=time+Range(1.1f,1.9f);
                    }
                    raceLane=gateSide<0?left:right;destination=new Vector2(raceLane,p.y+6);destinationUntil=gateCommitUntil;
                    command.Move=Vector2.ClampMagnitude(new Vector2(Mathf.Clamp((raceLane-p.x)*1.2f,-1,1),hit.distance<1.1f?.22f:.65f),1)*racePace;
                    obstacle=false;
                }
            }
            if(runner.Grounded&&time>=nextJump&&(gap||obstacle)) {command.Jump=true;nextJump=time+Range(.72f,.90f);}
            // Keep a committed line over a gap; sudden sideways avoidance in the air
            // makes every trailing courier repeat the first courier's fall.
            if(!runner.Grounded)command.Move=Vector2.ClampMagnitude(new Vector2(Mathf.Clamp((raceLane-p.x)*.35f,-.35f,.35f),1),1)*racePace;
            if(time<recoveryUntil&&runner.Grounded&&GroundAhead(pos+new Vector3(recoveryMove.x,0,recoveryMove.y))) {
                command.Move=recoveryMove*.75f;command.Jump=false;command.Dash=false;return;
            }
            if(!gap&&!obstacle&&runner.Grounded&&p.y>15&&runner.DashCooldown<=0&&random.NextDouble()<.018)command.Dash=true;
        }
        void ThinkCollection(Vector2 p,float time)
        {
            var arena=game.Course.Collection;
            if(pickupTarget<0||!arena.Available(pickupTarget)||time>=destinationUntil) {
                float best=float.PositiveInfinity;pickupTarget=-1;
                for(int id=0;id<BloomHunt.PickupCount;id++)if(arena.Available(id)) {
                    var world=BloomHunt.Position(id);var candidate=new Vector2(world.x,world.z);
                    float cost=Vector2.Distance(candidate,p)/Mathf.Sqrt(BloomHunt.Value(id))+Range(0,1.2f);
                    foreach(var other in game.Runners)if(other!=runner&&other.Active) {
                        if(Vector3.Distance(world,other.transform.position)<Vector2.Distance(candidate,p))cost+=1.8f;
                        if(other.OpponentBrain?.pickupTarget==id)cost+=4.5f;
                    }
                    if(cost<best){best=cost;pickupTarget=id;destination=candidate;}
                }
                destinationUntil=time+Range(1.4f,2.8f);
            }
            if(pickupTarget<0){command.Move=Vector2.zero;return;}
            command.Move=Vector2.ClampMagnitude((destination-p)*1.2f,1);
            var forward=new Vector3(command.Move.x,0,command.Move.y).normalized;
            if(runner.Grounded&&time>=nextJump&&HazardAhead(runner.transform.position,forward,1.6f,out _)) {
                command.Jump=true;nextJump=time+Range(.8f,1.05f);
            }
        }
    }
}

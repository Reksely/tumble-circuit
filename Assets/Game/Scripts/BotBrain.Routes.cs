using UnityEngine;

namespace TumbleCircuit
{
    public sealed partial class BotBrain
    {
        int pickupTarget=-1;
        float raceLane,racePace=.95f;
        void ThinkRace(Vector2 p,float time)
        {
            float limit=game.Course.Index==5?3.5f:game.Course.SafeWidth*.70f;
            if(time>=destinationUntil) {
                float best=float.PositiveInfinity;
                for(int i=0;i<12;i++) {
                    float lane=Range(-limit,limit);
                    float cost=CrowdCost(new Vector2(lane,p.y+2.5f))+Mathf.Abs(lane-p.x)*.18f+Range(0,.7f);
                    if(cost<best){best=cost;raceLane=lane;}
                }
                destinationUntil=time+Range(2.4f,5.2f);racePace=Range(.90f,1);
            }
            destination=new Vector2(raceLane,p.y+6);
            Vector2 move=new Vector2(Mathf.Clamp((raceLane-p.x)*.55f,-.65f,.65f),1);
            foreach(var other in game.Runners)if(other!=runner&&other.Active) {
                var delta=runner.transform.position-other.transform.position;
                if(delta.z<0&&delta.z>-1.8f&&Mathf.Abs(delta.x)<1.2f)move.x+=(Mathf.Abs(delta.x)>.1f?Mathf.Sign(delta.x):runner.Id<other.Id?-1:1)*.35f;
            }
            if(Mathf.Abs(p.x)>limit)move.x=-Mathf.Sign(p.x)*.65f;
            command.Move=Vector2.ClampMagnitude(move,1)*racePace;
            var pos=runner.transform.position;var forward=new Vector3(command.Move.x,0,command.Move.y).normalized;
            bool gap=!Physics.Raycast(pos+Vector3.up*.7f+forward*2,Vector3.down,2,~0,QueryTriggerInteraction.Ignore);
            bool obstacle=Physics.SphereCast(pos+Vector3.up*.55f,.25f,forward,out var hit,1.8f,~0,QueryTriggerInteraction.Ignore)&&hit.collider.GetComponentInParent<CourseHazard>();
            if(runner.Grounded&&time>=nextJump&&(gap||obstacle)) {command.Jump=true;nextJump=time+Range(.72f,.90f);}
            // Keep a committed line over a gap; sudden sideways avoidance in the air
            // makes every trailing courier repeat the first courier's fall.
            if(!runner.Grounded)command.Move=Vector2.ClampMagnitude(new Vector2(Mathf.Clamp((raceLane-p.x)*.35f,-.35f,.35f),1),1)*racePace;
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
                    foreach(var other in game.Runners)if(other!=runner&&other.Active&&Vector3.Distance(world,other.transform.position)<Vector2.Distance(candidate,p))cost+=1.8f;
                    if(cost<best){best=cost;pickupTarget=id;destination=candidate;}
                }
                destinationUntil=time+Range(1.4f,2.8f);
            }
            if(pickupTarget<0){command.Move=Vector2.zero;return;}
            command.Move=Vector2.ClampMagnitude((destination-p)*1.2f,1);
            var forward=new Vector3(command.Move.x,0,command.Move.y).normalized;
            if(runner.Grounded&&time>=nextJump&&Physics.SphereCast(runner.transform.position+Vector3.up*.55f,.25f,forward,out var hit,1.6f,~0,QueryTriggerInteraction.Ignore)&&hit.collider.GetComponentInParent<CourseHazard>()) {
                command.Jump=true;nextJump=time+Range(.8f,1.05f);
            }
        }
    }
}

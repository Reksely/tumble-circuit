using UnityEngine;

namespace TumbleCircuit
{
    // Time-driven projectiles reproduce exactly from match elapsed time. Only the
    // authority applies hits; no pooled rigidbody state is sent over the network.
    public sealed class CourseProjectile:MonoBehaviour
    {
        public const float Period=5.8f,Warning=.9f,Flight=3.5f;
        MatchDirector game;Vector3 from,to;float offset,previousTime;Transform ball,cannon;
        public void Initialize(MatchDirector director,Vector3 origin,Vector3 destination,float phase)
        {
            game=director;from=origin;to=destination;offset=3+phase;
            if(!(game.NetworkRace&&game.NetworkRace.IsServer)) {
                var source=Resources.Load<GameObject>("SeedCannon")??Resources.Load<GameObject>("InflatableBumper");
                if(source){cannon=Instantiate(source,transform,false).transform;cannon.position=origin;cannon.rotation=Quaternion.LookRotation(destination-origin);}
                var ammo=Resources.Load<GameObject>("SeedBomb")??Resources.Load<GameObject>("BloomPickup");
                if(ammo){ball=Instantiate(ammo,transform,false).transform;ball.localScale=Vector3.one*.9f;foreach(var renderer in ball.GetComponentsInChildren<Renderer>())renderer.sharedMaterial=WorldArt.SoftMaterial(GameCatalog.Hex("ECF8FF"));}
            }
            Advance(0,false);
        }
        public bool PositionAt(float time,out Vector3 position)
        {
            float age=time-offset;if(age<0){position=from+Vector3.up;return false;}
            age%=Period;float t=(age-Warning)/Flight;
            position=Vector3.Lerp(from,to,Mathf.Clamp01(t))+Vector3.up*(1.05f+Mathf.Sin(Mathf.Clamp01(t)*Mathf.PI)*.15f);
            return t>=0&&t<=1;
        }
        public bool Threatens(Vector3 point,float lookAhead)
        {
            if(!PositionAt(game.Elapsed+lookAhead,out var predicted))return false;
            var delta=predicted-point;return new Vector2(delta.x,delta.z).sqrMagnitude<3.2f&&point.y<1.7f;
        }
        public void Advance(float time,bool authority)
        {
            bool visible=PositionAt(time,out var position);
            if(ball){ball.gameObject.SetActive(visible);ball.position=position;ball.rotation=Quaternion.Euler(time*160,0,time*45);}
            if(cannon) {
                float age=time-offset;bool loading=age>=0&&age%Period<Warning;
                cannon.localScale=Vector3.one*(loading?1+Mathf.Sin(age%Period/Warning*Mathf.PI)*.07f:1);
            }
            if(visible&&authority&&game.Phase==MatchPhase.Playing) {
                bool previousVisible=PositionAt(previousTime,out var previous);if(!previousVisible||time-previousTime>.1f)previous=position;
                var line=position-previous;
                foreach(var runner in game.Runners)if(runner.Active) {
                    var feet=runner.transform.position;
                    float along=line.sqrMagnitude>.0001f?Mathf.Clamp01(Vector3.Dot(feet+Vector3.up*.9f-previous,line)/line.sqrMagnitude):0;
                    var shot=previous+line*along;
                    var center=new Vector3(feet.x,Mathf.Clamp(shot.y,feet.y+.36f,feet.y+1.39f),feet.z);
                    if(Vector3.Distance(center,shot)<.86f)runner.Knock((to-from).normalized*12);
                }
            }
            previousTime=time;
        }
    }
}

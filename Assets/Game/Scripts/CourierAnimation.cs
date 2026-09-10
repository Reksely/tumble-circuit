using System;
using System.Linq;
using UnityEngine;

namespace TumbleCircuit
{
    public enum CourierPose { Idle, Run, Jump, Fall, Dive, Stunned, Celebrate, Out }

    // Presentation only. Authored mesh pivots remain intact; the motor owns all collision and movement.
    public sealed partial class CourierAnimation : MonoBehaviour
    {
        sealed class Joint {
            public Transform Part;public Quaternion Rest;public Vector3 Position,Right,Forward;
            public Joint(Transform part,Transform frame){Part=part;Rest=part.localRotation;Position=part.localPosition;Right=part.parent.InverseTransformDirection(frame.right);Forward=part.parent.InverseTransformDirection(frame.forward);}
            public void Pose(float swing,float spread){Part.localPosition=Position;Part.localRotation=Quaternion.AngleAxis(spread,Forward)*Quaternion.AngleAxis(swing,Right)*Rest;}
        }
        sealed class Lid { public Transform Pivot;public Vector3 Scale;public Renderer Glint; }
        Joint leftFoot,rightFoot,leftHand,rightHand;
        Lid[] lids;
        Vector3 restScale,restPosition,verticalAxis;
        Quaternion restRotation;
        RunnerMotor motor;
        float clock,impact,lastVertical,blendTilt,blendRoll;
        bool wasGrounded,initialized;
        public bool ManualPreview;
        public CourierPose CurrentPose {get;private set;}

        public void Initialize()
        {
            if(initialized)return;initialized=true;
            restScale=transform.localScale;restPosition=transform.localPosition;restRotation=transform.localRotation;
            verticalAxis=Quaternion.Inverse(restRotation)*Vector3.up;
            verticalAxis=new Vector3(Mathf.Abs(verticalAxis.x),Mathf.Abs(verticalAxis.y),Mathf.Abs(verticalAxis.z));
            var parts=GetComponentsInChildren<Transform>();var frame=transform.parent;
            Joint Find(string name){var part=parts.FirstOrDefault(t=>t.name==name);return part?new Joint(part,frame):null;}
            leftFoot=Find("LeftLeg");rightFoot=Find("RightLeg");leftHand=Find("LeftArm");rightHand=Find("RightArm");
            InitializeExpression(parts,frame);
            var glints=parts.Where(t=>t.name.StartsWith("Eye_Glint",StringComparison.Ordinal)).ToList();
            lids=parts.Where(t=>t.name=="Eye_Left"||t.name=="Eye_Right").Select(eye=>{
                var pivot=new GameObject("Blink pivot").transform;pivot.position=eye.position;pivot.rotation=frame.rotation;pivot.SetParent(eye.parent,true);
                var glint=glints.OrderBy(t=>(t.position-eye.position).sqrMagnitude).FirstOrDefault();
                eye.SetParent(pivot,true);if(glint){glint.SetParent(pivot,true);glints.Remove(glint);}
                return new Lid{Pivot=pivot,Scale=pivot.localScale,Glint=glint?glint.GetComponent<Renderer>():null};
            }).ToArray();
            motor=GetComponentInParent<RunnerMotor>();clock=(motor?motor.Id:1)*.731f;
            wasGrounded=motor&&motor.Grounded;
        }
        void LateUpdate()
        {
            if(ManualPreview)return;Initialize();float dt=Mathf.Min(Time.deltaTime,.05f);clock+=dt;
            bool reduced=MatchDirector.Instance?.Profile?.reducedMotion??false;
            float speed=motor?new Vector2(motor.Velocity.x,motor.Velocity.z).magnitude:0;
            var pose=CourierPose.Idle;
            if(motor) {
                bool landed=!wasGrounded&&motor.Grounded&&lastVertical<-3;
                if(landed)impact=Mathf.Clamp01(-lastVertical/15);
                UpdateFeedback(landed);
                wasGrounded=motor.Grounded;lastVertical=motor.Velocity.y;
                pose=motor.Qualified?CourierPose.Celebrate:motor.Eliminated?CourierPose.Out:motor.Stun>0?CourierPose.Stunned:
                    motor.IsDiving?CourierPose.Dive:!motor.Grounded&&MatchDirector.Instance.Phase==MatchPhase.Playing?(motor.Velocity.y>0?CourierPose.Jump:CourierPose.Fall):speed>.3f?CourierPose.Run:CourierPose.Idle;
            }
            impact=Mathf.MoveTowards(impact,0,dt*4);
            float cycle=3.6f+(motor?motor.Id%4:1)*.31f,blinkTime=clock%cycle;
            float blink=blinkTime<.18f?1-Mathf.Sin(blinkTime/.18f*Mathf.PI)*.96f:1;
            RenderPose(pose,speed,clock,blink,impact,reduced,dt);
        }
        // The authored run cycle is a whole second of Blender time at 24fps. Playback follows
        // ground speed so the feet keep pace with the course instead of running at a fixed rate,
        // with a floor so a slow walk still reads as walking rather than sliding.
        public const float RunTopCadence=1.45f;
        public static float RunCadence(float pace)=>Mathf.Clamp(pace*RunTopCadence,.4f,RunTopCadence);
        public void RenderPose(CourierPose pose,float speed,float time,float blink=1,float landing=0,bool reduced=false,float smoothing=1)
        {
            Initialize();CurrentPose=pose;
            float pace=Mathf.Clamp01(speed/8.6f);
            // One turn of the authored cycle. Everything that swings with the run reads its phase
            // from here, so the procedural swing underneath the clip cannot beat against it.
            float phase=time*RunCadence(pace),stride=Mathf.Sin(phase*Mathf.PI*2)*pace;
            float foot=pose==CourierPose.Run?stride*32:pose==CourierPose.Jump?-18:pose==CourierPose.Dive?30:0;
            float hand=pose==CourierPose.Run?-stride*20:0;
            float spread=pose==CourierPose.Jump||pose==CourierPose.Fall?34:pose==CourierPose.Celebrate?65:pose==CourierPose.Dive?20:8;
            leftFoot?.Pose(foot,0);rightFoot?.Pose(pose==CourierPose.Run?-foot:foot,0);
            leftHand?.Pose(hand,spread);rightHand?.Pose(-hand,-spread);
            if(pose==CourierPose.Idle&&!reduced&&time%9<1.25f)rightHand?.Pose(Mathf.Sin(time*20)*18,-58);
            // Running no longer squashes: the stride-driven squash widened the body on every step,
            // which read as the courier pumping wider as it ran. Landing impact still squashes.
            float squash=pose==CourierPose.Jump?1.055f:pose==CourierPose.Dive?.93f:pose==CourierPose.Run?1:1+Mathf.Sin(time*2)*.009f;
            squash-=Mathf.Clamp01(landing)*.07f;
            float tilt=pose==CourierPose.Dive?30:pose==CourierPose.Run?7*pace:pose==CourierPose.Stunned?-15:0;
            float roll=pose==CourierPose.Stunned?Mathf.Sin(time*24)*14:pose==CourierPose.Celebrate?Mathf.Sin(time*5)*5:pose==CourierPose.Out?5:0;
            float bob=pose==CourierPose.Celebrate?Mathf.Abs(Mathf.Sin(time*5))*.13f:pose==CourierPose.Idle?Mathf.Sin(time*2)*.012f:0;
            if(reduced){squash=1;tilt=0;roll=0;bob=0;}
            float blend=1-Mathf.Exp(-Mathf.Max(0,smoothing)*16);
            blendTilt=Mathf.Lerp(blendTilt,tilt,blend);blendRoll=Mathf.Lerp(blendRoll,roll,blend);
            float wide=Mathf.Min(1.035f,1/Mathf.Sqrt(squash));
            transform.localScale=Vector3.Scale(restScale,new Vector3(Mathf.Lerp(wide,squash,verticalAxis.x),Mathf.Lerp(wide,squash,verticalAxis.y),Mathf.Lerp(wide,squash,verticalAxis.z)));
            var turn=Quaternion.Euler(blendTilt,0,blendRoll);transform.localRotation=turn*restRotation;
            Vector3 center=Vector3.up*.85f;transform.localPosition=restPosition+center-turn*center+Vector3.up*bob;
            float openness=Mathf.Clamp(blink,.04f,1);if(pose==CourierPose.Stunned)openness=Mathf.Min(openness,.35f);else if(pose==CourierPose.Out)openness=Mathf.Min(openness,.7f);
            else if(pose==CourierPose.Celebrate)openness*=.86f;
            foreach(var lid in lids){lid.Pivot.localScale=Vector3.Scale(lid.Scale,new Vector3(1,openness,1));if(lid.Glint)lid.Glint.enabled=openness>.3f;}
            ApplyAuthoredEmote(pose,time,reduced,pace);
            // The authored cycle keys only the four limb pivots, so its body track is flat and
            // would lerp any earlier lift back out. The run's vertical bounce is therefore added
            // after the clip, restrained, and phase-locked to the two foot contacts per cycle.
            if(pose==CourierPose.Run&&!reduced)
                transform.localPosition+=Vector3.up*(Mathf.Abs(Mathf.Sin(phase*Mathf.PI*2))*.026f*pace);
            RenderExpression(pose,time,phase,pace,landing,reduced,smoothing);
        }
    }
}

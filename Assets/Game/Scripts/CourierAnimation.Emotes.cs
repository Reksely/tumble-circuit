using UnityEngine;

namespace TumbleCircuit
{
    public sealed partial class CourierAnimation
    {
        static CourierEmoteLibrary emoteLibrary;
        CourierEmote playingEmote;
        float emoteStarted,emoteCancelled,emoteInterrupted,emoteWeight;
        // Release: how long an interrupted performance takes to ease out. Settle: how long the
        // framing (turn to camera, bubble) outlasts a clip that ran to its end, so the finish
        // registers before the courier goes back to business. Grace: a pose flicker shorter
        // than this is forgiven rather than treated as an interruption.
        const float EmoteRelease=.16f,EmoteSettle=.35f,EmoteGrace=.05f,EmotePop=.28f,EmoteTurn=.3f;

        public CourierEmote PlayingEmote=>playingEmote;
        public float EmoteElapsed=>playingEmote==CourierEmote.None?0:Time.unscaledTime-emoteStarted;
        // 0..1 envelope of the chosen layer as last rendered. The HUD bubble follows it so the
        // bubble can never outlive the performance it announces.
        public float EmoteWeight=>playingEmote==CourierEmote.None?0:emoteWeight;

        public void PlayEmote(CourierEmote emote)
        {
            Initialize();playingEmote=emote;emoteStarted=Time.unscaledTime;emoteCancelled=emoteInterrupted=0;emoteWeight=1;
            // A ring of stars marks the first beat at course distance, where a raised arm alone
            // is easy to miss. WorldFeedback already honours reduced motion and batch mode.
            WorldFeedback.Show(FeedbackBurst.Qualify,transform.position,GameHud.EmoteTint(emote),1,motor&&motor.IsLocalHuman);
        }

        // A respawn or teleport starts a new performance context. Without this the
        // courier keeps playing an emote it began somewhere else on the course.
        public void ClearEmote(){playingEmote=CourierEmote.None;emoteCancelled=emoteInterrupted=0;emoteWeight=0;}

        public float EmoteDuration(CourierEmote emote)
        {
            if(!emoteLibrary)emoteLibrary=Resources.Load<CourierEmoteLibrary>("CourierEmotes");
            var clip=emoteLibrary?emoteLibrary.Find(emote):null;
            return clip!=null?clip.duration:0;
        }

        // Off-screen review needs a clip sampled at an exact phase. The runtime path stays
        // wall-clock driven, so a still capture cannot step through a performance with it.
        public bool PreviewEmoteAt(CourierEmote emote,float elapsed)
        {
            Initialize();
            if(!emoteLibrary)emoteLibrary=Resources.Load<CourierEmoteLibrary>("CourierEmotes");
            var clip=emoteLibrary?emoteLibrary.Find(emote):null;
            if(clip==null||elapsed<0||elapsed>=clip.duration)return false;
            Apply(clip,elapsed,1,emote==CourierEmote.Run);
            return true;
        }

        void ApplyAuthoredEmote(CourierPose pose,float time,bool reduced,float pace)
        {
            if(!emoteLibrary)emoteLibrary=Resources.Load<CourierEmoteLibrary>("CourierEmotes");
            if(!emoteLibrary)return;
            // Reduced motion drops the performance outright; keeping it queued would
            // make it reappear the moment the setting is turned back off.
            if(reduced){playingEmote=CourierEmote.None;emoteWeight=0;return;}
            // Locomotion and celebration are a continuous base layer. A chosen emote blends
            // over them, so an interrupted performance releases instead of snapping back.
            if(pose==CourierPose.Run) {
                var run=emoteLibrary.Find(CourierEmote.Run);
                // The cycle advances with ground speed rather than wall clock, so the stride
                // matches how fast the courier is actually travelling. Frame 25 of the authored
                // loop repeats frame 1, so wrapping the turn count lands back on the first pose.
                if(run!=null)Apply(run,Mathf.Repeat(time*RunCadence(pace),1f)*run.duration,pace,true);
            }
            else if(pose==CourierPose.Celebrate) {
                var cheer=emoteLibrary.Find(CourierEmote.Cheer);
                float loop=cheer!=null?time%(cheer.duration+1.1f):0;
                if(cheer!=null&&loop<=cheer.duration)Apply(cheer,loop,Blend(cheer,loop),false);
            }
            ApplyChosenEmote(pose);
        }

        void ApplyChosenEmote(CourierPose pose)
        {
            if(playingEmote==CourierEmote.None){emoteWeight=0;return;}
            var clip=emoteLibrary.Find(playingEmote);
            if(clip==null){playingEmote=CourierEmote.None;emoteWeight=0;return;}
            float now=Time.unscaledTime;
            // isGrounded can drop for a single frame on a seam or a moving platform, which used
            // to cancel the performance at once and made emotes look like they never played.
            // A brief flicker is forgiven; a hit, a dive or a fall still releases immediately,
            // and running off keeps releasing once the flicker outlasts the grace.
            bool immediate=pose==CourierPose.Stunned||pose==CourierPose.Dive||pose==CourierPose.Out;
            if(pose==CourierPose.Idle||pose==CourierPose.Celebrate)emoteInterrupted=0;
            else if(emoteInterrupted<=0)emoteInterrupted=now;
            if(emoteCancelled<=0&&emoteInterrupted>0) {
                if(immediate)emoteCancelled=now;
                else if(now-emoteInterrupted>=EmoteGrace)emoteCancelled=emoteInterrupted+EmoteGrace;
            }
            // A cancelled performance freezes on its interrupted frame and fades out;
            // the pose itself keeps running underneath.
            float elapsed=Mathf.Max(0,(emoteCancelled>0?emoteCancelled:now)-emoteStarted);
            float release=emoteCancelled>0?1-(now-emoteCancelled)/EmoteRelease:1;
            // The clip's last frame is the rest pose, so the framing is what carries the ending.
            float settle=elapsed<clip.duration?1:1-(elapsed-clip.duration)/EmoteSettle;
            if(release<=0||settle<=0){playingEmote=CourierEmote.None;emoteWeight=0;return;}
            // The clip plays at full weight. It starts and ends on the rest pose by construction,
            // so easing it in and out only shrank the performance; a chosen emote has to win
            // outright over whatever pose is running underneath it.
            if(elapsed<clip.duration)Apply(clip,elapsed,Mathf.Clamp01(release),false);
            emoteWeight=Mathf.Clamp01(Mathf.Min(release,settle));
            FrameEmote(elapsed,emoteWeight);
        }

        // Framing for readability: the chase camera normally shows the courier's back, so the
        // performer turns to face whoever is watching, and the body pops on the first beat so
        // the start is unmistakable at course distance. Both are re-derived from the freshly
        // rendered pose every frame, so nothing accumulates and nothing is left behind.
        void FrameEmote(float elapsed,float weight)
        {
            float pop=elapsed<EmotePop?Mathf.Sin(elapsed/EmotePop*Mathf.PI)*.12f*weight:0;
            if(pop>0) {
                float tall=1+pop,wide=1+pop*.4f;
                transform.localScale=Vector3.Scale(transform.localScale,new Vector3(Mathf.Lerp(wide,tall,verticalAxis.x),Mathf.Lerp(wide,tall,verticalAxis.y),Mathf.Lerp(wide,tall,verticalAxis.z)));
            }
            var camera=MatchDirector.Instance?MatchDirector.Instance.Camera:null;
            if(!motor||!camera||weight<=0)return;
            var toCamera=camera.transform.position-motor.transform.position;toCamera.y=0;
            if(toCamera.sqrMagnitude<.01f)return;
            float yaw=Vector3.SignedAngle(motor.transform.forward,toCamera,Vector3.up);
            float turn=Mathf.SmoothStep(0,1,Mathf.Min(elapsed/EmoteTurn,1))*weight;
            // Premultiplying spins the visual about the runner's own up axis, in place.
            transform.localRotation=Quaternion.AngleAxis(yaw*turn,Vector3.up)*transform.localRotation;
        }

        // Blend in at the start and out at the end, so no endpoint leaves an offset behind.
        static float Blend(CourierEmoteLibrary.Clip clip,float elapsed)=>
            Mathf.SmoothStep(0,1,Mathf.Min(elapsed/.12f,(clip.duration-elapsed)/.16f));

        void Apply(CourierEmoteLibrary.Clip clip,float elapsed,float weight,bool feet)
        {
            if(weight<=0)return;
            var body=clip.Sample(clip.body,elapsed);
            transform.localPosition=Vector3.Lerp(transform.localPosition,restPosition+body.position,weight);
            transform.localRotation=Quaternion.Slerp(transform.localRotation,body.rotation*restRotation,weight);
            transform.localScale=Vector3.Lerp(transform.localScale,Vector3.Scale(restScale,body.scale),weight);
            ApplyHand(leftHand,clip.Sample(clip.leftHand,elapsed),weight);
            ApplyHand(rightHand,clip.Sample(clip.rightHand,elapsed),weight);
            if(feet){ApplyHand(leftFoot,clip.Sample(clip.leftFoot,elapsed),weight);ApplyHand(rightFoot,clip.Sample(clip.rightFoot,elapsed),weight);}
        }
        void ApplyHand(Joint joint,CourierEmoteLibrary.Pose pose,float weight)
        {
            if(joint==null)return;
            var offset=new Vector3(pose.position.x/Mathf.Abs(restScale.x),pose.position.y/Mathf.Abs(restScale.y),pose.position.z/Mathf.Abs(restScale.z));
            joint.Part.localPosition=Vector3.Lerp(joint.Part.localPosition,joint.Position+offset,weight);
            joint.Part.localRotation=Quaternion.Slerp(joint.Part.localRotation,pose.rotation*joint.Rest,weight);
        }
    }
}

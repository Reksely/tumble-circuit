using UnityEngine;

namespace TumbleCircuit
{
    public sealed partial class CourierAnimation
    {
        static CourierEmoteLibrary emoteLibrary;
        CourierEmote playingEmote;
        float emoteStarted,emoteCancelled;
        const float EmoteRelease=.14f;

        public void PlayEmote(CourierEmote emote)
        {
            Initialize();playingEmote=emote;emoteStarted=Time.unscaledTime;emoteCancelled=0;
        }

        // A respawn or teleport starts a new performance context. Without this the
        // courier keeps playing an emote it began somewhere else on the course.
        public void ClearEmote(){playingEmote=CourierEmote.None;emoteCancelled=0;}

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
            Apply(clip,elapsed,Blend(clip,elapsed),emote==CourierEmote.Run);
            return true;
        }

        void ApplyAuthoredEmote(CourierPose pose,float time,bool reduced,float pace)
        {
            if(!emoteLibrary)emoteLibrary=Resources.Load<CourierEmoteLibrary>("CourierEmotes");
            if(!emoteLibrary)return;
            // Reduced motion drops the performance outright; keeping it queued would
            // make it reappear the moment the setting is turned back off.
            if(reduced){playingEmote=CourierEmote.None;return;}
            // Locomotion and celebration are a continuous base layer. A chosen emote blends
            // over them, so an interrupted performance releases instead of snapping back.
            if(pose==CourierPose.Run) {
                var run=emoteLibrary.Find(CourierEmote.Run);
                if(run!=null)Apply(run,(time*(.8f+pace*.35f))%run.duration,pace,true);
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
            if(playingEmote==CourierEmote.None)return;
            var clip=emoteLibrary.Find(playingEmote);
            if(clip==null){playingEmote=CourierEmote.None;return;}
            if(pose!=CourierPose.Idle&&pose!=CourierPose.Celebrate&&emoteCancelled<=0)emoteCancelled=Time.unscaledTime;
            // A cancelled performance freezes on its interrupted frame and fades out;
            // the pose itself keeps running underneath.
            float elapsed=(emoteCancelled>0?emoteCancelled:Time.unscaledTime)-emoteStarted;
            float release=emoteCancelled>0?1-(Time.unscaledTime-emoteCancelled)/EmoteRelease:1;
            if(elapsed>=clip.duration||release<=0){playingEmote=CourierEmote.None;return;}
            Apply(clip,elapsed,Blend(clip,elapsed)*Mathf.Clamp01(release),false);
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

using System;
using UnityEngine;

namespace TumbleCircuit
{
    public enum CourierEmote : byte { None=0, Hop=1, Wave=2, Cheer=3, Run=4, Twirl=5, Hug=6, Shy=7 }

    // Samples are imported from ArtSource/courier_emotes.blend, authored in Blender.
    public sealed class CourierEmoteLibrary : ScriptableObject
    {
        public static bool IsPlayerEmote(CourierEmote emote)=>
            emote==CourierEmote.Hop||emote==CourierEmote.Wave||emote==CourierEmote.Cheer||
            emote==CourierEmote.Twirl||emote==CourierEmote.Hug||emote==CourierEmote.Shy;
        [Serializable] public struct Pose
        {
            public Vector3 position, scale;
            public Quaternion rotation;
        }
        [Serializable] public sealed class Clip
        {
            public CourierEmote emote;
            public float duration;
            public Pose[] body, leftHand, rightHand, leftFoot, rightFoot;
            public Pose Sample(Pose[] track, float time)
            {
                float frame = Mathf.Clamp01(time / duration) * (track.Length - 1);
                int a = Mathf.FloorToInt(frame), b = Mathf.Min(a + 1, track.Length - 1);
                float t = frame - a;
                return new Pose { position = Vector3.Lerp(track[a].position, track[b].position, t),
                    scale = Vector3.Lerp(track[a].scale, track[b].scale, t),
                    rotation = Quaternion.Slerp(track[a].rotation, track[b].rotation, t) };
            }
        }
        public Clip[] clips;
        public Clip Find(CourierEmote emote)
        {
            if(clips != null) foreach(var clip in clips) if(clip.emote == emote) return clip;
            return null;
        }
    }
}

using System;
using UnityEngine;

namespace TumbleCircuit
{
    public enum SoundCue { Click, Jump, Dive, Hit, Checkpoint, Go, Finish, Win }
    public sealed class GameSound : MonoBehaviour
    {
        AudioSource source;
        readonly AudioClip[] clips = new AudioClip[8];
        public void Initialize(float volume)
        {
            source = gameObject.AddComponent<AudioSource>(); source.volume = volume * .45f;
            for (int k = 0; k < clips.Length; k++)
            {
                int samples = k == 7 ? 22050 : 7000;
                var data = new float[samples];
                for (int i = 0; i < samples; i++)
                {
                    float t = (float)i / 44100, a = (float)i / samples;
                    float freq = k == 3 ? 120 - a * 60 : 380 + k * 90 + (k == 1 ? a * 450 : 0);
                    if (k == 7) freq = new[] { 523f, 659f, 784f, 1046f }[Mathf.Min(3, (int)(a * 4))];
                    data[i] = (float)(Math.Sin(t * freq * Math.PI * 2) * Math.Sin(Math.PI * a) * (1 - a) * .35);
                }
                clips[k] = AudioClip.Create("Original " + (SoundCue)k, samples, 1, 44100, false); clips[k].SetData(data, 0);
            }
        }
        public void SetVolume(float value) { if (source) source.volume = value * .45f; }
        public void Play(SoundCue cue) { if (source && clips[(int)cue]) source.PlayOneShot(clips[(int)cue]); }
    }
}

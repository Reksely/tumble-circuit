using System;
using UnityEngine;

namespace TumbleCircuit
{
    public enum SoundCue { Click, Jump, Dive, Hit, Checkpoint, Go, Finish, Win }
    public sealed class GameSound : MonoBehaviour
    {
        AudioSource source, music;
        readonly float[] lastPlayed = new float[8];
        readonly AudioClip[] clips = new AudioClip[8];
        public void Initialize(float volume)
        {
            if (Application.isBatchMode) return;
            gameObject.AddComponent<DisplayAwake>();
            source = gameObject.AddComponent<AudioSource>(); source.playOnAwake = false;
            music = gameObject.AddComponent<AudioSource>(); music.playOnAwake = false;
            music.loop = true; music.clip = OriginalGardenMusic.Create();
            SetVolume(volume); music.Play();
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
        public void SetVolume(float value) {
            value = Mathf.Clamp01(value);
            if (source) source.volume = value * .24f;
            if (music) music.volume = value * .34f;
        }
        public void Play(SoundCue cue) {
            int index = (int)cue;
            if (cue == SoundCue.Click || !source || index < 0 || index >= clips.Length || !clips[index]) return;
            // Contact/jump bursts must not stack into a shrill wall of sound.
            if (Time.unscaledTime < lastPlayed[index]) return;
            lastPlayed[index] = Time.unscaledTime + (cue == SoundCue.Hit ? .28f : .1f);
            source.PlayOneShot(clips[index]);
        }
        void OnDestroy() {
            foreach(var clip in clips) if(clip) Destroy(clip);
            if(music && music.clip) Destroy(music.clip);
        }
    }
}

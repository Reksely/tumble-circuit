using System;
using System.Collections.Generic;
using UnityEngine;

namespace TumbleCircuit
{
    public enum SoundCue { Click, Jump, Dive, Hit, Checkpoint, Go, Finish, Win, Land, Qualified, Eliminated, Pickup, Countdown }

    public sealed class GameSound : MonoBehaviour
    {
        // Two music sources so a theme change is a crossfade rather than a cut, and the
        // same pair carries phrase variation: the next variation is prepared on the idle
        // source and faded in at a phrase boundary, so the loop never repeats verbatim.
        AudioSource source, musicA, musicB;
        bool usingA = true;
        float musicVolume = 1, effectVolume = 1, duckUntil, themeSwitchAt;
        MusicTheme theme = MusicTheme.Lobby;
        int variation;
        readonly Dictionary<MusicTheme, AudioClip[]> themes = new Dictionary<MusicTheme, AudioClip[]>();
        readonly float[] lastPlayed = new float[16];
        readonly AudioClip[] clips = new AudioClip[16];
        // A hard voice cap: bursts during a crowded round must not stack into a wall of
        // sound or spike the audio thread. Oldest voices simply do not start.
        const int MaxVoicesPerSecond = 12;
        readonly Queue<float> recentVoices = new Queue<float>();

        public void Initialize(float volume) => Initialize(volume, volume);
        public void Initialize(float music, float effects)
        {
            if (Application.isBatchMode) return;
            gameObject.AddComponent<DisplayAwake>();
            source = gameObject.AddComponent<AudioSource>(); source.playOnAwake = false;
            musicA = gameObject.AddComponent<AudioSource>(); musicA.playOnAwake = false; musicA.loop = true;
            musicB = gameObject.AddComponent<AudioSource>(); musicB.playOnAwake = false; musicB.loop = true;
            SetVolume(music, effects);
            BuildEffects();
            // Rendered up front: a theme change happens at a round boundary, and building a
            // clip there would be an audible hitch on the first race and first survival round.
            Theme(MusicTheme.Lobby, 0); Theme(MusicTheme.Race, 0); Theme(MusicTheme.Survival, 0);
            PlayTheme(MusicTheme.Lobby, true);
        }

        AudioClip Theme(MusicTheme wanted, int index)
        {
            if (!themes.TryGetValue(wanted, out var set)) themes[wanted] = set = new AudioClip[OriginalGardenMusic.Variations];
            // Rendered on first use rather than all at once, so startup does not stall.
            return set[index] ??= OriginalGardenMusic.Create(wanted, index);
        }

        public void PlayTheme(MusicTheme wanted, bool immediate = false)
        {
            if (musicA == null) return;
            if (wanted == theme && !immediate) return;
            theme = wanted; variation = 0;
            var next = usingA ? musicB : musicA;
            next.clip = Theme(theme, 0); next.volume = immediate ? musicVolume : 0; next.Play();
            if (immediate) { (usingA ? musicA : musicB).Stop(); }
            usingA = !usingA;
            themeSwitchAt = Time.unscaledTime + next.clip.length;
        }

        void Update()
        {
            if (musicA == null) return;
            var live = usingA ? musicA : musicB;
            var fading = usingA ? musicB : musicA;
            // Outcome cues duck the music instead of fighting it.
            float target = musicVolume * (Time.unscaledTime < duckUntil ? .28f : 1);
            live.volume = Mathf.MoveTowards(live.volume, target, Time.unscaledDeltaTime * 1.6f);
            fading.volume = Mathf.MoveTowards(fading.volume, 0, Time.unscaledDeltaTime * 1.6f);
            if (fading.volume <= .001f && fading.isPlaying) fading.Stop();
            // Phrase variation: at each loop boundary, crossfade to the next arrangement.
            if (Time.unscaledTime >= themeSwitchAt && live.clip) {
                variation = (variation + 1) % OriginalGardenMusic.Variations;
                var next = usingA ? musicB : musicA;
                next.clip = Theme(theme, variation); next.volume = 0; next.Play();
                usingA = !usingA;
                themeSwitchAt = Time.unscaledTime + next.clip.length;
            }
        }

        public void SetVolume(float value) => SetVolume(value, value);
        // Music and effects are controlled separately; a single legacy value drives both.
        public void SetVolume(float music, float effects)
        {
            musicVolume = Mathf.Clamp01(music) * .34f;
            effectVolume = Mathf.Clamp01(effects) * .26f;
            if (source) source.volume = effectVolume;
            if (musicA && musicA.isPlaying && usingA) musicA.volume = musicVolume;
            if (musicB && musicB.isPlaying && !usingA) musicB.volume = musicVolume;
        }

        public void Play(SoundCue cue)
        {
            int index = (int)cue;
            // The menu click was deliberate noise pollution; it stays silent.
            if (cue == SoundCue.Click || !source || index < 0 || index >= clips.Length || !clips[index]) return;
            if (Time.unscaledTime < lastPlayed[index]) return;
            while (recentVoices.Count > 0 && recentVoices.Peek() < Time.unscaledTime - 1) recentVoices.Dequeue();
            if (recentVoices.Count >= MaxVoicesPerSecond) return;
            recentVoices.Enqueue(Time.unscaledTime);
            lastPlayed[index] = Time.unscaledTime + Spacing(cue);
            if (cue == SoundCue.Qualified || cue == SoundCue.Eliminated || cue == SoundCue.Win)
                duckUntil = Time.unscaledTime + 2.2f;
            source.PlayOneShot(clips[index], Gain(cue));
        }

        static float Spacing(SoundCue cue) => cue switch {
            SoundCue.Hit => .28f, SoundCue.Land => .16f, SoundCue.Pickup => .07f,
            SoundCue.Qualified or SoundCue.Eliminated or SoundCue.Win => 1.5f, _ => .1f };
        static float Gain(SoundCue cue) => cue switch {
            SoundCue.Land => .5f, SoundCue.Pickup => .7f, SoundCue.Countdown => .6f,
            SoundCue.Qualified or SoundCue.Eliminated or SoundCue.Win => 1.15f, _ => 1 };

        // Every effect is synthesised here, so there is nothing to licence and no file to
        // stream. Built once at startup; nothing allocates while a round is running.
        void BuildEffects()
        {
            for (int k = 0; k < clips.Length; k++) {
                var cue = (SoundCue)k;
                int samples = cue switch { SoundCue.Win => 26000, SoundCue.Qualified => 16000,
                    SoundCue.Eliminated => 14000, SoundCue.Land => 3200, SoundCue.Pickup => 3000, _ => 7000 };
                if (k >= 13) samples = 3000;
                var data = new float[samples];
                for (int i = 0; i < samples; i++) {
                    float t = (float)i / 44100, a = (float)i / samples;
                    float freq = Frequency(cue, k, a);
                    float shape = cue == SoundCue.Land ? Mathf.Exp(-9 * a) : Mathf.Sin(Mathf.PI * a) * (1 - a);
                    data[i] = (float)(Math.Sin(t * freq * Math.PI * 2) * shape * .35);
                }
                clips[k] = AudioClip.Create("Original " + cue, samples, 1, 44100, false);
                clips[k].SetData(data, 0);
            }
        }

        static float Frequency(SoundCue cue, int k, float a) => cue switch {
            // A rising major arpeggio reads as success; a falling minor one reads as out.
            SoundCue.Win => new[] { 523f, 659f, 784f, 1046f }[Mathf.Min(3, (int)(a * 4))],
            SoundCue.Qualified => new[] { 587f, 740f, 880f }[Mathf.Min(2, (int)(a * 3))],
            SoundCue.Eliminated => new[] { 440f, 370f, 294f }[Mathf.Min(2, (int)(a * 3))],
            SoundCue.Land => 150 - a * 60,
            SoundCue.Pickup => 880 + a * 320,
            SoundCue.Countdown => 660,
            SoundCue.Hit => 120 - a * 60,
            _ => 380 + k * 90 + (cue == SoundCue.Jump ? a * 450 : 0),
        };

        void OnDestroy()
        {
            foreach (var clip in clips) if (clip) Destroy(clip);
            foreach (var set in themes.Values) foreach (var clip in set) if (clip) Destroy(clip);
        }
    }
}

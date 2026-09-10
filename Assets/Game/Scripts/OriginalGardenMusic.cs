using System;
using UnityEngine;

namespace TumbleCircuit
{
    public enum MusicTheme { Lobby, Race, Survival }

    // Original compositions and synthesis for Tumble Circuit. No recordings, third-party
    // melodies, samples or external assets are used, so nothing here needs a licence.
    //
    // Each theme is an eight-bar arrangement rendered to its own clip. A theme is rendered
    // several times with a different phrase variation so the loop does not repeat verbatim;
    // GameSound crossfades between those variations at phrase boundaries.
    public static class OriginalGardenMusic
    {
        const int Rate = 22050;
        public const int Variations = 3;

        static double TempoFor(MusicTheme theme) => theme == MusicTheme.Race ? 60.0 / 112 : theme == MusicTheme.Survival ? 60.0 / 98 : 60.0 / 86;

        static int[][] ChordsFor(MusicTheme theme) => theme switch {
            // Lobby: warm and unhurried, the original garden progression.
            MusicTheme.Lobby => new[]{ new[]{48,55,60,64}, new[]{45,52,60,64}, new[]{53,60,65,69}, new[]{55,62,67,71},
                                       new[]{48,55,64,67}, new[]{45,52,60,67}, new[]{53,60,64,69}, new[]{55,62,65,69} },
            // Race: brighter, more forward motion, a lifted fourth in the middle.
            MusicTheme.Race => new[]{ new[]{50,57,62,66}, new[]{50,57,62,69}, new[]{55,62,67,71}, new[]{57,64,69,73},
                                      new[]{52,59,64,68}, new[]{50,57,62,66}, new[]{55,62,66,71}, new[]{57,64,67,71} },
            // Survival: darker, minor colouring, sparser motion as the floor shrinks.
            _ => new[]{ new[]{45,52,57,60}, new[]{43,50,55,60}, new[]{48,55,60,63}, new[]{41,48,55,60},
                        new[]{45,52,57,64}, new[]{43,50,58,62}, new[]{48,55,60,64}, new[]{40,47,55,59} },
        };

        static int[] MelodyFor(MusicTheme theme, int variation)
        {
            int[] baseLine = theme switch {
                MusicTheme.Lobby => new[]{72,76,79,76, 74,72,69,72, 77,76,72,69, 71,74,79,74,
                                          76,79,81,79, 76,72,74,76, 77,76,72,74, 71,67,69,71},
                MusicTheme.Race  => new[]{74,78,81,78, 81,83,81,78, 74,78,81,83, 85,83,81,78,
                                          76,79,83,79, 81,78,74,76, 78,81,83,86, 83,81,78,74},
                _                => new[]{69,72,76,72, 67,69,72,69, 64,67,72,67, 69,72,74,72,
                                          69,76,74,72, 67,72,69,67, 64,69,72,74, 72,69,67,64},
            };
            if (variation == 0) return baseLine;
            var phrase = (int[])baseLine.Clone();
            // Variation 1 lifts the second half an octave-friendly step and rests two beats;
            // variation 2 reverses the closing phrase. Both keep the harmony underneath.
            for (int i = 0; i < phrase.Length; i++) {
                if (variation == 1 && i >= 16) phrase[i] = i % 8 == 3 ? 0 : phrase[i] + 3;
                if (variation == 2 && i >= 24) phrase[i] = baseLine[31 - (i - 24)];
            }
            return phrase;
        }

        public static AudioClip Create(MusicTheme theme = MusicTheme.Lobby, int variation = 0)
        {
            double beat = TempoFor(theme);
            var data = new float[(int)(Rate * beat * 32)];
            var chords = ChordsFor(theme);
            var melody = MelodyFor(theme, Mathf.Clamp(variation, 0, Variations - 1));
            bool driving = theme != MusicTheme.Lobby;
            for (int bar = 0; bar < 8; bar++) {
                foreach (int note in chords[bar]) Add(data, note, bar * 4, 3.8, .032, false, beat);
                Add(data, chords[bar][0] - 12, bar * 4, 1.8, .072, false, beat);
                Add(data, chords[bar][0] - 12, bar * 4 + 2, 1.8, .052, false, beat);
                for (int b = 0; b < 4; b++) {
                    int note = melody[bar * 4 + b];
                    if (note <= 0) continue;
                    Add(data, note, bar * 4 + b, driving ? .6 : .85, .105, true, beat);
                    // The faster themes carry an offbeat echo so the pulse is felt, not beeped.
                    if (driving && b % 2 == 1) Add(data, note - 12, bar * 4 + b + .5, .28, .045, true, beat);
                }
            }
            var clip = AudioClip.Create($"Tumble Circuit original - {theme} {variation}", data.Length, 1, Rate, false);
            clip.SetData(data, 0); return clip;
        }

        static void Add(float[] data, int midi, double startBeat, double lengthBeats, double gain, bool pluck, double beat)
        {
            int start = (int)(startBeat * beat * Rate), count = (int)(lengthBeats * beat * Rate);
            if (start < 0 || count <= 0) return;
            double frequency = 440 * Math.Pow(2, (midi - 69) / 12.0);
            for (int i = 0; i < count && start + i < data.Length; i++) {
                double t = (double)i / Rate, progress = (double)i / count;
                double envelope = pluck ? Math.Min(1, t / .012) * Math.Exp(-4 * progress) * (1 - progress)
                    : Math.Sin(Math.PI * progress) * Math.Sin(Math.PI * progress);
                double wave = Math.Sin(t * frequency * Math.PI * 2) + .16 * Math.Sin(t * frequency * Math.PI * 4);
                data[start + i] += (float)(gain * envelope * wave);
            }
        }
    }
}

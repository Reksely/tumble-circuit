using System;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

namespace TumbleCircuit
{
    // Separates the four things that all get called "lag" so a report says which one it
    // actually was. Off unless TC_PERF=1, and it allocates only its own reusable buffer,
    // so leaving the component in costs nothing in an ordinary session.
    //
    //   frame   - wall time between frames, plus the worst frame in the window
    //   main    - scripting time on the main thread inside those frames
    //   gc      - managed bytes allocated per frame, the usual cause of periodic hitches
    //   net     - how far behind the authority the replica is presenting
    public sealed class PerformanceProbe : MonoBehaviour
    {
        public static bool Enabled => Environment.GetEnvironmentVariable("TC_PERF") == "1";
        const float WindowSeconds = 5;
        readonly StringBuilder line = new StringBuilder(160);
        int frames; float windowStart, worstFrame, mainAccum; long allocatedAtStart;
        MatchDirector match;

        void Start()
        {
            if (!Enabled) { enabled = false; return; }
            match = GetComponent<MatchDirector>();
            windowStart = Time.realtimeSinceStartup;
            allocatedAtStart = GC.GetTotalMemory(false);
        }

        void Update()
        {
            float frame = Time.unscaledDeltaTime;
            frames++; worstFrame = Mathf.Max(worstFrame, frame);
            // Time.deltaTime covers the whole frame; the scripting share is what we control.
            mainAccum += Time.deltaTime;
            float elapsed = Time.realtimeSinceStartup - windowStart;
            if (elapsed < WindowSeconds) return;

            long allocated = GC.GetTotalMemory(false);
            float perFrameBytes = frames > 0 ? Mathf.Max(0, allocated - allocatedAtStart) / (float)frames : 0;
            float netLag = match ? match.PresentationLagMs : 0;

            line.Clear();
            line.Append("TC_PERF frames=").Append(frames)
                .Append(" avg_ms=").Append((elapsed / Mathf.Max(1, frames) * 1000).ToString("F2"))
                .Append(" worst_ms=").Append((worstFrame * 1000).ToString("F2"))
                .Append(" main_ms=").Append((mainAccum / Mathf.Max(1, frames) * 1000).ToString("F2"))
                .Append(" gc_bytes_per_frame=").Append(perFrameBytes.ToString("F0"))
                .Append(" mono_mb=").Append((Profiler.GetMonoUsedSizeLong() / 1048576f).ToString("F1"))
                .Append(" net_lag_ms=").Append(netLag.ToString("F1"))
                .Append(" runners=").Append(match ? match.Runners.Count : 0);
            Debug.Log(line.ToString());

            frames = 0; worstFrame = 0; mainAccum = 0;
            windowStart = Time.realtimeSinceStartup; allocatedAtStart = GC.GetTotalMemory(false);
        }
    }
}

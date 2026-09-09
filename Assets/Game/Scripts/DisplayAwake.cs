using UnityEngine;

namespace TumbleCircuit
{
    // Restore the owner's normal timeout when the game leaves the foreground.
    public sealed class DisplayAwake : MonoBehaviour
    {
        int previous;
        bool paused, focused = true;
        void OnEnable() { previous = Screen.sleepTimeout; Apply(); }
        void Apply() {
            if(Application.isMobilePlatform)
                Screen.sleepTimeout = !paused && focused ? SleepTimeout.NeverSleep : previous;
        }
        void OnApplicationPause(bool value) { paused = value; Apply(); }
        void OnApplicationFocus(bool value) { focused = value; Apply(); }
        void OnDisable() { if(Application.isMobilePlatform) Screen.sleepTimeout = previous; }
    }
}

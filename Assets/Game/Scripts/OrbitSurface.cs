using UnityEngine;
using UnityEngine.EventSystems;

namespace TumbleCircuit
{
    // A raycast target that turns drags into orbit input. Placed beneath every control,
    // so uGUI itself decides ownership: a gesture that starts on the stick, a button or
    // any other widget is delivered to that widget and never reaches this surface. A
    // second finger therefore drives the camera while the first keeps steering.
    public sealed class OrbitSurface : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IScrollHandler
    {
        public CameraOrbit Orbit;
        public void OnPointerDown(PointerEventData e) { Orbit?.Claim(e.pointerId); }
        public void OnDrag(PointerEventData e) { Orbit?.Drag(e.pointerId, e.delta); }
        public void OnPointerUp(PointerEventData e) { Orbit?.Release(e.pointerId); }
        public void OnScroll(PointerEventData e) { Orbit?.Zoom(e.scrollDelta.y); }
        // A finger that is still down when the surface goes away, the app is paused or a
        // modal takes over never delivers its release, so ownership is dropped here.
        void OnDisable() { Orbit?.ReleaseAll(); }
        void OnApplicationPause(bool paused) { if (paused) Orbit?.ReleaseAll(); }
        void OnApplicationFocus(bool focused) { if (!focused) Orbit?.ReleaseAll(); }
    }
}

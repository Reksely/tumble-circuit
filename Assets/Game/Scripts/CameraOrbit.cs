using UnityEngine;

namespace TumbleCircuit
{
    // Free look for gameplay and for the 3D character previews. Kept as a plain class
    // with no Unity messages so the arbitration and reset rules can be tested directly.
    //
    // Yaw is unbounded and wraps; pitch and distance are clamped. Nothing here recentres
    // on its own: once a player has looked somewhere, the view stays there until they
    // recentre or the context changes, which is what "no forced snap-back" means.
    public sealed class CameraOrbit
    {
        public const float MinPitch=-18f, MaxPitch=64f, DragDegreesPerPixel=.22f;
        readonly float restYaw, restPitch, minDistance, maxDistance, restDistance;
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public float Distance { get; private set; }
        // A pointer id of int.MinValue means "nobody owns the gesture".
        public int Pointer { get; private set; } = int.MinValue;
        public bool Dragging => Pointer != int.MinValue;
        public CameraOrbit(float yaw=0,float pitch=24,float distance=1,float near=1,float far=1)
        {
            restYaw=yaw;restPitch=pitch;restDistance=distance;
            minDistance=Mathf.Min(near,far);maxDistance=Mathf.Max(near,far);
            Yaw=yaw;Pitch=pitch;Distance=Mathf.Clamp(distance,minDistance,maxDistance);
        }
        public bool Adjusted => !Mathf.Approximately(Yaw,restYaw)||!Mathf.Approximately(Pitch,restPitch)||!Mathf.Approximately(Distance,restDistance);
        // The authored rest heading. A turntable preview rotates the subject rather than
        // orbiting a camera around it, so it mirrors the drag about this value instead of
        // applying Yaw directly; see MatchDirector.ApplyShowcase.
        public float RestYaw => restYaw;
        public float Mirrored => Mathf.Repeat(2*restYaw-Yaw,360);
        // Only the first pointer to arrive owns the orbit. A second finger (the stick,
        // a button, a second drag) is ignored rather than fighting the first for the view.
        public bool Claim(int pointer)
        {
            if(Dragging)return false;
            Pointer=pointer;return true;
        }
        public void Drag(int pointer,Vector2 delta)
        {
            if(pointer!=Pointer)return;
            Yaw=Mathf.Repeat(Yaw+delta.x*DragDegreesPerPixel,360);
            Pitch=Mathf.Clamp(Pitch-delta.y*DragDegreesPerPixel,MinPitch,MaxPitch);
        }
        public void Release(int pointer){ if(pointer==Pointer)Pointer=int.MinValue; }
        public void Zoom(float steps)
        {
            if(Mathf.Approximately(minDistance,maxDistance))return;
            Distance=Mathf.Clamp(Distance-steps*(maxDistance-minDistance)*.12f,minDistance,maxDistance);
        }
        public void Look(Vector2 stick,float deltaTime)
        {
            if(stick.sqrMagnitude<.04f)return;
            Yaw=Mathf.Repeat(Yaw+stick.x*150*deltaTime,360);
            Pitch=Mathf.Clamp(Pitch-stick.y*110*deltaTime,MinPitch,MaxPitch);
        }
        public void Recenter(){ Yaw=restYaw;Pitch=restPitch;Distance=Mathf.Clamp(restDistance,minDistance,maxDistance); }
        // Pause, backgrounding, a modal or a scene change all invalidate an in-flight
        // gesture: the finger that started it will never send its release.
        public void ReleaseAll(){ Pointer=int.MinValue; }
        public void Reset(){ ReleaseAll();Recenter(); }
        public Quaternion Rotation => Quaternion.Euler(Pitch,Yaw,0);
        public Vector3 Offset(Vector3 restOffset)
        {
            float radius=restOffset.magnitude*Distance;
            return Rotation*Vector3.back*radius+Vector3.up*Mathf.Max(0,restOffset.y*.12f);
        }
    }
}

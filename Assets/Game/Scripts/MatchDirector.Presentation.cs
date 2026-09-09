using UnityEngine;

namespace TumbleCircuit
{
    public sealed partial class MatchDirector
    {
        public const float RoundIntroLength=7f, CoursePreviewStart=5.75f, ReadyCountdown=3.5f;
        public bool ShowingCoursePreview=>Phase==MatchPhase.Countdown&&Countdown>ReadyCountdown;
        bool UpdateCoursePreview()
        {
            if(!ShowingCoursePreview || Course==null || (NetworkRace&&NetworkRace.IsServer))return false;
            float progress=Mathf.Clamp01((CoursePreviewStart-Countdown)/(CoursePreviewStart-ReadyCountdown));
            float t=Mathf.SmoothStep(0,1,progress);
            Vector3 position,focus;
            if(Course.Kind==CourseKind.Race) {
                float z=Mathf.Lerp(-6,Course.FinishZ-18,Profile.reducedMotion?.45f:t);
                position=new Vector3(-Course.SafeWidth*.65f,13,z);
                focus=new Vector3(0,1,z+20);
            } else {
                var center=Course.Petal?Vector3.up*((PetalPlunge.Layers-1)*PetalPlunge.LayerGap):
                    IsBattle?BloomBattle.Origin(TeamOf(CameraTarget.Id)):Vector3.zero;
                float angle=Mathf.Lerp(-.3f,.3f,Profile.reducedMotion?.5f:t);
                position=center+new Vector3(Mathf.Sin(angle)*24,18,-Mathf.Cos(angle)*24);
                focus=center;
            }
            Camera.transform.SetPositionAndRotation(position,Quaternion.LookRotation(focus-position));
            // Cut cleanly to the start row for 3–2–1, without sweeping backwards through the course.
            cameraSnap=1;return true;
        }
    }
}

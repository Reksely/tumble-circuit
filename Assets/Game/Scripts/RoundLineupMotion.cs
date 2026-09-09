using UnityEngine;

namespace TumbleCircuit
{
    public sealed class RoundLineupMotion : MonoBehaviour
    {
        public bool Qualified,Reduced;
        public float Delay;
        RectTransform rect;
        CanvasGroup fade;
        Vector2 origin;
        float started;
        void Start(){rect=(RectTransform)transform;origin=rect.anchoredPosition;started=Time.unscaledTime;fade=gameObject.AddComponent<CanvasGroup>();}
        void Update()
        {
            if(!rect||Reduced)return;
            float time=Time.unscaledTime-started-Delay;
            if(Qualified) {
                float hop=time>1?Mathf.Sin(Mathf.Clamp01((time-1)/.7f)*Mathf.PI)*16:0;
                rect.anchoredPosition=origin+Vector2.up*hop;
            } else {
                float t=Mathf.SmoothStep(0,1,Mathf.Clamp01((time-1.25f)/.7f));
                rect.anchoredPosition=origin+Vector2.down*t*65;fade.alpha=1-t;
            }
        }
    }
}

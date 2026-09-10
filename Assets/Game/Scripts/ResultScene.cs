using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TumbleCircuit
{
    // Presentation only: animates the dressing of one result page. Every element handed in
    // stays a non-target for raycasts, so the next-action button underneath always gets the tap.
    public sealed class ResultScene : MonoBehaviour
    {
        public bool Celebration,Reduced;
        sealed class Piece { public RectTransform Rect;public Vector2 Origin;public float Turn,Speed,Phase; }
        readonly List<Piece> pieces=new List<Piece>();
        readonly List<Graphic> glows=new List<Graphic>();
        readonly List<Color> glowColors=new List<Color>();
        RectTransform pop;Vector2 popOrigin;
        float started;
        void Awake(){started=Time.unscaledTime;}
        // Confetti rains and spins across the page; petals drift down slowly. Each piece loops
        // over the full height so the shower never runs out while the page is up.
        public void Confetti(RectTransform piece)
        {
            var graphic=piece.GetComponent<Graphic>();if(graphic)graphic.raycastTarget=false;
            int i=pieces.Count;
            pieces.Add(new Piece{Rect=piece,Origin=piece.anchoredPosition,Turn=piece.localEulerAngles.z,
                Speed=Celebration?58+(i*29)%40:17+(i*11)%14,Phase=i*1.37f});
        }
        public void Glow(Graphic glow){glow.raycastTarget=false;glows.Add(glow);glowColors.Add(glow.color);}
        public void Pop(RectTransform rect){pop=rect;popOrigin=rect.anchoredPosition;if(!Reduced)Scale(0);}
        void Update()
        {
            if(Reduced)return;float time=Time.unscaledTime-started;
            foreach(var p in pieces) {
                if(!p.Rect)continue;
                float fall=Mathf.Repeat(-p.Origin.y+time*p.Speed,1000)-50;
                float sway=Mathf.Sin(time*(Celebration?1.6f:.9f)+p.Phase)*(Celebration?18:34);
                p.Rect.anchoredPosition=new Vector2(p.Origin.x+sway,-fall);
                p.Rect.localRotation=Quaternion.Euler(0,0,p.Turn+time*(Celebration?90+p.Speed:22)*(p.Phase%2<1?1:-1));
            }
            for(int i=0;i<glows.Count;i++) {
                if(!glows[i])continue;
                var color=glowColors[i];color.a*=.72f+.28f*Mathf.Sin(time*2.4f+i*.9f);glows[i].color=color;
            }
            if(pop)Scale(time);
        }
        // Scales the portrait about its own centre, so a top-left pivot never nudges it off frame.
        void Scale(float time)
        {
            float t=Mathf.Clamp01(time/.45f),s=Mathf.Lerp(.93f,1,1-Mathf.Pow(1-t,3));
            pop.localScale=Vector3.one*s;
            var size=pop.sizeDelta;pop.anchoredPosition=popOrigin+new Vector2(size.x*(1-s)*.5f,-size.y*(1-s)*.5f);
            if(t>=1)pop=null;
        }
    }
}

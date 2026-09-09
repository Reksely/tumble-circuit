using UnityEngine;
using UnityEngine.UI;

namespace TumbleCircuit
{
    // Small vector controls stay crisp at phone and desktop resolutions.
    public sealed class HudSymbol : MaskableGraphic
    {
        public enum Shape { Jump, Dash, Pause, Next, Marker, Ring, Smile }
        public Shape Icon;
        float amount = 1;
        public float Amount { get => amount; set { value = Mathf.Clamp01(value); if (Mathf.Approximately(amount, value)) return; amount = value; SetVerticesDirty(); } }
        void Triangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c)
        {
            int start = vh.currentVertCount;
            var rect = GetPixelAdjustedRect();
            foreach (var p in new[] { a, b, c })
                vh.AddVert(new Vector3(rect.xMin + p.x * rect.width, rect.yMin + p.y * rect.height), color, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
        }
        void Quad(VertexHelper vh, float x, float y, float w, float h)
        {
            Triangle(vh, new Vector2(x,y),new Vector2(x+w,y),new Vector2(x+w,y+h));
            Triangle(vh, new Vector2(x,y),new Vector2(x+w,y+h),new Vector2(x,y+h));
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            switch (Icon)
            {
                case Shape.Smile:
                    Quad(vh,.26f,.57f,.11f,.18f); Quad(vh,.63f,.57f,.11f,.18f);
                    for(int i=0;i<16;i++) {
                        float a=(205+i*130f/16)*Mathf.Deg2Rad, b=(205+(i+1)*130f/16)*Mathf.Deg2Rad;
                        var center=new Vector2(.5f,.48f);var u=new Vector2(Mathf.Cos(a),Mathf.Sin(a));var v=new Vector2(Mathf.Cos(b),Mathf.Sin(b));
                        Triangle(vh,center+u*.31f,center+v*.31f,center+v*.23f);
                        Triangle(vh,center+u*.31f,center+v*.23f,center+u*.23f);
                    }
                    break;
                case Shape.Jump:
                    Quad(vh,.40f,.18f,.20f,.40f);
                    Triangle(vh,new Vector2(.13f,.52f),new Vector2(.87f,.52f),new Vector2(.5f,.88f));
                    break;
                case Shape.Dash:
                    Triangle(vh,new Vector2(.58f,.92f),new Vector2(.18f,.40f),new Vector2(.61f,.40f));
                    Triangle(vh,new Vector2(.39f,.60f),new Vector2(.82f,.60f),new Vector2(.42f,.08f));
                    break;
                case Shape.Pause:
                    Quad(vh,.24f,.20f,.18f,.60f); Quad(vh,.58f,.20f,.18f,.60f);
                    break;
                case Shape.Next:
                    Triangle(vh,new Vector2(.27f,.12f),new Vector2(.73f,.50f),new Vector2(.27f,.88f));
                    break;
                case Shape.Marker:
                    Triangle(vh,new Vector2(.08f,.78f),new Vector2(.92f,.78f),new Vector2(.5f,.08f));
                    break;
                case Shape.Ring:
                    int segments = Mathf.CeilToInt(64 * amount);
                    for (int i=0; i<segments; i++)
                    {
                        float a = (90-360*Mathf.Min(i/64f,amount))*Mathf.Deg2Rad;
                        float b = (90-360*Mathf.Min((i+1)/64f,amount))*Mathf.Deg2Rad;
                        var center = Vector2.one*.5f;
                        var u = new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                        var v = new Vector2(Mathf.Cos(b),Mathf.Sin(b));
                        Triangle(vh,center+u*.49f,center+v*.49f,center+v*.435f);
                        Triangle(vh,center+u*.49f,center+v*.435f,center+u*.435f);
                    }
                    break;
            }
        }
    }
}

using UnityEngine;
using UnityEngine.UI;
namespace TumbleCircuit
{
    // Geometry-based corners avoid a texture atlas and scale cleanly with safe-area UI.
    public sealed class RoundedPanel:Image
    {
        public float Radius=12;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=GetPixelAdjustedRect();float radius=Mathf.Min(Radius,Mathf.Min(r.width,r.height)*.5f);
            var v=UIVertex.simpleVert;v.color=color;v.position=r.center;vh.AddVert(v);
            int count=0;
            for(int corner=0;corner<4;corner++) {
                Vector2 center=new Vector2(corner<2?r.xMax-radius:r.xMin+radius,corner==0||corner==3?r.yMax-radius:r.yMin+radius);
                for(int step=0;step<=6;step++) {
                    float a=(90-corner*90-step*15)*Mathf.Deg2Rad;
                    v.position=center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;vh.AddVert(v);count++;
                }
            }
            for(int i=1;i<=count;i++)vh.AddTriangle(0,i,i==count?1:i+1);
        }
    }
}

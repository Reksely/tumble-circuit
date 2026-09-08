using UnityEngine;
using UnityEngine.UI;

namespace TumbleCircuit
{
    public sealed class LobbyPanel : Image
    {
        public Color Top=Color.white, Bottom=Color.white, Border=new Color(.08f,.17f,.32f);
        public float Radius=18, BorderWidth=3;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var rect=GetPixelAdjustedRect();
            Add(vh,rect,Radius,Border,Border);
            var inside=new Rect(rect.x+BorderWidth,rect.y+BorderWidth,rect.width-2*BorderWidth,rect.height-2*BorderWidth);
            Add(vh,inside,Mathf.Max(0,Radius-BorderWidth),Bottom,Top);
        }
        void Add(VertexHelper vh,Rect rect,float radius,Color bottom,Color top)
        {
            if(rect.width<=0||rect.height<=0)return;
            radius=Mathf.Min(radius,Mathf.Min(rect.width,rect.height)*.5f);
            int first=vh.currentVertCount;
            void Vertex(Vector2 p) { var v=UIVertex.simpleVert;v.position=p;v.color=Color.Lerp(bottom,top,Mathf.InverseLerp(rect.yMin,rect.yMax,p.y))*color;vh.AddVert(v); }
            Vertex(rect.center);
            for(int corner=0;corner<4;corner++)
            {
                var center=new Vector2(corner<2?rect.xMax-radius:rect.xMin+radius,corner==0||corner==3?rect.yMax-radius:rect.yMin+radius);
                for(int step=0;step<=8;step++)
                {
                    float angle=(90-corner*90-step*11.25f)*Mathf.Deg2Rad;
                    Vertex(center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius);
                }
            }
            for(int i=1;i<=36;i++)vh.AddTriangle(first,first+i,first+(i==36?1:i+1));
        }
    }
}

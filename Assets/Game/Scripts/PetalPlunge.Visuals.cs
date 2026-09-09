using UnityEngine;

namespace TumbleCircuit
{
    public sealed partial class PetalPlunge
    {
        readonly Transform[] visuals=new Transform[TileCount];
        readonly MeshCollider[] colliders=new MeshCollider[TileCount];
        readonly Renderer[][] renderers=new Renderer[TileCount][];
        readonly bool[] warned=new bool[TileCount];
        MaterialPropertyBlock properties;
        readonly float[] visibility=new float[TileCount];
        Vector3 viewFocus;
        public int UpdateView(Vector3 focus)
        {
            viewFocus=focus;
            int next=ViewLayer;
            // Change tiers near the destination floor, not halfway through a fall.
            // A jump/knockback from that floor cannot toggle the camera back up.
            while(next<Layers-1&&focus.y<Center((next+1)*TilesPerLayer).y+.8f)next++;
            while(next>0&&focus.y>Center((next-1)*TilesPerLayer).y-.35f)next--;
            SetViewLayer(next);return ViewLayer;
        }
        float CutawayVisibility(int index)
        {
            if(index/TilesPerLayer>=ViewLayer||!match.Camera)return 1;
            Vector3 camera=match.Camera.transform.position,focus=viewFocus+Vector3.up*.8f;
            float height=Center(index).y;
            float along=(height-focus.y)/Mathf.Max(.01f,camera.y-focus.y);
            Vector3 crossing=Vector3.Lerp(focus,camera,Mathf.Clamp01(along));
            Vector3 delta=Center(index)-crossing;delta.y=0;
            // A local aperture follows the camera ray; the rest of each upper tier
            // remains visible, showing other couriers and the layered arena.
            return Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.5f,7.5f,delta.magnitude));
        }
        static Material[] palette;static Material flower;
        void BuildTiles()
        {
            properties=new MaterialPropertyBlock();
            var prefab=Resources.Load<GameObject>("PetalTile");if(!prefab)throw new System.InvalidOperationException("PetalTile is missing");
            if(palette==null||!palette[0]) {
                palette=new Material[Layers];Color[] colors={GameCatalog.Hex("B7B0EF"),GameCatalog.Hex("EAA8C4"),GameCatalog.Hex("A6D5A5")};
                for(int i=0;i<Layers;i++)palette[i]=new Material(Resources.Load<Shader>("CloudCharacter")){name="Petal tier "+i,color=colors[i],enableInstancing=true};
                flower=new Material(Resources.Load<Shader>("CloudCharacter")){name="Petal flower inlay",color=GameCatalog.Hex("FFF0C4"),enableInstancing=true};
            }
            var mesh=CollisionHex();gameObject.AddComponent<OwnedPresentationMesh>().Value=mesh;
            for(int i=0;i<TileCount;i++) {
                var root=new GameObject("Petal tile "+i).transform;root.SetParent(transform,false);root.localPosition=Center(i);
                var collider=root.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=mesh;collider.convex=true;collider.enabled=match.HasSimulationAuthority;colliders[i]=collider;visibility[i]=1;
                var touch=root.gameObject.AddComponent<PetalTileContact>();touch.Arena=this;touch.Index=i;
                var model=Instantiate(prefab,root,false);model.name="Flower tile visual";visuals[i]=model.transform;
                // The authored tile has a flat-facing corner; align it to the point-up axial grid.
                model.transform.localRotation=Quaternion.Euler(0,30,0);
                renderers[i]=model.GetComponentsInChildren<Renderer>();
                foreach(var renderer in renderers[i])renderer.sharedMaterial=renderer.name.Contains("Flower")?flower:palette[i/TilesPerLayer];
            }
        }
        static Mesh CollisionHex()
        {
            var vertices=new Vector3[14];var triangles=new int[72];vertices[12]=Vector3.zero;vertices[13]=Vector3.down*.36f;
            for(int i=0;i<6;i++){float angle=(30+i*60)*Mathf.Deg2Rad;vertices[i]=new Vector3(Mathf.Cos(angle)*Radius,0,Mathf.Sin(angle)*Radius);vertices[i+6]=vertices[i]+Vector3.down*.36f;}
            int n=0;for(int i=0;i<6;i++){int j=(i+1)%6;int[] face={12,j,i,13,i+6,j+6,i,j,j+6,i,j+6,i+6};foreach(int v in face)triangles[n++]=v;}
            var mesh=new Mesh{name="Petal hex collision"};mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        void PoseTile(int index,float time,bool gone)
        {
            bool show=!gone;
            if(visuals[index].gameObject.activeSelf!=show)visuals[index].gameObject.SetActive(show);
            if(!show)return;
            float target=CutawayVisibility(index);
            float next=Mathf.MoveTowards(visibility[index],target,Mathf.Max(0,Time.unscaledDeltaTime)*6);
            bool visibilityChanged=Mathf.Abs(next-visibility[index])>.0001f;visibility[index]=next;
            float warning=deadlines[index]>0?1-Mathf.Clamp01((deadlines[index]-time)/WarningSeconds):0;
            if(warning<=0&&!warned[index]&&!visibilityChanged)return;
            warned[index]=warning>0;
            // Only the model sinks; collision remains flat until collapse.
            visuals[index].localPosition=Vector3.down*(warning*.11f);
            foreach(var renderer in renderers[index]) {
                Color color=renderer.sharedMaterial.color;
                if(warning>0)color=Color.Lerp(color,GameCatalog.Hex("F28376"),.35f+warning*.65f);
                properties.Clear();properties.SetColor("_BaseColor",color);properties.SetFloat("_Visibility",visibility[index]);renderer.SetPropertyBlock(properties);
            }
        }
        public void SetViewLayer(int layer)
        {
            int next=Mathf.Clamp(layer,0,Layers-1);
            if(next!=ViewLayer) {
                ViewLayer=next;
                for(int i=0;i<TileCount;i++)PoseTile(i,clock,Gone(i,clock));
            }
            foreach(var runner in match.Runners)runner.SetArenaVisible(true);
        }
    }
}

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TumbleCircuit
{
    public sealed class OwnedPresentationMesh:MonoBehaviour { public Mesh Value;void OnDestroy(){if(Value)Destroy(Value);} }
    public sealed class OwnedPresentationResources:MonoBehaviour
    {
        public Material Sky;
        public VolumeProfile Profile;
        void OnDestroy() {
            if(Sky){if(RenderSettings.skybox==Sky)RenderSettings.skybox=null;Destroy(Sky);}
            if(Profile){foreach(var effect in Profile.components)if(effect)Destroy(effect);Destroy(Profile);}
        }
    }
    public static class FestivalPresentation
    {
        public static void Lighting(Camera camera,Transform owner)
        {
            Shader.SetGlobalFloat("_TCPreviewMode",3);
            var owned=owner.gameObject.AddComponent<OwnedPresentationResources>();
            var sky=Resources.Load<Shader>("FestivalSky");
            if(sky){
                owned.Sky=new Material(sky);RenderSettings.skybox=owned.Sky;camera.clearFlags=CameraClearFlags.Skybox;
                owned.Sky.SetColor("_Zenith",new Color(.25f,.30f,.54f));
                owned.Sky.SetColor("_Horizon",new Color(.86f,.71f,.65f));
                owned.Sky.SetColor("_Nadir",new Color(.38f,.39f,.60f));
            }
            // The owner selected the warm-key/cool-shadow C comparison.
            foreach(var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if(light.type==LightType.Directional&&light.shadows!=LightShadows.None) {
                    light.intensity=1.8f;light.color=new Color(1,.77f,.58f);
                    light.transform.rotation=Quaternion.Euler(28,-38,0);
                }
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.28f,.36f,.56f);
            RenderSettings.ambientEquatorColor=new Color(.20f,.23f,.39f);
            RenderSettings.ambientGroundColor=new Color(.15f,.15f,.27f);
            RenderSettings.fogColor=new Color(.59f,.63f,.78f);
            var fill=new GameObject("Soft storybook fill").AddComponent<Light>();fill.transform.SetParent(owner);fill.type=LightType.Directional;
            fill.intensity=.17f;fill.color=new Color(.64f,.77f,1);fill.shadows=LightShadows.None;fill.transform.rotation=Quaternion.Euler(25,145,0);
            var data=camera.GetUniversalAdditionalCameraData();data.renderPostProcessing=true;
            data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality=AntialiasingQuality.High;
            camera.allowHDR=true;
            var volume=new GameObject("Festival color and bloom").AddComponent<Volume>();volume.transform.SetParent(owner);volume.isGlobal=true;
            owned.Profile=ScriptableObject.CreateInstance<VolumeProfile>();volume.sharedProfile=owned.Profile;
            var tone=owned.Profile.Add<Tonemapping>(true);tone.mode.Override(TonemappingMode.Neutral);
            var bloom=owned.Profile.Add<Bloom>(true);bloom.threshold.Override(1.2f);bloom.intensity.Override(.045f);bloom.scatter.Override(.42f);
            var color=owned.Profile.Add<ColorAdjustments>(true);color.postExposure.Override(-.08f);color.contrast.Override(15);color.saturation.Override(6);
        }
        public static void Showcase(Transform root)
        {
            LobbyStage.Build(root);
            var key=new GameObject("Garden soft fill").AddComponent<Light>();key.transform.SetParent(root);key.type=LightType.Point;
            key.transform.localPosition=new Vector3(3,4,-3);key.color=new Color(.80f,.90f,1);key.intensity=2;key.range=9;
        }
        public static void ApplyMaterials(Transform root)
        {
            if(!root||(MatchDirector.Instance?.NetworkRace?.IsServer??false))return;
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true)) {
                var materials=renderer.sharedMaterials;bool changed=false;
                for(int i=0;i<materials.Length;i++) {
                    var original=materials[i];
                    if(!original||original.shader.name!="Universal Render Pipeline/Lit")continue;
                    if(original.IsKeywordEnabled("_EMISSION")||original.GetFloat("_Surface")>.5f)continue;
                    var texture=original.GetTexture("_BaseMap");
                    if(texture&&(texture.width>4||texture.height>4))continue;
                    // The existing color-keyed pool survives rounds: no clone per
                    // renderer or references to destroyed per-round materials.
                    materials[i]=WorldArt.SoftMaterial(original.GetColor("_BaseColor"));changed=true;
                }
                if(changed)renderer.sharedMaterials=materials;
            }
        }
        public static bool TryGardenSet(string name,Transform parent)
        {
            var prefab=Resources.Load<GameObject>(name);
            if(!prefab)return false;
            var instance=Object.Instantiate(prefab,parent,false);instance.name=name;
            return true;
        }
        static void PrimitiveShowcase(Transform root)
        {
            GardenIsland(root,new Vector3(2.3f,-.35f,0),4.8f,GameCatalog.Mint);
            Arc(root,new Vector3(2.3f,-.1f,4),4.5f,new Color(1,.68f,.73f));
            Arc(root,new Vector3(2.3f,-.1f,4),4.85f,new Color(1,.84f,.55f));
            Arc(root,new Vector3(2.3f,-.1f,4),5.2f,new Color(.63f,.82f,1));
            for(int i=0;i<7;i++) {
                float x=-13+i*5,z=14+(i%3)*5;
                GardenIsland(root,new Vector3(x,-3+i%3,z),3+i%2,i%2==0?new Color(.72f,.87f,.55f):new Color(.85f,.72f,.94f));
                Tree(root,new Vector3(x,-2.5f+i%3,z),1.5f+i%2*.4f,i%2==0?new Color(1,.72f,.78f):new Color(.57f,.81f,.66f));
            }
            Flower(root,new Vector3(-.8f,.0f,.4f),.75f,new Color(1,.70f,.80f));
            Flower(root,new Vector3(5.1f,.0f,.8f),.9f,new Color(1,.85f,.47f));
            Flower(root,new Vector3(4.7f,.0f,-1.6f),.6f,new Color(.80f,.70f,1));

        }
        public static void GardenIsland(Transform parent,Vector3 position,float radius,Color grass)
        {
            WorldArt.Shape("Floating garden",PrimitiveType.Sphere,position+Vector3.down*.95f,new Vector3(radius*2,1.8f,radius*1.6f),new Color(.94f,.79f,.70f),parent,false);
            WorldArt.Shape("Soft meadow",PrimitiveType.Sphere,position,new Vector3(radius*2,.36f,radius*1.6f),grass,parent,false);
            for(int i=0;i<5;i++) {
                float a=i*Mathf.PI*2/5;
                WorldArt.Shape("Fluffy cloud",PrimitiveType.Sphere,position+new Vector3(Mathf.Sin(a)*radius*.65f,-1.1f,Mathf.Cos(a)*radius*.45f),new Vector3(radius*.9f,1.2f,radius*.7f),GameCatalog.Cream,parent,false);
            }
        }
        public static void Tree(Transform parent,Vector3 position,float size,Color leaves)
        {
            WorldArt.Shape("Little tree trunk",PrimitiveType.Capsule,position+Vector3.up*size*.45f,new Vector3(size*.22f,size*.65f,size*.22f),new Color(.72f,.52f,.43f),parent,false);
            for(int i=0;i<3;i++)WorldArt.Shape("Candy tree crown",PrimitiveType.Sphere,position+new Vector3((i-1)*size*.32f,size*(1.1f+(i%2)*.2f),0),new Vector3(size*.95f,size*1.05f,size*.85f),leaves,parent,false);
        }
        public static void Flower(Transform parent,Vector3 position,float size,Color petals)
        {
            WorldArt.Shape("Flower stem",PrimitiveType.Capsule,position+Vector3.up*size*.5f,new Vector3(size*.09f,size*.5f,size*.09f),GameCatalog.Mint,parent,false);
            for(int i=0;i<5;i++) {
                float a=i*Mathf.PI*2/5;
                WorldArt.Shape("Flower petal",PrimitiveType.Sphere,position+new Vector3(Mathf.Sin(a)*size*.24f,size+Mathf.Cos(a)*size*.24f,0),new Vector3(size*.36f,size*.36f,size*.18f),petals,parent,false);
            }
            WorldArt.Shape("Flower center",PrimitiveType.Sphere,position+new Vector3(0,size,-.06f),Vector3.one*size*.23f,GameCatalog.Cream,parent,false);
        }
        static void Arc(Transform parent,Vector3 position,float radius,Color color)
        {
            const int segments=40,sides=10;var vertices=new Vector3[(segments+1)*sides];var normals=new Vector3[vertices.Length];var triangles=new int[segments*sides*6];
            for(int i=0;i<=segments;i++) {
                float a=i*Mathf.PI/segments;var outward=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);var center=outward*radius;
                for(int j=0;j<sides;j++){float t=j*Mathf.PI*2/sides;var normal=outward*Mathf.Cos(t)+Vector3.forward*Mathf.Sin(t);vertices[i*sides+j]=center+normal*.14f;normals[i*sides+j]=normal;}
            }
            int n=0;for(int i=0;i<segments;i++)for(int j=0;j<sides;j++) {
                int a=i*sides+j,b=i*sides+(j+1)%sides,c=a+sides,d=b+sides;
                triangles[n++]=a;triangles[n++]=c;triangles[n++]=b;triangles[n++]=b;triangles[n++]=c;triangles[n++]=d;
            }
            var mesh=new Mesh{name="Pastel garden arch"};mesh.vertices=vertices;mesh.normals=normals;mesh.triangles=triangles;mesh.RecalculateBounds();
            var go=new GameObject("Pastel garden arch");go.transform.SetParent(parent,false);go.transform.localPosition=position;go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=WorldArt.Material(color);go.AddComponent<OwnedPresentationMesh>().Value=mesh;
        }
    }
}

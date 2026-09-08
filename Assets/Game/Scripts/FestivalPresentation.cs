using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TumbleCircuit
{
    public static class FestivalPresentation
    {
        public static void Lighting(Camera camera,Transform owner)
        {
            var sky=Resources.Load<Shader>("FestivalSky");
            if(sky){RenderSettings.skybox=new Material(sky);camera.clearFlags=CameraClearFlags.Skybox;}
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.43f,.57f,.72f);
            RenderSettings.ambientEquatorColor=new Color(.31f,.38f,.45f);
            RenderSettings.ambientGroundColor=new Color(.16f,.20f,.27f);
            RenderSettings.fogColor=new Color(.65f,.80f,.87f);
            var data=camera.GetUniversalAdditionalCameraData();data.renderPostProcessing=true;
            data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality=AntialiasingQuality.High;
            camera.allowHDR=true;
            var volume=new GameObject("Festival color and bloom").AddComponent<Volume>();volume.transform.SetParent(owner);volume.isGlobal=true;
            volume.profile=ScriptableObject.CreateInstance<VolumeProfile>();
            var tone=volume.profile.Add<Tonemapping>(true);tone.mode.Override(TonemappingMode.ACES);
            var bloom=volume.profile.Add<Bloom>(true);bloom.threshold.Override(1.1f);bloom.intensity.Override(.12f);bloom.scatter.Override(.45f);
            var color=volume.profile.Add<ColorAdjustments>(true);color.postExposure.Override(.2f);color.contrast.Override(8);color.saturation.Override(8);
        }
        public static void Showcase(Transform root)
        {
            var ink=GameCatalog.Ink;var mint=GameCatalog.Mint;var cream=GameCatalog.Cream;var orange=GameCatalog.Orange;
            WorldArt.Shape("Skyport deck",PrimitiveType.Cylinder,new Vector3(2.3f,-.65f,1),new Vector3(18,.22f,14),new Color(.34f,.49f,.57f),root,false);
            WorldArt.Shape("Launch platform",PrimitiveType.Cylinder,new Vector3(2.3f,-.27f,0),new Vector3(4.8f,.20f,4.8f),cream,root,false);
            WorldArt.Shape("Lit platform rim",PrimitiveType.Cylinder,new Vector3(2.3f,-.42f,0),new Vector3(4.94f,.09f,4.94f),mint,root,false);
            WorldArt.Shape("Platform base",PrimitiveType.Cylinder,new Vector3(2.3f,-.54f,0),new Vector3(5.1f,.08f,5.1f),ink,root,false);
            for(int i=0;i<24;i++) {
                float a=i*Mathf.PI/12;
                var tick=WorldArt.Shape("Platform route marks",PrimitiveType.Cube,new Vector3(2.3f+Mathf.Sin(a)*2.1f,-.058f,Mathf.Cos(a)*2.1f),new Vector3(.07f,.012f,.18f),i%3==0?orange:ink,root,false);
                tick.transform.localRotation=Quaternion.Euler(0,i*15,0);
            }
            // Distant transit structures give the character a place in the world.
            for(int i=0;i<7;i++) {
                float x=-10+i*4.3f,z=12+(i%3)*4,height=3+i%4;
                WorldArt.Shape("Skyport tower",PrimitiveType.Cube,new Vector3(x,height/2-3,z),new Vector3(2.4f,height,2.4f),i%2==0?cream:new Color(.32f,.48f,.61f),root,false);
                WorldArt.Shape("Tower roof",PrimitiveType.Cube,new Vector3(x,height-2.9f,z),new Vector3(2.65f,.24f,2.65f),i%2==0?orange:mint,root,false);
                for(int row=0;row<3;row++)WorldArt.Shape("Transit window",PrimitiveType.Cube,new Vector3(x,height-3.6f-row*.6f,z-1.22f),new Vector3(1.8f,.25f,.04f),ink,root,false);
            }
            for(int i=0;i<5;i++) {
                float x=-5+i*3.3f;
                WorldArt.Shape("Safety railing post",PrimitiveType.Cylinder,new Vector3(x,.0f,5.6f),new Vector3(.13f,.62f,.13f),ink,root,false);
            }
            WorldArt.Shape("Safety rail",PrimitiveType.Cube,new Vector3(1.6f,.6f,5.6f),new Vector3(13.6f,.12f,.12f),cream,root,false);
            WorldArt.Shape("Route stripe",PrimitiveType.Cube,new Vector3(1.6f,-.18f,5.6f),new Vector3(13.6f,.2f,.08f),orange,root,false);
            for(int i=0;i<12;i++) {
                float x=-18+i*4.2f,z=20+(i%4)*5;
                WorldArt.Shape("Cloud bank",PrimitiveType.Sphere,new Vector3(x,-4+i%3,z),new Vector3(5+i%3,1.3f,3.2f),cream,root,false);
            }
            var key=new GameObject("Showcase soft fill").AddComponent<Light>();key.transform.SetParent(root);key.type=LightType.Point;
            key.transform.localPosition=new Vector3(3,4,-3);key.color=new Color(.66f,.88f,1);key.intensity=4;key.range=9;
        }
    }
}

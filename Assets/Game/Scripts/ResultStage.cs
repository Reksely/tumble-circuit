using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using TumbleCircuit.Services;

namespace TumbleCircuit
{
    // One live character portrait while a result page is visible. It never moves a race runner.
    public sealed class ResultStage : MonoBehaviour
    {
        GameObject studio;
        Camera camera;
        RenderTexture texture;
        CourierAnimation motion;
        CourierPose pose;
        bool reduced;
        float started;
        public void Show(RawImage image,EquippedSlots outfit,Color paint,CourierPose expression,bool reducedMotion,bool podium=true)
        {
            pose=expression;reduced=reducedMotion;started=Time.unscaledTime;
            studio=new GameObject("Result portrait studio");studio.transform.position=new Vector3(2000,1000,0);
            if(podium){
            var pedestal=new GameObject("Winner podium").transform;pedestal.SetParent(studio.transform,false);
            RoundedBlockVisual.Build(pedestal,new Vector3(2.6f,.45f,1.9f),GameCatalog.Hex("689CD5"),new Vector3(0,.225f,0));
            RoundedBlockVisual.Build(pedestal,new Vector3(2.72f,.13f,2),GameCatalog.Hex("FFD264"),new Vector3(0,.51f,0));
            }
            var holder=new GameObject("Result courier").transform;holder.SetParent(studio.transform,false);holder.localPosition=new Vector3(0,.58f,0);
            holder.localScale=Vector3.one*1.38f;
            var model=WorldArt.Robot(holder,paint,outfit);motion=model.GetComponent<CourierAnimation>();motion.ManualPreview=true;
            holder.localRotation=Quaternion.Euler(0,165,0);motion.RenderPose(pose,0,2,1,0,reduced);
            foreach(var part in studio.GetComponentsInChildren<Transform>(true))part.gameObject.layer=29;
            foreach(var renderer in studio.GetComponentsInChildren<Renderer>(true))renderer.shadowCastingMode=ShadowCastingMode.Off;
            camera=new GameObject("Result portrait camera").AddComponent<Camera>();camera.transform.SetParent(studio.transform,false);
            camera.transform.localPosition=new Vector3(0,2.6f,-7);camera.transform.LookAt(studio.transform.position+Vector3.up*1.65f);
            camera.orthographic=true;camera.orthographicSize=2.1f;camera.aspect=1;camera.nearClipPlane=.05f;camera.farClipPlane=20;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.cullingMask=1<<29;camera.depth=-50;
            var settings=camera.GetUniversalAdditionalCameraData();settings.renderPostProcessing=false;settings.renderShadows=false;
            camera.enabled=SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null;
            if(camera.enabled) {
                texture=new RenderTexture(768,768,16,RenderTextureFormat.ARGB32){name="Live result portrait",antiAliasing=1};texture.Create();
                camera.targetTexture=texture;image.texture=texture;
            }
        }
        void LateUpdate()
        {
            if(!motion)return;float time=Time.unscaledTime-started;
            float blink=time%3.8f;float open=blink<.18f?1-Mathf.Sin(blink/.18f*Mathf.PI)*.96f:1;
            motion.RenderPose(pose,pose==CourierPose.Run?7.3f:0,time,open,0,reduced,Time.unscaledDeltaTime);
        }
        void OnDisable(){if(studio)studio.SetActive(false);}
        void OnDestroy(){if(camera)camera.targetTexture=null;if(texture){texture.Release();Destroy(texture);}if(studio)Destroy(studio);}
    }
}

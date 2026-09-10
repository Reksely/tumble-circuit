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
        // The authored three-quarter heading every courier portrait rests at.
        public const float RestHeading=165;
        // Square on to the lens: where a celebrating courier turns to once it has landed.
        public const float CameraHeading=180;
        GameObject studio;
        Camera camera;
        RenderTexture texture;
        CourierAnimation motion;
        CourierPose pose;
        bool reduced,flourished,showered;
        float started,entry,nextShower;
        Transform subject;
        Vector3 rest;
        Color paint;
        WorldFeedback shower;
        // Optional turntable. When a screen wants the portrait to be spinnable it hands over an
        // orbit and drives it from a pointer surface; the portrait then mirrors the drag about its
        // authored rest heading, exactly like the lobby showcase.
        public CameraOrbit Orbit;
        // A staged portrait arrives rather than appears: a qualifier hops onto the podium under
        // confetti and turns to the camera, an eliminated courier floats down and settles under
        // petals. Unstaged portraits (matchmaking) keep the plain rest pose.
        public bool Staged {get;private set;}
        public bool Celebration {get;private set;}
        public void Show(RawImage image,EquippedSlots outfit,Color paint,CourierPose expression,bool reducedMotion,bool podium=true,bool staged=false)
        {
            pose=expression;reduced=reducedMotion;started=Time.unscaledTime;this.paint=paint;
            Staged=staged;Celebration=expression==CourierPose.Celebrate;entry=Celebration?.62f:1.05f;
            studio=new GameObject("Result portrait studio");studio.transform.position=new Vector3(2000,1000,0);
            if(podium){
            var pedestal=new GameObject("Winner podium").transform;pedestal.SetParent(studio.transform,false);
            RoundedBlockVisual.Build(pedestal,new Vector3(2.6f,.45f,1.9f),GameCatalog.Hex("689CD5"),new Vector3(0,.225f,0));
            RoundedBlockVisual.Build(pedestal,new Vector3(2.72f,.13f,2),GameCatalog.Hex("FFD264"),new Vector3(0,.51f,0));
            }
            var holder=new GameObject("Result courier").transform;holder.SetParent(studio.transform,false);holder.localPosition=new Vector3(0,.58f,0);
            holder.localScale=Vector3.one*1.38f;rest=holder.localPosition;
            var model=WorldArt.Robot(holder,paint,outfit);motion=model.GetComponent<CourierAnimation>();motion.ManualPreview=true;
            subject=holder;holder.localRotation=Quaternion.Euler(0,RestHeading,0);motion.RenderPose(pose,0,2,1,0,reduced);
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
                if(staged){shower=WorldFeedback.Stage(studio.transform);if(shower)settings.requiresDepthTexture=true;}
            }
            if(staged&&!reduced)Arrive(0);
        }
        void LateUpdate()
        {
            if(!motion)return;float time=Time.unscaledTime-started;
            if(subject&&Orbit!=null)subject.localRotation=Quaternion.Euler(0,Orbit.Mirrored,0);
            float landing=Staged&&!reduced?Arrive(time):0;
            if(Staged)Shower(time);
            float blink=time%3.8f;float open=blink<.18f?1-Mathf.Sin(blink/.18f*Mathf.PI)*.96f:1;
            motion.RenderPose(pose,pose==CourierPose.Run?7.3f:0,time,open,landing,reduced,Time.unscaledDeltaTime);
        }
        // Returns the landing squash for this frame. A qualifier drops in with a quick ease
        // and a proper squash; an eliminated courier eases in over a longer arc with only a
        // gentle settle, so being out never lands as a thump.
        float Arrive(float time)
        {
            float t=Mathf.Clamp01(time/entry);
            float drop=Celebration?1-(1-t)*(1-t):1-Mathf.Pow(1-t,3);
            subject.localPosition=rest+Vector3.up*(Celebration?1.3f:1.6f)*(1-drop);
            float landing=time<entry?0:Mathf.Clamp01(1-(time-entry)/.4f)*(Celebration?1:.55f);
            if(Orbit==null&&Celebration)
                subject.localRotation=Quaternion.Euler(0,Mathf.Lerp(RestHeading,CameraHeading,Mathf.SmoothStep(0,1,Mathf.Clamp01((time-entry)/.55f))),0);
            if(!flourished&&time>=entry+(Celebration?.25f:.5f)) {
                flourished=true;
                // Out is the settle; once down, a shy little wave keeps the courier cute and
                // the caption carries the verdict. Celebrate keeps its authored cheer loop and
                // the twirl plays over it as the arrival flourish.
                if(Celebration)motion.PlayEmote(CourierEmote.Twirl);
                else{pose=CourierPose.Idle;motion.PlayEmote(CourierEmote.Shy);}
            }
            return landing;
        }
        void Shower(float time)
        {
            if(!shower||!studio||time<nextShower)return;
            if(Celebration&&!showered&&time<entry)return;
            float strength=showered?.8f:1.25f;showered=true;nextShower=time+(Celebration?1.4f:.9f);
            shower.Burst(Celebration?FeedbackBurst.Confetti:FeedbackBurst.Petals,studio.transform.position+Vector3.up*3.9f,paint,strength);
        }
        void OnDisable(){if(studio)studio.SetActive(false);}
        void OnDestroy(){if(camera)camera.targetTexture=null;if(texture){texture.Release();Destroy(texture);}if(studio)Destroy(studio);}
    }
}

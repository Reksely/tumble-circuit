using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace TumbleCircuit
{
    public sealed class CosmeticThumbnails : MonoBehaviour
    {
        sealed class Entry { public Texture2D Texture;public int Used; }
        sealed class Request { public string Key;public EquippedSlots Outfit;public bool Rear;public CourierPose Pose;public RawImage Image; }
        readonly Dictionary<string,Entry> cache=new Dictionary<string,Entry>();
        readonly Queue<Request> pending=new Queue<Request>();
        Camera camera;RenderTexture target;GameObject stage;Coroutine worker;int use;
        public static EquippedSlots PreviewOutfit(CosmeticItem item,EquippedSlots equipped)
        {
            var result=new EquippedSlots{body=equipped?.body,paint=equipped?.paint,head=equipped?.head,back=equipped?.back,trail=equipped?.trail,emote=equipped?.emote};
            if(item.slot=="body")result.body=item.id;else if(item.slot=="paint")result.paint=item.id;else if(item.slot=="head")result.head=item.id;else if(item.slot=="back")result.back=item.id;
            return result;
        }
        public static string CacheKey(EquippedSlots outfit,bool rear)=>JsonUtility.ToJson(outfit)+(rear?"/rear":"/front");
        public void Show(CosmeticItem item,EquippedSlots equipped,RawImage image)
        {
            Show(PreviewOutfit(item,equipped),image,item.slot=="back");
        }
        public void Show(EquippedSlots equipped,RawImage image,bool rear=false,CourierPose pose=CourierPose.Idle)
        {
            // Snapshot each member's outfit so polling cannot change a queued preview.
            var outfit=new EquippedSlots{body=equipped?.body,paint=equipped?.paint,head=equipped?.head,back=equipped?.back,trail=equipped?.trail,emote=equipped?.emote};
            string key=CacheKey(outfit,rear)+(pose==CourierPose.Idle?"":"|"+pose);
            if(cache.TryGetValue(key,out var hit)){hit.Used=++use;image.texture=hit.Texture;image.color=Color.white;return;}
            image.color=Color.clear;pending.Enqueue(new Request{Key=key,Outfit=outfit,Rear=rear,Pose=pose,Image=image});
            if(worker==null&&SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)worker=StartCoroutine(RenderPending());
        }
        IEnumerator RenderPending()
        {
            // One small render per frame keeps tab changes responsive; abandoned UI requests are skipped.
            while(pending.Count>0) {
                yield return null;var request=pending.Dequeue();if(!request.Image)continue;
                if(!cache.TryGetValue(request.Key,out var entry)) {
                    if(!camera) {
                        stage=new GameObject("Cosmetic thumbnail studio");stage.transform.position=new Vector3(10000,1000,0);
                        camera=new GameObject("Cosmetic thumbnail camera").AddComponent<Camera>();camera.transform.SetParent(stage.transform,false);
                        camera.enabled=false;camera.orthographic=true;camera.cullingMask=1<<30;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;
                        camera.nearClipPlane=.05f;camera.farClipPlane=20;
                        camera.GetUniversalAdditionalCameraData().renderPostProcessing=false;camera.GetUniversalAdditionalCameraData().renderShadows=false;
                        target=new RenderTexture(512,512,16,RenderTextureFormat.ARGB32){name="Cosmetic thumbnail render",antiAliasing=1};target.Create();
                    }
                    var holder=new GameObject("Thumbnail courier");holder.transform.SetParent(stage.transform,false);
                    var previous=RenderTexture.active;
                    try {
                        int paint=Array.IndexOf(GameCatalog.PaintIds,request.Outfit.paint);
                        var model=WorldArt.Robot(holder.transform,GameCatalog.Paints[Mathf.Max(0,paint)],request.Outfit);
                        var motion=model.GetComponent<CourierAnimation>();motion.ManualPreview=true;motion.RenderPose(request.Pose,0,2,1,0,true);
                        holder.transform.localRotation=Quaternion.Euler(0,request.Rear?-15:165,0);
                        foreach(var part in holder.GetComponentsInChildren<Transform>())part.gameObject.layer=30;
                        var renderers=holder.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;
                        foreach(var renderer in renderers){bounds.Encapsulate(renderer.bounds);renderer.shadowCastingMode=ShadowCastingMode.Off;}
                        camera.transform.position=bounds.center+new Vector3(0,.3f,-5);camera.transform.LookAt(bounds.center);
                        camera.orthographicSize=Mathf.Max(bounds.size.x,bounds.size.y)*.61f;camera.aspect=1;
                        RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
                        RenderTexture.active=target;var texture=new Texture2D(512,512,TextureFormat.RGBA32,false){name="Cosmetic "+request.Key,filterMode=FilterMode.Bilinear};
                        texture.ReadPixels(new Rect(0,0,512,512),0,0);texture.Apply(false,true);
                        if(cache.Count>=48){var oldest=cache.OrderBy(p=>p.Value.Used).First();Destroy(oldest.Value.Texture);cache.Remove(oldest.Key);}
                        entry=new Entry{Texture=texture,Used=++use};cache[request.Key]=entry;
                    }
                    catch(Exception error){Debug.LogWarning("Cosmetic preview unavailable: "+error.GetType().Name);continue;}
                    finally {RenderTexture.active=previous;holder.SetActive(false);Destroy(holder);}
                }
                entry.Used=++use;
                if(request.Image){request.Image.texture=entry.Texture;request.Image.color=Color.white;}
            }
            worker=null;
        }
        void OnDestroy()
        {
            if(worker!=null)StopCoroutine(worker);
            foreach(var entry in cache.Values)if(entry.Texture)Destroy(entry.Texture);
            if(target){target.Release();Destroy(target);}if(stage)Destroy(stage);
        }
    }
}

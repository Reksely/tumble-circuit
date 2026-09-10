using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TumbleCircuit
{
    // Values are persisted in the profile; never renumber.
    public enum GraphicsTier { Auto=0, Low=1, Medium=2, High=3 }

    // Everything Auto looks at, captured as plain numbers so the resolution rule is a
    // pure function that tests can feed a phone or a workstation without owning one.
    public struct DeviceCapability
    {
        public bool Mobile;
        public int SystemMemoryMB, GraphicsMemoryMB, ProcessorCount, PixelCount;
        public GraphicsDeviceType Api;
        public static DeviceCapability Current()=>new DeviceCapability {
            // WebGL shares a phone's constraints: no control over the compositor, weak GPU budget.
            Mobile=Application.isMobilePlatform||Application.platform==RuntimePlatform.WebGLPlayer,
            SystemMemoryMB=SystemInfo.systemMemorySize,GraphicsMemoryMB=SystemInfo.graphicsMemorySize,
            ProcessorCount=SystemInfo.processorCount,PixelCount=Screen.width*Screen.height,Api=SystemInfo.graphicsDeviceType };
    }

    public enum GraphicsAa { None, Fast, Smaa }

    // Plain values only (no pipeline types) so the test assembly can read them back.
    public struct GraphicsPreset
    {
        public float RenderScale, ShadowDistance;
        public int Msaa, Cascades, ShadowmapResolution, TargetFrameRate, VSync;
        public bool SoftShadows, PostProcessing, Hdr;
        public GraphicsAa Antialiasing;
    }

    // Tier table (mobile / desktop). Every row is something the renderer really does:
    //   LOW     scale .65/.80, MSAA off, no post (no bloom, tonemap or grading), no HDR target,
    //           no AA, shadows 25m · 1 cascade · 512 map · hard, 30/60 fps, vsync off.
    //   MEDIUM  scale .80/1.0, MSAA off, post on, HDR, FXAA, shadows 40m · 2 · 1024 · hard,
    //           60 fps, vsync off.  (Mobile: the shipped Mobile_RPAsset look, paced at 60.)
    //   HIGH    scale 1.0, MSAA 4x, post on, HDR, SMAA high, shadows 60m · 4 · 2048 · soft,
    //           mobile 60 fps vsync off (never 120: thermals and battery), desktop display-paced vsync.
    // Soft shadows take effect only where the active pipeline asset allows them (PC yes, Mobile no);
    // the sun light still switches so a PC player sees the difference. Physics and the network
    // tick are untouched by design: this class only speaks to the pipeline asset, the camera,
    // the sun and frame pacing.
    public static class GraphicsQuality
    {
        // Auto never hands a phone the heaviest tier; a player may still pick it explicitly.
        public const GraphicsTier MobileAutoCap=GraphicsTier.Medium;
        public static GraphicsTier Applied { get; private set; }
        static GraphicsTier? autoTier;

        public static GraphicsTier Clamp(int value)=>value<(int)GraphicsTier.Auto||value>(int)GraphicsTier.High?GraphicsTier.Auto:(GraphicsTier)value;
        public static GraphicsTier Next(GraphicsTier tier)=>tier>=GraphicsTier.High?GraphicsTier.Auto:tier+1;
        public static string Name(GraphicsTier tier)=>tier.ToString().ToUpperInvariant();
        // Resolved once per session: capability does not change while the app runs, and the
        // requirement forbids re-evaluating mid-match.
        public static GraphicsTier AutoTier { get { if(autoTier==null)autoTier=Resolve(DeviceCapability.Current()); return autoTier.Value; } }
        public static GraphicsTier Effective(ProfileData profile)=>Effective(profile,AutoTier);
        public static GraphicsTier Effective(ProfileData profile,GraphicsTier resolvedAuto)
        {
            var chosen=Clamp(profile.graphicsQuality);
            return chosen==GraphicsTier.Auto?resolvedAuto:chosen;
        }
        // Honest label: Auto shows the tier it actually applied.
        public static string Label(ProfileData profile)
        {
            var chosen=Clamp(profile.graphicsQuality);
            return chosen==GraphicsTier.Auto?"AUTO · "+Name(AutoTier):Name(chosen);
        }

        public static GraphicsTier Resolve(DeviceCapability c)
        {
            // Sandboxed runtimes report 0 for what they will not tell; treat unknown as modest.
            int ram=c.SystemMemoryMB>0?c.SystemMemoryMB:2048, vram=c.GraphicsMemoryMB>0?c.GraphicsMemoryMB:1024, cores=c.ProcessorCount>0?c.ProcessorCount:2;
            if(c.Mobile) {
                // A tablet-sized panel on a small-memory chip is the case that overheats first.
                bool low=ram<3072||cores<4||(c.PixelCount>4_500_000&&ram<6144);
                var tier=low?GraphicsTier.Low:GraphicsTier.Medium;
                return tier>MobileAutoCap?MobileAutoCap:tier;
            }
            // GLES on a non-mobile platform means an emulator or a Chromebook-class device.
            if(ram<4096||cores<4||vram<1024||c.Api==GraphicsDeviceType.OpenGLES3) return GraphicsTier.Low;
            // 4K-class desktops need real video memory before the full-scale tier makes sense.
            if(ram>=8192&&cores>=6&&vram>=2048&&(c.PixelCount<=4_500_000||vram>=4096)) return GraphicsTier.High;
            return GraphicsTier.Medium;
        }

        public static GraphicsPreset Preset(GraphicsTier tier,bool mobile)
        {
            switch(tier) {
                case GraphicsTier.Low: return new GraphicsPreset { RenderScale=mobile?.65f:.8f,Msaa=1,ShadowDistance=25,Cascades=1,ShadowmapResolution=512,SoftShadows=false,
                    PostProcessing=false,Hdr=false,Antialiasing=GraphicsAa.None,TargetFrameRate=mobile?30:60,VSync=0 };
                // High raises what is drawn, not how fast it is paced. Every tier holds the 60 the
                // game has always run at: letting desktop High go display-paced would push a 120Hz
                // panel to 120fps, doubling GPU load and heat for no gameplay gain, and it would
                // silently change pacing under a player who never asked for it.
                case GraphicsTier.High: return new GraphicsPreset { RenderScale=1,Msaa=4,ShadowDistance=60,Cascades=4,ShadowmapResolution=2048,SoftShadows=true,
                    PostProcessing=true,Hdr=true,Antialiasing=GraphicsAa.Smaa,TargetFrameRate=60,VSync=0 };
                default: return new GraphicsPreset { RenderScale=mobile?.8f:1,Msaa=1,ShadowDistance=40,Cascades=2,ShadowmapResolution=1024,SoftShadows=false,
                    PostProcessing=true,Hdr=true,Antialiasing=GraphicsAa.Fast,TargetFrameRate=60,VSync=0 };
            }
        }

        public static GraphicsPreset Apply(ProfileData profile)=>Apply(Effective(profile),DeviceCapability.Current().Mobile);
        public static GraphicsPreset Apply(GraphicsTier tier,bool mobile)
        {
            if(tier==GraphicsTier.Auto)tier=AutoTier;
            var p=Preset(tier,mobile);Write(p);Applied=tier;return p;
        }
        static Camera GameCamera { get { var director=MatchDirector.Instance; return director?director.Camera:null; } }
        // What the renderer is doing right now; false when no pipeline asset is active.
        public static bool ReadBack(out GraphicsPreset p)
        {
            p=default;var asset=UniversalRenderPipeline.asset;if(!asset)return false;
            p.RenderScale=asset.renderScale;p.Msaa=asset.msaaSampleCount;p.Hdr=asset.supportsHDR;
            p.ShadowDistance=asset.shadowDistance;p.Cascades=asset.shadowCascadeCount;p.ShadowmapResolution=asset.mainLightShadowmapResolution;
            p.VSync=QualitySettings.vSyncCount;p.TargetFrameRate=Application.targetFrameRate;
            var camera=GameCamera;
            if(camera) {
                var data=camera.GetUniversalAdditionalCameraData();p.PostProcessing=data.renderPostProcessing;
                p.Antialiasing=data.antialiasing==AntialiasingMode.None?GraphicsAa.None:data.antialiasing==AntialiasingMode.FastApproximateAntialiasing?GraphicsAa.Fast:GraphicsAa.Smaa;
            }
            foreach(var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if(light.type==LightType.Directional&&light.shadows!=LightShadows.None)p.SoftShadows|=light.shadows==LightShadows.Soft;
            return true;
        }
        public static void Write(GraphicsPreset p)
        {
            var asset=UniversalRenderPipeline.asset;
            if(asset) {
                ArmEditorRestore(asset);
                asset.renderScale=p.RenderScale;asset.msaaSampleCount=p.Msaa;asset.supportsHDR=p.Hdr;
                asset.shadowDistance=p.ShadowDistance;asset.shadowCascadeCount=p.Cascades;asset.mainLightShadowmapResolution=p.ShadowmapResolution;
            }
            var camera=GameCamera;
            if(camera) {
                var data=camera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing=p.PostProcessing;data.antialiasingQuality=AntialiasingQuality.High;
                data.antialiasing=p.Antialiasing==GraphicsAa.None?AntialiasingMode.None:p.Antialiasing==GraphicsAa.Fast?AntialiasingMode.FastApproximateAntialiasing:AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                camera.allowHDR=p.Hdr;camera.allowMSAA=p.Msaa>1;
            }
            foreach(var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if(light.type==LightType.Directional&&light.shadows!=LightShadows.None)light.shadows=p.SoftShadows?LightShadows.Soft:LightShadows.Hard;
            QualitySettings.vSyncCount=p.VSync;Application.targetFrameRate=p.TargetFrameRate;
        }

        // The pipeline asset is a project file. In a player the edits live in memory only; in
        // the editor they would otherwise be written into Assets/Settings on the next save.
        static void ArmEditorRestore(UniversalRenderPipelineAsset asset)
        {
#if UNITY_EDITOR
            if(restoreArmed)return;restoreArmed=true;
            float scale=asset.renderScale,distance=asset.shadowDistance;int msaa=asset.msaaSampleCount,cascades=asset.shadowCascadeCount,map=asset.mainLightShadowmapResolution,vsync=QualitySettings.vSyncCount;bool hdr=asset.supportsHDR;
            Application.quitting+=()=>{
                if(!asset)return;
                asset.renderScale=scale;asset.shadowDistance=distance;asset.msaaSampleCount=msaa;asset.shadowCascadeCount=cascades;asset.mainLightShadowmapResolution=map;asset.supportsHDR=hdr;
                QualitySettings.vSyncCount=vsync;restoreArmed=false;
            };
#endif
        }
#if UNITY_EDITOR
        static bool restoreArmed;
#endif
    }

    // Applies the saved choice once at boot. Start() runs after every AfterSceneLoad
    // bootstrap, so MatchDirector.Awake has already created the camera and set its own
    // frame cap; this then takes over pacing and destroys itself.
    sealed class GraphicsQualityBoot : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            // A headless server has no display to pace; leave the director's cap alone.
            if(Application.isBatchMode||SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return;
            new GameObject("Graphics quality").AddComponent<GraphicsQualityBoot>();
        }
        void Start()
        {
            var director=MatchDirector.Instance;
            GraphicsQuality.Apply(director&&director.Profile!=null?director.Profile:ProfileStore.Load());
            Destroy(gameObject);
        }
    }
}

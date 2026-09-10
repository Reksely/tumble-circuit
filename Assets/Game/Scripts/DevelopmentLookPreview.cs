#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TumbleCircuit
{
    // Explicit screenshot comparison only. No startup hook and no release build code.
    public static class DevelopmentLookPreview
    {
        public static void Apply(string look,Camera camera)
        {
            if(string.IsNullOrWhiteSpace(look)||string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TC_LOOK_PREVIEW")))return;
            look=(look??"").ToLowerInvariant();
            int mode=look=="clay"?1:look=="toon"?2:look=="dusk"?3:0;
            if(mode==0)throw new ArgumentException("Preview look must be clay, toon, or dusk.",nameof(look));
            Shader.SetGlobalFloat("_TCPreviewMode",mode);
            foreach(var renderer in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                FestivalPresentation.ApplyMaterials(renderer.transform);
            bool clay=mode==1,toon=mode==2;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=clay?new Color(.43f,.48f,.55f):toon?new Color(.37f,.42f,.57f):new Color(.28f,.36f,.56f);
            RenderSettings.ambientEquatorColor=clay?new Color(.33f,.34f,.39f):toon?new Color(.24f,.27f,.41f):new Color(.20f,.23f,.39f);
            RenderSettings.ambientGroundColor=clay?new Color(.26f,.23f,.26f):toon?new Color(.18f,.17f,.29f):new Color(.15f,.15f,.27f);
            RenderSettings.fogColor=clay?new Color(.67f,.77f,.82f):toon?new Color(.59f,.74f,.88f):new Color(.59f,.63f,.78f);
            foreach(var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) {
                if(light.type==LightType.Directional&&light.shadows!=LightShadows.None) {
                    light.intensity=clay?1.6f:toon?1.5f:1.8f;
                    light.color=clay?new Color(1,.94f,.85f):toon?new Color(1,.95f,.86f):new Color(1,.77f,.58f);
                    light.transform.rotation=Quaternion.Euler(clay?42:toon?48:28,-38,0);
                } else if(light.type==LightType.Directional) {
                    light.intensity=clay?.23f:toon?.08f:.17f;light.color=new Color(.64f,.77f,1);
                } else light.intensity=clay?3:toon?0:2;
            }
            if(RenderSettings.skybox) {
                // Runtime copy: source shader/material defaults are unchanged.
                var sky=RenderSettings.skybox;
                sky.SetColor("_Zenith",clay?new Color(.22f,.44f,.67f):toon?new Color(.19f,.43f,.78f):new Color(.25f,.30f,.54f));
                sky.SetColor("_Horizon",clay?new Color(.69f,.81f,.87f):toon?new Color(.66f,.84f,.96f):new Color(.86f,.71f,.65f));
                sky.SetColor("_Nadir",clay?new Color(.30f,.50f,.64f):toon?new Color(.31f,.52f,.74f):new Color(.38f,.39f,.60f));
            }
            var go=GameObject.Find("Explicit look preview");
            if(!go){go=new GameObject("Explicit look preview");if(camera)go.transform.SetParent(camera.transform,false);}
            var volume=go.GetComponent<Volume>()??go.AddComponent<Volume>();volume.isGlobal=true;volume.priority=1000;
            var owned=go.GetComponent<OwnedPresentationResources>()??go.AddComponent<OwnedPresentationResources>();
            var profile=owned.Profile;
            if(!profile){profile=ScriptableObject.CreateInstance<VolumeProfile>();owned.Profile=profile;volume.sharedProfile=profile;}
            foreach(var effect in profile.components)if(effect)UnityEngine.Object.Destroy(effect);profile.components.Clear();
            var tone=profile.Add<Tonemapping>(true);tone.mode.Override(TonemappingMode.Neutral);
            var color=profile.Add<ColorAdjustments>(true);color.postExposure.Override(clay?-.1f:toon?0:-.08f);
            color.contrast.Override(clay?9:toon?13:15);color.saturation.Override(clay?3:toon?12:6);
            var bloom=profile.Add<Bloom>(true);bloom.intensity.Override(clay?.025f:toon?0:.045f);bloom.threshold.Override(1.2f);
            if(camera)camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            Debug.Log("TC_LOOK_PREVIEW_APPLIED "+look);
        }
    }
}
#endif

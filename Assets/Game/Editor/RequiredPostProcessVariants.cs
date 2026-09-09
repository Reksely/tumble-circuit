using System.Collections.Generic;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace TumbleCircuit.Editor
{
    // The gameplay camera and its post-processing volume are created at runtime.
    // URP 17.0.4 stripped all 960 Metal fragment variants of UberPost in beta 1,
    // making MaterialLibrary.uber null and aborting every rendered frame on iOS.
    // Simulator exports can also remove the runtime character/surface forward
    // passes. Keep normal filtering unless it removes an entire required pass.
    // Incoming variants have already passed platform/settings filtering.
    internal static class RequiredPostProcessVariants
    {
        internal const string ShaderName="Hidden/Universal Render Pipeline/UberPost";
        internal static bool Required(Shader shader)=>shader.name==ShaderName||shader.name=="Tumble Circuit/Cloud Character"||shader.name=="Tumble Circuit/Garden Surface";
        internal static readonly Dictionary<(Shader,string,ShaderType),ShaderCompilerData[]> Captured=new();
    }

    internal sealed class CaptureRequiredPostProcessVariants:IPreprocessShaders
    {
        public int callbackOrder=>int.MinValue;
        public void OnProcessShader(Shader shader,ShaderSnippetData snippet,IList<ShaderCompilerData> variants)
        {
            if(!RequiredPostProcessVariants.Required(shader))return;
            var copy=new ShaderCompilerData[variants.Count];variants.CopyTo(copy,0);
            RequiredPostProcessVariants.Captured[(shader,snippet.passName,snippet.shaderType)]=copy;
        }
    }

    internal sealed class PreserveRequiredPostProcessVariants:IPreprocessShaders
    {
        public int callbackOrder=>int.MaxValue;
        public void OnProcessShader(Shader shader,ShaderSnippetData snippet,IList<ShaderCompilerData> variants)
        {
            var key=(shader,snippet.passName,snippet.shaderType);
            if(!RequiredPostProcessVariants.Captured.TryGetValue(key,out var captured))return;
            RequiredPostProcessVariants.Captured.Remove(key);
            if(variants.Count!=0)return;
            foreach(var variant in captured)variants.Add(variant);
            if(captured.Length>0)Debug.Log($"TC_REQUIRED_POST_PROCESS: retained {captured.Length} {snippet.shaderType} variants of {shader.name}");
        }
    }
}

Shader "TumbleCircuit/PrismLight"
{
    Properties { _BaseColor("Light color",Color)=(1,1,1,1) _Glow("Glow",Range(0,2))=.35 }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _Glow;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; };
            struct Varyings { float4 positionCS:SV_POSITION; };
            Varyings vert(Attributes input) { Varyings output;output.positionCS=TransformObjectToHClip(input.positionOS.xyz);return output; }
            half4 frag(Varyings input):SV_Target { return half4(_BaseColor.rgb*(1+_Glow),_BaseColor.a); }
            ENDHLSL
        }
    }
}

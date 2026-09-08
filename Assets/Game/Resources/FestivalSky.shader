Shader "TumbleCircuit/FestivalSky"
{
    Properties { _Zenith("Zenith",Color)=(.16,.43,.72,1) _Horizon("Horizon",Color)=(.77,.89,.92,1) _Nadir("Below",Color)=(.32,.55,.69,1) }
    SubShader {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 ray:TEXCOORD0; };
            half4 _Zenith,_Horizon,_Nadir;
            Varyings vert(Attributes input) { Varyings o; o.positionCS=TransformObjectToHClip(input.positionOS.xyz);o.ray=input.positionOS.xyz;return o; }
            half4 frag(Varyings input):SV_Target {
                float3 ray=normalize(input.ray);float h=ray.y;
                half3 color=h>0?lerp(_Horizon.rgb,_Zenith.rgb,pow(saturate(h),.65)):lerp(_Horizon.rgb,_Nadir.rgb,saturate(-h*2));
                float sun=pow(saturate(dot(ray,normalize(float3(-.6,.6,-.5)))),160);
                return half4(color+sun*half3(.3,.22,.1),1);
            }
            ENDHLSL
        }
    }
}

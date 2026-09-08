Shader "Tumble Circuit/Garden Feedback"
{
    Properties { _Shape("Dust or star",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Shape;
            CBUFFER_END
            struct A {float4 p:POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;};
            struct V {float4 p:SV_POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;half fog:TEXCOORD1;};
            V Vert(A i){V o;o.p=TransformObjectToHClip(i.p.xyz);o.uv=i.uv;o.color=i.color;o.fog=ComputeFogFactor(o.p.z);return o;}
            half4 Frag(V i):SV_Target
            {
                float2 p=i.uv*2-1;float radius=length(p);
                float edge=_Shape<.5?.88:.63+.25*cos(atan2(p.y,p.x)*5);
                float softness=_Shape<.5?.32:max(fwidth(radius)*1.5,.025);
                float alpha=1-smoothstep(edge-softness,edge,radius);
                float scene=LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.p)),_ZBufferParams);
                float own=LinearEyeDepth(i.p.z,_ZBufferParams);
                alpha*=saturate((scene-own)/.18);
                half3 color=i.color.rgb*lerp(.88,1,saturate(i.uv.y+.25));
                return half4(MixFog(color,i.fog),i.color.a*alpha);
            }
            ENDHLSL
        }
    }
}

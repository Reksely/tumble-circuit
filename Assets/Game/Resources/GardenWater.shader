Shader "Tumble Circuit/Garden Water"
{
    Properties { _BaseColor("Deep pond",Color)=(.06,.48,.57,1) _ShallowColor("Shallows",Color)=(.24,.76,.66,1) _ShoreFade("Center XZ and fade radii",Vector)=(0,0,35,70) }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-100" }
        Pass {
            Tags { "LightMode"="UniversalForwardOnly" }
            ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor,_ShallowColor;float4 _ShoreFade;
            CBUFFER_END
            struct A {float4 p:POSITION;};
            struct V {float4 p:SV_POSITION;float3 world:TEXCOORD0;half fog:TEXCOORD1;};
            V Vert(A i){V o;o.world=TransformObjectToWorld(i.p.xyz);o.p=TransformWorldToHClip(o.world);o.fog=ComputeFogFactor(o.p.z);return o;}
            half4 Frag(V i):SV_Target {
                float2 uv=GetNormalizedScreenSpaceUV(i.p);
                float depth=LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams)-LinearEyeDepth(i.p.z,_ZBufferParams);
                float t=_Time.y;
                float wave=sin(i.world.x*1.8+i.world.z*.55+t*.8)+sin(i.world.z*2.1-i.world.x*.35-t*.6);
                half3 n=normalize(half3(cos(i.world.x*1.8+i.world.z*.55+t*.8)*.055,1,cos(i.world.z*2.1-i.world.x*.35-t*.6)*.045));
                half3 view=GetWorldSpaceNormalizeViewDir(i.world);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 c=lerp(_ShallowColor.rgb,_BaseColor.rgb,saturate(depth*.12));
                c*=.96+wave*.007;
                half fresnel=pow(1-saturate(dot(n,view)),4);
                c=lerp(c,half3(.68,.87,.91),fresnel*.76);
                float ripple=pow(saturate(sin(i.world.x*1.7+sin(i.world.z*.7+t*.12)*1.8+t*.4)
                    *sin(i.world.z*2.3+sin(i.world.x*.5)*1.5-t*.25)),12);
                c+=ripple*.008;
                float foam=(1-smoothstep(.10,1.35,depth))*(.84+.16*sin(i.world.x*2.5+i.world.z*1.5+t*.65));
                float caustic=pow(saturate(sin(i.world.x*1.1+i.world.z*.8+t*.35)*sin(i.world.z*1.25-i.world.x*.6-t*.28)),8);
                c+=half3(.22,.44,.35)*caustic*.18*(1-saturate(depth*.18));
                c=lerp(c,half3(.91,.98,.94),saturate(foam)*.8);
                half spec=pow(saturate(dot(n,normalize(view+sun.direction))),90);
                c+=sun.color*spec*.22*sun.shadowAttenuation;
                c*=lerp(.77,1,sun.shadowAttenuation);
                float horizon=1-smoothstep(_ShoreFade.z,_ShoreFade.w,length(i.world.xz-_ShoreFade.xy));
                return half4(MixFog(c,i.fog),horizon);
            }
            ENDHLSL
        }
    }
}

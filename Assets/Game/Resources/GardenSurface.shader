Shader "Tumble Circuit/Garden Surface"
{
    Properties
    {
        [MainColor] _BaseColor("Body color", Color) = (1,0.58,0.33,1)
        _ShadeColor("Soft shadow tint", Color) = (0.82,0.87,0.97,1)
        _RimColor("Warm edge light", Color) = (1,0.87,0.76,1)
        _AccentColor("Secondary color", Color) = (.6,.75,.3,1)
        _Kind("Surface type", Float) = 0
        _DetailStrength("Surface grain", Range(0,1)) = 1
        _CliffColor("Exposed bank", Color) = (.38,.43,.34,1)
        _Wrap("Light wrap", Range(0,1)) = 0.35
        _Rim("Edge softness", Range(0,0.3)) = 0.09
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _ShadeColor, _RimColor, _AccentColor, _CliffColor;
            half _Kind, _DetailStrength;
            half _Wrap, _Rim;
        CBUFFER_END
        // C is the normal look; explicit development previews override modes 1/2.
        float _TCPreviewMode;
        struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; half3 normalWS:TEXCOORD1; half fog:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
        Varyings Vert(Attributes input)
        {
            Varyings output;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            VertexPositionInputs position=GetVertexPositionInputs(input.positionOS.xyz);
            if(_Kind>2.5&&_Kind<3.5) {
                position.positionWS.x+=sin(position.positionWS.z*1.3+_Time.y*1.6)*.045;
                position.positionCS=TransformWorldToHClip(position.positionWS);
            }
            output.positionCS=position.positionCS; output.positionWS=position.positionWS;
            output.normalWS=TransformObjectToWorldNormal(input.normalOS);
            output.fog=ComputeFogFactor(position.positionCS.z);
            return output;
        }
        float Hash(float2 p) {return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
        float Noise(float2 p) {
            float2 i=floor(p), f=frac(p);f=f*f*(3-2*f);
            return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);
        }
        half3 Surface(float3 p,half3 n) {
            // Fade detail below the pixel footprint instead of letting fine grain
            // crawl across grass/decks when a phone camera moves.
            float footprint=max(length(ddx(p.xz)),length(ddy(p.xz)));
            float detailVisibility=1-smoothstep(.04,.18,footprint);
            float broad=Noise(p.xz*.28),fine=lerp(.5,Noise(p.xz*5),detailVisibility);
            half3 c=lerp(_BaseColor.rgb,_AccentColor.rgb,broad);
            if(_Kind<.5) {
                c*=lerp(1,.87+fine*.20,_DetailStrength);
                half3 rock=_CliffColor.rgb*lerp(1,0.85+Noise(p.xy*1.3)*.3,_DetailStrength);
                c=lerp(rock,c,smoothstep(.28,.8,n.y));
            } else if(_Kind<1.5) {
                float2 cell=floor((p.xz+float2(8,9))*.5);
                float2 edge=min(frac((p.xz+float2(8,9))*.5),1-frac((p.xz+float2(8,9))*.5));
                float edgeDistance=min(edge.x,edge.y);
                float seam=1-smoothstep(.008,.018+fwidth(edgeDistance),edgeDistance);
                c*=.95+Hash(cell)*.08+fine*.012;
                c=lerp(c,_CliffColor.rgb*.75,seam*.24);
            } else if(_Kind<2.5) {
                c*=.87+Noise(p.xz*.8+p.y)*.18;
                c*=.96+.04*sin(p.y*16+Noise(p.xz)*3);
            } else if(_Kind<3.5) c*=lerp(1,.86+Noise(p.xz*1.4)*.12+max(0,n.y)*.12,_DetailStrength);
            else if(_Kind<4.5) {
                float phase=p.z*110+sin(p.x*.7)*2+Noise(p.xz*4)*1.5;
                float grainVisibility=1-smoothstep(1.5,5.5,fwidth(phase));
                float grain=.5+sin(phase)*.5*grainVisibility;
                c=lerp(_BaseColor.rgb,_AccentColor.rgb,Hash(float2(floor(p.z+.5),0))*.7);
                c*=.91+grain*.07+Noise(p.xz*3)*.06;
            } else if(_Kind<5.5) c*=.96+fine*.035+Noise(p.xz*.7)*.025;
            else {
                // Concentric inlaid markings clarify the circular playable floor.
                float radius=length(p.xz),aa=max(fwidth(radius),.012);
                float rim=1-smoothstep(.035,.07+aa,min(abs(radius-7.8),abs(radius-4.8)));
                c=lerp(_BaseColor.rgb,_AccentColor.rgb,smoothstep(2,8.5,radius));
                c=lerp(c,half3(.97,.93,.78),rim*.6);
                c*=.97+fine*.035;
            }
            return c;
        }
        half3 SoftLight(Light light, half3 normal)
        {
            half ndl=dot(normal,light.direction);
            half wrap=saturate((ndl+_Wrap)/(1+_Wrap));
            if(_TCPreviewMode>0.5&&_TCPreviewMode<1.5)wrap=saturate((ndl+.14)/1.14);
            if(_TCPreviewMode>1.5&&_TCPreviewMode<2.5) {
                half aa=max(fwidth(ndl),.008);
                wrap=.13+.43*smoothstep(.10-aa,.10+aa,ndl)+.44*smoothstep(.64-aa,.64+aa,ndl);
            }
            return light.color*wrap*light.distanceAttenuation*light.shadowAttenuation;
        }
        ENDHLSL
        Pass
        {
            Name "Soft Forward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            half4 Frag(Varyings input):SV_Target
            {
                half3 normal=normalize(input.normalWS);
                half3 view=GetWorldSpaceNormalizeViewDir(input.positionWS);
                Light main=GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 light=SoftLight(main,normal);
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData=(InputData)0;
                inputData.positionWS=input.positionWS;
                inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(input.positionCS);
                #if USE_FORWARD_PLUS
                [loop] for(uint lightIndex=0;lightIndex<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS);lightIndex++)
                {
                    FORWARD_PLUS_SUBTRACTIVE_LIGHT_CHECK
                    light+=SoftLight(GetAdditionalLight(lightIndex,input.positionWS,half4(1,1,1,1)),normal);
                }
                #endif
                uint count=GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    light+=SoftLight(GetAdditionalLight(lightIndex,input.positionWS,half4(1,1,1,1)),normal);
                LIGHT_LOOP_END
                #endif
                AmbientOcclusionFactor ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(input.positionCS));
                half3 ambient=max(SampleSH(normal),half3(.16,.18,.22))*ao.indirectAmbientOcclusion;
                light*=ao.directAmbientOcclusion;
                half3 color=Surface(input.positionWS,normal)*(ambient*_ShadeColor.rgb+light*0.68);
                half edge=pow(1-saturate(dot(normal,view)),3)*_Rim;
                edge*=_TCPreviewMode>.5&&_TCPreviewMode<1.5?.25:_TCPreviewMode>1.5&&_TCPreviewMode<2.5?.10:.45;
                color+=_RimColor.rgb*edge*saturate(dot(normal,main.direction)*0.5+0.5);
                return half4(MixFog(color,input.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection, _LightPosition;
            float4 ShadowVert(Attributes input):SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 position=TransformObjectToWorld(input.positionOS.xyz);
                float3 normal=TransformObjectToWorldNormal(input.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 direction=normalize(_LightPosition-position);
                #else
                float3 direction=_LightDirection;
                #endif
                float4 clip=TransformWorldToHClip(ApplyShadowBias(position,normal,direction));
                #if UNITY_REVERSED_Z
                clip.z=min(clip.z,UNITY_NEAR_CLIP_VALUE*clip.w);
                #else
                clip.z=max(clip.z,UNITY_NEAR_CLIP_VALUE*clip.w);
                #endif
                return clip;
            }
            half4 DepthFrag():SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            half4 DepthFrag(Varyings input):SV_Target { return input.positionCS.z; }
            ENDHLSL
        }
    }
}

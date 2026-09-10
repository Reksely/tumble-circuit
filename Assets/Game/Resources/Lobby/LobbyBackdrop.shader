Shader "Tumble Circuit/Lobby Backdrop"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            ZWrite On Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes {float4 positionOS:POSITION;float2 uv:TEXCOORD0;};
            struct Varyings {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;};
            Varyings Vert(Attributes input){Varyings o;o.positionCS=TransformObjectToHClip(input.positionOS.xyz);o.uv=input.uv;o.world=TransformObjectToWorld(input.positionOS.xyz);return o;}
            half4 Frag(Varyings input):SV_Target
            {
                float2 uv=input.uv;
                half3 color=lerp(half3(.055,.53,.64),half3(.035,.25,.47),smoothstep(.30,.74,uv.y));
                float glow=exp(-dot((uv-float2(.5,.43))*float2(5,4),(uv-float2(.5,.43))*float2(5,4)));
                color+=half3(.035,.13,.13)*glow;
                float2 tile=uv*float2(30,18);tile.x+=fmod(floor(tile.y),2)*.5;
                float2 p=frac(tile)-.5;
                float cloud=min(length(p-float2(-.12,-.01))-.12,min(length(p-float2(.02,.08))-.15,length(p-float2(.14,-.01))-.11));
                float motif=(1-smoothstep(-.01,.015,cloud))*.045;
                // A soft studio contact patch at the projected foot plane. It lives in
                // the backdrop without requiring another transparent render pass.
                float2 contact=(input.world.xy-float2(2.3,-1.02))/float2(1.95,.30);
                float contactShade=exp(-dot(contact,contact)*2.2)*.24;
                return half4((color+motif)*(1-contactShade),1);
            }
            ENDHLSL
        }
    }
}

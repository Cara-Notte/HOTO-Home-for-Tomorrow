Shader "Hoto/Storm Cloud Light"
{
    Properties
    {
        [PerRendererData] _MainTex ("Painted clouds", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off
        Blend OneMinusDstColor One
        ColorMask RGB
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _StrikeLights[3];
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 world : TEXCOORD1; };
            Varyings Vert(float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(vertex.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.world = world.xy;
                o.uv = uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half coverage = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a;
                float bloom = 0;
                [unroll] for (int n = 0; n < 3; n++)
                {
                    float2 offset = (i.world - _StrikeLights[n].xy) * float2(.46, 1.35);
                    bloom = max(bloom, _StrikeLights[n].z * exp2(-dot(offset, offset)));
                }
                return half4(half3(.74, .85, 1) * (coverage * bloom), 1);
            }
            ENDHLSL
        }
    }
}

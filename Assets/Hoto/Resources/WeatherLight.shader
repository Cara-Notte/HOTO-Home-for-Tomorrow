Shader "Hoto/Weather Light"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _LightColor ("Light tint", Color) = (1, .84, .54, 1)
        [HideInInspector] _OutdoorLightSource ("Outdoor light source", Vector) = (0, 0, 0, 0)
        _Strength ("Light intensity", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest Always
        // Screen blend preserves the scene's highlights and colours the surfaces under each shaft.
        Blend OneMinusDstColor One
        ColorMask RGB
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma require integers
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Strength;
                half4 _LightColor;
                float4 _OutdoorLightSource;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float2 worldXY : TEXCOORD0; };
            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.worldXY = GetAbsolutePositionWS(positionWS).xy;
                return o;
            }

            float OpeningAlongRay(float distance, int ray)
            {
                uint2 cell = asuint(int2(ray, (int)floor(distance)));
                return lerp(GenerateHashedRandomFloat(cell), GenerateHashedRandomFloat(cell + uint2(0, 1)),
                    smoothstep(0, 1, frac(distance)));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // Every ray has one distant origin. Points along it share the same intercept at y = 0.
                float2 source = _OutdoorLightSource.xy;
                float2 p = i.worldXY;
                float groundX = source.x + (p.x - source.x) * source.y / max(source.y - p.y, 1);
                // The mapping stays increasing, so openings keep their order across the entire map.
                float aperture = .36 * groundX + .31 * sin(.45 * groundX + .7) + .23 * sin(.39 * groundX - 1.6) + 3.6;
                int ray = (int)floor(aperture);
                float center = .32 + .36 * GenerateHashedRandomFloat(asuint(int2(ray, 9)));
                float side = frac(aperture) - center;
                float across = abs(side) / (side < 0 ? center : 1 - center);

                // Modulate width and brightness along each ray without moving its centerline.
                float seed = GenerateHashedRandomFloat(asuint(int2(ray, 37)));
                float travel = length(p - source) * (.57 + .26 * seed) + 12 * seed + 6;
                float broad = OpeningAlongRay(travel, ray + 31);
                float detail = OpeningAlongRay(1.82 * travel + 4.7, ray + 82);
                float opening = smoothstep(.24, .78, lerp(broad, detail, .28));
                float width = .65 + .34 * opening;
                float sky = smoothstep(3.3, 6.1, p.y);
                float light = .82 * opening * (1 - smoothstep(.02, width, across)) * lerp(1, .62, sky);
                return half4(_LightColor.rgb * (light * _Strength), 1);
            }
            ENDHLSL
        }
    }
}

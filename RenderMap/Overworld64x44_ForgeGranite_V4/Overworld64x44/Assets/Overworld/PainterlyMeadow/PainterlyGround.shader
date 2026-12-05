Shader "Foothill/PainterlyGround"
{
    Properties
    {
        _MapBounds ("Map Origin XY and Size XY", Vector) = (0, 0, 64, 44)
        _CanopyMask ("H1 Canopy Mask", 2D) = "white" {}
        _CanopyBounds ("Canopy Origin XY and Size XY", Vector) = (22, 0, 22, 44)
        [Toggle] _UseCanopyMask ("Use H1 Canopy Mask", Float) = 0
        _DetailTex ("Grass Detail", 2D) = "white" {}
        _MeadowVariations ("Grass Density and Color", 2D) = "gray" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "MeadowShade.hlsl"

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 world : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_DetailTex);
            SAMPLER(sampler_DetailTex);
            TEXTURE2D(_MeadowVariations);
            SAMPLER(sampler_MeadowVariations);

            TEXTURE2D(_CanopyMask);
            SAMPLER(sampler_CanopyMask);

            CBUFFER_START(UnityPerMaterial)
                float4 _CanopyBounds;
                float _UseCanopyMask;
                float4 _MapBounds;
                half4 _Color;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                Varyings output = (Varyings)0;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.world = TransformObjectToWorld(input.positionOS).xy;
                output.color = input.color * _Color * unity_SpriteColor;
                return output;
            }

            float2 Offset(float2 cell)
            {
                float3 hash = frac(float3(cell.x, cell.y, cell.x) * float3(0.1031, 0.1030, 0.0973));
                hash += dot(hash, hash.yzx + 33.33);
                return frac((hash.xx + hash.yz) * hash.zy);
            }

            half3 SampleGrass(float2 uv, float2 cell)
            {
                // Use whole source pixels so blending preserves the sharp blades.
                float2 offset = floor(256.0 * Offset(cell + 12.7)) / 256.0;
                return SAMPLE_TEXTURE2D(_DetailTex, sampler_DetailTex, uv + offset).rgb;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half coverage = input.color.a;
                half droopShade = 0;
                if (_UseCanopyMask > .5)
                {
                    float2 canopyUV = (input.world - _CanopyBounds.xy) / max(_CanopyBounds.zw, float2(.001, .001));
                    half2 cap = SAMPLE_TEXTURE2D(_CanopyMask, sampler_CanopyMask, canopyUV).rg;
                    coverage *= cap.r;
                    droopShade = cap.g;
                    clip(coverage - .003);
                }
                float2 uv = input.world / 8.0;
                float2 grid = input.world / float2(4.7, 5.9);
                float2 cell = floor(grid);
                float2 blend = smoothstep(0.15, 0.85, frac(grid));
                float4 weight = float4((1.0 - blend.x) * (1.0 - blend.y),
                    blend.x * (1.0 - blend.y), (1.0 - blend.x) * blend.y, blend.x * blend.y);
                half3 grass = SampleGrass(uv, cell) * weight.x
                    + SampleGrass(uv, cell + float2(1, 0)) * weight.y
                    + SampleGrass(uv, cell + float2(0, 1)) * weight.z
                    + SampleGrass(uv, cell + 1) * weight.w;

                // Keep transition areas from losing blade contrast as samples overlap.
                half3 meanGrass = half3(0.316, 0.420, 0.240);
                half3 base = meanGrass + (grass - meanGrass) * rsqrt(dot(weight, weight));
                float2 terrainUV = (input.world - _MapBounds.xy) / max(_MapBounds.zw, float2(.001, .001));
                half3 variations = SAMPLE_TEXTURE2D(_MeadowVariations, sampler_MeadowVariations, terrainUV).rgb;
                half3 tint = lerp(half3(0.82, 0.92, 0.98), half3(1.01, 0.99, 0.88), variations.b);
                half3 grassColor = base * tint * lerp(0.91, 1.03, variations.r);
                grassColor *= lerp(half3(1, 1, 1), half3(0.80, 0.89, 0.91), variations.g);
                grassColor *= lerp(half3(1, 1, 1), half3(.74, .86, .62), droopShade);
                return half4(ShadeMeadow(grassColor * input.color.rgb, input.world), coverage);
            }
            ENDHLSL
        }
    }
}

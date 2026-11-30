Shader "RenderMap/2D/Layer1EarthV1Lit"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _V1Base ("V1 Base Earth (#C28E44)", Color) = (0.760784, 0.556863, 0.266667, 1)
        _V1Light ("V1 Light Cluster (#CA974C)", Color) = (0.792157, 0.592157, 0.298039, 1)
        _V1Warm ("V1 Warm Cluster (#B8843C)", Color) = (0.721569, 0.517647, 0.235294, 1)
        _PPU ("Pixels Per Unit", Float) = 32.0
        _Color ("Tint", Color) = (1,1,1,1)
        _MaskTex ("Light Mask", 2D) = "white" {}
        _NormalMap ("Normal Map", 2D) = "bump" {}
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode"="Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 color : COLOR;
                float2 worldXY : TEXCOORD2;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_MaskTex);
            SAMPLER(sampler_MaskTex);
            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _V1Base;
                half4 _V1Light;
                half4 _V1Warm;
                float _PPU;
            CBUFFER_END

            float hash21(float2 p, float seed)
            {
                p = frac(p * float2(0.1031, 0.1030) + seed * 0.0137);
                p += dot(p, p.yx + 33.33);
                return frac((p.x + p.y) * p.x);
            }

            float vNoise(float2 p, float seed)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash21(i, seed);
                float b = hash21(i + float2(1.0, 0.0), seed);
                float c = hash21(i + float2(0.0, 1.0), seed);
                float d = hash21(i + float2(1.0, 1.0), seed);
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                SetUpSpriteInstanceProperties();

                float3 posWS = TransformObjectToWorld(input.positionOS);
                o.positionCS = TransformWorldToHClip(posWS);
                o.uv = input.uv;
                o.lightingUV = half2(ComputeScreenPos(o.positionCS / o.positionCS.w).xy);
                o.color = input.color * _Color * unity_SpriteColor;
                o.worldXY = posWS.xy;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                if (tex.a < 0.02)
                    discard;

                half3 rgb = tex.rgb;

                // Match ONLY pure V1 base earth pixels (#C28E44 / #CA974C / #B8843C) so rocks, AO & grass stay untouched!
                float d0 = length(rgb - _V1Base.rgb);
                float d1 = length(rgb - _V1Light.rgb);
                float d2 = length(rgb - _V1Warm.rgb);
                if (min(d0, min(d1, d2)) < 0.025)
                {
                    float2 px = floor(input.worldXY * _PPU);
                    float2 bpx = floor(px * 0.5) * 2.0;
                    float n = vNoise(bpx * float2(0.045, 0.055), 211.0) * 0.58
                            + vNoise(bpx * float2(0.115, 0.130), 223.0) * 0.28
                            + vNoise(px * 0.24, 229.0) * 0.14;
                    if (n > 0.59)
                        rgb = _V1Light.rgb;
                    else if (n < 0.42)
                        rgb = _V1Warm.rgb;
                    else
                        rgb = _V1Base.rgb;
                }

                half4 lightMask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, input.uv);
                half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv));

                SurfaceData2D surfaceData;
                InputData2D inputData;
                InitializeSurfaceData(rgb * input.color.rgb, tex.a * input.color.a, lightMask, normalTS, surfaceData);
                InitializeInputData(input.uv, input.lightingUV, inputData);
                return CombinedShapeLightShared(surfaceData, inputData);
            }
            ENDHLSL
        }
    }
}

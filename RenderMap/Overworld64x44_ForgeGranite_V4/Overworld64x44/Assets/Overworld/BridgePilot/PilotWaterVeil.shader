Shader "Foothill/PilotWaterVeil"
{
    Properties
    {
        _MapBounds ("Map Origin XY and Size XY", Vector) = (0, 0, 64, 44)
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        _RiverProfile ("River Flow Profile", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };
            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
                float2 world : TEXCOORD2;
            };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _MapBounds;
                half4 _Color;
            CBUFFER_END
            #include "../Daylight/Daylight.hlsl"

            TEXTURE2D(_RiverProfile);
            SAMPLER(sampler_RiverProfile);
            float4 _MeadowRiverMotion;

            Varyings Vert(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonUnlitVertex(input);
                output.color = input.color * _Color * unity_SpriteColor;
                output.world = TransformObjectToWorld(input.positionOS).xy;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = CommonUnlitFragment(input, input.color);
                float2 world = input.world;
                float northToSouth = saturate((_MapBounds.y + _MapBounds.w - world.y) / max(.001, _MapBounds.w));
                float4 profile = SAMPLE_TEXTURE2D(_RiverProfile, sampler_RiverProfile, float2(.5, northToSouth));
                float lateral = world.x - profile.x;
                float reach = profile.y;
                float bankDistance = (lateral < 0 ? profile.z : profile.w) - abs(lateral);
                float openWater = smoothstep(.035, .45, bankDistance);
                float clock = _MeadowRiverMotion.x * 6.2831853;

                // Two staggered wave trains follow distance along the river's centerline.
                float shape = DaylightNoise(float2(lateral * 1.28 + 3.4, reach * .86));
                float phase = reach * 5.1 - clock + shape * 3.8 + lateral * .60;
                float shortPhase = reach * 10.3 - clock * 2.0 - shape * 4.4 - lateral * .77;
                float first = sin(phase);
                float shortWave = sin(shortPhase);
                float sections = DaylightNoise(float2(lateral * 2.0 + 11.4, reach * 1.47 + 6.2));
                float crest = smoothstep(.61, .97, first) * smoothstep(.29, .76, sections);
                float surface = (first * .56 + shortWave * .28) * (.43 + sections * .57);
                float wave = surface * _MeadowRiverMotion.y * openWater;

                half sun = SunPatches(world) * _FoothillSun.a;
                half rippleCrest = saturate(crest * _MeadowRiverMotion.y);
                half waveLight = max(0, wave) * .24 + rippleCrest * .19 * sun;
                half waveShade = max(0, -wave) * .20;
                half glint = smoothstep(.94,.999,first) * smoothstep(.47,.78,sections) * sun * .34 * _MeadowRiverMotion.z;
                half3 upper = lerp(half3(.17,.43,.42), half3(.65,.83,.69), saturate(rippleCrest * sun));
                half3 highlight = lerp(upper,_FoothillSun.rgb*.86,glint);
                half3 tint = lerp(highlight,half3(.022,.15,.16),waveShade/(waveLight+waveShade+.001));
                half alpha = color.a * openWater * (.10 + waveLight + waveShade + glint);
                return half4(tint,alpha);
            }
            ENDHLSL
        }
    }
}

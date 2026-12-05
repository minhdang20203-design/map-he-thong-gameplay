Shader "Foothill/Wind Grass Overlay"
{
    Properties
    {
        _MapBounds ("Map Origin XY and Size XY", Vector) = (0, 0, 64, 44)
        _BankClear ("River Shelf Grass Clearance", 2D) = "black" {}
        _BankTrim ("Low Grass at Bank Lip", 2D) = "black" {}
        [Toggle] _Foreground ("Draw Around Player Feet", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../PainterlyMeadow/MeadowShade.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _MapBounds;
                float _Foreground;
            CBUFFER_END

            float4 _MeadowWind;
            float4 _MeadowWindPlayer;

            struct Attributes
            {
                float3 position : POSITION;
                float2 root : TEXCOORD0;
                float3 blade : TEXCOORD1;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 world : TEXCOORD0;
                float2 root : TEXCOORD1;
                float side : TEXCOORD2;
                float blossom : TEXCOORD3;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.position);
                float2 root = TransformObjectToWorld(float3(input.root, 0)).xy;
                float height = saturate((world.y - root.y) / .45);
                float curvature = input.blade.x * input.blade.x;
                float time = _MeadowWind.x * 1.5707963;
                float wave = sin(dot(root, float2(.83, .46)) - time);
                float ripple = sin(dot(root, float2(-1.38, .67)) - time * 2);
                float gust = (.028 + height * .105) * (wave + .28 * ripple) * _MeadowWind.y;

                float2 away = root - _MeadowWindPlayer.xy;
                float distanceToPlayer = length(away);
                float push = (1 - smoothstep(.08, .73, distanceToPlayer)) * _MeadowWindPlayer.z;
                float2 displacement = away / max(distanceToPlayer, .14) * push * .21;
                displacement.y -= push * .047;
                world.xy += (float2(gust, -.012 * wave) + displacement) * curvature;
                output.position = TransformWorldToHClip(world);
                output.world = world.xy;
                output.root = root;
                output.side = input.blade.y;
                output.blossom = input.blade.z;
                output.color = input.color;
                return output;
            }

            TEXTURE2D(_BankClear);
            SAMPLER(sampler_BankClear);
            TEXTURE2D(_BankTrim);
            SAMPLER(sampler_BankTrim);

            half4 Frag(Varyings input) : SV_Target
            {
                float2 actor = _MeadowWindPlayer.xy;
                // Move just the hairs on the camera side of the player's feet to the foreground pass.
                float acrossFeet = 1 - smoothstep(.20, .34, abs(input.world.x - actor.x));
                float feetHeight = 1 - smoothstep(.14, .265, input.world.y - actor.y);
                float rootsInFront = smoothstep(.01, .12, actor.y - input.root.y);
                float nearFeet = 1 - smoothstep(.27, .60, distance(input.root, actor));
                float front = acrossFeet * feetHeight * rootsInFront * nearFeet * _MeadowWindPlayer.z;
                float layerWeight = lerp(1 - front, front, _Foreground);
                float edge = 1 - smoothstep(1 - clamp(fwidth(input.side) * .44, .12, .64), 1, abs(input.side));
                float2 uv = (input.root - _MapBounds.xy) / max(_MapBounds.zw, float2(.001, .001));
                half clear = SAMPLE_TEXTURE2D(_BankClear, sampler_BankClear, uv).r;
                half trim = SAMPLE_TEXTURE2D(_BankTrim, sampler_BankTrim, uv).r;
                half grassOnly = 1 - step(.5, input.blossom);
                half alpha = input.color.a * edge * layerWeight * (1 - smoothstep(.12, .81, clear));
                alpha *= 1 - grassOnly * trim * .93;
                clip(alpha - .024);
                if (input.blossom > .5)
                {
                    half glow = SunPatches(input.world) * _FoothillSun.a;
                    half3 tint = _FoothillAmbient.rgb + glow * lerp(half3(1, 1, 1), _FoothillSun.rgb, .31) * .59;
                    return half4(saturate(input.color.rgb * tint + .012 * glow), alpha);
                }
                return half4(ShadeMeadow(input.color.rgb, input.world), alpha);
            }
            ENDHLSL
        }
    }
}

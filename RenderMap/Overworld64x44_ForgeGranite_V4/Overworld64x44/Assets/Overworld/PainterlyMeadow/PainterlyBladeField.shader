Shader "Foothill/PainterlyBladeField"
{
    Properties
    {
        _MapBounds ("Map Origin XY and Size XY", Vector) = (0, 0, 64, 44)
        _BankClear ("River Shelf Grass Clearance", 2D) = "black" {}
        _BankTrim ("Low Grass at Bank Lip", 2D) = "black" {}
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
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
            #include "MeadowShade.hlsl"

            Varyings Vert(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonUnlitVertex(input);
                output.color = input.color * _Color * unity_SpriteColor;
                output.world = TransformObjectToWorld(input.positionOS).xy;
                return output;
            }

            TEXTURE2D(_BankClear);
            SAMPLER(sampler_BankClear);
            TEXTURE2D(_BankTrim);
            SAMPLER(sampler_BankTrim);

            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = CommonUnlitFragment(input, input.color);
                float2 uv = (input.world - _MapBounds.xy) / max(_MapBounds.zw, float2(.001, .001));
                half clear = SAMPLE_TEXTURE2D(_BankClear, sampler_BankClear, uv).r;
                half trim = SAMPLE_TEXTURE2D(_BankTrim, sampler_BankTrim, uv).r;
                return half4(ShadeMeadow(color.rgb, input.world), color.a * (1 - clear * .98) * (1 - trim * .92));
            }
            ENDHLSL
        }
    }
}

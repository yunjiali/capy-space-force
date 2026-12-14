// The scrolling procedural backdrop of a world (maths in CzfBackdrop.hlsl). One quad behind everything.
Shader "CZF/Backdrop"
{
    Properties { }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Background" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Backdrop"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CzfCommon.hlsl"
            #include "CzfBackdrop.hlsl"

            float _CZF_Time;
            float4 _CZF_Quality;
            float4 _CZF_Backdrop;       // x = style, y = scroll distance, z = brightness, w = zen blend 0..1
            float4 _CZF_SkyTop;
            float4 _CZF_SkyBottom;
            float4 _CZF_Ground;
            float4 _CZF_Accent;
            float4 _CZF_Fog;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 uv0 : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 world : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.world = v.uv0.xy;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float3 c = czf_backdrop(int(_CZF_Backdrop.x + 0.5), i.world, _CZF_Backdrop.y, _CZF_Time, _CZF_SkyTop.rgb, _CZF_SkyBottom.rgb, _CZF_Ground.rgb, _CZF_Accent.rgb, _CZF_Fog.rgb, _CZF_Quality.x);
                // Zen Mode: the world calms — colours soften towards a warm, dimmer tone so the golden effects sing
                float g = czf_luma(c);
                float3 zen = lerp(czf_v3(g), float3(1.0, 0.85, 0.6) * g, 0.6) * 0.6;
                c = lerp(c, zen, _CZF_Backdrop.w);
                // the combat lane keeps its exact width everywhere; outside it (landscape displays) the backdrop is dimmed
                float outside = smoothstep(4.5, 4.62, abs(i.world.x));
                c *= lerp(1.0, 0.32, outside);
                return float4(c * _CZF_Backdrop.z, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}

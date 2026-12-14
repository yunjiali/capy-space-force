// Every batched 2D shape: hostile bullets, friendly shots, particles, lasers, arcs and zones (maths in CzfShapes.hlsl).
// Vertex data (written by the renderers in Scripts/Game/Rendering):
//   uv0 = local x, local y, mode * 64 + kind, param          uv1 = colour (rgb, a)
//   uv2 = second colour, or size / length data                 uv3 = mode specific (see frag)
Shader "CZF/Shapes"
{
    Properties { }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Shapes"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CzfCommon.hlsl"
            #include "CzfShapes.hlsl"

            float _CZF_Time;
            float4 _CZF_BulletStyle;    // outline width multiplier, glow multiplier, high contrast (0/1), unused
            float4 _CZF_Quality;        // x = quality level 0..2, y = glow scale

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
                float4 uv2 : TEXCOORD2;
                float4 uv3 : TEXCOORD3;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
                float4 uv2 : TEXCOORD2;
                float4 uv3 : TEXCOORD3;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv0 = v.uv0;
                o.uv1 = v.uv1;
                o.uv2 = v.uv2;
                o.uv3 = v.uv3;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                int code = int(i.uv0.z + 0.5);
                int mode = code / 64;
                int kind = code - mode * 64;
                float2 p = i.uv0.xy;
                float4 c;
                if (mode == 0)
                {
                    // hostile bullet: uv3.x = flicker phase
                    c = czf_bullet(kind, p, i.uv1.rgb, _CZF_Time, float4(_CZF_BulletStyle.x, _CZF_BulletStyle.y, _CZF_BulletStyle.z, i.uv3.x));
                    c *= i.uv1.a;
                }
                else if (mode == 1)
                {
                    // friendly shot: uv2 = glow colour, uv3.x = opacity
                    c = czf_shot(kind, p, i.uv1.rgb, i.uv2.rgb, _CZF_Time, i.uv3.x);
                    c.rgb *= _CZF_Quality.y;
                }
                else if (mode == 2)
                {
                    // particle: uv0.w = param
                    c = czf_particle(kind, p, i.uv1, i.uv0.w, _CZF_Time);
                    c.rgb *= _CZF_Quality.y;
                }
                else if (mode == 3)
                {
                    // hostile laser: uv2 = length, warning 0..1, firing 0/1
                    c = czf_laser(p, i.uv2.x, _CZF_Time, i.uv2.y, i.uv2.z, i.uv1.rgb, _CZF_BulletStyle.z);
                }
                else if (mode == 4)
                {
                    // arc: uv2 = length, seed, life
                    c = czf_arc(kind, p, i.uv2.x, _CZF_Time, i.uv2.y, i.uv2.z, i.uv1.rgb);
                    c.rgb *= _CZF_Quality.y;
                }
                else
                {
                    // zone: uv2 = radius, width, height, param; uv3 = warning 0..1, active 0/1, progress 0..1, seed
                    c = czf_zone(kind, p, i.uv2, _CZF_Time, i.uv3.x, i.uv3.y, i.uv3.z, i.uv1.rgb, i.uv3.w);
                    c *= i.uv1.a;
                }
                return c;
            }
            ENDHLSL
        }
    }
    Fallback Off
}

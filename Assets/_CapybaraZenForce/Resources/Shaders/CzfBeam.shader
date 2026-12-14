// Premium beams: body, muzzle and impact layers in one batched draw call. All the maths lives in CzfBeam.hlsl.
// Vertex data (written by BeamRenderer):
//   uv0 = local x, local y, beam length, half width          uv1 = type + 16 * layer, level, life, dissipation
//   uv2 = seed, evolved, hue shift, circle spin               uv3 = charge, fire, flash, impact power
Shader "CZF/Beam"
{
    Properties { }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+30" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Beam"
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
            #include "CzfBeam.hlsl"

            float _CZF_Time;
            float4 _CZF_BeamTune;       // core intensity, halo intensity, flow speed, noise frequency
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
                int code = int(i.uv1.x + 0.5);
                int layer = code / 16;
                int type = code - layer * 16;
                float4 c;
                if (layer == 0)
                {
                    CzfBeamIn b;
                    b.p = i.uv0.xy;
                    b.len = i.uv0.z;
                    b.hw = i.uv0.w;
                    b.t = _CZF_Time;
                    b.seed = i.uv2.x;
                    b.level = i.uv1.y;
                    b.life = i.uv1.z;
                    b.diss = i.uv1.w;
                    b.evolved = i.uv2.y;
                    b.core = _CZF_BeamTune.x;
                    b.halo = _CZF_BeamTune.y;
                    b.flow = _CZF_BeamTune.z;
                    b.freq = _CZF_BeamTune.w;
                    b.quality = _CZF_Quality.x;
                    b.hue = i.uv2.z;
                    c = czf_beam(type, b);
                }
                else if (layer == 1)
                {
                    c = czf_muzzle(type, i.uv0.xy, _CZF_Time, i.uv2.x, i.uv1.y, i.uv3.x, i.uv3.y, i.uv3.z, i.uv2.w, _CZF_Quality.x, i.uv2.z);
                }
                else
                {
                    c = czf_impact(type, i.uv0.xy, _CZF_Time, i.uv2.x, i.uv1.y, i.uv3.w, _CZF_Quality.x, i.uv2.z);
                }
                c.rgb *= _CZF_Quality.y;
                return c;
            }
            ENDHLSL
        }
    }
    Fallback Off
}

// Vertex-coloured toon shading for every procedural model (aircraft, pilots, enemies, bosses, props, pickups).
//   vertex colour rgb = albedo, a = emission mask (engines, lamps, crystals)
//   per-renderer (MaterialPropertyBlock, GPU-instanced): _Tint, _Fx = hit flash, frost, fade (1 = solid), glow boost
// Two passes: an inverted-hull outline and a three-band lit pass. The light is a fixed key light (no shadows) so the
// figurine look is identical on every device.
Shader "CZF/Toon"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Fx ("Flash, Frost, Fade, Glow", Vector) = (0, 0, 1, 1)
        _OutlineWidth ("Outline width (world units)", Float) = 0.028
        _OutlineColour ("Outline colour", Color) = (0.13, 0.07, 0.05, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        float4 _CZF_LightDir;       // xyz = direction towards the light (world), w = unused
        float4 _CZF_LightColour;    // rgb = key light, a = ambient level
        float4 _CZF_Quality;        // x = quality level, y = glow scale
        float _OutlineWidth;
        float4 _OutlineColour;

        UNITY_INSTANCING_BUFFER_START(CzfProps)
            UNITY_DEFINE_INSTANCED_PROP(float4, _Tint)
            UNITY_DEFINE_INSTANCED_PROP(float4, _Fx)
        UNITY_INSTANCING_BUFFER_END(CzfProps)

        struct Attributes
        {
            float3 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 color : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 normalWS : TEXCOORD0;
            float4 color : TEXCOORD1;
            float3 viewWS : TEXCOORD2;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        // 4x4 ordered dither, used to fade stealthy enemies without leaving the opaque queue
        float CzfDither(float2 pixel)
        {
            float2 q = floor(fmod(pixel, 4.0));
            float i = q.x + q.y * 4.0;
            float v = fmod(i * 7.0 + floor(i / 4.0) * 5.0 + q.y * 3.0, 16.0);
            return (v + 0.5) / 16.0;
        }
        ENDHLSL

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 positionWS = TransformObjectToWorld(v.positionOS);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
                positionWS += normalWS * _OutlineWidth;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = normalWS;
                o.color = v.color;
                o.viewWS = float3(0.0, 0.0, -1.0);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 fx = UNITY_ACCESS_INSTANCED_PROP(CzfProps, _Fx);
                float4 tint = UNITY_ACCESS_INSTANCED_PROP(CzfProps, _Tint);
                clip(fx.z - CzfDither(i.positionCS.xy));
                float3 c = lerp(_OutlineColour.rgb, i.color.rgb * tint.rgb * 0.35, 0.35);
                c = lerp(c, float3(1.0, 1.0, 1.0), fx.x * 0.8);
                return float4(c, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Toon"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 positionWS = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.viewWS = GetWorldSpaceViewDir(positionWS);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 fx = UNITY_ACCESS_INSTANCED_PROP(CzfProps, _Fx);
                float4 tint = UNITY_ACCESS_INSTANCED_PROP(CzfProps, _Tint);
                clip(fx.z - CzfDither(i.positionCS.xy));

                float3 n = normalize(i.normalWS);
                float3 l = normalize(_CZF_LightDir.xyz);
                float3 v = normalize(i.viewWS);
                float ndl = dot(n, l);
                // three flat bands with soft joins: shade, light, highlight
                float band = smoothstep(-0.06, 0.06, ndl) * 0.50 + smoothstep(0.62, 0.70, ndl) * 0.16;
                float ambient = _CZF_LightColour.a;
                float3 albedo = i.color.rgb * tint.rgb;
                float3 lit = albedo * (ambient + band * _CZF_LightColour.rgb);
                // cool shade, warm light: a cheap way to keep toy-like forms readable
                lit = lerp(lit * float3(0.86, 0.90, 1.06), lit, smoothstep(-0.06, 0.06, ndl));
                float rim = pow(1.0 - saturate(dot(n, v)), 3.0) * smoothstep(-0.2, 0.4, ndl);
                lit += albedo * rim * 0.45;
                // emission mask → HDR so URP Bloom picks it up
                lit += albedo * i.color.a * (1.6 * fx.w) * _CZF_Quality.y;
                // frost: icy tint and a sparkle on up-facing surfaces
                float3 ice = float3(0.62, 0.86, 1.0) * (0.75 + 0.45 * saturate(ndl));
                lit = lerp(lit, ice, fx.y * 0.65);
                // hit flash
                lit = lerp(lit, float3(1.6, 1.6, 1.6), fx.x);
                return float4(lit, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}

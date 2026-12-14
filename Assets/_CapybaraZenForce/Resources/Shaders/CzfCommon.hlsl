#ifndef CZF_COMMON_INCLUDED
#define CZF_COMMON_INCLUDED

// =================================================================================================
//  CAPYBARA Space Force — shared procedural shader maths.
//
//  Written in a deliberately small dialect (float / floatN / int, explicit float literals, no
//  matrices, no textures, no implicit scalar→vector casts) so that the very same file compiles as
//  Unity HLSL and — through a dozen #defines — as GLSL ES 3.0 in the WebGL preview harness
//  (Tools/Preview). Keep it that way: every float literal needs a decimal point.
// =================================================================================================

#define CZF_PI 3.14159265
#define CZF_TAU 6.28318531

float3 czf_v3(float x) { return float3(x, x, x); }
float czf_mod(float a, float b) { return a - b * floor(a / b); }
float czf_sq(float x) { return x * x; }

// ---- hashes (no trigonometry: stable across GPUs) ------------------------------------------------
float czf_hash11(float p)
{
    p = frac(p * 0.1031);
    p *= p + 33.33;
    p *= p + p;
    return frac(p);
}

float czf_hash21(float2 p)
{
    float3 p3 = frac(float3(p.x, p.y, p.x) * 0.1031);
    p3 += dot(p3, float3(p3.y, p3.z, p3.x) + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float2 czf_hash22(float2 p)
{
    float3 p3 = frac(float3(p.x, p.y, p.x) * float3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, float3(p3.y, p3.z, p3.x) + 33.33);
    return frac((float2(p3.x, p3.x) + float2(p3.y, p3.z)) * float2(p3.z, p3.y));
}

// ---- value noise ----------------------------------------------------------------------------------
float czf_noise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = czf_hash21(i);
    float b = czf_hash21(i + float2(1.0, 0.0));
    float c = czf_hash21(i + float2(0.0, 1.0));
    float d = czf_hash21(i + float2(1.0, 1.0));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

float czf_noise1(float x)
{
    float i = floor(x);
    float f = frac(x);
    float u = f * f * (3.0 - 2.0 * f);
    return lerp(czf_hash11(i), czf_hash11(i + 1.0), u);
}

float czf_fbm2(float2 p)
{
    return czf_noise(p) * 0.65 + czf_noise(p * 2.13 + float2(17.1, 5.3)) * 0.35;
}

float czf_fbm3(float2 p)
{
    return czf_noise(p) * 0.55 + czf_noise(p * 2.13 + float2(17.1, 5.3)) * 0.29 + czf_noise(p * 4.31 + float2(3.7, 29.9)) * 0.16;
}

// ---- shaping ----------------------------------------------------------------------------------------
// 1 inside |d| < w, falling smoothly to 0 at w + f.
float czf_band(float d, float w, float f) { return 1.0 - smoothstep(w, w + f, abs(d)); }
// Gaussian line profile.
float czf_glow(float d, float w) { float q = d / w; return exp(-q * q); }
// Thin anti-aliased line of half-width w around d = 0 (px = size of one pixel in d units).
float czf_line(float d, float w, float px) { return 1.0 - smoothstep(w, w + px, abs(d)); }
float czf_tri(float x) { return abs(frac(x) * 2.0 - 1.0); }
float czf_ease(float x) { x = saturate(x); return x * x * (3.0 - 2.0 * x); }
float czf_pulse(float x, float a, float b, float f) { return smoothstep(a - f, a, x) * (1.0 - smoothstep(b, b + f, x)); }

float2 czf_rot(float2 p, float a)
{
    float s = sin(a);
    float c = cos(a);
    return float2(p.x * c - p.y * s, p.x * s + p.y * c);
}

// ---- distance helpers -------------------------------------------------------------------------------
float czf_sd_segment(float2 p, float2 a, float2 b)
{
    float2 pa = p - a;
    float2 ba = b - a;
    float h = saturate(dot(pa, ba) / max(dot(ba, ba), 0.000001));
    return length(pa - ba * h);
}

// Signed distance to a regular n-gon of circum-radius r (n as float).
float czf_sd_ngon(float2 p, float n, float r)
{
    float an = CZF_PI / n;
    float a = atan2(p.y, p.x);
    float sector = czf_mod(a + an, 2.0 * an) - an;
    return length(p) * cos(sector) - r * cos(an);
}

// 0 at the centre line of an n-pointed star's rays, used for flares.
float czf_star_rays(float2 p, float n, float sharp)
{
    float a = atan2(p.y, p.x);
    float r = abs(cos(a * n * 0.5));
    return pow(r, sharp);
}

// Vesica / leaf shape: signed distance, length 2*h along x, half-width w.
float czf_sd_leaf(float2 p, float h, float w)
{
    p = abs(p);
    float r = (h * h + w * w) / (2.0 * w);
    return length(p + float2(0.0, r - w)) - r;
}

// ---- colour -----------------------------------------------------------------------------------------
float3 czf_hue(float h)
{
    float3 k = abs(frac(float3(h, h, h) + float3(0.0, 0.6666667, 0.3333333)) * 6.0 - 3.0) - 1.0;
    return saturate(k);
}

float3 czf_ramp3(float3 a, float3 b, float3 c, float x)
{
    x = saturate(x);
    return x < 0.5 ? lerp(a, b, x * 2.0) : lerp(b, c, x * 2.0 - 2.0 + 1.0);
}

float czf_luma(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }

#endif

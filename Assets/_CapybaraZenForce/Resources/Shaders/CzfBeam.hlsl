#ifndef CZF_BEAM_INCLUDED
#define CZF_BEAM_INCLUDED

// =================================================================================================
//  Premium beam maths (same restricted dialect as CzfCommon.hlsl — see the note there).
//
//  A beam is drawn as three procedural quads that share one material:
//    body   — layers 1-5: HDR core, coloured body, additive halo, flowing pulses, secondary structures
//    muzzle — layer 6: converging charge particles, concentric rotating circles, release flash
//    impact — layer 7: flare, sparks, shockwave rings, element-specific burst
//
//  Every function returns premultiplied colour: rgb is added (HDR, feeds URP Bloom), a is coverage
//  (how much of the background the beam hides). a = 0 means purely additive.
//
//  Beam types: 0 Solar Lance, 1 Arc Lightning, 2 Mystic Void, 3 Frost Ray, 4 Verdant Pulse,
//              5 Phoenix Inferno, 6 Prism Needle, 7 Zen Nova Cannon, 8 drone / utility laser.
// =================================================================================================

// Half-width of the body quad in units of the beam's nominal half-width (room for halo and branches).
#define CZF_BEAM_PAD 3.6

struct CzfBeamIn
{
    float2 p;       // x = distance from the muzzle along the beam, y = signed distance across (world units)
    float len;      // beam length (world units)
    float hw;       // nominal half-width (world units)
    float t;        // time (seconds)
    float seed;     // per-beam random
    float level;    // weapon level 1..8 (adds structure)
    float life;     // 0..1 lifecycle envelope (brightness)
    float diss;     // 0..1 dissipation (beam breaks into fading strands)
    float evolved;  // 0 / 1
    float core;     // core intensity multiplier
    float halo;     // halo intensity multiplier
    float flow;     // flow speed multiplier
    float freq;     // noise frequency multiplier
    float quality;  // 0 low, 1 medium, 2 high
    float hue;      // hue rotation (beam skins), 0 = none
};

// ---- palettes ---------------------------------------------------------------------------------------
float3 czf_beam_core_colour(int type)
{
    if (type == 0) return float3(1.00, 0.97, 0.82);
    if (type == 1) return float3(0.86, 0.96, 1.00);
    if (type == 2) return float3(0.96, 0.86, 1.00);
    if (type == 3) return float3(0.90, 0.98, 1.00);
    if (type == 4) return float3(0.90, 1.00, 0.78);
    if (type == 5) return float3(1.00, 0.95, 0.70);
    if (type == 6) return float3(1.00, 1.00, 1.00);
    if (type == 7) return float3(1.00, 0.96, 0.80);
    return float3(1.00, 0.90, 0.75);
}

float3 czf_beam_body_colour(int type)
{
    if (type == 0) return float3(1.00, 0.60, 0.06);
    if (type == 1) return float3(0.08, 0.66, 1.00);
    if (type == 2) return float3(0.52, 0.12, 1.00);
    if (type == 3) return float3(0.30, 0.72, 1.00);
    if (type == 4) return float3(0.04, 0.90, 0.32);
    if (type == 5) return float3(1.00, 0.36, 0.03);
    if (type == 6) return float3(0.70, 0.80, 1.00);
    if (type == 7) return float3(1.00, 0.62, 0.10);
    return float3(1.00, 0.55, 0.20);
}

float3 czf_beam_edge_colour(int type)
{
    if (type == 0) return float3(1.00, 0.26, 0.02);
    if (type == 1) return float3(0.04, 0.22, 1.00);
    if (type == 2) return float3(1.00, 0.08, 0.70);
    if (type == 3) return float3(0.08, 0.30, 1.00);
    if (type == 4) return float3(0.00, 0.50, 0.22);
    if (type == 5) return float3(0.85, 0.05, 0.01);
    if (type == 6) return float3(0.55, 0.40, 1.00);
    if (type == 7) return float3(1.00, 0.36, 0.02);
    return float3(1.00, 0.30, 0.10);
}

float3 czf_hue_rotate(float3 c, float h)
{
    // Rotation around the grey axis (cheap YIQ-style), h in turns.
    float a = h * CZF_TAU;
    float s = sin(a);
    float k = cos(a);
    float3 w = float3(0.57735, 0.57735, 0.57735);
    float d = dot(w, c);
    float3 cr = float3(w.y * c.z - w.z * c.y, w.z * c.x - w.x * c.z, w.x * c.y - w.y * c.x);
    return c * k + cr * s + w * d * (1.0 - k);
}

// ---- shared structure helpers -----------------------------------------------------------------------

// Elliptical rings that wrap the beam and travel along it (seen edge-on they read as "( )" arcs).
float czf_wrap_rings(float2 p, float hw, float spacing, float travel, float reach, float thick)
{
    float cx = czf_mod(p.x - travel, spacing) - spacing * 0.5;
    float e = length(float2(cx / (hw * 0.42), p.y / (hw * reach)));
    return czf_glow(e - 1.0, thick);
}

// A sinusoidal ribbon winding round the beam. Returns brightness; "front" (0..1) tells which half is nearer.
float czf_helix(float2 p, float hw, float k, float phase, float amp, float thick, out float front)
{
    float a = p.x * k + phase;
    float y = sin(a) * amp * hw;
    front = 0.5 + 0.5 * cos(a);
    float slope = cos(a) * amp * hw * k;                    // keep the ribbon's thickness constant when it is steep
    float d = abs(p.y - y) / sqrt(1.0 + slope * slope);
    return czf_glow(d, thick * hw);
}

// Jagged, constantly re-drawn lightning path. Returns the distance from the bolt's centre line.
float czf_bolt_dist(float2 p, float hw, float amp, float t, float seed, float rate, float freq)
{
    float ft = t * rate;
    float i = floor(ft);
    float f = frac(ft);
    f = f * f * (3.0 - 2.0 * f);
    float x = p.x * freq;
    float a0 = czf_noise(float2(x, i * 7.31 + seed)) * 0.60 + czf_noise(float2(x * 2.7, i * 3.17 + seed + 9.0)) * 0.28 + czf_noise(float2(x * 6.3, i * 5.71 + seed + 21.0)) * 0.12;
    float a1 = czf_noise(float2(x, (i + 1.0) * 7.31 + seed)) * 0.60 + czf_noise(float2(x * 2.7, (i + 1.0) * 3.17 + seed + 9.0)) * 0.28 + czf_noise(float2(x * 6.3, (i + 1.0) * 5.71 + seed + 21.0)) * 0.12;
    float c = (lerp(a0, a1, f) - 0.5) * 2.0 * amp * hw;
    return abs(p.y - c);
}

// Twinkling point sprites scattered in beam space and drifting with (vx, vy). Returns brightness.
float czf_sparkles(float2 p, float hw, float2 cell, float2 drift, float t, float seed, float size, float spread)
{
    float2 q = float2(p.x - drift.x * t, p.y - drift.y * t) / cell;
    float2 id = floor(q);
    float2 f = frac(q) - 0.5;
    float2 h = czf_hash22(id + float2(seed, seed * 1.7));
    float2 o = (h - 0.5) * 0.7;
    float tw = 0.5 + 0.5 * sin(t * (6.0 + h.x * 9.0) + h.y * CZF_TAU);
    float d = length((f - o) * cell);
    float within = 1.0 - smoothstep(spread * hw * 0.6, spread * hw, abs(p.y));
    float star = size * hw / (d + 0.02 * hw);
    return saturate(star * star * 0.06) * tw * within * step(0.35, h.y);
}

// Start / end envelope of the beam along its length.
float czf_beam_ends(float x, float len, float hw)
{
    float start = smoothstep(-0.3 * hw, 1.4 * hw, x);
    float end = 1.0 - smoothstep(len - 0.5 * hw, len + 0.9 * hw, x);
    return start * end;
}

// The beam swells from the muzzle to its full width.
float czf_beam_taper(float x, float hw)
{
    return lerp(0.55, 1.0, smoothstep(0.0, 3.0 * hw, x));
}

// ---- type 0: Solar Lance ----------------------------------------------------------------------------
float4 czf_beam_solar(CzfBeamIn b, float3 cCore, float3 cBody, float3 cEdge)
{
    float w = b.hw * czf_beam_taper(b.p.x, b.hw);
    float d = abs(b.p.y) / w;
    float flow = b.t * b.flow;
    float n1 = czf_noise(float2(b.p.x * 1.1 * b.freq - flow * 6.0, b.p.y / w * 1.8 + b.seed));
    float n2 = czf_noise(float2(b.p.x * 2.2 * b.freq - flow * 10.0, b.p.y / w * 3.5 - b.seed));

    float core = czf_glow(d, 0.20 + 0.04 * n1);
    float body = czf_band(d, 0.42, 0.50) * (0.6 + 0.5 * n1);
    float halo = exp(-d * 0.95);

    // racing pulses + orange plasma streaks hugging the edge
    float pulse = pow(0.5 + 0.5 * sin(b.p.x * 2.1 - flow * 13.0 + n1 * 3.5), 5.0) * czf_band(d, 0.45, 0.6);
    float streak = pow(n2, 2.2) * czf_band(d - 0.85, 0.35, 0.5);
    float streak2 = pow(czf_noise(float2(b.p.x * 0.7 * b.freq - flow * 15.0, b.p.y / w * 9.0)), 3.0) * czf_band(d, 1.3, 0.6);

    // golden rings wrapping the beam, more of them with every level
    float ringGap = lerp(3.4, 1.9, saturate((b.level - 1.0) / 5.0));
    float rings = czf_wrap_rings(b.p, w, ringGap, flow * 2.6, 1.75, 0.09);
    if (b.level > 2.5 && b.quality > 0.5) rings += czf_wrap_rings(b.p, w, ringGap * 0.5, flow * 4.1 + 0.7, 1.25, 0.08) * 0.5;

    float3 col = cCore * core * 3.4 * b.core;
    col += cBody * body * 1.05;
    col += cEdge * halo * 0.42 * b.halo;
    col += lerp(cBody, cCore, 0.4) * pulse * 0.9;
    col += cEdge * (streak * 1.5 + streak2 * 0.9);
    col += float3(1.0, 0.72, 0.20) * rings * 1.1;
    if (b.evolved > 0.5)
    {
        // miniature solar prominences arcing off the beam
        float arcPhase = czf_mod(b.p.x - flow * 1.7, 4.2);
        float arc = czf_glow(length(float2((arcPhase - 2.1) / (1.5 * w), (abs(b.p.y) - 1.0 * w) / (1.3 * w))) - 1.0, 0.14);
        col += float3(1.0, 0.42, 0.06) * arc * step(1.0 * w, abs(b.p.y)) * 1.3;
    }
    float alpha = saturate(core * 0.9 + body * 0.4 + halo * 0.12);
    return float4(col, alpha);
}

// ---- type 1: Arc Lightning --------------------------------------------------------------------------
float4 czf_beam_arc(CzfBeamIn b, float3 cCore, float3 cBody, float3 cEdge)
{
    float w = b.hw * czf_beam_taper(b.p.x, b.hw);
    float flow = b.t * b.flow;
    float pin = smoothstep(0.0, 2.5 * b.hw, b.p.x) * (1.0 - smoothstep(b.len - 2.5 * b.hw, b.len, b.p.x) * 0.75); // bolts converge on both ends

    // the main bolt: a hard, jagged, near-white line that is redrawn about twenty times a second
    float dMain = czf_bolt_dist(b.p, w, 1.05 * pin, b.t, b.seed, 20.0 * b.flow, 1.25 * b.freq);
    float bolt0 = czf_glow(dMain, 0.13 * w) + czf_glow(dMain, 0.42 * w) * 0.35;
    float glowPath = exp(-dMain / w * 1.1);

    float dB = czf_bolt_dist(b.p, w, 1.9 * pin, b.t + 3.1, b.seed + 31.0, 16.0 * b.flow, 0.8 * b.freq);
    float second = czf_glow(dB, 0.075 * w) + czf_glow(dB, 0.3 * w) * 0.28;

    float third = 0.0;
    float fourth = 0.0;
    if (b.quality > 0.5)
    {
        float dC = czf_bolt_dist(b.p, w, 2.7 * pin, b.t + 7.7, b.seed + 57.0, 13.0 * b.flow, 0.6 * b.freq);
        // branches only live in windows along the beam so they read as forks that leave and rejoin
        float win = smoothstep(0.38, 0.6, czf_noise(float2(b.p.x * 0.45 - flow * 2.0, floor(b.t * 9.0) * 0.37 + b.seed)));
        third = (czf_glow(dC, 0.06 * w) + czf_glow(dC, 0.24 * w) * 0.25) * win;
        if (b.level > 3.5)
        {
            float dD = czf_bolt_dist(b.p, w, 3.1 * pin, b.t + 11.3, b.seed + 83.0, 11.0 * b.flow, 0.5 * b.freq);
            float win2 = smoothstep(0.45, 0.7, czf_noise(float2(b.p.x * 0.6 + flow * 1.3, floor(b.t * 7.0) * 0.53 + b.seed + 4.0)));
            fourth = (czf_glow(dD, 0.05 * w) + czf_glow(dD, 0.2 * w) * 0.25) * win2;
        }
    }

    float d = abs(b.p.y) / w;
    float halo = exp(-d * 0.8);
    float flicker = 0.80 + 0.20 * czf_hash11(floor(b.t * 30.0) + b.seed);

    float3 col = cCore * bolt0 * 3.6 * b.core * flicker;
    col += cBody * glowPath * 0.75;
    col += lerp(cBody, cCore, 0.6) * second * 2.0;
    col += lerp(cBody, cCore, 0.35) * (third + fourth) * 2.0;
    col += cEdge * halo * 0.45 * b.halo * flicker;
    // crackling nodes
    float node = czf_sparkles(b.p, w, float2(1.1, 1.1) * w, float2(0.0, 0.0), b.t * 2.0, b.seed, 0.12, 2.2);
    col += cCore * node * 1.0;
    float alpha = saturate(bolt0 * 0.8 + glowPath * 0.2);
    return float4(col, alpha);
}

// ---- type 2: Mystic Void ----------------------------------------------------------------------------
float czf_rune(float2 q, float2 id)
{
    // A small glyph made of three strokes chosen by hash; q in -0.5..0.5.
    float2 h1 = czf_hash22(id + float2(3.1, 7.7));
    float2 h2 = czf_hash22(id + float2(11.3, 1.9));
    float2 h3 = czf_hash22(id + float2(5.9, 13.1));
    float2 a = (floor(h1 * 3.0) - 1.0) * 0.26;
    float2 c = (floor(h2 * 3.0) - 1.0) * 0.26;
    float2 e = (floor(h3 * 3.0) - 1.0) * 0.26;
    float d = min(czf_sd_segment(q, a, c), czf_sd_segment(q, c, e));
    d = min(d, czf_sd_segment(q, e, float2(-a.y, a.x)));
    float ring = abs(length(q) - 0.42);
    return max(czf_glow(d, 0.035), czf_glow(ring, 0.022) * 0.8);
}

float4 czf_beam_void(CzfBeamIn b, float3 cCore, float3 cBody, float3 cEdge)
{
    float w = b.hw * czf_beam_taper(b.p.x, b.hw);
    float d = abs(b.p.y) / w;
    float flow = b.t * b.flow;
    // space bends: the whole cross-section breathes and wobbles
    float wob = (czf_noise(float2(b.p.x * 0.6 * b.freq - flow * 2.2, b.seed)) - 0.5) * 0.35;
    float dw = abs(b.p.y / w - wob);

    float core = czf_glow(dw, 0.16);
    float n1 = czf_fbm2(float2(b.p.x * 1.2 * b.freq - flow * 4.0, b.p.y / w * 2.0 + b.seed));
    float body = czf_band(dw, 0.40, 0.55) * (0.5 + 0.7 * n1);
    float halo = exp(-d * 0.85);
    // a dark sheath between body and halo gives the "void" contrast
    float sheath = czf_band(dw - 0.95, 0.12, 0.35);

    float f1 = 0.0;
    float f2 = 0.0;
    float k = 1.7 / w * 0.42;
    float h1 = czf_helix(b.p, w, k, -flow * 6.0, 1.3, 0.13, f1);
    float h2 = czf_helix(b.p, w, k, -flow * 6.0 + CZF_PI, 1.3, 0.13, f2);
    float helix = h1 * (0.35 + 0.9 * f1) + h2 * (0.35 + 0.9 * f2);
    if (b.level > 2.5 && b.quality > 0.5)
    {
        float f3 = 0.0;
        helix += czf_helix(b.p, w, k * 0.5, flow * 3.5 + 1.0, 1.9, 0.07, f3) * (0.3 + 0.6 * f3);
    }

    // arcane glyphs drifting along both flanks
    float runes = 0.0;
    if (b.quality > 0.5)
    {
        float cell = 1.5 * w;
        float2 q = float2(b.p.x - flow * 1.6, abs(b.p.y) - 2.05 * w) / cell;
        float2 id = float2(floor(q.x), step(0.0, b.p.y) + floor(b.seed * 7.0));
        float2 f = float2(frac(q.x) - 0.5, q.y);
        float fade = czf_band(q.y, 0.45, 0.1) * step(0.45, czf_hash21(id));
        runes = czf_rune(czf_rot(f, b.t * (czf_hash21(id) - 0.5) * 2.0), id) * fade;
    }
    float pulse = pow(0.5 + 0.5 * sin(b.p.x * 1.4 - flow * 9.0 + n1 * 4.0), 4.0) * czf_band(dw, 0.4, 0.5);

    float3 col = cCore * core * 3.2 * b.core;
    col += cBody * body * 1.15;
    col += lerp(cBody, cEdge, 0.5) * halo * 0.45 * b.halo;
    col += lerp(cEdge, cCore, 0.25) * helix * 1.7;
    col += cBody * pulse * 0.8;
    col += lerp(cEdge, cCore, 0.45) * runes * 1.2;
    if (b.evolved > 0.5)
    {
        // a wandering dark knot with a bright accretion rim (the singularity travelling along the beam)
        float sx = czf_mod(b.p.x - flow * 1.1, 5.0) - 2.5;
        float sr = length(float2(sx, b.p.y)) / (1.25 * w);
        col *= smoothstep(0.55, 1.0, sr);
        col += cEdge * czf_glow(sr - 1.0, 0.12) * 2.2;
    }
    float alpha = saturate(core * 0.8 + body * 0.4 + sheath * 0.55);
    col *= 1.0 - sheath * 0.35;
    return float4(col, alpha);
}

// ---- type 3: Frost Ray ------------------------------------------------------------------------------
float czf_facets(float2 p)
{
    // Cheap crystalline facet pattern: nearest-cell distance difference (edges between cells light up).
    float2 i = floor(p);
    float2 f = frac(p);
    float d1 = 8.0;
    float d2 = 8.0;
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            float2 g = float2(float(x), float(y));
            float2 o = czf_hash22(i + g);
            float2 r = g + o - f;
            float dd = dot(r, r);
            if (dd < d1) { d2 = d1; d1 = dd; }
            else if (dd < d2) { d2 = dd; }
        }
    }
    return sqrt(d2) - sqrt(d1);
}

float4 czf_beam_frost(CzfBeamIn b, float3 cCore, float3 cBody, float3 cEdge)
{
    float w = b.hw * czf_beam_taper(b.p.x, b.hw);
    float flow = b.t * b.flow;
    // crystal shards give the beam a spiky silhouette that slides along it; each flank has its own rhythm
    float sx = b.p.x / w * 0.42 * b.freq - flow * 1.1 + step(0.0, b.p.y) * 0.37;
    float shardH = 0.35 + 0.65 * czf_hash11(floor(sx) + b.seed + step(0.0, b.p.y) * 17.0);
    float saw = 1.0 - frac(sx);                               // a sharp leading point, a long trailing edge
    float shardEdge = 1.0 + 1.25 * saw * saw * shardH;
    float d = abs(b.p.y) / w;
    float ds = d / shardEdge;

    float core = czf_glow(d, 0.19);
    float fac = b.quality > 0.5 ? czf_facets(float2(b.p.x / w * 0.9 * b.freq - flow * 2.4, b.p.y / w * 1.6)) : czf_noise(float2(b.p.x / w * 1.8 - flow * 4.0, b.p.y / w * 3.0));
    float facetLine = 1.0 - smoothstep(0.0, 0.10, fac);
    float body = czf_band(ds, 0.60, 0.10) * (0.45 + 0.45 * fac);
    float rim = czf_glow(ds - 0.68, 0.06);
    float halo = exp(-d * 0.95);
    float pulse = pow(0.5 + 0.5 * sin(b.p.x * 1.6 - flow * 8.0), 8.0) * czf_band(d, 0.5, 0.5);

    float3 col = cCore * core * 3.2 * b.core;
    col += cBody * body * 1.0;
    col += cCore * facetLine * czf_band(ds, 0.6, 0.1) * 0.75;
    col += lerp(cBody, cCore, 0.75) * rim * 1.5;
    col += cEdge * halo * 0.42 * b.halo;
    col += cCore * pulse * 0.6;
    // snow: sparkles drifting outwards and backwards
    float snow = czf_sparkles(b.p, w, float2(0.9, 0.8) * w, float2(-1.4, 0.0), b.t, b.seed, 0.10, 3.0);
    if (b.quality > 0.5) snow += czf_sparkles(b.p, w, float2(1.7, 1.3) * w, float2(-2.3, 0.25), b.t, b.seed + 5.0, 0.16, 3.3);
    col += float3(0.85, 0.95, 1.0) * snow * 1.4;
    if (b.evolved > 0.5)
    {
        // aurora curtains wavering beside the ray
        float wave = czf_noise(float2(b.p.x * 0.45 - flow * 1.2, 3.0 + step(0.0, b.p.y) * 5.0));
        float curtain = czf_glow(d - (1.7 + 0.9 * wave), 0.30) * (0.35 + 0.65 * czf_noise(float2(b.p.x * 1.3 - flow * 2.6, 11.0)));
        col += lerp(float3(0.20, 1.0, 0.62), float3(0.55, 0.45, 1.0), wave) * curtain * 0.55;
    }
    float alpha = saturate(core * 0.7 + body * 0.55);
    return float4(col, alpha);
}

// ---- type 4: Verdant Pulse --------------------------------------------------------------------------
float4 czf_beam_verdant(CzfBeamIn b, float3 cCore, float3 cBody, float3 cEdge)
{
    float flow = b.t * b.flow;
    // the beam is a train of travelling swellings ("pulses")
    float swell = 1.0 + 0.32 * sin(b.p.x * 1.15 / b.hw * 0.32 - flow * 7.0);
    float w = b.hw * czf_beam_taper(b.p.x, b.hw) * swell;
    float d = abs(b.p.y) / w;

    float core = czf_glow(d, 0.19);
    float n1 = czf_fbm2(float2(b.p.x * 1.0 * b.freq - flow * 5.0, b.p.y / w * 2.0 + b.seed));
    float body = czf_band(d, 0.52, 0.42) * (0.55 + 0.55 * n1);
    float halo = exp(-d * 0.9);

    float f1 = 0.0;
    float f2 = 0.0;
    float k = 0.95 / b.hw * 0.4;
    float h1 = czf_helix(b.p, b.hw, k, -flow * 5.0, 1.45, 0.10, f1);
    float h2 = czf_helix(b.p, b.hw, k, -flow * 5.0 + CZF_PI, 1.45, 0.10, f2);
    float helix = h1 * (0.4 + 0.8 * f1) + h2 * (0.4 + 0.8 * f2);
    // rungs between the two strands, like a living ladder
    float rungX = czf_mod(b.p.x * k + -flow * 5.0, CZF_PI) - CZF_PI * 0.5;
    float rung = czf_glow(rungX / k, 0.05 * b.hw) * czf_band(b.p.y / b.hw, 1.3 * abs(sin(b.p.x * k - flow * 5.0)), 0.1) * 0.5;

    // leaves streaming along the flanks
    float leaves = 0.0;
    if (b.quality > 0.5)
    {
        float cell = 1.3 * b.hw;
        float2 q = float2(b.p.x - flow * 2.4 * b.hw * 3.0, b.p.y) / cell;
        float2 id = floor(q);
        float2 f = frac(q) - 0.5;
        float2 h = czf_hash22(id + float2(b.seed, 2.0));
        float2 lp = czf_rot(f - (h - 0.5) * 0.5, h.x * CZF_TAU + b.t * (h.y - 0.5) * 4.0);
        float leaf = 1.0 - smoothstep(-0.02, 0.02, czf_sd_leaf(lp, 0.22, 0.09));
        float where = czf_band(abs(b.p.y) / b.hw - 2.0, 0.8, 0.4) * step(0.55, h.y);
        leaves = leaf * where;
    }
    float rings = czf_wrap_rings(b.p, b.hw, 3.0, flow * 2.0, 2.0, 0.08) * (0.5 + 0.5 * step(2.5, b.level));

    float3 col = cCore * core * 3.0 * b.core;
    col += cBody * body * 1.05;
    col += cEdge * halo * 0.6 * b.halo;
    col += lerp(cBody, cCore, 0.45) * helix * 1.6;
    col += cBody * rung * 1.0;
    col += float3(0.55, 1.0, 0.35) * leaves * 1.1;
    col += float3(0.6, 1.0, 0.5) * rings * 0.9;
    if (b.evolved > 0.5)
    {
        float petals = czf_sparkles(b.p, b.hw, float2(1.4, 1.2) * b.hw, float2(2.0, 0.3), b.t, b.seed + 3.0, 0.2, 3.2);
        col += float3(1.0, 0.75, 0.85) * petals * 1.2;
    }
    float alpha = saturate(core * 0.7 + body * 0.4);
    return float4(col, alpha);
}

// ---- type 5: Phoenix Inferno ------------------------------------------------------------------------
float4 czf_beam_phoenix(CzfBeamIn b, float3 cCore, float3 cBody, float3 cEdge)
{
    float w = b.hw * czf_beam_taper(b.p.x, b.hw);
    float flow = b.t * b.flow;
    // turbulent flame: the edge is pushed about by noise that streams down the beam
    float2 np = float2(b.p.x / w * 0.30 * b.freq - flow * 3.4, b.p.y / w * 0.8 + b.seed);
    float turb = b.quality > 0.5 ? czf_fbm3(np) : czf_fbm2(np);
    float lick = czf_noise(float2(b.p.x / w * 0.75 * b.freq - flow * 6.0, abs(b.p.y) / w * 1.3 - flow * 1.2));
    float edge = 0.45 + 1.25 * turb + 1.5 * lick * lick * lick;   // long tongues where both noises agree
    float d = abs(b.p.y) / w;
    float df = d / edge;

    float core = czf_glow(d, 0.17 + 0.06 * turb);
    float flame = 1.0 - smoothstep(0.15, 1.0, df);
    // temperature ramp: yellow heart, orange body, deep red tips
    float heat = flame * flame * (0.75 + 0.5 * turb);
    float3 hot = czf_ramp3(cEdge, cBody, float3(1.0, 0.78, 0.22), heat);
    float halo = exp(-d * 0.85);
    float pulse = pow(0.5 + 0.5 * sin(b.p.x * 1.7 - flow * 11.0 + turb * 5.0), 4.0) * czf_band(d, 0.35, 0.4);

    float3 col = cCore * core * 3.3 * b.core;
    col += hot * flame * 1.25;
    col += cEdge * halo * 0.5 * b.halo;
    col += float3(1.0, 0.7, 0.2) * pulse * 0.7;
    // embers: bright motes shed outwards
    float embers = czf_sparkles(b.p, w, float2(1.0, 0.9) * w, float2(-2.0, 0.0), b.t, b.seed, 0.09, 3.2);
    if (b.quality > 0.5) embers += czf_sparkles(b.p, w, float2(1.9, 1.5) * w, float2(-3.1, 0.4), b.t, b.seed + 9.0, 0.14, 3.4);
    col += float3(1.0, 0.55, 0.12) * embers * 1.6;
    if (b.evolved > 0.5)
    {
        // phoenix wings swept back from the head of the flame, beating slowly
        float hx = (b.p.x - (b.len - 3.2 * b.hw)) / b.hw;
        float span = abs(b.p.y) / b.hw;
        float beat = 0.9 + 0.1 * sin(b.t * 5.0);
        float centre = (0.42 * span - 0.30 * span * span) * beat;                 // leading edge curves back towards the tips
        float chord = max(0.0, 1.0 - span / 3.5);                                  // wings narrow towards the tips
        float feather = 0.75 + 0.25 * sin(span * 9.0 + hx * 3.0);                  // feathered trailing edge
        float wing = czf_pulse(hx - centre, -2.6 * chord * feather, 0.0, 0.25) * smoothstep(0.35, 0.9, span) * (1.0 - smoothstep(2.8, 3.4, span));
        float3 wingCol = czf_ramp3(cEdge, cBody, float3(1.0, 0.85, 0.4), saturate(1.0 + (hx - centre) / max(chord * 2.6, 0.05)));
        col += wingCol * wing * 1.1;
    }
    float alpha = saturate(core * 0.7 + flame * 0.5);
    return float4(col, alpha);
}

// ---- type 6: Prism Needle ---------------------------------------------------------------------------
float4 czf_beam_prism(CzfBeamIn b, float3 cCore, float3 cBody, float3 cEdge)
{
    float w = b.hw * czf_beam_taper(b.p.x, b.hw);
    float flow = b.t * b.flow;
    float y = b.p.y / w;
    float d = abs(y);

    float core = czf_glow(d, 0.11);
    // chromatic dispersion: the three primaries ride at slightly different offsets that breathe along the beam
    float sep = 0.46 + 0.14 * sin(b.p.x * 0.8 - flow * 4.0);
    float r = czf_glow(y - sep, 0.16) + czf_glow(y + sep * 1.7, 0.12) * 0.6;
    float g = czf_glow(y, 0.2) * 0.5 + czf_glow(y - sep * 1.7, 0.12) * 0.5 + czf_glow(y + sep * 0.9, 0.12) * 0.5;
    float bl = czf_glow(y + sep, 0.16) + czf_glow(y - sep * 2.4, 0.12) * 0.6;
    float3 fringe = float3(r, g, bl);
    // a slow rainbow rolling down the outer glow
    float3 rainbow = czf_hue(b.p.x * 0.11 - flow * 0.9 + d * 0.18);
    float halo = exp(-d * 0.8);

    // fast dashes racing along the core
    float dash = step(0.55, frac(b.p.x * 0.9 - flow * 16.0)) * czf_glow(d, 0.2);
    float dash2 = step(0.8, frac(b.p.x * 0.33 - flow * 9.0 + 0.3)) * czf_glow(d - 0.9, 0.08);

    float3 col = cCore * core * 4.2 * b.core;
    col += fringe * 1.6;
    col += rainbow * halo * 0.8 * b.halo;
    col += cCore * dash * 1.4 + rainbow * dash2 * 1.5;
    // four-pointed star glints
    float glint = 0.0;
    {
        float cell = 2.3 * w * 2.0;
        float2 q = float2(b.p.x - flow * 3.0, b.p.y) / cell;
        float2 id = floor(q);
        float2 f = (frac(q) - 0.5) * cell;
        float2 h = czf_hash22(id + float2(b.seed, 4.0));
        float2 o = f - (h - 0.5) * cell * 0.6;
        float tw = pow(0.5 + 0.5 * sin(b.t * (5.0 + h.x * 7.0) + h.y * CZF_TAU), 3.0);
        float crossGlint = max(czf_glow(o.x, 0.035 * w * 2.0) * czf_glow(o.y, 0.5 * w * 2.0), czf_glow(o.y, 0.035 * w * 2.0) * czf_glow(o.x, 0.5 * w * 2.0));
        glint = crossGlint * tw * czf_band(abs(b.p.y) / w, 2.6, 0.6);
    }
    col += lerp(float3(1.0, 1.0, 1.0), rainbow, 0.35) * glint * 2.0;
    if (b.evolved > 0.5)
    {
        // twin satellite needles
        col += czf_hue(b.p.x * 0.2 + flow) * (czf_glow(d - 2.2, 0.07) * (0.6 + 0.4 * sin(b.p.x * 3.0 - flow * 20.0))) * 1.4;
    }
    float alpha = saturate(core * 0.9);
    return float4(col, alpha);
}

// ---- type 7: Zen Nova Cannon ------------------------------------------------------------------------
float czf_orange_slice(float2 q)
{
    // A stylised orange slice: outer rind, inner ring and eight segment spokes. q in -1..1.
    float r = length(q);
    float a = atan2(q.y, q.x);
    float rind = czf_glow(r - 0.86, 0.07);
    float inner = czf_glow(r - 0.66, 0.035);
    float spokes = czf_glow(abs(czf_mod(a + CZF_PI / 8.0, CZF_PI / 4.0) - CZF_PI / 8.0) * r, 0.035) * czf_band(r - 0.36, 0.28, 0.04);
    float pip = czf_glow(r, 0.10);
    return saturate(rind + inner * 0.8 + spokes * 0.8 + pip * 0.7);
}

float4 czf_beam_zen(CzfBeamIn b, float3 cCore, float3 cBody, float3 cEdge)
{
    float w = b.hw * lerp(0.7, 1.0, smoothstep(0.0, 2.0 * b.hw, b.p.x));
    float d = abs(b.p.y) / w;
    float flow = b.t * b.flow;
    float n1 = czf_fbm2(float2(b.p.x * 0.45 * b.freq - flow * 3.0, b.p.y / w * 1.4 + b.seed));

    // a broad, serene, nearly flat-topped core
    float core = 1.0 - smoothstep(0.30, 0.72, d);
    float body = czf_band(d, 0.72, 0.36) * (0.7 + 0.4 * n1);
    float halo = exp(-d * 1.0);
    // slow luminous waves
    float wave = pow(0.5 + 0.5 * sin(b.p.x * 0.55 - flow * 4.5 + n1 * 2.0), 3.0) * czf_band(d, 0.8, 0.4);
    // expanding rings shed outwards from the beam
    float rings = czf_wrap_rings(b.p, w, 2.6, flow * 2.2, 1.45, 0.05) + czf_wrap_rings(b.p, w, 2.6, flow * 2.2 + 1.3, 1.85, 0.04) * 0.7;

    // orange-slice sigils gliding up both flanks
    float sig = 0.0;
    {
        float cell = 1.9 * w;
        float2 q = float2(b.p.x - flow * 1.3, abs(b.p.y) - 1.55 * w) / cell;
        float2 id = float2(floor(q.x), step(0.0, b.p.y));
        float2 f = float2(frac(q.x) - 0.5, q.y) * 2.6;
        sig = czf_orange_slice(czf_rot(f, b.t * 0.8 * (id.y * 2.0 - 1.0))) * step(length(f), 1.0);
    }
    // golden lightning crawling along the rim
    float bolt = 0.0;
    if (b.quality > 0.5)
    {
        float dl = czf_bolt_dist(float2(b.p.x, abs(b.p.y) - 1.12 * w), w, 0.22, b.t, b.seed + step(0.0, b.p.y) * 9.0, 16.0, 0.8);
        bolt = czf_glow(dl, 0.035 * w) + czf_glow(dl, 0.14 * w) * 0.3;
    }

    float3 col = cCore * core * 2.4 * b.core;
    col += cBody * body * 1.1;
    col += cEdge * halo * 0.5 * b.halo;
    col += lerp(cBody, cCore, 0.6) * wave * 0.9;
    col += float3(1.0, 0.86, 0.45) * rings * 1.2;
    col += float3(1.0, 0.72, 0.25) * sig * 1.2;
    col += float3(1.0, 0.92, 0.6) * bolt * 1.6;
    float motes = czf_sparkles(b.p, w, float2(0.8, 0.7) * w, float2(1.6, 0.0), b.t, b.seed, 0.07, 2.4);
    col += float3(1.0, 0.95, 0.75) * motes * 1.2;
    float alpha = saturate(core * 0.85 + body * 0.4);
    return float4(col, alpha);
}

// ---- type 8: drone / utility laser (cheap) ----------------------------------------------------------
float4 czf_beam_simple(CzfBeamIn b, float3 cCore, float3 cBody, float3 cEdge)
{
    float w = b.hw * czf_beam_taper(b.p.x, b.hw);
    float d = abs(b.p.y) / w;
    float flow = b.t * b.flow;
    float core = czf_glow(d, 0.3);
    float pulse = pow(0.5 + 0.5 * sin(b.p.x * 3.0 - flow * 18.0), 3.0);
    float3 col = cCore * core * 2.6 * b.core + cBody * czf_band(d, 0.5, 0.6) * (0.8 + 0.5 * pulse) + cEdge * exp(-d * 1.4) * 0.45 * b.halo;
    return float4(col, saturate(core * 0.7));
}

// ---- body entry point -------------------------------------------------------------------------------
float4 czf_beam(int type, CzfBeamIn b)
{
    float3 cCore = czf_beam_core_colour(type);
    float3 cBody = czf_beam_body_colour(type);
    float3 cEdge = czf_beam_edge_colour(type);
    if (b.hue != 0.0)
    {
        cBody = max(czf_hue_rotate(cBody, b.hue), czf_v3(0.0));
        cEdge = max(czf_hue_rotate(cEdge, b.hue), czf_v3(0.0));
        cCore = lerp(cCore, max(czf_hue_rotate(cCore, b.hue), czf_v3(0.0)), 0.6);
    }

    float4 c;
    if (type == 0) c = czf_beam_solar(b, cCore, cBody, cEdge);
    else if (type == 1) c = czf_beam_arc(b, cCore, cBody, cEdge);
    else if (type == 2) c = czf_beam_void(b, cCore, cBody, cEdge);
    else if (type == 3) c = czf_beam_frost(b, cCore, cBody, cEdge);
    else if (type == 4) c = czf_beam_verdant(b, cCore, cBody, cEdge);
    else if (type == 5) c = czf_beam_phoenix(b, cCore, cBody, cEdge);
    else if (type == 6) c = czf_beam_prism(b, cCore, cBody, cEdge);
    else if (type == 7) c = czf_beam_zen(b, cCore, cBody, cEdge);
    else c = czf_beam_simple(b, cCore, cBody, cEdge);

    // dissipation: the beam thins and tears into strands that fade (no popping)
    if (b.diss > 0.001)
    {
        float strand = czf_noise(float2(b.p.x * 0.5 - b.t * 6.0, b.p.y / b.hw * 4.5 + b.seed)) * 0.7 + czf_noise(float2(b.p.x * 2.1 - b.t * 9.0, b.p.y / b.hw * 2.0 - b.seed)) * 0.3;
        float tear = smoothstep(b.diss * 1.15 - 0.15, b.diss * 1.15 + 0.2, strand);
        float thin = 1.0 - smoothstep(1.0 - b.diss, 1.6 - b.diss, abs(b.p.y) / b.hw * 0.6);
        c *= tear * thin * (1.0 - b.diss * b.diss);
    }

    float ends = czf_beam_ends(b.p.x, b.len, b.hw);
    float side = 1.0 - smoothstep(CZF_BEAM_PAD * 0.72, CZF_BEAM_PAD, abs(b.p.y) / b.hw);
    c *= ends * side * b.life;
    return c;
}

// =================================================================================================
//  Layer 6 — muzzle / charge.  q = position relative to the muzzle in units of the muzzle radius
//  (+x points along the beam). charge 0..1 = build-up before release, fire 0..1 = beam running,
//  flash 0..1 = release flash (1 at the instant of release, decaying).
// =================================================================================================

float czf_dashed_ring(float2 q, float radius, float width, float dashes, float duty, float angle)
{
    float r = length(q);
    float a = atan2(q.y, q.x) + angle;
    float ring = czf_glow(r - radius, width);
    float dash = dashes <= 0.0 ? 1.0 : smoothstep(duty - 0.06, duty + 0.06, czf_tri(a / CZF_TAU * dashes));
    return ring * dash;
}

float czf_tick_ring(float2 q, float radius, float len, float count, float angle)
{
    float r = length(q);
    float a = atan2(q.y, q.x) + angle;
    float sector = abs(czf_mod(a, CZF_TAU / count) - CZF_PI / count) * r;
    return czf_glow(sector, 0.02) * czf_band(r - radius, len, 0.02);
}

float czf_poly_ring(float2 q, float n, float radius, float width, float angle)
{
    return czf_glow(czf_sd_ngon(czf_rot(q, angle), n, radius), width);
}

float4 czf_muzzle(int type, float2 q, float t, float seed, float level, float charge, float fire, float flash, float spin, float quality, float hue)
{
    float3 cCore = czf_beam_core_colour(type);
    float3 cBody = czf_beam_body_colour(type);
    float3 cEdge = czf_beam_edge_colour(type);
    if (hue != 0.0)
    {
        cBody = max(czf_hue_rotate(cBody, hue), czf_v3(0.0));
        cEdge = max(czf_hue_rotate(cEdge, hue), czf_v3(0.0));
    }
    float r = length(q);
    float a = atan2(q.y, q.x);
    float on = max(charge, fire);
    float rot = t * spin;
    float3 col = czf_v3(0.0);

    // the gathering orb: grows while charging, stays as a hot bulb while firing
    float orbR = lerp(0.10, 0.34, czf_ease(charge)) * (1.0 - fire) + 0.30 * fire + 0.25 * flash;
    float orb = czf_glow(r, orbR);
    float awake = smoothstep(0.0, 0.12, on + flash);
    col += (cCore * orb * (2.6 + 2.5 * flash) + cBody * czf_glow(r, orbR * 2.2) * 0.9) * awake;

    // concentric rotating circles — each beam has its own geometry
    float circles = 0.0;
    float rings2 = 0.0;
    float grow = czf_ease(on);                                // circles open out as the weapon wakes
    float2 qs = q / max(grow, 0.001);
    if (type == 0)
    {
        circles = czf_dashed_ring(qs, 0.92, 0.018, 0.0, 0.5, 0.0) + czf_dashed_ring(qs, 0.80, 0.014, 24.0, 0.5, rot) + czf_tick_ring(qs, 0.86, 0.05, 36.0, -rot * 0.6);
        rings2 = czf_dashed_ring(qs, 0.56, 0.02, 8.0, 0.35, -rot * 1.4) + czf_star_rays(czf_rot(qs, rot * 0.5), 12.0, 14.0) * czf_band(r / grow - 0.69, 0.10, 0.02) * 0.8;
    }
    else if (type == 1)
    {
        circles = czf_dashed_ring(qs, 0.90, 0.016, 5.0, 0.55, rot * 2.2) + czf_dashed_ring(qs, 0.74, 0.016, 3.0, 0.4, -rot * 3.1);
        float bolt = czf_glow(abs(czf_mod(a + rot * 0.3 + czf_noise1(r * 9.0 + floor(t * 20.0)) * 0.5, CZF_TAU / 5.0) - CZF_PI / 5.0) * r, 0.03);
        rings2 = bolt * czf_band(r / grow - 0.5, 0.4, 0.05) * (0.6 + 0.4 * czf_hash11(floor(t * 24.0) + seed));
    }
    else if (type == 2)
    {
        circles = czf_dashed_ring(qs, 0.93, 0.016, 0.0, 0.5, 0.0) + czf_poly_ring(qs, 6.0, 0.78, 0.016, rot) + czf_poly_ring(qs, 3.0, 0.55, 0.016, -rot * 1.6) + czf_poly_ring(qs, 3.0, 0.55, 0.016, -rot * 1.6 + CZF_PI);
        rings2 = czf_tick_ring(qs, 0.86, 0.045, 18.0, rot * 0.7) + czf_dashed_ring(qs, 0.40, 0.014, 12.0, 0.5, rot * 2.0);
        col *= 1.0 - 0.6 * czf_band(r - 0.42 * fire, 0.10, 0.08) * fire;          // dark throat of the void
    }
    else if (type == 3)
    {
        float six = abs(czf_mod(a + rot * 0.4, CZF_TAU / 6.0) - CZF_PI / 6.0);
        float spokes = czf_glow(six * r, 0.022) * czf_band(r / grow - 0.5, 0.42, 0.03);
        float barbs = czf_glow(abs(six * r - (r / grow - 0.35) * 0.45), 0.02) * czf_band(r / grow - 0.6, 0.2, 0.03);
        circles = czf_poly_ring(qs, 6.0, 0.90, 0.016, rot * 0.4 + CZF_PI / 6.0) + czf_dashed_ring(qs, 0.70, 0.014, 12.0, 0.5, -rot);
        rings2 = spokes + barbs * 0.8;
    }
    else if (type == 4)
    {
        float petals = 0.5 + 0.5 * cos((a + rot * 0.6) * 8.0);
        circles = czf_glow(r / grow - (0.74 + 0.14 * petals), 0.018) + czf_dashed_ring(qs, 0.95, 0.014, 16.0, 0.5, -rot * 0.8);
        float petals2 = 0.5 + 0.5 * cos((a - rot) * 5.0);
        rings2 = czf_glow(r / grow - (0.42 + 0.12 * petals2), 0.018) + czf_tick_ring(qs, 0.58, 0.03, 10.0, rot);
    }
    else if (type == 5)
    {
        float swirl = czf_noise(float2(a * 2.0 + r * 5.0 - t * 4.0, r * 3.0 - t * 2.0));
        circles = czf_dashed_ring(qs, 0.90, 0.02, 7.0, 0.35, rot * 1.5 + r * 2.0) + czf_dashed_ring(qs, 0.70, 0.02, 5.0, 0.35, -rot * 2.1 - r * 2.0);
        rings2 = swirl * czf_band(r / grow - 0.5, 0.35, 0.2) * 0.9;
    }
    else if (type == 6)
    {
        circles = czf_poly_ring(qs, 4.0, 0.88, 0.012, rot) + czf_poly_ring(qs, 4.0, 0.88, 0.012, rot + CZF_PI / 4.0) + czf_dashed_ring(qs, 0.62, 0.012, 0.0, 0.5, 0.0);
        rings2 = czf_star_rays(czf_rot(qs, -rot * 0.7), 4.0, 40.0) * czf_band(r / grow, 0.95, 0.05) * 0.9 + czf_tick_ring(qs, 0.7, 0.04, 24.0, rot * 2.0) * 0.7;
    }
    else if (type == 7)
    {
        circles = czf_dashed_ring(qs, 0.95, 0.014, 0.0, 0.5, 0.0) + czf_dashed_ring(qs, 0.88, 0.012, 32.0, 0.5, rot * 0.5) + czf_tick_ring(qs, 0.80, 0.03, 8.0, -rot * 0.5);
        float2 qo = czf_rot(qs, rot * 0.35) / 0.72;
        rings2 = czf_orange_slice(qo) * step(length(qo), 1.05) + czf_dashed_ring(qs, 0.30, 0.012, 8.0, 0.5, -rot);
    }
    else
    {
        circles = czf_dashed_ring(qs, 0.8, 0.02, 6.0, 0.5, rot);
    }
    float inside = step(r / max(grow, 0.001), 1.2);
    float3 ringCol = type == 6 ? czf_hue(a / CZF_TAU + t * 0.2) : lerp(cBody, cCore, 0.45);
    col += ringCol * circles * inside * on * 1.6;
    col += lerp(cEdge, cCore, 0.3) * rings2 * inside * on * 1.2;

    // converging particles while charging (and a slower trickle while firing)
    float conv = 0.0;
    float count = quality > 0.5 ? 14.0 : 8.0;
    for (int i = 0; i < 14; i++)
    {
        if (float(i) >= count) break;
        float fi = float(i);
        float h = czf_hash11(fi * 7.13 + seed);
        float ph = frac(h + t * (0.9 + h * 0.8) * (0.5 + charge));
        float pr = lerp(1.15, 0.08, ph * ph);
        float pa = h * CZF_TAU + fi * 2.399 + ph * 1.2;
        float2 pp = float2(cos(pa), sin(pa)) * pr;
        float2 dv = q - pp;
        // stretch each mote along its inward path so it reads as a streak
        float2 dir = float2(cos(pa), sin(pa));
        float along = dot(dv, dir);
        float across = dot(dv, float2(-dir.y, dir.x));
        conv += czf_glow(across, 0.022) * czf_glow(along, 0.07 + 0.08 * ph) * (0.3 + 0.7 * ph);
    }
    col += lerp(cBody, cCore, 0.6) * conv * (charge * 1.6 + fire * 0.5);

    // release flash: a soft bloom with long star rays
    if (flash > 0.001)
    {
        float rays = czf_star_rays(czf_rot(q, 0.3), 6.0, 60.0) + czf_star_rays(q, 2.0, 200.0) * 0.8;
        col += cCore * (czf_glow(r, 0.55) * 2.4 + rays * exp(-r * 2.2) * 2.0) * flash;
        col += cBody * czf_glow(r - (1.0 - flash) * 1.1, 0.06) * flash * 1.6;       // expanding shock ring
    }

    float fade = 1.0 - smoothstep(1.15, 1.45, r);
    float alpha = saturate(orb * 0.8) * on;
    return float4(col * fade, alpha * fade);
}

// =================================================================================================
//  Layer 7 — impact.  q = position relative to the hit point in units of the impact radius
//  (+x points along the incoming beam). power 0..1.
// =================================================================================================
float4 czf_impact(int type, float2 q, float t, float seed, float level, float power, float quality, float hue)
{
    float3 cCore = czf_beam_core_colour(type);
    float3 cBody = czf_beam_body_colour(type);
    float3 cEdge = czf_beam_edge_colour(type);
    if (hue != 0.0)
    {
        cBody = max(czf_hue_rotate(cBody, hue), czf_v3(0.0));
        cEdge = max(czf_hue_rotate(cEdge, hue), czf_v3(0.0));
    }
    float r = length(q);
    float a = atan2(q.y, q.x);
    float3 col = czf_v3(0.0);

    // flare
    float flick = 0.85 + 0.15 * czf_hash11(floor(t * 28.0) + seed);
    float flare = czf_glow(r, 0.22) * flick;
    col += cCore * flare * 3.2 + cBody * czf_glow(r, 0.5) * 1.0;
    float rays = czf_star_rays(czf_rot(q, t * 0.7), 4.0, 50.0) * exp(-r * 3.0);
    col += cCore * rays * 1.4 * flick;

    // shockwave rings, shed repeatedly
    float ph = frac(t * 2.2 + seed);
    float ring = czf_glow(r - ph * 0.95, 0.035 + 0.03 * ph) * (1.0 - ph);
    float ph2 = frac(t * 2.2 + seed + 0.5);
    ring += czf_glow(r - ph2 * 0.95, 0.035 + 0.03 * ph2) * (1.0 - ph2);
    col += lerp(cBody, cCore, 0.4) * ring * 1.3;

    // sparks: streaks flying out, biased back towards the beam (they splash off the surface)
    float sparks = 0.0;
    float n = quality > 0.5 ? 16.0 : 9.0;
    for (int i = 0; i < 16; i++)
    {
        if (float(i) >= n) break;
        float fi = float(i);
        float h = czf_hash11(fi * 3.71 + seed * 1.3);
        float sp = frac(h * 5.3 + t * (1.6 + h * 1.8));
        float sa = CZF_PI + (h - 0.5) * 4.4 + sin(fi * 12.9) * 0.3;
        float2 dir = float2(cos(sa), sin(sa));
        float2 pp = dir * (0.12 + sp * 0.95);
        float2 dv = q - pp;
        float along = dot(dv, dir);
        float across = dot(dv, float2(-dir.y, dir.x));
        sparks += czf_glow(across, 0.014) * czf_glow(along, 0.10 * (1.0 - sp * 0.5)) * (1.0 - sp);
    }
    col += lerp(cBody, cCore, 0.6) * sparks * 2.0;

    // element-specific burst
    float burst = 0.0;
    if (type == 0)
    {
        burst = czf_star_rays(czf_rot(q, -t * 0.4), 10.0, 8.0) * czf_band(r - 0.45, 0.3, 0.25) * 0.8;
        col += float3(1.0, 0.6, 0.15) * burst;
    }
    else if (type == 1)
    {
        float fork = abs(czf_mod(a + czf_noise1(r * 7.0 + floor(t * 22.0) * 1.7) * 0.8, CZF_TAU / 6.0) - CZF_PI / 6.0) * r;
        burst = czf_glow(fork, 0.02) * czf_band(r - 0.5, 0.45, 0.1) * (0.5 + 0.5 * czf_hash11(floor(t * 22.0) + 3.0));
        col += cCore * burst * 1.6;
    }
    else if (type == 2)
    {
        float arms = pow(0.5 + 0.5 * sin(a * 3.0 + r * 11.0 + t * 7.0), 3.0);
        burst = arms * czf_band(r - 0.55, 0.3, 0.2);
        col = col * smoothstep(0.02, 0.26, r) + lerp(cBody, cEdge, 0.6) * burst * 1.0 + cCore * czf_glow(r - 0.28, 0.035) * 1.8;
    }
    else if (type == 3)
    {
        float six = abs(czf_mod(a + seed, CZF_TAU / 8.0) - CZF_PI / 8.0);
        burst = (1.0 - smoothstep(0.0, 0.10, six * (0.4 + r))) * czf_band(r - 0.45, 0.42, 0.05);
        col += lerp(cBody, cCore, 0.7) * burst * 1.1;
    }
    else if (type == 4)
    {
        float petals = 0.5 + 0.5 * cos((a + t) * 6.0);
        burst = czf_glow(r - (0.45 + 0.2 * petals) * (0.7 + 0.3 * sin(t * 6.0)), 0.04);
        col += float3(0.6, 1.0, 0.45) * burst * 1.3;
    }
    else if (type == 5)
    {
        float fl = czf_fbm2(float2(a * 2.5 - t * 1.5, r * 4.0 - t * 5.0));
        float tongues = smoothstep(0.35, 0.75, fl) * (1.0 - smoothstep(0.25, 0.25 + 0.75 * fl, r));
        burst = tongues;
        col += czf_ramp3(cEdge, cBody, float3(1.0, 0.8, 0.3), tongues * fl * 1.6) * burst * 1.2;
    }
    else if (type == 6)
    {
        // refraction: thin rainbow rays leave the hit point
        float fan = abs(czf_mod(a + CZF_PI / 5.0, CZF_TAU / 5.0) - CZF_PI / 5.0) * r;
        burst = czf_glow(fan, 0.012) * czf_band(r - 0.55, 0.45, 0.05);
        col += czf_hue(a / CZF_TAU + t * 0.3) * burst * 2.2;
    }
    else if (type == 7)
    {
        float2 qo = czf_rot(q, t * 0.6) / 0.8;
        burst = czf_orange_slice(qo) * step(length(qo), 1.05) * 0.8 + czf_glow(r - 0.9, 0.03);
        col += float3(1.0, 0.8, 0.35) * burst * 1.1;
    }

    float fade = 1.0 - smoothstep(0.9, 1.2, r);
    float alpha = saturate(flare * 0.8);
    return float4(col * fade * power, alpha * fade * power);
}

#endif

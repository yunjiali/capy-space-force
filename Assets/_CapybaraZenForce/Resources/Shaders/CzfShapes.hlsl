#ifndef CZF_SHAPES_INCLUDED
#define CZF_SHAPES_INCLUDED

// =================================================================================================
//  Procedural 2D shapes for everything that is drawn as a batched quad: hostile bullets, friendly
//  shots, pickups' glows, particles, hazard zones, hostile lasers and lightning arcs.
//  Restricted dialect (see CzfCommon.hlsl). Everything returns premultiplied colour.
//
//  Readability rule: hostile bullets carry meaning in their SHAPE, always have a dark outline and a
//  bright rim, and are drawn above everything else. Friendly shots are softer and never outlined.
// =================================================================================================

// ---- signed distances, all fitting inside the unit circle; +x is the direction of travel -----------
float czf_sd_box(float2 p, float2 b) { float2 d = abs(p) - b; return length(max(d, float2(0.0, 0.0))) + min(max(d.x, d.y), 0.0); }

float czf_sd_rhombus(float2 p, float2 b)
{
    p = abs(p);
    float h = clamp((-2.0 * (p.x * b.x - p.y * b.y) + b.x * b.x - b.y * b.y) / dot(b, b), -1.0, 1.0);
    float d = length(p - 0.5 * b * float2(1.0 - h, 1.0 + h));
    return d * sign(p.x * b.y + p.y * b.x - b.x * b.y);
}

float czf_sd_star5(float2 p, float r, float rf)
{
    float2 k1 = float2(0.809016994, -0.587785252);
    float2 k2 = float2(-k1.x, k1.y);
    p.x = abs(p.x);
    p -= 2.0 * max(dot(k1, p), 0.0) * k1;
    p -= 2.0 * max(dot(k2, p), 0.0) * k2;
    p.x = abs(p.x);
    p.y -= r;
    float2 ba = rf * float2(-k1.y, k1.x) - float2(0.0, 1.0);
    float h = clamp(dot(p, ba) / dot(ba, ba), 0.0, r);
    return length(p - ba * h) * sign(p.y * ba.x - p.x * ba.y);
}

float czf_sd_teardrop(float2 p)
{
    // round head at +x, tail tapering to -x
    float head = length(p - float2(0.35, 0.0)) - 0.55;
    float t = saturate((0.35 - p.x) / 1.25);
    float tail = abs(p.y) - 0.55 * (1.0 - t) * (1.0 - t * 0.35);
    float body = max(tail, max(p.x - 0.35, -p.x - 0.9));
    return min(head, body);
}

float czf_sd_shape(int shape, float2 p)
{
    if (shape == 0) return length(p) - 0.82;                                             // orb
    if (shape == 1) return czf_sd_rhombus(p, float2(0.98, 0.30));                        // needle
    if (shape == 2) return czf_sd_rhombus(p, float2(0.90, 0.66)) - 0.04;                 // diamond
    if (shape == 3) return czf_sd_star5(float2(p.y, p.x), 0.92, 0.48) - 0.03;            // star
    if (shape == 4) return abs(length(p) - 0.62) - 0.22;                                 // ring
    if (shape == 5)                                                                      // shard: a lopsided crystal
    {
        float2 q = float2(p.x + 0.1, p.y);
        return max(czf_sd_rhombus(q, float2(0.95, 0.42)), -(q.x + 0.55) * 0.9 - abs(q.y) * 0.2);
    }
    if (shape == 6) return czf_sd_teardrop(p);                                           // flame
    if (shape == 7) return length(p) - 0.84;                                             // bubble (hollow look comes from shading)
    if (shape == 8) return czf_sd_box(p, float2(0.60, 0.60)) - 0.08;                     // square
    if (shape == 9)                                                                      // bolt: a zig-zag
    {
        float d1 = czf_sd_segment(p, float2(0.85, 0.25), float2(0.05, -0.20));
        float d2 = czf_sd_segment(p, float2(0.05, -0.20), float2(-0.05, 0.20));
        float d3 = czf_sd_segment(p, float2(-0.05, 0.20), float2(-0.85, -0.25));
        return min(d1, min(d2, d3)) - 0.20;
    }
    if (shape == 10) return czf_sd_leaf(p, 0.92, 0.46);                                  // petal
    if (shape == 11)                                                                     // skull (round and cute): head + jaw
    {
        float head = length(p - float2(0.1, 0.0)) - 0.62;
        float jaw = czf_sd_box(p - float2(-0.45, 0.0), float2(0.22, 0.30)) - 0.10;
        return min(head, jaw);
    }
    if (shape == 12) return czf_sd_box(p, float2(0.92, 0.34)) - 0.06;                    // capsule / pellet
    if (shape == 13) return max(abs(p.y) - 0.5 * (1.0 - (p.x * 0.5 + 0.5)) - 0.06, abs(p.x) - 0.92);   // wedge (slice)
    if (shape == 14) return czf_sd_ngon(p, 6.0, 0.86);                                   // hexagon
    if (shape == 15) return czf_sd_ngon(float2(-p.x, p.y), 3.0, 0.9);                    // triangle pointing along +x
    if (shape == 16)                                                                     // four-pointed sparkle
    {
        float2 a = abs(p);
        return (a.x + a.y) - 0.92 + 1.6 * min(a.x, a.y);
    }
    if (shape == 17)                                                                     // crescent
    {
        return max(length(p) - 0.86, -(length(p - float2(-0.38, 0.0)) - 0.70));
    }
    if (shape == 18)                                                                     // heart (point towards -x)
    {
        float2 q = float2(abs(p.y), -p.x + 0.25);
        float a = length(q - float2(0.33, 0.25)) - 0.40;
        float b = czf_sd_rhombus(float2(q.x, q.y + 0.42), float2(0.62, 0.62));
        return min(a, max(b, q.y - 0.3));
    }
    if (shape == 19) return min(czf_sd_box(p, float2(0.28, 0.9)), czf_sd_box(p, float2(0.9, 0.28)));   // plus
    return length(p) - 0.82;
}

// ---- hostile bullets --------------------------------------------------------------------------------
// style.x outline width multiplier, style.y glow multiplier, style.z high contrast (0/1), style.w flicker phase
float4 czf_bullet(int shape, float2 p, float3 col, float t, float4 style)
{
    float d = czf_sd_shape(shape, p * 1.18);                 // leave a margin for outline and glow inside the quad
    float px = 0.045;                                        // soft anti-aliasing width in shape units
    float3 rimCol = col;
    float3 fill = lerp(col, float3(1.0, 1.0, 1.0), 0.86);
    if (style.z > 0.5) { rimCol = float3(1.0, 0.1, 0.75); fill = float3(1.0, 1.0, 1.0); }

    float inside = 1.0 - smoothstep(-px, px, d);
    float rim = 1.0 - smoothstep(0.10, 0.30, abs(d + 0.16)); // saturated band just inside the edge
    float outlineW = 0.12 * style.x;
    float outline = (1.0 - smoothstep(outlineW - px, outlineW + px, d)) * (1.0 - inside);   // dark ring: colour 0, coverage ~1
    float glow = exp(-max(d - outlineW, 0.0) * 7.0) * (1.0 - inside) * (1.0 - outline) * style.y;
    float pulse = 0.9 + 0.1 * sin(t * 9.0 + style.w);

    float3 c = lerp(fill, rimCol * 0.92, rim) * inside * pulse * 1.2;
    if (shape == 7)
    {
        // bubble: transparent middle, bright wall, a glint
        float wall = 1.0 - smoothstep(0.0, 0.26, abs(d + 0.13));
        float glint = czf_glow(length(p * 1.18 - float2(0.25, 0.30)), 0.14);
        c = (rimCol * wall * 1.2 + float3(1.0, 1.0, 1.0) * (glint * 1.1 + 0.18)) * inside;
    }
    if (shape == 11)
    {
        // friendly round eyes so the "skull" reads as cute
        float2 q = p * 1.18;
        float eyes = min(length(q - float2(0.16, 0.24)), length(q - float2(0.16, -0.24))) - 0.15;
        c = lerp(c, float3(0.06, 0.02, 0.10), 1.0 - smoothstep(-px, px, eyes));
    }
    c += rimCol * glow * 0.75 * (1.0 - smoothstep(0.72, 1.0, length(p)));
    float alpha = saturate(inside + outline * 0.94);
    return float4(c, alpha);
}

// ---- friendly shots ---------------------------------------------------------------------------------
float4 czf_shot(int shape, float2 p, float3 colA, float3 colB, float t, float opacity)
{
    float d = czf_sd_shape(shape, p * 1.25);
    float inside = 1.0 - smoothstep(-0.06, 0.06, d);
    float heart = 1.0 - smoothstep(-0.55, -0.05, d);
    float glow = exp(-max(d, 0.0) * 5.0) * (1.0 - inside);
    float3 c = (lerp(colA, float3(1.0, 1.0, 1.0), heart * 0.85) * inside * 1.5 + colB * glow * 0.8) * opacity;
    return float4(c, inside * 0.55 * opacity);
}

// ---- particles --------------------------------------------------------------------------------------
// kind: 0 soft dot, 1 spark (stretched along +x), 2 ring, 3 four-point star, 4 smoke puff, 5 shape sdf (param = shape id), 6 flare with rays
float4 czf_particle(int kind, float2 p, float4 col, float param, float t)
{
    float r = length(p);
    float a = 0.0;
    float cover = 0.0;
    if (kind == 0) a = czf_glow(r, 0.42);
    else if (kind == 1) a = czf_glow(p.y, 0.16) * czf_glow(p.x, 0.62);
    else if (kind == 2) a = czf_glow(r - 0.78, 0.05 + 0.10 * param) * (1.0 - smoothstep(0.9, 1.0, r));
    else if (kind == 3) { float2 q = abs(p); a = saturate(1.0 - ((q.x + q.y) + 2.2 * min(q.x, q.y)) / 0.95); a = a * a + czf_glow(r, 0.22); }
    else if (kind == 4)
    {
        float n = czf_noise(p * 2.2 + float2(param * 7.0, t * 0.6));
        a = (1.0 - smoothstep(0.35, 0.95, r + (n - 0.5) * 0.5)) * 0.8;
        cover = a * 0.6;
    }
    else if (kind == 5)
    {
        float d = czf_sd_shape(int(param + 0.5), p * 1.15);
        a = 1.0 - smoothstep(-0.05, 0.05, d);
        cover = a * 0.9;
    }
    else { a = czf_glow(r, 0.3) + czf_star_rays(p, 4.0, 40.0) * exp(-r * 3.0) * 0.9; a *= 1.0 - smoothstep(0.85, 1.0, r); }
    return float4(col.rgb * a * col.a, cover * col.a);
}

// ---- hostile lasers ---------------------------------------------------------------------------------
// p.x along the laser in world units, p.y across in units of the half-width. warn 0..1 while telegraphing, live 0/1 (firing).
float4 czf_laser(float2 p, float len, float t, float warn, float live, float3 col, float highContrast)
{
    float d = abs(p.y);
    float ends = smoothstep(0.0, 0.25, p.x) * (1.0 - smoothstep(len - 0.25, len, p.x));
    if (live < 0.5)
    {
        // warning: a thin dashed guide line that thickens and brightens as the shot approaches — never damaging
        float dash = step(0.5, frac(p.x * 1.4 - t * 3.0));
        float line1 = (1.0 - smoothstep(0.04 + 0.10 * warn, 0.10 + 0.14 * warn, d)) * dash;
        float bounds = czf_glow(d - 1.0, 0.05) * (0.3 + 0.7 * warn) * (0.6 + 0.4 * sin(t * 18.0 * warn));
        float3 c = col * (line1 * (0.5 + warn) + bounds * 0.9);
        return float4(c * ends, line1 * 0.25 * ends);
    }
    float core = 1.0 - smoothstep(0.30, 0.48, d);
    float body = 1.0 - smoothstep(0.55, 0.86, d);
    float outline = (1.0 - smoothstep(0.90, 1.0, d)) * (1.0 - body);
    float flow = 0.85 + 0.15 * sin(p.x * 5.0 - t * 30.0);
    float3 rimCol = highContrast > 0.5 ? float3(1.0, 0.1, 0.75) : col;
    float3 c = lerp(rimCol * 1.3, float3(1.0, 1.0, 1.0) * 1.8, core) * body * flow;
    return float4(c * ends, saturate(body + outline * 0.9) * ends);
}

// ---- lightning arcs (chain lightning, prism rays, fracture lines, drone links) --------------------
// p.x along 0..len (world units), p.y across (world units). life 0..1 (1 = fresh).
float4 czf_arc(int style, float2 p, float len, float t, float seed, float life, float3 col)
{
    float jag = (style == 1 || style == 2 || style == 4) ? 0.0 : 1.0;          // rays are straight
    float pin = smoothstep(0.0, 0.5, p.x) * (1.0 - smoothstep(len - 0.5, len, p.x));
    float off = (czf_noise(float2(p.x * 2.6, seed + floor(t * 24.0) * 3.1)) - 0.5) * 0.55 * pin * jag
              + (czf_noise(float2(p.x * 7.0, seed * 1.7 + floor(t * 24.0) * 5.3)) - 0.5) * 0.18 * pin * jag;
    float d = abs(p.y - off);
    float core = czf_glow(d, 0.045);
    float halo = czf_glow(d, 0.16);
    float ends = smoothstep(-0.05, 0.1, p.x) * (1.0 - smoothstep(len - 0.1, len + 0.05, p.x));
    float3 c = (float3(1.0, 1.0, 1.0) * core * 2.4 + col * halo * 1.1) * life * ends;
    return float4(c, core * 0.5 * life * ends);
}

// =================================================================================================
//  Zones. p is in world units relative to the zone centre (already rotated into the zone's frame);
//  size = (radius, width, height, param). warn 0..1 fills up during the telegraph; live 0/1;
//  progress 0..1 across the live time.
//
//  Hostile zones follow one grammar so that a child can learn it once:
//    telegraph = red-orange hatched outline that fills up, never harmful;
//    active  = solid, bright, with a dark edge.
//  kind uses the simulation's ZoneKind numbering.
// =================================================================================================
float czf_zone_hatch(float2 p, float t)
{
    return step(0.5, frac((p.x + p.y) * 1.6 - t * 0.9));
}

float4 czf_zone_warning(float d, float2 p, float t, float warn, float3 col)
{
    // d: signed distance to the zone's edge in world units (negative inside)
    float inside = 1.0 - smoothstep(-0.03, 0.03, d);
    float edge = czf_glow(d, 0.05);
    float fill = inside * czf_zone_hatch(p, t) * (0.10 + 0.22 * warn);
    float blink = 0.65 + 0.35 * sin(t * (6.0 + 14.0 * warn));
    float3 c = col * (edge * (0.7 + 0.9 * warn) * blink + fill);
    return float4(c, inside * 0.10 * warn);
}

// Signed distance to the DAMAGING shape of a zone — this mirrors ZoneSystem.Contains in the simulation exactly,
// so what is drawn is what hurts. size = (Radius, Width, Height, Param) straight from the simulation's Zone.
float czf_zone_sd(int kind, float2 p, float4 size)
{
    float r = length(p);
    if (kind == 1 || kind == 3 || kind == 4 || kind == 6 || kind == 7 || kind == 10 || kind == 25)
        return czf_sd_box(p, float2(max(size.y, 0.001) * 0.5, max(size.z, 0.001) * 0.5));
    if (kind == 13)
    {
        // rotating barrier: Param arms reaching from Height to Radius, Width thick
        float arms = max(1.0, floor(size.w + 0.5));
        float best = 1000.0;
        for (int k = 0; k < 8; k++)
        {
            if (float(k) >= arms) break;
            float a = float(k) * CZF_TAU / arms;
            float2 dir = float2(cos(a), sin(a));
            best = min(best, czf_sd_segment(p, dir * size.z, dir * size.x));
        }
        return best - size.y * 0.5;
    }
    if (kind == 14)
    {
        // shockwave: a band Width thick at Radius, with Param safe gaps of half-angle Height centred on k * tau / Param
        float band = abs(r - size.x) - size.y * 0.5;
        float gaps = floor(size.w + 0.5);
        if (gaps < 0.5) return band;
        float stepA = CZF_TAU / gaps;
        float a = atan2(p.y, p.x);
        float rel = abs(a - floor(a / stepA + 0.5) * stepA);
        return max(band, (size.z - rel) * max(r, 0.05));      // inside a gap → positive (safe)
    }
    return r - max(size.x, 0.001);
}

float4 czf_zone(int kind, float2 p, float4 size, float t, float warn, float live, float progress, float3 col, float seed)
{
    float r = length(p);
    float a = atan2(p.y, p.x);
    float radius = max(size.x, 0.001);
    float d = czf_zone_sd(kind, p, size);
    float fadeOut = 1.0 - smoothstep(0.85, 1.0, progress);
    float fadeIn = smoothstep(0.0, 0.06, progress);
    float env = fadeIn * fadeOut;
    float inside = 1.0 - smoothstep(-0.04, 0.04, d);

    // ---------------- hostile ----------------
    if (kind <= 17)
    {
        float3 warnCol = float3(1.0, 0.36, 0.12);
        if (live < 0.5) return czf_zone_warning(d, p, t, warn, warnCol);

        if (kind == 0)          // lava eruption
        {
            float n = czf_fbm2(p * 1.6 + float2(0.0, -t * 1.5));
            float3 c = czf_ramp3(float3(0.75, 0.05, 0.0), float3(1.0, 0.45, 0.05), float3(1.0, 0.95, 0.6), n * 1.2 + (1.0 - r / radius) * 0.5);
            float edge = czf_glow(d, 0.08);
            return float4((c * inside * 1.3 + float3(1.0, 0.6, 0.1) * edge) * env, inside * 0.85 * env);
        }
        if (kind == 1 || kind == 6)   // fire barrier / ice barrier
        {
            float3 a0 = kind == 1 ? float3(0.85, 0.08, 0.0) : float3(0.15, 0.35, 0.9);
            float3 a1 = kind == 1 ? float3(1.0, 0.55, 0.08) : float3(0.55, 0.85, 1.0);
            float3 a2 = kind == 1 ? float3(1.0, 0.95, 0.6) : float3(0.95, 1.0, 1.0);
            float n = kind == 1 ? czf_fbm2(float2(p.x * 2.0, p.y * 3.0 - t * 3.0)) : 1.0 - smoothstep(0.0, 0.2, abs(czf_noise(p * 3.0 + seed) - 0.5));
            float3 c = czf_ramp3(a0, a1, a2, n + (1.0 - saturate(-d * 4.0)) * 0.15);
            float edge = czf_glow(d + 0.04, 0.05);
            return float4((c * inside * 1.2 + a2 * edge * 0.8) * env, inside * 0.9 * env);
        }
        if (kind == 2 || kind == 9)   // whirlpool / gravity well: spiral arms pulling inwards
        {
            float3 c0 = kind == 2 ? float3(0.1, 0.55, 0.9) : float3(0.55, 0.2, 0.95);
            float arms = 0.5 + 0.5 * sin(a * 3.0 + log(max(r, 0.01)) * 5.0 + t * (kind == 2 ? 4.0 : -5.0));
            float body = inside * (0.25 + 0.75 * arms * arms) * (0.35 + 0.65 * r / radius);
            float eye = czf_glow(r, radius * 0.16);
            float3 c = c0 * body * 0.9 + float3(1.0, 1.0, 1.0) * czf_glow(d, 0.04) * 0.5;
            c *= 1.0 - eye * (kind == 9 ? 0.9 : 0.3);
            return float4(c * env, inside * (0.22 + eye * 0.5) * env);
        }
        if (kind == 3 || kind == 4)   // current / wind gust: chevrons drifting along +x (the push direction)
        {
            float3 c0 = kind == 3 ? float3(0.25, 0.75, 1.0) : float3(0.85, 0.95, 1.0);
            float2 pc = czf_rot(p, -size.w);
            float chev = frac((pc.x - abs(pc.y) * 0.6) * 0.9 - t * 1.6);
            float streak = smoothstep(0.0, 0.12, chev) * (1.0 - smoothstep(0.12, 0.38, chev));
            return float4(c0 * (streak * 0.7 + czf_glow(d, 0.04) * 0.6) * inside * env + c0 * czf_glow(d, 0.04) * 0.4 * env, inside * 0.10 * env);
        }
        if (kind == 5)          // slippery ice: a glassy sheet
        {
            float glint = pow(czf_noise(p * 2.5 + float2(t * 0.2, 0.0)), 3.0);
            float cracks = 1.0 - smoothstep(0.0, 0.05, abs(czf_noise(p * 1.4 + seed) - 0.5));
            float3 c = float3(0.55, 0.85, 1.0) * (0.18 + glint * 0.8 + cracks * 0.35) * inside + float3(0.8, 0.95, 1.0) * czf_glow(d, 0.04) * 0.7;
            return float4(c * env, inside * 0.25 * env);
        }
        if (kind == 7)          // laser gate: a beam between two posts, blinking
        {
            float core = 1.0 - smoothstep(0.2, 0.5, abs(p.y) / max(size.z * 0.5, 0.01));
            float3 c = lerp(float3(1.0, 0.15, 0.3), float3(1.0, 1.0, 1.0), core) * inside * (0.9 + 0.1 * sin(p.x * 8.0 - t * 30.0)) * 1.4;
            return float4(c * env, inside * 0.9 * env);
        }
        if (kind == 8)          // EMP field: a hex-cell dome that jams weapons
        {
            float2 g = p * 2.2;
            float cells = 1.0 - smoothstep(0.0, 0.10, czf_tri(g.x + 0.5 * floor(g.y)) * czf_tri(g.y));
            float3 c = float3(0.35, 0.9, 1.0) * (cells * 0.5 + 0.12) * inside * (0.7 + 0.3 * sin(t * 12.0)) + float3(0.6, 1.0, 1.0) * czf_glow(d, 0.05);
            return float4(c * env, inside * 0.15 * env);
        }
        if (kind == 10)         // vine sweep
        {
            float w = 1.0 - smoothstep(0.6, 1.0, abs(p.y) / max(size.z * 0.5, 0.01));
            float thorn = step(0.82, czf_tri(p.x * 2.5)) * step(0.5, abs(p.y) / max(size.z * 0.5, 0.01));
            float3 c = lerp(float3(0.10, 0.45, 0.12), float3(0.45, 0.95, 0.30), w) * inside * 1.1 + float3(0.9, 1.0, 0.5) * thorn * inside * 0.6;
            return float4(c * env, inside * 0.92 * env);
        }
        if (kind == 11)         // candy bumper: a striped sweet that bounces bullets
        {
            float stripes = step(0.5, frac(a / CZF_TAU * 6.0 + r * 0.8 - t * 0.3));
            float3 c = lerp(float3(1.0, 0.45, 0.7), float3(1.0, 1.0, 1.0), stripes) * inside * 0.9 + float3(1.0, 0.8, 0.9) * czf_glow(d, 0.06);
            return float4(c * env, inside * 0.55 * env);
        }
        if (kind == 12)         // dream portal: a swirling doorway (harmless to aircraft, it moves bullets)
        {
            float sw = 0.5 + 0.5 * sin(a * 4.0 - r * 7.0 + t * 5.0);
            float3 c = lerp(float3(0.45, 0.25, 0.95), float3(1.0, 0.65, 0.95), sw) * inside * (0.4 + 0.6 * r / radius) + float3(1.0, 0.9, 1.0) * czf_glow(d, 0.05);
            return float4(c * env, inside * 0.3 * env);
        }
        if (kind == 13)         // rotating barrier: arms of light; the quad already rotates with the zone
        {
            float arm = inside;
            float hot = 1.0 - smoothstep(-size.y * 0.5, -size.y * 0.1, d);
            float3 c = lerp(float3(1.0, 0.22, 0.32), float3(1.0, 1.0, 1.0), hot) * arm * 1.4;
            float hub = czf_glow(r, 0.16);
            float outline = (1.0 - smoothstep(0.05, 0.11, d)) * (1.0 - arm);
            return float4((c + float3(1.0, 0.6, 0.6) * hub) * env, saturate(arm + outline * 0.9 + hub * 0.5) * env);
        }
        if (kind == 14)         // shockwave: an expanding band with safe gaps
        {
            float band = inside;
            float hot = 1.0 - smoothstep(-size.y * 0.5, -size.y * 0.15, d);
            float outline = (1.0 - smoothstep(0.05, 0.11, d)) * (1.0 - band);
            float3 c = lerp(float3(1.0, 0.45, 0.12), float3(1.0, 1.0, 1.0), hot) * band * 1.4;
            return float4(c * fadeOut, saturate(band + outline * 0.9) * fadeOut);
        }
        if (kind == 17)         // dark pulse: a throbbing violet disc with a bright, dark-edged rim
        {
            float throb = 0.75 + 0.25 * sin(t * 10.0 - r * 6.0);
            float rimD = czf_glow(d + 0.06, 0.06);
            float outline = (1.0 - smoothstep(0.05, 0.11, d)) * (1.0 - inside);
            float3 c = float3(0.45, 0.12, 0.85) * inside * throb + float3(1.0, 0.75, 1.0) * rimD * 1.2;
            return float4(c * env, saturate(inside * 0.8 + outline * 0.9) * env);
        }
        if (kind == 15)         // asteroid: drawn by a model; the zone only shows its danger ring
        {
            return float4(float3(1.0, 0.5, 0.2) * czf_glow(d, 0.04) * 0.8 * env, 0.0);
        }
        if (kind == 16)         // sugar cloud: a soft sparkling pink cloud (a helpful speed boost)
        {
            float n = czf_fbm2(p * 1.3 + float2(t * 0.15, seed));
            float cloud = (1.0 - smoothstep(0.5, 1.0, r / radius + (n - 0.5) * 0.5));
            float3 c = lerp(float3(1.0, 0.6, 0.8), float3(1.0, 0.95, 1.0), n) * cloud * 0.55;
            return float4(c * env, cloud * 0.25 * env);
        }
        return float4(warnCol * czf_glow(d, 0.05) * env, 0.0);
    }

    // ---------------- friendly (soft, never outlined, never hides hostile bullets) ----------------
    float pulse = 0.85 + 0.15 * sin(t * 4.0 + seed);
    float edge = czf_glow(d, 0.05);
    if (kind == 18)             // bubble dome
    {
        float wall = czf_glow(d + 0.06, 0.07);
        float glint = czf_glow(length(p - float2(-0.35, 0.4) * radius), radius * 0.18);
        float3 c = col * (wall * 1.2 + inside * 0.10) + float3(1.0, 1.0, 1.0) * glint * 0.5 * inside;
        return float4(c * env * pulse, inside * 0.06 * env);
    }
    if (kind == 19 || kind == 29)   // sanctuary / healing rain: gentle rising motes
    {
        float petals = 0.5 + 0.5 * cos(a * 8.0 + t * 0.8);
        float ringA = czf_glow(r - radius * (0.86 + 0.06 * petals), 0.035);
        float2 mq = float2(p.x * 5.0, p.y * 5.0 - t * 2.0);
        float motes = step(0.93, czf_hash21(floor(mq))) * czf_glow(length(frac(mq) - 0.5), 0.22) * inside;
        return float4(col * (ringA * 1.1 + inside * 0.10 + motes * 0.8) * env, 0.0);
    }
    if (kind == 23 || kind == 24)   // singularity / void orb: dark heart, bright accretion ring
    {
        float disc = czf_glow(r - radius * 0.55, radius * 0.16) * (0.6 + 0.4 * sin(a * 2.0 + t * 8.0));
        float heart = 1.0 - smoothstep(radius * 0.18, radius * 0.42, r);
        return float4(col * (disc * 1.5 + edge * 0.3) * env, heart * 0.9 * env);
    }
    if (kind == 25)             // fracture line (drawn in a rect frame): a crack of light
    {
        float crack = czf_glow(p.y - (czf_noise(float2(p.x * 3.0, seed)) - 0.5) * 0.25, 0.05);
        return float4((float3(1.0, 1.0, 1.0) * crack * 1.6 + col * czf_glow(p.y, 0.2) * 0.6) * inside * env, 0.0);
    }
    if (kind == 28)             // electric field
    {
        float n = czf_noise(float2(a * 3.0, floor(t * 16.0) + r * 2.0));
        float zap = (1.0 - smoothstep(0.0, 0.08, abs(n - 0.5))) * inside;
        return float4(col * (zap * 1.0 + edge * 0.8 + inside * 0.06) * env, 0.0);
    }
    // splash pool, frost field, bloom flower, stalk patch, burn ground, solar flower, drone link …
    float n2 = czf_noise(p * 2.0 + float2(seed, t * 0.5));
    return float4(col * (edge * 0.9 + inside * (0.10 + 0.14 * n2)) * env * pulse, 0.0);
}

#endif

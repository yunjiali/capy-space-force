#ifndef CZF_BACKDROP_INCLUDED
#define CZF_BACKDROP_INCLUDED

// =================================================================================================
//  Scrolling procedural backdrops, one style per world (restricted dialect — see CzfCommon.hlsl).
//  Backdrops are deliberately low in contrast and value so that bullets, beams and aircraft stay
//  readable; 3D props drawn above them carry the detail.
//
//  p      world position on the gameplay plane        scroll  distance flown (world units)
//  cTop / cBottom / cGround / cAccent / cFog          the world's palette (WorldDef)
// =================================================================================================

float czf_bd_stars(float2 q, float density, float size)
{
    float2 id = floor(q);
    float2 f = frac(q) - 0.5;
    float2 h = czf_hash22(id);
    float on = step(1.0 - density, h.x);
    return on * czf_glow(length(f - (h - 0.5) * 0.6), size * (0.5 + h.y));
}

float czf_bd_cracks(float2 q)
{
    return 1.0 - smoothstep(0.0, 0.06, abs(czf_fbm2(q) - 0.5));
}

float3 czf_backdrop(int style, float2 p, float scroll, float t, float3 cTop, float3 cBottom, float3 cGround, float3 cAccent, float3 cFog, float quality)
{
    float2 q = float2(p.x, p.y + scroll);                    // far layer
    float2 q2 = float2(p.x, p.y + scroll * 1.6);             // near layer (parallax)
    float v = saturate(p.y / 16.0 + 0.5);                    // 0 bottom of the screen, 1 top
    float3 base = lerp(cBottom, cTop, v);
    float3 c = base;

    if (style == 0)             // Orange Island: turquoise sea, sand bars, sun glints
    {
        float sea = czf_fbm2(q * 0.22 + float2(t * 0.02, 0.0));
        c = lerp(cBottom, cTop, sea);
        float island = czf_fbm2(q * 0.11 + float2(7.0, 3.0));
        float shore = smoothstep(0.60, 0.64, island);
        float grass = smoothstep(0.68, 0.72, island);
        c = lerp(c, lerp(cFog, c, 0.4), smoothstep(0.54, 0.60, island) * 0.7);      // shallows
        c = lerp(c, float3(0.93, 0.83, 0.58) * 0.8, shore);
        c = lerp(c, cGround, grass);
        float glint = pow(czf_noise(float2(q.x * 3.0 + t * 0.4, q.y * 9.0)), 6.0) * (1.0 - shore);
        c += cFog * glint * 0.25;
    }
    else if (style == 1)        // Emerald Amazon: canopy, a winding river
    {
        float canopy = czf_fbm3(q2 * 0.55);
        float clump = czf_noise(q2 * 1.7);
        c = lerp(cGround * 0.55, cGround, canopy) * (0.8 + 0.3 * clump);
        float river = abs(q.x - sin(q.y * 0.21) * 2.4 - sin(q.y * 0.07 + 1.0) * 1.2);
        float water = 1.0 - smoothstep(0.7, 1.0, river);
        c = lerp(c, lerp(cBottom, cTop, 0.5 + 0.5 * czf_noise(q * 0.8 + float2(0.0, t * 0.2))), water);
        c += cAccent * step(0.985, czf_hash21(floor(q2 * 3.0))) * 0.25 * (1.0 - water);   // blossom specks
    }
    else if (style == 2)        // Candy Cosmos: pastel swirls and sprinkles
    {
        float swirl = sin(q.x * 0.6 + sin(q.y * 0.33) * 2.0 + czf_fbm2(q * 0.25) * 4.0);
        c = lerp(cBottom, cTop, 0.5 + 0.5 * swirl);
        c = lerp(c, cGround, smoothstep(0.55, 0.75, czf_fbm2(q2 * 0.2 + 9.0)) * 0.6);
        float sprinkle = czf_bd_stars(q2 * 1.8, 0.12, 0.10);
        c += czf_hue(czf_hash21(floor(q2 * 1.8))) * sprinkle * 0.35;
    }
    else if (style == 3)        // Ocean of Dreams: deep water, caustics, light shafts
    {
        float ca = abs(czf_noise(q * 0.9 + float2(t * 0.15, 0.0)) - 0.5) + abs(czf_noise(q * 1.3 - float2(0.0, t * 0.12)) - 0.5);
        float caustic = pow(1.0 - saturate(ca * 2.2), 5.0);
        c = base + cFog * caustic * 0.22;
        float shaft = pow(czf_noise(float2(p.x * 0.5 + p.y * 0.18, t * 0.1)), 3.0) * v;
        c += cAccent * shaft * 0.12;
        c = lerp(c, cGround, smoothstep(0.62, 0.72, czf_fbm2(q2 * 0.16 + 4.0)) * 0.55);     // reefs below
    }
    else if (style == 4)        // Frost Kingdom: snowfields, blue ice, crevasses, aurora
    {
        float snow = czf_fbm3(q * 0.3);
        c = lerp(cGround, cFog, snow);
        float ice = smoothstep(0.52, 0.62, czf_fbm2(q * 0.14 + 11.0));
        c = lerp(c, lerp(cBottom, cTop, 0.5), ice * 0.75);
        c = lerp(c, cBottom * 0.5, czf_bd_cracks(q * 0.5) * ice * 0.7);
        float aur = pow(czf_noise(float2(p.x * 0.35 + t * 0.05, p.y * 0.08 + t * 0.03)), 2.0) * v * v;
        c += lerp(float3(0.2, 1.0, 0.7), cAccent, czf_noise1(p.x * 0.3 + t * 0.1)) * aur * 0.22;
    }
    else if (style == 5)        // Volcano Realm: basalt and glowing lava seams
    {
        float rock = czf_fbm3(q2 * 0.45);
        c = lerp(cGround * 0.5, cGround, rock);
        float seam = czf_bd_cracks(q2 * 0.28 + float2(0.0, t * 0.01));
        float lake = smoothstep(0.66, 0.74, czf_fbm2(q2 * 0.12 + 5.0));
        float heat = saturate(seam * 0.9 + lake);
        float3 lava = czf_ramp3(cBottom, cAccent, cTop, 0.4 + 0.6 * czf_noise(q2 * 1.2 + float2(0.0, t * 0.3)));
        c = lerp(c, lava, heat * 0.85);
        c += cFog * czf_noise(q * 0.2 + float2(t * 0.05, 0.0)) * 0.08;                   // ash haze
    }
    else if (style == 6)        // Sky Temple: high blue, cloud decks, golden light
    {
        float clouds = smoothstep(0.45, 0.75, czf_fbm3(q * 0.16 + float2(t * 0.01, 0.0)));
        float near = smoothstep(0.5, 0.8, czf_fbm3(q2 * 0.22 + float2(31.0, 0.0)));
        c = base;
        c = lerp(c, cFog * 0.85, clouds * 0.7);
        c = lerp(c, cFog, near * 0.6);
        c += cAccent * pow(czf_noise(float2(p.x * 0.2 - p.y * 0.1, 3.0)), 3.0) * 0.15;
    }
    else if (style == 7)        // Cyber City: dark towers, neon grid, traffic
    {
        float2 g = q2 * 0.5;
        float2 cell = floor(g);
        float2 f = frac(g);
        float h = czf_hash21(cell);
        float roof = step(0.08, f.x) * step(f.x, 0.92) * step(0.08, f.y) * step(f.y, 0.92);
        c = lerp(cBottom * 0.5, cGround * (0.5 + 0.6 * h), roof);
        float street = 1.0 - roof;
        float lane = step(0.6, frac(q2.y * 0.9 + h * 3.0 - t * (0.5 + h))) * street;
        c += cAccent * street * 0.10 + lerp(cAccent, cTop, h) * lane * 0.22;
        float win = step(0.72, czf_hash21(floor(g * 6.0))) * roof * step(0.5, h);
        c += cTop * win * 0.14;
    }
    else if (style == 8)        // Asteroid Frontier: stars, nebula, drifting dust
    {
        float neb = czf_fbm3(q * 0.09 + float2(5.0, 1.0));
        c = lerp(cBottom, cTop, neb * neb);
        c += cAccent * pow(czf_fbm2(q * 0.14 + 20.0), 3.0) * 0.35;
        c += czf_v3(1.0) * czf_bd_stars(q * 1.4, 0.10, 0.07) * 0.55;
        c += cFog * czf_bd_stars(q2 * 0.7, 0.06, 0.10) * 0.5;
        c += cGround * smoothstep(0.6, 0.8, czf_noise(q2 * 0.35)) * 0.10;
    }
    else if (style == 9)        // Gravity Galaxy: lensed star streams around distant wells
    {
        float2 w = float2(sin(q.y * 0.05) * 3.0, czf_mod(q.y, 28.0) - 14.0);
        float2 dv = float2(p.x - w.x, czf_mod(q.y, 28.0) - 14.0);
        float r = length(dv);
        float a = atan2(dv.y, dv.x);
        float arms = 0.5 + 0.5 * sin(a * 2.0 + log(max(r, 0.05)) * 4.0 - t * 0.3);
        c = lerp(cBottom, cTop, czf_fbm2(q * 0.1) * 0.8);
        c += cAccent * arms * arms * exp(-r * 0.22) * 0.30;
        c *= smoothstep(0.2, 1.6, r) * 0.6 + 0.4;
        c += czf_v3(1.0) * czf_bd_stars(q * 1.2 + float2(arms, 0.0), 0.09, 0.07) * 0.5;
    }
    else if (style == 10)       // Dream Wonderland: pastel dusk, soft clouds, moons and stars
    {
        float cl = smoothstep(0.4, 0.8, czf_fbm3(q * 0.18 + float2(t * 0.015, 0.0)));
        c = lerp(base, cFog, cl * 0.55);
        c = lerp(c, cGround, smoothstep(0.6, 0.85, czf_fbm2(q2 * 0.13 + 8.0)) * 0.5);
        float tw = 0.6 + 0.4 * sin(t * 2.0 + czf_hash21(floor(q * 1.1)) * CZF_TAU);
        c += cAccent * czf_bd_stars(q * 1.1, 0.10, 0.10) * tw * 0.6;
    }
    else if (style == 11)       // Nightmare Citadel: great dark flagstones, violet seams, drifting embers
    {
        float2 g = q2 * 0.36;
        float2 f = frac(g + float2(0.5 * floor(g.y), 0.0));
        float joint = 1.0 - smoothstep(0.0, 0.05, min(min(f.x, 1.0 - f.x), min(frac(g.y), 1.0 - frac(g.y))));
        float stone = czf_fbm2(q2 * 0.9);
        c = lerp(cGround * 0.45, cGround * 0.9, stone);
        c = lerp(c, cAccent * 0.9, joint * (0.35 + 0.25 * sin(t * 1.5 + g.y)));
        c += cTop * czf_bd_stars(q * 0.9 + float2(0.0, t * 0.2), 0.05, 0.08) * 0.35;
        c = lerp(c, cBottom, (1.0 - v) * 0.25);
    }
    else                        // menus and laboratories: a calm night sky
    {
        c = lerp(cBottom, cTop, v * v) + cAccent * czf_fbm2(q * 0.12) * 0.10;
        c += czf_v3(1.0) * czf_bd_stars(q * 1.3, 0.08, 0.07) * 0.5;
    }

    // gentle vignette towards the side walls keeps the eye on the lane
    float edge = smoothstep(3.2, 4.5, abs(p.x));
    c *= 1.0 - edge * 0.25;
    return c;
}

#endif

// The lie of the land, shared by ground, water and grass: height (exactly as Valley.Height), what grows where, fields and their rows. OWNER: land agent.
#ifndef BTTB_LAND
#define BTTB_LAND
#include "Common.hlsl"
TEXTURE2D(_LSunTex); SAMPLER(sampler_LSunTex);  // r height the sun clears here, metres; g how soft the edge of the shadow is
float4 _LSunOn;                                 // x how much of it to believe
/// Sun that gets past the hills, 0..1. Works at any height, so roofs catch the last light before the street does.
half LSunVis(float3 ws) { float2 s = SAMPLE_TEXTURE2D_LOD(_LSunTex, sampler_LSunTex, ws.xz / 4096 + .5, 0).rg; float g = max(s.g, .01); return lerp(1, smoothstep(-g, g, ws.y + g * .4 - s.r), _LSunOn.x); }
half LClouds(float3 ws) { return BClouds(ws) * LSunVis(ws); }
#define BClouds(ws) LClouds(ws)
#include "Surface.hlsl"
#undef BClouds

TEXTURE2D_FLOAT(_LHeight); TEXTURE2D(_LSlope); SAMPLER(sampler_LSlope); TEXTURE2D(_LGround); SAMPLER(sampler_LGround); TEXTURE2D(_LCrops); SAMPLER(sampler_LCrops); TEXTURE2D(_LFlow); SAMPLER(sampler_LFlow); TEXTURE2D(_LStamp); SAMPLER(sampler_LStamp); TEXTURE2D(_LWaves); SAMPLER(sampler_LWaves);
float4 _LMap;    // samples along a side, samples per metre, 0, kernel (0 straight, 1 Catmull-Rom as in Valley.Height)
float4 _LMapB;   // metres = texel * x + y; z 1 when there is a ground map; w metres between the samples of a slope
float4 _LEye;    // where the ground is centred; w tier 0..3
float4 _LCell;   // x finest cell, y how far it has melted into the next, z cells from the middle to the edge
float4 _LMother; // middle x, z and 1 / half length, 1 / half width of the hill that breathes
float4 _LGrassR; // x reach of the drawn grass, y 1 while there is any, z its fade with size
float4 _LRip[24]; float4 _LRipN; // x z birth size · how many

float LHash(float2 p) { float3 q = frac(float3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float2 LHash2(float2 p) { float3 q = frac(float3(p.xyx) * float3(.1031, .1030, .0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }
float LVal(float2 p) { float2 i = floor(p), f = p - i; f = f * f * (3 - 2 * f); return lerp(lerp(LHash(i), LHash(i + float2(1, 0)), f.x), lerp(LHash(i + float2(0, 1)), LHash(i + 1), f.x), f.y); }
static float lpix = 0; // metres per pixel, set by pixel programs before they ask for noise
float4 LN(float2 p, float freq) { return SAMPLE_TEXTURE2D_LOD(_BNoise, sampler_BNoise, p * freq, max(log2(freq * 512 * lpix + 1e-6), 0)); }

// ------------------------------------------------------------------ height
float LTexel(int2 i) { return LOAD_TEXTURE2D_LOD(_LHeight, uint2(clamp(i, 0, (int)_LMap.x - 1)), 0).r; }
float4 LKernel(float f)
{
    float g = f * f, h = g * f;
    if (_LMap.w < .5) return float4(0, 1 - f, f, 0);
    return float4(-.5 * f + g - .5 * h, 1 - 2.5 * g + 1.5 * h, .5 * f + 2 * g - 1.5 * h, -.5 * g + .5 * h);
}
/// Height inside the square; outside it the edge goes on for ever.
float LBase(float2 p)
{
    float2 t = clamp((p + 2048) * _LMap.y + _LMap.z, 0, _LMap.x - 1); float2 b = floor(t); float2 f = t - b; int2 i = int2(b); float4 x = LKernel(f.x), y = LKernel(f.y); float r = 0;
    if (_LMap.w < .5) { r = lerp(lerp(LTexel(i), LTexel(i + int2(1, 0)), f.x), lerp(LTexel(i + int2(0, 1)), LTexel(i + int2(1, 1)), f.x), f.y); }
    else { [unroll] for (int k = 0; k < 4; k++) r += y[k] * (x.x * LTexel(i + int2(-1, k - 1)) + x.y * LTexel(i + int2(0, k - 1)) + x.z * LTexel(i + int2(1, k - 1)) + x.w * LTexel(i + int2(2, k - 1))); }
    return r * _LMapB.x + _LMapB.y;
}
float LOut(float2 p) { return length(max(abs(p) - 2046, 0)); }
/// Outside the square: the rim goes on as range after range of mountains.
float LFar(float2 p, float d)
{
    float a = 1 - abs(2 * LVal(p * .00068 + 7.1) - 1), b = 1 - abs(2 * LVal(p * .0017 + 3.7) - 1), c = LVal(p * .0052), e = LVal(p * .013); float h = 150 + 560 * a * a + 230 * b * b * a + 70 * c + 22 * e;
    return h * (1 - .45 * smoothstep(3200, 7000, d));
}
float4 _BDens[3]; // middle of each den's hollow (x, z), its radius, how deep the ground is dug away under it: the cave has a floor of its own
float LDug(float2 p) { float s = 0; for (int i = 0; i < 3; i++) s += _BDens[i].w * smoothstep(1.32, 1.02, length(p - _BDens[i].xy) / max(_BDens[i].z, .01)); return s; }
float LHeight(float2 p) { float d = LOut(p), h = LBase(p); if (d > 0) h = lerp(h, max(LFar(p, d), h * .55), smoothstep(0, 1, saturate(d / 900))); return h; }

// ------------------------------------------------------------------ what is where
struct LMask { half road, field, rock, wet, built, bare, ao, mother; float2 slope; float h; };
LMask LMasks(float2 p)
{
    LMask m; float2 u = p / 4096 + .5; float4 s = SAMPLE_TEXTURE2D_LOD(_LSlope, sampler_LSlope, u, 0); half4 g = SAMPLE_TEXTURE2D_LOD(_LGround, sampler_LGround, u, 0) * _LMapB.z; half2 t = SAMPLE_TEXTURE2D_LOD(_LStamp, sampler_LStamp, u, 0).rg;
    m.slope = s.xy; m.h = s.z; m.ao = s.w; m.road = g.r; m.field = g.g; m.rock = g.b; m.wet = g.a; m.built = t.r; m.bare = t.g; float2 e = (p - _LMother.xy) * _LMother.zw; m.mother = smoothstep(1.08, .82, length(e) + (LVal(p * .02) - .5) * .16) * step(1e-6, _LMother.z); return m;
}

// ------------------------------------------------------------------ fields: a patchwork of parcels, each with a crop and rows (Valley.CropMap)
#define CROP_NONE 0
#define CROP_WHEAT 1
#define CROP_GREENS 2
#define CROP_PLOUGH 3
#define CROP_STUBBLE 4
#define CROP_HAY 5
#define CROP_RAPE 6
#define CROP_LAVENDER 7
struct LField { int crop; float row, along, tone, wood; float2 dir; };
LField LFields(float2 p)
{
    LField f; float2 t = (p + 2048) * .25 - .5, b = floor(t), k = t - b; int2 i = int2(b); 
    half4 a = LOAD_TEXTURE2D_LOD(_LCrops, uint2(clamp(i, 0, 1023)), 0), c = LOAD_TEXTURE2D_LOD(_LCrops, uint2(clamp(i + int2(1, 0), 0, 1023)), 0), d = LOAD_TEXTURE2D_LOD(_LCrops, uint2(clamp(i + int2(0, 1), 0, 1023)), 0), e = LOAD_TEXTURE2D_LOD(_LCrops, uint2(clamp(i + 1, 0, 1023)), 0);
    f.wood = lerp(lerp(a.a, c.a, k.x), lerp(d.a, e.a, k.x), k.y) * _LMapB.z; half3 q = k.x < .5 ? (k.y < .5 ? a.rgb : d.rgb) : (k.y < .5 ? c.rgb : e.rgb); f.crop = (int)(q.r * 5 * _LMapB.z + .5); f.tone = frac(q.b * 7.13 + .11);
    if (f.crop == CROP_WHEAT && q.b > .72) f.crop = CROP_RAPE; else if (f.crop == CROP_GREENS && q.b > .64) f.crop = CROP_LAVENDER; float s, o; sincos(q.g * 3.14159265, s, o); f.dir = float2(-s, o); float2 w = p + 1.6 * sin(p.yx * .021); f.row = dot(w, f.dir); f.along = dot(w, float2(o, s)); return f;
}
/// 0 between the rows .. 1 on top of one, gone soft where a pixel (pix metres) is wider than a row. slope = which way it leans.
half LRow(float row, float every, float pix, out half slope) { float q = row / every, k = saturate(1.35 - pix * 2.2 / every); float s, c; sincos(q * 6.28318, s, c); slope = s * k; return .5 + .5 * c * k; }

// ------------------------------------------------------------------ colours that ground and grass must agree on (linear)
/// n: broad noise at three sizes
half3 LGrassTint(float2 p, half4 n2, half4 n3) { half3 lush = half3(.105, .205, .024), dry = half3(.300, .262, .052), deep = half3(.055, .125, .020); half d = smoothstep(.40, .72, n2.r * .55 + n3.r * .45); half3 c = lerp(lush, dry, d * .8); return lerp(c, deep, smoothstep(.56, .34, n3.g * .6 + n2.g * .4) * .75); }
half3 LFlower(half k) { return k < .27 ? half3(.62, .045, .020) : k < .52 ? half3(.80, .56, .035) : k < .76 ? half3(.80, .78, .70) : half3(.27, .17, .55); }
/// How thick the flowers stand here, 0..1, and which.
half LDrift(half4 n2, half4 n3, out half3 col) { col = LFlower(frac(n3.g * 5.3 + n3.r * 3.1)); return smoothstep(.52, .70, n2.g * .75 + n3.r * .25); }
half3 LCropTint(int c, half tone)
{
    half3 r = half3(.58, .365, .095); if (c == CROP_GREENS) r = half3(.075, .175, .035); else if (c == CROP_PLOUGH) r = half3(.125, .072, .040); else if (c == CROP_STUBBLE) r = half3(.50, .385, .185); else if (c == CROP_RAPE) r = half3(.68, .52, .030); else if (c == CROP_HAY) r = half3(.165, .265, .038); else if (c == CROP_LAVENDER) r = half3(.235, .150, .400); return r * (.84 + .32 * tone);
}
/// The big slow gusts, seen as light running over grass and corn.
half LGust(float2 p) { float2 d = _BWind.xy * _BScale.z; half a = LN(p - (d * .055) / .0125, .0125).r, b = LN(p - (d * .11) / .041, .041).r; return saturate((a * .7 + b * .3 - .32) * 2.4); }

// ------------------------------------------------------------------ water
/// Slope of the water surface at p. pix metres per pixel: ripples smaller than that fade by their mips. e: how rough. Second result: height, for foam.
float3 LWaves(float2 p, float2 flow, float pix, float2 dx, float2 dy)
{
    float t = _BScale.z; float2 w = _BWind.xy * .35 + .001; float3 s = 0;
    float2 h = frac(t * .22 + float2(0, .5)); float2 k = 1 - abs(2 * h - 1); float2 a = (p - flow * (h.x - .5) * 4.5) / 3.1, b = (p - flow * (h.y - .5) * 4.5) / 3.1 + .37;
    s += (SAMPLE_TEXTURE2D_GRAD(_LWaves, sampler_LWaves, a, dx / 3.1, dy / 3.1).xyz * k.x + SAMPLE_TEXTURE2D_GRAD(_LWaves, sampler_LWaves, b, dx / 3.1, dy / 3.1).xyz * k.y) * .60;
    float2 q = float2(p.x * .8 - p.y * .6, p.x * .6 + p.y * .8); float2 qx = float2(dx.x * .8 - dx.y * .6, dx.x * .6 + dx.y * .8), qy = float2(dy.x * .8 - dy.y * .6, dy.x * .6 + dy.y * .8);
    float3 c = SAMPLE_TEXTURE2D_GRAD(_LWaves, sampler_LWaves, q / 11.3 + w * t * .045, qx / 11.3, qy / 11.3).xyz; s += float3(c.x * .8 + c.y * .6, -c.x * .6 + c.y * .8, c.z) * .85;
    s += SAMPLE_TEXTURE2D_GRAD(_LWaves, sampler_LWaves, p / 47 - w * t * .012 + .21, dx / 47, dy / 47).xyz * .60; c = SAMPLE_TEXTURE2D_GRAD(_LWaves, sampler_LWaves, q / 210 + w * t * .004, qx / 210, qy / 210).xyz; s += float3(c.x * .8 + c.y * .6, -c.x * .6 + c.y * .8, c.z) * .42; return s;
}
/// Rings from everything that has touched the water lately. xy slope, z foam.
float3 LRings(float2 p)
{
    float3 r = 0; int n = (int)_LRipN.x; [loop] for (int i = 0; i < 24; i++)
    {
        if (i >= n) break; float4 q = _LRip[i]; float2 d = p - q.xy; float l = length(d), age = _BScale.z - q.z, z = q.w, speed = 1.15 * sqrt(z) + .35 * z, R = age * speed, wide = z * (.45 + age * .35 / (1 + z * .15)), x = (l - R) / wide; if (abs(x) > 3 && l > z * 1.6) continue;
        float life = 2.2 + 1.4 * sqrt(z), a = saturate(1 - age / life); a *= a / (1 + R / (z * 2.5)); float s, c; sincos(x * 4.2, s, c); r.xy += d / max(l, 1e-3) * (exp(-x * x) * s * a * .62); r.z += a * exp(-l * l / (z * z * (.6 + age * 1.1))) * saturate(1.1 - age * .7) + a * a * exp(-x * x * 5) * .35;
    }
    return r;
}
/// Which way the river runs: along its banks and down towards the lake.
float2 LFlow(float2 p) { half4 f = SAMPLE_TEXTURE2D_LOD(_LFlow, sampler_LFlow, p / 4096 + .5, 0); return (f.xy * 2 - 1) * f.z * .8; }
#endif

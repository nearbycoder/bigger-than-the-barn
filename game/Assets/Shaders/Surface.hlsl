// What a surface does with light: patterns from the texture sheets, normal and roughness maps, baked AO, light through thin things, rim light, caustics. OWNER: surface agent. Names and signatures are the contract.
#ifndef BTTB_SURFACE
#define BTTB_SURFACE
#include "Common.hlsl"
struct BSurf { half3 albedo, normal; half smooth, metal, ao, through /* light through it 0..1 */, glow, rim; half3 throughCol; };
// Set these before BLight if you have them: darkness from the screen-space AO pass, and for thin things how many metres towards the sun to look before asking for shadow (so a leaf does not shade itself).
static half bAirAO = 1, bSunAO = 1; static float bThin = 0;
void BScreenAO(float4 cs)
{
    #if defined(_SCREEN_SPACE_OCCLUSION)
    AmbientOcclusionFactor f = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(cs), false); bAirAO = lerp(1, f.indirectAmbientOcclusion, LAB_AO); bSunAO = lerp(1, f.directAmbientOcclusion, LAB_AO);
    #endif
}
half3 BLinear(half3 c) { return c * (c * (c * .305306011 + .682171111) + .012522878); }
half BLum(half3 c) { return dot(c, half3(.2126, .7152, .0722)); }
/// normalize() that survives a normal blended down to nothing: one NaN and the bloom makes a black square of it.
float3 BUnit(float3 n) { float q = dot(n, n); return q > 1e-6 ? n * rsqrt(q) : float3(0, 1, 0); }

/// One layer of the sheets on a horizontal ground plane (uv in metres), for terrain. a = RGB detail (mid grey = 1x) and height, b = normal xy, AO, roughness.
void BLayer(float2 metres, float layer, float tile, out half4 a, out half4 b) { float2 u = metres / tile; a = SAMPLE_TEXTURE2D_ARRAY(_BSurface, sampler_BSurface, u, layer); b = SAMPLE_TEXTURE2D_ARRAY(_BBump, sampler_BBump, u, layer); }

/// Moving light under and beside water. 0 away from water. Below the surface it lies on the bottom, slanted with the sun; above it, it is thrown up onto hulls, walls and the undersides of bridges.
half3 BCausticLight(float3 ws, half3 n)
{
    float deep = _BWater.x - ws.y; [branch] if (deep < -5 || deep > 14 || _BWater.z * LAB_CAUSTIC <= .001) return 0;
    float t = _BScale.z; float2 p = ws.xz + _BSunDir.xz / max(_BSunDir.y, .25) * deep; if (deep < 0) p += (1 - abs(n.y)) * ws.y * float2(1, .8); p *= .125; float2 q = float2(p.x * .8 - p.y * .6, p.x * .6 + p.y * .8) * 1.31;
    half wob = SAMPLE_TEXTURE2D_LOD(_BNoise, sampler_BNoise, p * .31 + t * .011, 0).g * .10; half blur = min(max(deep, 0) * .35, 3);
    half a = SAMPLE_TEXTURE2D_LOD(_BCaustics, sampler_BCaustics, p + wob + float2(t * .021, t * .013), blur).r, b = SAMPLE_TEXTURE2D_LOD(_BCaustics, sampler_BCaustics, q - wob + float2(-t * .017, t * .019), blur).r; half c = min(a, b) * 1.6 + a * b * 1.8;
    half place = deep > 0 ? saturate(n.y * .75 + .35) * exp(-deep * .22) * saturate(deep * 4 + .4) : saturate(.40 - n.y * .55) * .62 * pow(saturate(1 + deep * .2), 2); return half3(c * .92 + c * c * .5, c + c * c * .35, c * 1.02 + c * c * .12) * (3.4 * place * _BWater.z * LAB_CAUSTIC);
}

/// Everything together: sun, sky, light through, rim, reflection, caustics. ws world position, v towards the eye. Fog is added by the caller with BFogged.
half3 BLight(BSurf s, float3 ws, half3 v)
{
    float3 l = _BSunDir.xyz; half cl = BClouds(ws), sh = BShadow(ws) * cl, ao = lerp(1, s.ao, LAB_AO) * bAirAO, thr = s.through * LAB_SSS; half nl = dot(s.normal, l), nv = saturate(dot(s.normal, v)); half3 dif = s.albedo * (1 - s.metal);
    // The edge of a shadow is warmer than its middle: light has been through a little skin, dust or leaf on the way.
    half3 pen = half3(pow(max(sh, 1e-4), .80), sh, sh * lerp(sh, 1, .7)); half3 sun = _BSunCol.rgb * pen * bSunAO * lerp(1, saturate(ao * 1.25 + .1), .5);
    half w = thr * .42; half wrap = saturate((nl + w) / ((1 + w) * (1 + w))); half3 c = dif * sun * lerp(wrap.xxx, half3(wrap, saturate(nl), saturate(nl)) * .5 + wrap * .5, thr);
    [branch] if (thr > .01)
    {   // light through it: seen best from the dark side, looking towards the sun
        half through = bThin > 0 ? BShadow(ws + l * bThin) * cl : sh; half back = pow(saturate(dot(-v, normalize(l + s.normal * .28))), 4); half soft = saturate(.32 - nl * .68); c += s.throughCol * _BSunCol.rgb * (thr * through * (soft * .85 + back * (.6 + soft) * 1.7) * lerp(1, ao, .5)); c += s.throughCol * BAmbient(-s.normal) * (thr * .30 * ao);
    }
    // sunlight glancing off (GGX)
    float r1 = max(1 - s.smooth, .055), a = r1 * r1, a2 = a * a; float3 h = BUnit(v + l); float nh = saturate(dot(s.normal, h)), lh = saturate(dot(l, h)), nls = saturate(nl), d = (nh * a2 - nh) * nh + 1, D = a2 / (d * d + 1e-7), V = .5 / max(lerp(2 * nls * nv, nls + nv, a), 1e-3); half3 f0 = lerp(half3(.04, .04, .04), s.albedo, s.metal); half3 F = f0 + (1 - f0) * pow(1 - lh, 5) * saturate(1.2 - r1); c += min(D * V * nls, 30) * F * sun;
    // light from the whole sky and from the ground, darker and warmer in corners
    half3 up = BAmbient(s.normal), many = max(ao, ((ao * (2.0404 * s.albedo - .3324) + (-4.7951 * s.albedo + .6417)) * ao + (2.7552 * s.albedo + .6903)) * ao); c += dif * up * many; c += dif * _BSunCol.rgb * half3(1, .82, .56) * (saturate(.30 - s.normal.y * .55) * .055 * ao * cl);
    float3 rd = reflect(-v, s.normal); half3 sky = lerp(BSky(rd) * _BTwi.w, _BGround.rgb * _BTwi.w, smoothstep(.04, -.28, rd.y)), env = lerp(sky, BAmbient(rd), saturate(r1 * 1.35)); float4 k = r1 * float4(-1, -.0275, -.572, .022) + float4(1, .0425, 1.04, -.04); float k1 = min(k.x * k.x, exp2(-9.28 * nv)) * k.x + k.y; float2 ab = float2(-1.04, 1.04) * k1 + k.zw; half so = saturate(pow(max(nv + ao, 1e-3), exp2(-16 * r1 - 1)) - 1 + ao); c += env * (f0 * ab.x + ab.y) * so;
    [branch] if (s.rim > .001) { half e = pow(1 - nv, 3.2); half3 edge = _BSunCol.rgb * (.22 + .78 * sh) * saturate(nl * .55 + .5) * .40 + (_BHorizon.rgb + _BTwi.rgb * .5) * .42 * _BTwi.w; c += e * s.rim * edge * (.30 + .70 * sqrt(max(s.albedo, 1e-4))) * lerp(.4, 1, ao) * LAB_RIM; }
    c += dif * BCausticLight(ws, s.normal) * _BSunCol.rgb * lerp(max(sh, saturate(.3 - s.normal.y) * .7 * cl), 1, .06) * ao; return c + s.albedo * s.glow * s.glow * 12;
}

// ---------------------------------------------------------------- things made of the Models vertex format
//                                 metal planks bark leaf grass dirt gravel rock snow plaster brick cobble ashlar fieldstone thatch rooftile cloth fur feather leather wicker scales wheat moss_rock   (the same numbers as Mat.Tile)
static const float BTILE[24] = { .8, 1.2, 1.4, 1.6, 2.4, 2.8, 2.2, 5, 4, 2.6, 1.6, 2.0, 3.2, 2.4, 2.0, 1.8, .22, .5, .3, .4, .4, .5, 3, 5 };
static const half BBUMP[24] = { .35, .9, 1.2, 1.0, .9, .9, 1, 1.25, .5, .7, 1.05, 1.1, 1.1, 1.2, 1.1, 1.15, .7, .8, .9, .7, 1, 1.1, 1, 1.25 };
struct BAttr { float3 pos : POSITION; float4 nor : NORMAL; half4 col : COLOR; half4 mat : TEXCOORD0; half4 tr : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
float BLayerOf(half m) { return floor(m * 255 + .5); }
/// What is known about one point of a thing.
struct BPoint { float3 ws, os; half3 n, on, v; half4 col /* linear */, mat, tr; half shut, weather, glint, warm; float seed, top; };

/// Wind, cloth, and the push of a passing dragon. h = metres above the foot of the thing. cloth: x flies from a pole, y hangs, z height of the top.
float3 BSway(float3 ws, float3 os, half4 mat, half4 tr, float h, float4 cloth)
{
    [branch] if (tr.y > .01)
    {
        float t = _BScale.z; float2 dir = _BWind.xy; float gust = SAMPLE_TEXTURE2D_LOD(_BNoise, sampler_BNoise, ws.xz * .0045 - dir * t * .035, 0).r; gust = saturate((gust - .28) * 1.7); float amp = min(max(h, 0) * .075, .55) * tr.y * (.25 + _BWind.z * .75); float ph = ws.x * .37 + ws.z * .29 + ws.y * .21;
        ws.xz += dir * amp * (gust * 1.5 + .28 * sin(t * 1.35 + ph) * (.4 + gust)); float f = t * (3.1 + gust * 3.5), a = min(amp, .11) * (.25 + gust * .8); ws += a * float3(sin(f + os.x * 5.1 + os.y * 3.7), .55 * sin(f * 1.21 + os.z * 6.3 + os.x * 2.2), cos(f * .87 + os.z * 4.7 + os.y * 5.9));
        float3 d = ws - _BDragon.xyz; float reach = max(_BDragon.w, .3) * 1.9, q = saturate(1 - length(d * float3(1, .75, 1)) / reach); [branch] if (q > 0) { float2 o = d.xz / max(length(d.xz), .05); float push = q * q * min(max(h, 0) * .42, _BDragon.w * .22) * tr.y * (1 + .3 * sin(t * 17 + ph * 9)); ws.xz += o * push; ws.y -= push * .35; }
    }
    [branch] if (cloth.x + cloth.y > .001 && BLayerOf(mat.x) == 16)
    { float t = _BScale.z, far = cloth.x > 0 ? length(os.xz) : max(cloth.z - os.y, 0), a = (cloth.x + cloth.y) * min(far, 3) * (.35 + _BWind.z * .7), ph = os.x * 1.9 + os.z * 2.3 + os.y * 1.1 + ws.x * .01; ws += float3(_BWind.x, 0, _BWind.y) * a * (.35 + .5 * sin(t * 2.6 - far * 2.1 + ph)) + float3(-_BWind.y, .25, _BWind.x) * a * .6 * sin(t * 3.7 - far * 3.3 + ph * 1.3); }
    return ws;
}

void BPick(float2 u, float L, float2 gx, float2 gy, out half4 a, out half4 b) { a = SAMPLE_TEXTURE2D_ARRAY_GRAD(_BSurface, sampler_BSurface, u, L, gx, gy); b = SAMPLE_TEXTURE2D_ARRAY_GRAD(_BBump, sampler_BBump, u, L, gx, gy); b.xy = b.xy * 2 - 1; }
/// The sheets laid on a thing from its own space. bn: which way the surface leans, in that space. Sawn wood follows its grain, roofs run down their slope, all else is projected from three sides.
void BTri(float3 p, half3 on, float L, half axis, float seed, float3 dx, float3 dy, out half4 a, out half4 b, out half3 bn)
{
    float k = 1 / BTILE[(int)(L + .5)]; p *= k; dx *= k; dy *= k; a = 0; b = 0; bn = 0; half3 m = abs(on);
    [branch] if (L == 1)
    {
        float3 U, W; float g = floor(axis * 255 + .5); if (g == 2) { U = float3(0, 1, 0); W = m.x > m.z ? float3(0, 0, 1) : float3(1, 0, 0); if (m.y > .8) { U = float3(1, 0, 0); W = float3(0, 0, 1); } } else if (g == 3) { U = float3(0, 0, 1); W = m.x > m.y ? float3(0, 1, 0) : float3(1, 0, 0); if (m.z > .8) { U = float3(1, 0, 0); W = float3(0, 1, 0); } } else { U = float3(1, 0, 0); W = m.y > m.z ? float3(0, 0, 1) : float3(0, 1, 0); if (m.x > .8) { U = float3(0, 0, 1); W = float3(0, 1, 0); } }
        // Boards are modelled: only the inside of a painted board is used, folded back and forth, so no false gaps run across a real plank.
        float y = dot(p, W) / .304 + seed * 7, row = floor(y), f = (y - row) * 2 - 1, sg = f < 0 ? -1 : 1, id = frac(sin(row * 12.9898 + seed * 78.2) * 43758.5); float2 u = float2(dot(p, U) + id * 3.7, (floor(id * 5) + .12 + .76 * abs(f)) * .2); BPick(u, L, float2(dot(dx, U), dot(dx, W) * sg), float2(dot(dy, U), dot(dy, W) * sg), a, b); bn = U * b.x + W * (b.y * sg); return;
    }
    [branch] if ((L == 14 || L == 15) && m.y < .94)
    { float sl = rcp(max(sqrt(1 - on.y * on.y), .3)); float3 U = m.z > m.x ? float3(1, 0, 0) : float3(0, 0, 1); BPick(float2(dot(p, U), p.y * sl), L, float2(dot(dx, U), dx.y * sl), float2(dot(dy, U), dy.y * sl), a, b); bn = U * b.x + normalize(float3(0, 1, 0) - on * on.y) * b.y; return; }
    half3 w = m * m; w *= w; w = saturate(w / (w.x + w.y + w.z) - .05); w /= w.x + w.y + w.z; half4 c, d;
    [branch] if (w.x > 0) { BPick(p.zy, L, dx.zy, dy.zy, c, d); a += w.x * c; b += w.x * d; bn += w.x * half3(0, d.y, d.x); }
    [branch] if (w.y > 0) { BPick(p.xz, L, dx.xz, dy.xz, c, d); a += w.y * c; b += w.y * d; bn += w.y * half3(d.x, 0, d.y); }
    [branch] if (w.z > 0) { BPick(p.xy, L, dx.xy, dy.xy, c, d); a += w.z * c; b += w.z * d; bn += w.z * half3(d.x, d.y, 0); }
}
/// Leans a normal by a slope given in any space the point has a position in (own space, rest pose): works for turned, scaled, instanced and skinned things alike. The line with sqrt takes the thing's own scale out again, so bumps are as deep on a dragon of 400 m as on one of 40 cm.
half3 BLean(float3 n, float3 bn, float3 dx, float3 dy, float3 wx, float3 wy)
{
    float3 r1 = cross(wy, n), r2 = cross(n, wx); float det = dot(wx, r1), s = det < 0 ? -1 : 1; float3 g = s * (dot(bn, dx) * r1 + dot(bn, dy) * r2);
    g *= sqrt((dot(wx, wx) + dot(wy, wy)) / max(dot(dx, dx) + dot(dy, dy), 1e-20)); float3 o = abs(det) * n + g; float q = dot(o, o); return q > 1e-30 ? o * rsqrt(q) : n;
}
/// Shiny things far away sparkle like television snow unless what is too small to see is turned into roughness.
half BCalm(half smooth, half3 n) { float3 a = ddx(n), b = ddy(n); float v = saturate(dot(a, a) + dot(b, b)) * .5, r = 1 - smooth; r = r * r; return 1 - sqrt(sqrt(saturate(r * r + min(v, .16)))); }

/// The whole recipe for anything out of the workshop: pattern, wear, dirt, moss, wet, light through, glow.
BSurf BObject(BPoint i, float3 dx, float3 dy, float3 wx, float3 wy)
{
    BSurf s = (BSurf)0; float L = BLayerOf(i.mat.x); half3 alb = i.col.rgb, on = BUnit(i.on), n = i.n; half smooth = i.mat.z, ao = 1 - saturate(i.shut), str = i.mat.y, thr = i.tr.x; bool leaf = L == 3 || i.tr.y > .4; float3 o = i.os + i.seed * float3(17, 5, 11);
    half4 big = SAMPLE_TEXTURE2D(_BNoise, sampler_BNoise, float2(o.x + o.z * .73, o.y * .8 + o.z * .41) * .17), mid = SAMPLE_TEXTURE2D(_BNoise, sampler_BNoise, float2(o.x - o.z * .61, o.y + o.x * .23 + o.z * .52) * 1.13); half run = SAMPLE_TEXTURE2D(_BNoise, sampler_BNoise, float2((o.x + o.z) * .29, o.y * .021)).g;
    // two sizes of unevenness over every surface, so nothing is ever one colour
    half patchy = (.76 + .48 * big.r) * (.87 + .26 * mid.g); alb *= lerp(1, patchy, LAB_NOISE); alb = lerp(alb, alb * half3(1.13, .97, .80), saturate((mid.r - .35) * 1.1) * .55 * LAB_NOISE);
    half rough = 0;
    [branch] if (L < 24) { half4 a, b; half3 bn; BTri(i.os, on, L, i.tr.z, i.seed, dx, dy, a, b, bn); half3 g = BLinear(a.rgb) * 4.67; alb *= lerp(half3(1, 1, 1), min(g, 3.2), str * LAB_NOISE); n = BLean(n, bn * (BBUMP[(int)(L + .5)] * str * LAB_NORMAL), dx, dy, wx, wy); rough = (.66 - b.w) * .62 * str; ao *= lerp(1, b.z, str * .85); if (L == 0) rough += (mid.g - .5) * .5 - saturate(big.r - .45) * .5; }
    else { half3 bn = half3(mid.g - .5, mid.r - .5, big.g - .5); n = BLean(n, bn * (.10 * (1 - smooth * .7) * LAB_NORMAL), dx, dy, wx, wy); rough = (mid.g - .5) * .30 - saturate(mid.r - .5) * .22; }
    smooth = saturate(smooth + rough * LAB_ROUGH);
    half farLeaf = leaf ? smoothstep(50, 480, distance(_WorldSpaceCameraPos, i.ws)) : 0; thr *= 1 - .7 * farLeaf; // from far off a tree is a dark green thing, not a lamp
    if (leaf) { alb *= lerp(half3(1, 1, 1), half3(.62, .80, .70), farLeaf); alb *= lerp(half3(.86, .92, .74), half3(1.20, 1.10, .92), i.seed); alb *= lerp(.62, 1.12, ao); } else alb *= lerp(.91, 1.08, i.seed) * lerp(half3(1.03, 1, .96), half3(.97, 1, 1.03), frac(i.seed * 7.3));
    // Years of dirt settle where the air never moves; rain draws stripes down walls; moss and dust lie on what faces up.
    [branch] if (i.weather > .01 && i.col.a < .1)
    {
        half age = saturate(i.shut * 1.4 - .12) * saturate(.4 + 1.3 * mid.g - .3 * big.r); age += saturate(1 - abs(on.y) * 2) * smoothstep(.54, .78, run) * (.20 + .45 * i.shut); age += saturate(1 - i.os.y * 1.6) * .35 * mid.r * step(2.4, i.top); age = saturate(age) * .74 * i.weather; if (!leaf) { alb = lerp(alb, alb * half3(.42, .37, .29) + half3(.010, .008, .005), age * LAB_NOISE); smooth *= 1 - .55 * age; }
        half stony = (L == 1 || L == 2 || L == 7 || (L >= 10 && L <= 15) || L == 23) ? 1 : 0; half lie = smoothstep(.42, .86, n.y + (mid.g - .5) * .5); half low = 1 - smoothstep(60, 260, i.ws.y);
        half moss = stony * lie * smoothstep(.50, .66, big.r + mid.r * .32 - .10 + i.shut * .30 + (on.y < .9 ? .03 : 0)) * low * i.weather * LAB_NOISE * (L == 1 ? .45 : .85); alb = lerp(alb, lerp(half3(.085, .115, .022), half3(.19, .20, .045), mid.g), moss); smooth = lerp(smooth, .06, moss); thr = max(thr, moss * .3); ao = lerp(ao, 1, moss * .3);
        half dust = (leaf ? 0 : 1) * lie * (1 - moss) * saturate(mid.r * 1.3 - .3) * .24 * i.weather * (1 - i.mat.w); alb = lerp(alb, half3(.42, .36, .26), dust * LAB_NOISE); smooth *= 1 - dust;
        half snow = smoothstep(330, 400, i.ws.y + (big.r - .5) * 90) * smoothstep(.35, .7, n.y + (mid.g - .5) * .4); if (snow > 0) { alb = lerp(alb, half3(.80, .85, .93), snow); smooth = lerp(smooth, .35, snow); thr = lerp(thr, .5, snow); }
    }
    { float up = i.ws.y - _BWater.x; half wet = (1 - smoothstep(.05, .75, up + (mid.r - .5) * .5)) * step(-60, up); wet = max(wet, _BWater.w * (.35 + .65 * saturate(on.y))) * (leaf ? .4 : 1); alb *= lerp(1, .52, wet * (1 - i.mat.w)); smooth = lerp(smooth, max(smooth, .80), wet * .75); half slime = (1 - smoothstep(.0, .30, abs(up - .05) + (mid.g - .5) * .25)) * i.weather; alb = lerp(alb, half3(.030, .045, .014), slime * .55 * (leaf ? 0 : 1)); }
    // light that goes through keeps, and deepens, the colour of what it went through
    half3 deep = alb * alb / max(BLum(alb), .03); s.throughCol = min(lerp(alb, deep, .65) * 1.55, 2); if (leaf) s.throughCol = alb * lerp(half3(2.15, 2.3, .55), half3(1.3, 1.7, .5), farLeaf) + half3(.03, .045, 0); bThin = leaf ? .7 : L == 16 ? .12 : 0; if (L == 8) s.throughCol = half3(.35, .55, .85);
    // Lit windows and lamps wake at dusk, one by one, and none of them burns quite steadily.
    half glow = i.col.a; [branch] if (glow > .05)
    {
        half night = _BSkyP.w, id = frac(sin(floor(i.os.x * .9 + .5) * 12.99 + floor(i.os.y * .55) * 78.2 + floor(i.os.z * .9 + .5) * 37.7 + i.seed * 41) * 43758.5); float t = _BScale.z; bool pane = glow > .4 && glow < .58; half fl = 1 + .06 * sin(t * 7.1 + id * 40) + .05 * sin(t * 11.7 + id * 90) + .04 * sin(t * 2.3 + id * 17);
        if (pane) { half awake = smoothstep(id * .75, id * .75 + .2, night + .10); glow *= lerp(.52, .84, awake) * sqrt(max(fl, 0)); alb = lerp(alb, alb * alb * half3(1.05, .80, .55), awake * .85); /* lamplight, not a searchlight */ half2 g = abs(frac(i.os.xy * 2.2) - .5); alb = lerp(alb, alb * half3(1, .72, .42), saturate(big.r * .9 + mid.r * .5 - .35)); } else { fl = 1 + (fl - 1) * 2.4; glow *= sqrt(max(fl, .1)); alb = lerp(alb, half3(1, .82, .42), saturate(ao - .35) * .4); } n = i.n;
    }
    s.albedo = saturate(alb); s.normal = n; s.smooth = BCalm(smooth, n); s.metal = i.mat.w; s.ao = ao; s.through = thr; s.glow = glow; s.rim = .16; return s;
}
/// The lights the game itself puts on a thing: a sweep over treasure, and warmth on what the claws are about to take.
half3 BNotice(BPoint i, BSurf s, half3 c)
{
    [branch] if (i.glint > .01) { float size = max(i.top, .05), at = (i.os.y + i.os.x * .8 + i.os.z * .45) / size, t = frac(_BScale.z * .23 + i.seed) * 7 - 1.6, b = at - t; half3 sheen = _BSunCol.rgb * .45 + _BHorizon.rgb * .5; c += sheen * (exp(-b * b * 26) * (.30 + s.metal * .55) + exp(-(b - .22) * (b - .22) * 190) * .35) * i.glint * (.35 + s.albedo); half st = smoothstep(.985, 1, SAMPLE_TEXTURE2D_LOD(_BNoise, sampler_BNoise, i.os.xy * 3.1 / size + i.os.z, 0).a) * saturate(sin(_BScale.z * 3 + i.seed * 60 + at * 20)); c += sheen * st * 5 * i.glint * s.metal; }
    [branch] if (i.warm > .005) { half e = pow(1 - saturate(dot(s.normal, i.v)), 2); c += half3(1, .56, .16) * i.warm * (.10 + e * 1.1) + c * i.warm * .22; } return c;
}
float BDither(float2 p) { return frac(52.9829189 * frac(dot(p, float2(.06711056, .00583715)))); }
#endif

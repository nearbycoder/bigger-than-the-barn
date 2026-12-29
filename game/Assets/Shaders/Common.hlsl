// Shared by every Bttb shader: the globals Look sets each frame, and what the air does to a colour. OWNER: atmosphere agent. Names and signatures are the contract.
#ifndef BTTB_COMMON
#define BTTB_COMMON
// The project keeps its shadow bias on the receiving side, so the shader has to ask for it. (It is zero whenever the casters carry it.)
#ifndef _SHADOW_RECEIVER_NORMAL_BIAS
#define _SHADOW_RECEIVER_NORMAL_BIAS 1
#endif
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
float4 _BSunDir;   // xyz towards the sun, or towards the moon at night: whatever throws the shadows
float4 _BSunCol;   // linear, intensity included
float4 _BZenith, _BHorizon, _BGround, _BGlow; // sky above, sky at the edge, light from below, colour round the sun
float4 _BFog;      // x density per metre at the ground, y height falloff per metre, z ground level of the fog, w how much the sun shows in it
float4 _BScale;    // x dragon length S, y 1/S, z time in seconds, w Big01
float4 _BWind;     // xy direction, z strength, w gust phase
float4 _BDragon;   // xyz position, w length
float4 _BWater;    // x level (0), y mirror on 0..1, z caustics strength, w wetness
float4 _BLab[3];   // the twelve techniques in order, 1 = on: _BLab[0].x noise, .y normal maps, .z roughness maps, .w AO; [1].x soft shadows, .y SSS, .z planar reflection, .w caustics; [2].x rim, .y volumetric fog, .z bloom, .w ACES
// More from Look, free to use anywhere:
float4 _BSunTrue;  // xyz towards the real sun even after it has set, w how far above the horizon it is, -1..1
float4 _BMoon;     // xyz towards the moon, w how bright 0..1
float4 _BTwi;      // the band of light where the sun went down or is about to come up; w how much of the sky reaches this place (less in a cave)
float4 _BSkyP;     // x stars 0..1, y cloud cover 0..1, z lightning 0..1 right now, w night 0..1: windows and lamps are lit when it is 1
float4 _BCloudLit; // rgb the sunny side of clouds, w how dark their shadows on the ground are 0..1
float4 _BCloudDark;// rgb the shady side, w how much storm there is 0..1
float4 _BMist;     // the low mist in the valley bottom: x density per metre, y height falloff per metre, z patches per metre, w strength of the sun in the air
float4 _BQual;     // x tier 0..3, y steps through the clouds, z steps through the fog, w width of _BNoise in texels
TEXTURE2D_ARRAY(_BSurface); SAMPLER(sampler_BSurface); TEXTURE2D_ARRAY(_BBump); SAMPLER(sampler_BBump);
TEXTURE2D(_BNoise); SAMPLER(sampler_BNoise); TEXTURE2D(_BCaustics); SAMPLER(sampler_BCaustics); TEXTURE2D(_BMirrorTex); SAMPLER(sampler_BMirrorTex);
#define LAB_NOISE _BLab[0].x
#define LAB_NORMAL _BLab[0].y
#define LAB_ROUGH _BLab[0].z
#define LAB_AO _BLab[0].w
#define LAB_SHADOW _BLab[1].x
#define LAB_SSS _BLab[1].y
#define LAB_MIRROR _BLab[1].z
#define LAB_CAUSTIC _BLab[1].w
#define LAB_RIM _BLab[2].x
#define LAB_FOG _BLab[2].y
#define BCLOUD_LOW 1900.0
#define BCLOUD_HIGH 2230.0
#define BCLOUD_FREQ .00030

/// The sky itself, without sun disc or clouds: for reflections and for fog.
half3 BSky(float3 d)
{
    float h = saturate(d.y), low = exp(-h * 5.5); float2 a = d.xz * rcp(max(length(d.xz), 1e-3)); float t = saturate(dot(a, normalize(_BSunTrue.xz + 1e-5)) * .5 + .5);
    // When the sun is low the far side of the sky has gone cool already.
    float late = saturate(1 - abs(_BSunTrue.w) * 2.6); half3 edge = lerp(_BHorizon.rgb, lerp(_BHorizon.rgb, _BZenith.rgb, .62) * .92, late * (1 - t) * (1 - t * .4)); half3 c = lerp(_BZenith.rgb, edge, exp(-h * 4.4) * .97);
    float s = saturate(dot(d, _BSunDir.xyz)), s2 = s * s, s4 = s2 * s2, s8 = s4 * s4, s32 = s8 * s8 * s8 * s8; c += _BGlow.rgb * (s4 * s2 * .26 * (.2 + .8 * low) + s32 * .34 + s32 * s32 * s32 * .5); return c + _BTwi.rgb * (t * t * t * .92 + .08) * exp(-h * 7);
}
/// Light arriving from everywhere but the sun, for a surface facing n. (The sky colours seen from below, evened out.)
half3 BAmbient(half3 n)
{
    half3 side = lerp(_BHorizon.rgb, _BZenith.rgb, .48) + _BGlow.rgb * .16 * saturate(dot(n, _BSunDir.xyz) * .5 + .5) + _BTwi.rgb * .18 * saturate(dot(n, _BSunTrue.xyz) * .5 + .5);
    half3 up = lerp(_BHorizon.rgb, _BZenith.rgb, .82); return ((n.y > 0 ? lerp(side, up, n.y) : lerp(side, _BGround.rgb, -n.y)) + _BSkyP.z * half3(.55, .62, .8) * (n.y * .5 + .5)) * _BTwi.w;
}
/// Air between the eye and ws, in optical depths: a thin haze over everything and a thicker mist lying in the valley bottom.
float BAirDepth(float3 ws)
{
    float3 e = _WorldSpaceCameraPos; float y0 = max(e.y - _BFog.z, -2), y1 = max(ws.y - _BFog.z, -2), dy = y1 - y0, len = length(ws - e); bool flat_ = abs(dy) < .02;
    float2 f = float2(_BFog.y, _BMist.y), a = exp(-f * y0), b = exp(-f * y1), k = flat_ ? a : (a - b) / (f * (flat_ ? 1 : dy)); return max(dot(float2(_BFog.x, _BMist.x), k) * len, 0);
}
/// How much of the thing is left at ws (1 near .. 0 swallowed), and the colour of the air in front of it. Cheap analytic height fog: the volumetric pass adds shafts and drifting patches on top.
half BHaze(float3 ws, out half3 air)
{
    float3 v = ws - _WorldSpaceCameraPos; float3 d = v / max(length(v), 1e-4); float od = BAirDepth(ws);
    air = BSky(normalize(float3(d.x, max(d.y * .6, .012), d.z))); air = lerp(dot(air, half3(.3, .59, .11)).xxx, air, .80); return lerp(1, exp(-od * .85), LAB_FOG);
}
/// Haze laid over a colour. Blue goes first and comes back as air light, as it does over a real valley.
half3 BFogged(half3 c, float3 ws) { half3 air; half k = BHaze(ws, air); half3 k3 = half3(sqrt(sqrt(k)) * sqrt(k), k, k * lerp(1, k, .22)); return c * k3 + air * (1 - k3); }

/// Sun shadow at a point of a surface facing n, soft, 0..1.
half BShadow(float3 ws, float3 n)
{
    half s = SampleMainLightRealtimeShadow(TransformWorldToShadowCoord(ws, false, n), false); return lerp(1, lerp(s, 1, GetMainLightShadowFade(ws)), LAB_SHADOW);
}
/// The same where no normal is at hand: stepping towards the sun does the same job.
half BShadow(float3 ws) { return BShadow(ws, _BSunDir.xyz); }
/// What the clouds are made of, at a place over the valley (metres): about .5 on average. The sky and the shadows on the ground read the same thing, so the shadows belong to the clouds.
float BCloudMap(float2 xz, float lod)
{
    float2 u = xz * BCLOUD_FREQ + _BScale.z * .00042 * _BWind.xy, w = float2(u.x * .80 - u.y * .60, u.x * .60 + u.y * .80);
    return SAMPLE_TEXTURE2D_LOD(_BNoise, sampler_BNoise, u, lod).r * .60 + SAMPLE_TEXTURE2D_LOD(_BNoise, sampler_BNoise, w * 2.9 + .37, lod + 1.5).r * .28 + SAMPLE_TEXTURE2D_LOD(_BNoise, sampler_BNoise, w.yx * .23 + .11, lod).r * .34 - .11;
}
float BCloudEdge() { return lerp(.80, .32, _BSkyP.y); }
/// Slow cloud shadows drifting over the valley.
half BClouds(float3 ws)
{
    float2 at = ws.xz + _BSunDir.xz * ((BCLOUD_LOW - ws.y) / max(_BSunDir.y, .22)); float e = BCloudEdge(); half c = smoothstep(e - .02, e + .15, BCloudMap(at, 1)); return 1 - c * _BCloudLit.w;
}
#endif

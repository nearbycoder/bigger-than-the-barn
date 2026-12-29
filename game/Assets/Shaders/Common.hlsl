// Shared by every Bttb shader: the globals Look sets each frame, and what the air does to a colour. OWNER: atmosphere agent. Names and signatures are the contract.
#ifndef BTTB_COMMON
#define BTTB_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
float4 _BSunDir;   // xyz towards the sun
float4 _BSunCol;   // linear, intensity included
float4 _BZenith, _BHorizon, _BGround, _BGlow; // sky above, sky at the edge, light from below, colour round the sun
float4 _BFog;      // x density per metre at the ground, y height falloff per metre, z ground level of the fog, w how much the sun shows in it
float4 _BScale;    // x dragon length S, y 1/S, z time in seconds, w Big01
float4 _BWind;     // xy direction, z strength, w gust phase
float4 _BDragon;   // xyz position, w length
float4 _BWater;    // x level (0), y mirror on 0..1, z caustics strength, w wetness
float4 _BLab[3];   // the twelve techniques in order, 1 = on: _BLab[0].x noise, .y normal maps, .z roughness maps, .w AO; [1].x soft shadows, .y SSS, .z planar reflection, .w caustics; [2].x rim, .y volumetric fog, .z bloom, .w ACES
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

/// Light arriving from everywhere but the sun, for a surface facing n.
half3 BAmbient(half3 n)
{
    half3 side = _BHorizon.rgb + _BGlow.rgb * .25 * saturate(dot(n, _BSunDir.xyz) * .5 + .5);
    return n.y > 0 ? lerp(side, _BZenith.rgb, n.y) : lerp(side, _BGround.rgb, -n.y);
}
/// The sky itself, without sun disc or clouds: for reflections and for fog.
half3 BSky(float3 d) { half3 c = lerp(_BHorizon.rgb, _BZenith.rgb, pow(saturate(d.y), .55)); half s = saturate(dot(d, _BSunDir.xyz)); return c + _BGlow.rgb * (pow(s, 6) * .5 + pow(s, 48) * .8); }
/// How much of the thing is left at ws (1 near .. 0 swallowed), and the colour of the air in front of it. Cheap analytic height fog: the volumetric pass adds shafts on top.
half BHaze(float3 ws, out half3 air)
{
    float3 v = ws - _WorldSpaceCameraPos; float len = length(v); float3 d = v / max(len, 1e-4);
    float f = _BFog.y, a = _BFog.x * exp(-f * max(_WorldSpaceCameraPos.y - _BFog.z, 0)); float k = abs(d.y * f) > 1e-5 ? (1 - exp(-min(len * d.y * f, 60))) / (d.y * f) : len;
    air = BSky(normalize(float3(d.x, max(d.y, .02), d.z))) * .95; return lerp(1, exp(-max(a * k, 0)), LAB_FOG);
}
half3 BFogged(half3 c, float3 ws) { half3 air; half k = BHaze(ws, air); return lerp(air, c, k); }
/// Sun shadow at a point, soft, 0..1.
half BShadow(float3 ws) { float4 sc = TransformWorldToShadowCoord(ws); return MainLightRealtimeShadow(sc); }
/// Slow cloud shadows drifting over the valley.
half BClouds(float3 ws) { half c = SAMPLE_TEXTURE2D_LOD(_BNoise, sampler_BNoise, ws.xz * .00055 + _BScale.z * .0016 * _BWind.xy, 0).r; return lerp(1, .52, smoothstep(.52, .66, c)); }
#endif

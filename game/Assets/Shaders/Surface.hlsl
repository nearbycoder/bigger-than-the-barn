// What a surface does with light: patterns from the texture sheets, normal and roughness maps, baked AO, light through thin things, rim light, caustics. OWNER: surface agent. Names and signatures are the contract.
#ifndef BTTB_SURFACE
#define BTTB_SURFACE
#include "Common.hlsl"
struct BSurf { half3 albedo, normal; half smooth, metal, ao, through /* light through it 0..1 */, glow, rim; half3 throughCol; };
/// One layer of the sheets on a horizontal ground plane (uv in metres), for terrain. a = RGB detail (mid grey = 1x) and height, b = normal xy, AO, roughness.
void BLayer(float2 metres, float layer, float tile, out half4 a, out half4 b) { float2 u = metres / tile; a = SAMPLE_TEXTURE2D_ARRAY(_BSurface, sampler_BSurface, u, layer); b = SAMPLE_TEXTURE2D_ARRAY(_BBump, sampler_BBump, u, layer); }
/// Moving light under and beside water. 0 away from water.
half3 BCausticLight(float3 ws, half3 n) { float depth = _BWater.x - ws.y; if (depth < -1.5) return 0; float2 u = ws.xz * .11; half c = min(SAMPLE_TEXTURE2D(_BCaustics, sampler_BCaustics, u + _BScale.z * .013).r, SAMPLE_TEXTURE2D(_BCaustics, sampler_BCaustics, u * 1.37 - _BScale.z * .017).r); return c * c * 6 * saturate(depth * 2 + 1) * exp(-max(depth, 0) * .35) * _BWater.z * LAB_CAUSTIC; }
/// Everything together: sun, sky, light through, rim, reflection, caustics. ws world position, v towards the eye. Fog is added by the caller with BFogged.
half3 BLight(BSurf s, float3 ws, half3 v)
{
    half sh = BShadow(ws) * BClouds(ws); half nl = dot(s.normal, _BSunDir.xyz); half3 sun = _BSunCol.rgb * sh; half3 dif = s.albedo * (1 - s.metal); half3 c = dif * sun * saturate(nl) + dif * BAmbient(s.normal) * s.ao;
    c += s.throughCol * s.through * sun * saturate(-nl * .7 + .3) * LAB_SSS; half3 h = normalize(v + _BSunDir.xyz); half r = max(1 - s.smooth, .05); r *= r; half nh = saturate(dot(s.normal, h)); half d = (nh * r * r - nh) * nh + 1; half3 f0 = lerp(.04, s.albedo, s.metal); c += min(r * r / (d * d * 3.14 + 1e-4), 24) * f0 * sun * saturate(nl) * .5;
    half fr = pow(1 - saturate(dot(s.normal, v)), 4); c += BSky(reflect(-v, s.normal)) * (f0 + fr * .5) * s.ao * s.smooth; c += fr * s.rim * (_BSunCol.rgb * .25 * sh + _BHorizon.rgb) * LAB_RIM; c += dif * BCausticLight(ws, s.normal) * sun; return c + s.albedo * s.glow * s.glow * 12;
}
#endif

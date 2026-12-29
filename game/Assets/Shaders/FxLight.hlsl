// Warm light thrown by fires, for any shader that wants it: the four nearest fires (the dragon's own flame counts as one), set by Render/Fx.cs every frame. OWNER: fx agent.
// Use: #include "FxLight.hlsl" and add albedo * BFireLight(ws, n) to the light. Costs four small dot products and nothing at all when no fire is near.
#ifndef BTTB_FXLIGHT
#define BTTB_FXLIGHT
float4 _BFire[4];  // xyz where, w 1/reach (0 = no fire here)
float4 _BFireCol;  // rgb linear colour, w how many burn
half3 BFireLight(float3 ws, half3 n)
{
    half sum = 0; if (_BFireCol.w < .5) return 0;
    for (int i = 0; i < 4; i++) { float3 d = _BFire[i].xyz - ws; float r2 = dot(d, d) * _BFire[i].w * _BFire[i].w; half f = saturate(1 - r2); sum += f * f * saturate(dot(n, d * rsqrt(max(dot(d, d), 1e-6))) * .75 + .25) * step(1e-7, _BFire[i].w); }
    return _BFireCol.rgb * sum;
}
/// Colour of something burning: h 1 = yellow white heart, 0 = last dull red. Goes well over 1 so that it blooms.
half3 BBlackbody(half h) { h = saturate(h); return pow(half3(1, .43, .115), lerp(2.6, .32, h)) * (.18 + h * h * 9); }
#endif

// Made once at the start, on the graphics card: slopes, shore and hollows from the height map; hill shadows whenever the sun moves; a tile of ripples. OWNER: land agent.
Shader "Hidden/Bttb/LandBake"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always // no pipeline tag: this runs in Awake, before a player has a pipeline to match it with
        HLSLINCLUDE
        #pragma target 3.5
        #include "Land.hlsl"
        struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
        V vert(uint id : SV_VertexID) { V o; o.cs = GetFullScreenTriangleVertexPosition(id); o.uv = GetFullScreenTriangleTexCoord(id); return o; }
        ENDHLSL
        Pass // 0: slope x, slope z, height clamped for the shore, open sky
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(V i) : SV_Target
            {
                float2 p = (i.uv - .5) * 4096; float e = max(_LMapB.w, .5); float h = LBase(p); float2 g = float2(LBase(p + float2(e, 0)) - LBase(p - float2(e, 0)), LBase(p + float2(0, e)) - LBase(p - float2(0, e))) / (2 * e); float open = 0;
                [loop] for (int a = 0; a < 8; a++) { float s, c; sincos(a * .7854 + .3, s, c); float t = 0, d = 7; [loop] for (int k = 0; k < 7; k++) { t = max(t, (LTexel(int2(floor((p + float2(c, s) * d + 2048) * _LMap.y + .5))) * _LMapB.x + _LMapB.y - h) / d); d *= 1.9; } open += t / sqrt(1 + t * t); }
                return float4(g, clamp(h, -30, 900), saturate(1 - open / 8 * 1.15));
            }
            ENDHLSL
        }
        Pass // 1: what the sun has to clear to reach this place
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(V i) : SV_Target
            {
                // Far hills are let off: with a low sun the rim would otherwise keep the whole valley in the dark. Their shadows stop about a kilometre out.
                float2 p = (i.uv - .5) * 4096; float2 d = _BSunDir.xz; float l = max(length(d), 1e-3), slope = _BSunDir.y / l; d /= l; float top = -200, soft = 1, x = 26;
                [loop] for (int k = 0; k < 60; k++) { float2 q = p + d * x; float h = SAMPLE_TEXTURE2D_LOD(_LSlope, sampler_LSlope, q / 4096 + .5, clamp(log2(x * .02), 0, 3)).z - x * slope * (1 + x * x / 202500); if (h > top) { top = h; soft = 1.2 + x * .022; } x *= 1.082; x += 3; if (max(abs(q.x), abs(q.y)) > 2100) break; }
                return float4(top, soft, 0, 1);
            }
            ENDHLSL
        }
        Pass // 2: a tile of ripples: slope x, slope z, height
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(V i) : SV_Target
            {
                float3 r = 0; [loop] for (int k = 0; k < 44; k++)
                {
                    float2 h = LHash2(float2(k * 7.3 + 1.7, k * 3.1 + 11)); float f = 2 + pow(LHash(float2(k, 5.5)), 1.6) * 15, an = (h.x - .5) * 4.6 + .6; float2 w = round(float2(cos(an), sin(an)) * f); float n = max(length(w), 1), a = pow(n, -1.45), s, c; sincos(dot(w, i.uv) * 6.28318 + h.y * 6.28318, s, c);
                    float sharp = exp(s - 1); r += float3(w * 6.28318 * c * sharp, 0) * a * .035 + float3(0, 0, (sharp - .47) * a);
                }
                return float4(r, 1);
            }
            ENDHLSL
        }
    }
}

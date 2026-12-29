// The sky over the valley: a gradient with a real sun in it, heaped clouds you can see light through, three ranges of far mountains, and at night stars and a moon. OWNER: atmosphere agent.
Shader "Bttb/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Common.hlsl"
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            float Hash(float3 p) { p = frac(p * .1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
            float N(float2 u, float lod) { return SAMPLE_TEXTURE2D_LOD(_BNoise, sampler_BNoise, u, lod).r; }

            half3 Stars(float3 d)
            {
                half3 c = 0; float tw = _BScale.z;
                for (int k = 0; k < 2; k++)
                {   // two sizes: a few you would wish on, and dust
                    float3 q = d * (k ? 210 : 95), f = floor(q); float h = Hash(f + k * 17), b = smoothstep(k ? .955 : .972, 1, h); if (b <= 0) continue;
                    float3 o = float3(Hash(f + 3.1), Hash(f + 7.7), Hash(f + 5.3)) * .5 + .25; float r = length(frac(q) - o); half m = smoothstep(k ? .20 : .15, .01, r); half3 tint = lerp(half3(1, .82, .62), half3(.72, .84, 1.15), Hash(f + 1.9));
                    c += tint * m * b * (k ? .75 : 2.4) * (.78 + .22 * sin(tw * (1.5 + h * 3) + h * 900));
                }
                float band = exp(-pow(dot(d, normalize(float3(.55, .35, -.76))) * 3.2, 2)); c += half3(.060, .070, .115) * band * (.35 + 1.3 * N(d.xz * .9 + d.y, 0) * N(d.zy * 2.3, 0)); return c;
            }
            half3 Moon(float3 d, half3 c)
            {
                float3 m = _BMoon.xyz; float s = dot(d, m); if (s < .990) return c + half3(.10, .13, .2) * _BMoon.w * pow(saturate(s), 60);
                float3 r = normalize(cross(m, float3(0, 1, 0))), u = cross(r, m); float2 p = float2(dot(d, r), dot(d, u)) / .026; float q = dot(p, p); half edge = smoothstep(1.03, .95, q); float3 n = float3(p, sqrt(saturate(1 - q)));
                half phase = saturate(dot(n, normalize(float3(-.55, .25, .75))) * 1.6 + .08); half sea = lerp(1, .62, smoothstep(.45, .62, N(p * .16 + .3, 0))); return lerp(c + half3(.10, .13, .2) * _BMoon.w * (.6 + .9 * exp(-q * .5)), half3(1.0, .96, .86) * (phase * sea * 3.2 + .03), edge * _BMoon.w);
            }
            // Heaped clouds: a walk through a real layer of air, so they have flat grey bellies, bright shoulders and thin edges that catch the sun.
            half4 Clouds(float3 d, float2 px)
            {
                float3 e = _WorldSpaceCameraPos; if (d.y < .012 || e.y > BCLOUD_LOW - 50) return 0; float t0 = (BCLOUD_LOW - e.y) / d.y, t1 = (BCLOUD_HIGH - e.y) / d.y; int n = (int)_BQual.y; float s = saturate(dot(d, _BSunDir.xyz)), edge = BCloudEdge(), ign = InterleavedGradientNoise(px, 0) - .5;
                float lod = max(log2(t0 * 1.25 / _ScreenParams.y * BCLOUD_FREQ * _BQual.w / max(d.y, .06) * .30), 0); float2 toSun = _BSunDir.xz * 150 / max(_BSunDir.y, .35); half3 col = 0; float T = 1, seg = min((BCLOUD_HIGH - BCLOUD_LOW) / d.y, 5200) / n;
                float silver = pow(s, 7) * 1.1 + pow(s, 90) * 5;
                [loop] for (int i = 0; i < 14; i++)
                {
                    if (i >= n || T < .03) break; float h = (i + .5 + ign * .8) / n; float2 p = e.xz + d.xz * lerp(t0, t1, h); float m = BCloudMap(p, lod), fine = lerp(SAMPLE_TEXTURE2D_LOD(_BNoise, sampler_BNoise, p * .0021 + h * .31, lod + 2.8).g, .5, saturate(lod * .3));
                    float shape = edge + h * h * .26 + saturate(.18 - h) * .35, den = saturate((m - shape - (fine - .42) * .20) * 6.5); if (den <= .002) continue;
                    float up = BCloudMap(p + toSun, lod + .5), shade = exp(-saturate((up - edge - h * h * .22) * 5.5) * 1.9 - den * .35); half3 q = lerp(_BCloudDark.rgb, _BCloudLit.rgb, saturate(shade * (.40 + .75 * h)));
                    q += _BGlow.rgb * silver * exp(-den * 2.6) * (.4 + shade); q += half3(.75, .82, 1) * _BSkyP.z * (.6 + 2.4 * smoothstep(.55, .75, fine));
                    float a = 1 - exp(-den * seg * .0052); col += q * a * T; T *= 1 - a;
                }
                float fade = smoothstep(.012, .13, d.y); return half4(col, 1 - T) * fade;
            }
            // Beyond the rim the world goes on. Far ranges with snow on them, each paler than the one in front; the same haze the valley has eats their feet.
            half3 Ranges(float3 d, half3 sky)
            {
                float flat_ = max(length(d.xz), 1e-3); float2 a = d.xz / flat_; float slope = d.y / flat_; if (slope > .5) return sky; half3 c = sky; float3 e = _WorldSpaceCameraPos; float px = 1.3 / _ScreenParams.y;
                for (int k = 0; k < 3; k++)
                {
                    float D = k == 0 ? 15000 : k == 1 ? 9000 : 5200, H = k == 0 ? 2300 : k == 1 ? 1450 : 820; float2 u = a * D; float y = e.y + slope * D; if (y > H * 1.35) continue;
                    float big = N(u * .000071 + k * .31, 0), mid = N(u * .00031 + k * .17, 0), fine = N(u * .0013 + k * .23, 0); float ridge = 1 - abs(mid * 2 - 1); float top = H * (.12 + .95 * smoothstep(.22, .80, big)) * (.62 + .30 * ridge + .16 * fine);
                    float in_ = smoothstep(-px * D * .8, px * D * .8, top - y); if (in_ <= 0) continue;
                    // light: the slope that faces the sun, broken up by gullies that run down the face
                    float2 side = float2(-a.y, a.x); float next = N((u + side * D * .010) * .00031 + k * .17, 0), gully = N(float2(dot(u, side) * .0 + atan2(a.x, a.y) * D * .0021, y * .00042 + k * .3) + (mid - .5) * .35, 0); float face = (mid - next) * 7 * sign(dot(side, _BSunDir.xz) + 1e-4) + (gully - .5) * 2.2;
                    half lit = saturate(.42 + face) * saturate(.55 - dot(a, _BSunDir.xz) * .55 + .12); float snow = smoothstep(.45, .66, y / H + (gully - .5) * .45 + (fine - .5) * .3); half3 rock = lerp(half3(.115, .125, .10), half3(.70, .76, .86), snow);
                    half3 q = rock * (_BSunCol.rgb * lit * .8 + _BZenith.rgb * .55 + _BHorizon.rgb * .25); float3 at = float3(e.x + u.x, max(y, _BFog.z), e.z + u.y); half3 air; half keep = BHaze(at, air); keep *= lerp(1, k == 0 ? .42 : k == 1 ? .60 : .80, LAB_FOG); c = lerp(c, lerp(air, q, keep), in_);
                }
                return c;
            }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); half3 c = BSky(float3(d.x, max(d.y, 0), d.z)); float s = saturate(dot(d, _BSunTrue.xyz));
                if (d.y > 0) { half up = saturate(d.y * 5); if (_BSkyP.x > .01) c += Stars(d) * _BSkyP.x * up; if (_BMoon.w > .01) c = Moon(d, c); }
                float vis = saturate(_BSunTrue.w * 30 + .8) * (1 - _BCloudDark.w * .6); float disc = smoothstep(.99984, .99991, s); c += (_BSunCol.rgb * .75 + _BGlow.rgb * 2) * vis * (disc * 16 + pow(s, 900) * .9);
                half4 k = Clouds(d, i.cs.xy); c = c * (1 - k.a) + k.rgb;
                if (d.y > .02)
                {   // a high thin veil, combed by the wind
                    float2 u = d.xz / (d.y + .16); float2 w = float2(u.x * .92 + u.y * .39, -u.x * .39 + u.y * .92); float l = max(log2(.9 / _ScreenParams.y * .35 * _BQual.w / (d.y + .16)), 0); float v = N(w * float2(.055, .19) + _BScale.z * .00006, l) * .6 + N(w * float2(.13, .52) + .4, l + 1.4) * .4;
                    c = lerp(c, _BCloudLit.rgb * .92 + _BGlow.rgb * pow(s, 10) * .8, smoothstep(.50, .78, v) * .38 * smoothstep(.02, .22, d.y) * (1 - k.a));
                }
                return half4(max(Ranges(d, c), 0), 1);
            }
            ENDHLSL
        }
    }
}

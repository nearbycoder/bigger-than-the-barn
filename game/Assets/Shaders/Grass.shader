// Every blade on the lawn, and every ear of corn: placed, bent and coloured on the graphics card from nothing but its own number. OWNER: land agent.
Shader "Bttb/Grass"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Land.hlsl"
            #define K 32
            float4 _GTile[128]; // whole tile numbers x, z
            float4 _GRing;      // cell size, how far cells have melted into the next size, blade width, blades in a tuft
            float4 _GFade;      // grows in from x to y metres, gone from z to w
            float4 _GSize;      // x taller, y all of it fading as the dragon outgrows it
            float4 _GTrail[12]; float4 _GTrailN; // x z radius strength
            float4 _GBox[16], _GBoxR[16]; float4 _GBoxN; // houses near by: middle x z, half sizes · cos, sin
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half4 c : TEXCOORD1; /* colour, height along the blade */ half3 n : TEXCOORD2; half3 g : TEXCOORD3; };
            struct B { float2 at; float4 r; };
            B Seed(float2 id, float cell, float salt) { B b; b.at = (id + LHash2(id + salt)) * cell; b.r = float4(LHash2(id * 1.37 + 5.1 + salt), LHash2(id * 1.91 + 91.7 + salt)); return b; }
            V vert(float3 q : POSITION, uint inst : SV_InstanceID) // x across -1..1, y up 0..1, z which blade of the tuft
            {
                V o = (V)0; o.cs = float4(0, 0, -10, 1); uint t = inst / (K * K), k = inst - t * (K * K); float2 id = _GTile[min(t, 127)].xy * K + float2(k % K, k / K); float cell = _GRing.x, melt = _GRing.y, keep = 1, salt = _GRing.w * 13;
                B b = Seed(id, cell, salt); float2 odd = frac(id * .5) * 2; if (odd.x + odd.y > .5) keep = 1 - smoothstep(0, 1, melt); else { B c = Seed(id * .5, cell * 2, salt); b.at = lerp(b.at, c.at, melt); b.r = lerp(b.r, c.r, melt); } if (keep < .02) return o;
                float2 p = b.at; float dist = distance(p, _LEye.xz), grow = smoothstep(_GFade.x, _GFade.y, dist + .001) * (1 - smoothstep(_GFade.z, _GFade.w, dist)) * keep * _GSize.y; if (grow < .02 || LOut(p) > 0) return o;
                if (_GRing.w > 1.5) { float2 j = LHash2(id + q.z * 17.3 + 3) - .5; p += j * cell * .9; b.r = frac(b.r + q.z * float4(.37, .59, .23, .71)); }

                LMask m = LMasks(p); half4 n1 = LN(p, .0273), n2 = LN(p, .00471), n3 = LN(p + .37 / .00083, .00083), n0 = LN(p, .19); float steep = length(m.slope); half rag = (n1.r - .5) + (n0.r - .5) * .6; float y = LHeight(p);
                float ok = saturate((.48 - m.road - rag * .22) * 7) * saturate((.40 - m.built - rag * .4) * 8) * saturate((.35 - m.bare - rag * .3) * 8) * saturate((y - .55 + rag * .5) * 2.5) * saturate((1.05 - steep) * 3) * saturate((.40 - m.rock) * 6) * saturate((340 - y) * .02); if (m.wet > .4) ok *= .35;
                float strip = smoothstep(.90, .98, m.road + rag * .12) * .5; ok = max(ok, strip * step(b.r.x, .6)); int nb = (int)_GBoxN.x; [loop] for (int a = 0; a < 16; a++) { if (a >= nb) break; float2 d = p - _GBox[a].xy; d = abs(float2(d.x * _GBoxR[a].x - d.y * _GBoxR[a].y, d.x * _GBoxR[a].y + d.y * _GBoxR[a].x)) - _GBox[a].zw; ok *= smoothstep(0, _GBoxR[a].z, max(d.x, d.y)); } if (ok < .06) return o;

                // what grows here
                half3 petals; half drift = LDrift(n2, n3, petals); half3 root = LGrassTint(p, n2, n3) * lerp(.80, 1.22, n1.g), tip = root * half3(1.55, 1.42, 1.3) + half3(.05, .035, 0) * b.r.w; float tall = lerp(.13, .36, smoothstep(.32, .68, n1.r * .5 + n2.r * .5)) * (.6 + .8 * b.r.y), wide = 1, up = .75, fat = 0; half yard = smoothstep(46, 24, length(p - float2(4, -4)) + rag * 16); tall = lerp(tall, .055 + .05 * b.r.y, yard); tall *= lerp(1, .35, saturate(m.road * 2.2)); tall *= 1 + .9 * saturate(m.wet * 2 + smoothstep(2, .8, y));
                LField f = LFields(p); tall *= 1 - .5 * f.wood; if (f.wood > .3 && b.r.z < f.wood * .75) return o; bool corn = f.crop > 0 && m.field + rag * .25 > .47; half sl; half head = 0;
                if (corn)
                {
                    half3 c = LCropTint(f.crop, f.tone); float r = f.row;
                    if (f.crop == CROP_WHEAT) { root = c * .62; tip = c * 1.55; tall = .74 + .24 * b.r.y; up = .92; head = 1; float tr = abs(abs(frac(r / 15) * 15 - 7.5) - .9); if (tr < .26) tall *= .22; }
                    else if (f.crop == CROP_GREENS) { half w = LRow(r, 1.1, 0, sl); if (w < .52) return o; root = c * .75; tip = c * 1.9; tall = .20 + .16 * b.r.y; wide = 2.6; up = .45; }
                    else if (f.crop == CROP_RAPE) { root = half3(.09, .17, .03); tip = c * 1.35; tall = .70 + .25 * b.r.y; up = .85; head = 1.4; }
                    else if (f.crop == CROP_LAVENDER) { half w = LRow(r, 1.9, 0, sl); if (w < .50) return o; root = half3(.10, .13, .05); tip = c * 1.7; tall = .34 + .16 * w; up = .7; head = 1.2; }
                    else if (f.crop == CROP_STUBBLE) { half w = LRow(r, .32, 0, sl); if (w < .42 && _GRing.x < .09) return o; root = c * .7; tip = c * 1.35; tall = .09 + .06 * b.r.y; up = .95; }
                    else if (f.crop == CROP_HAY) { root = c * .85; tip = c * 1.45; tall = .10 + .10 * b.r.y; }
                    else return o;
                }
                else if (b.r.z < drift * .16 * (1 - yard) && steep < .8) { tip = petals * 1.25; tall *= 1.12; fat = 1; up = .9; }
                tall *= grow * saturate(ok) * _GSize.x; wide *= _GRing.z * (.75 + .5 * b.r.x) * (.35 + .65 * saturate(tall * 7)); if (tall < .008) return o;

                // how it stands: its own way, then the wind, then you
                float s, c; sincos(b.r.x * 6.28318, s, c); float2 face = float2(c, s), lean = float2(-s, c) * (1 - up) * (.5 + b.r.w); half gust = LGust(p); float flut = sin(_BScale.z * (2.2 + b.r.y * 1.8) + p.x * 1.7 + p.y * 1.3 + b.r.z * 6.28); float wind = .10 + .55 * saturate(_BWind.z); lean += _BWind.xy * wind * (gust * 1.15 + .12 * flut * (.4 + gust)); 
                float S = _BDragon.w, press = 0; float2 away = p - _BDragon.xz; float l = max(length(away), 1e-3), low = saturate(1.35 - (_BDragon.y - y - tall) / (S * 1.5)), near = low * exp(-l * l / (S * S * .9)); lean += away / l * near * 1.7 + float2(-away.y, away.x) / l * near * .35 * sin(_BScale.z * 11 - l * 5 / S); press = near * .45 * saturate(1.2 - (_BDragon.y - y) / S);
                int nt = (int)_GTrailN.x; [loop] for (int j = 0; j < 12; j++) { if (j >= nt) break; float4 T = _GTrail[j]; float2 d = p - T.xy; float e = exp(-dot(d, d) / (T.z * T.z)) * T.w; lean += normalize(d + 1e-3) * e * .85 + _BWind.xy * 0; press = max(press, e * .35); }
                float bend = min(length(lean), 1.5); lean *= bend / max(length(lean), 1e-3); float v = q.y, vy = fat > 0 ? (v < .5 ? v * 1.46 : .73 + (v - .5) * .54) : v, flex = vy * vy; /* a flower is a small head on a stalk */ float2 off = lean * tall * flex * .85; float rise = tall * vy * (1 - press) * (1 - .30 * bend * bend * vy / 1.6);
                float sw = head > 0 ? lerp(.55, .75 + head * .5, smoothstep(.5, .72, v)) * (v > .99 ? 0 : 1) : fat > 0 ? (v < .5 ? .3 : 2.1) : 1 - v * v * .75; if (v > .99) sw = 0; float3 w = float3(p.x + off.x + face.x * q.x * wide * sw, y + rise - .01, p.y + off.y + face.y * q.x * wide * sw);
                // never thinner than most of a pixel: far blades grow wider and fewer instead of flickering
                o.ws = w; o.cs = TransformWorldToHClip(w); half hv = head > 0 ? smoothstep(.45, .7, v) : fat > 0 ? step(.5, v) : v * v * (3 - 2 * v); o.c.rgb = lerp(root, tip, hv); o.c.rgb *= 1 + (gust - .4) * .26 * v; o.c.a = v; o.g = normalize(half3(-m.slope.x, 1, -m.slope.y)); half3 bn = normalize(half3(-face.y, .55 + bend * .6 * v, face.x) + half3(face.x, 0, face.y) * q.x * .55); o.n = bn; 
                // near the end of its reach it is exactly the colour of the ground it stands on
                half melts = smoothstep(_GFade.z * .55, _GFade.w, dist); o.n = normalize(lerp(bn, o.g, .45 + .5 * melts)); o.c.rgb = lerp(o.c.rgb, lerp(root, tip, .28), melts * .8); o.c.a = lerp(o.c.a, .8, melts); return o;
            }
            half4 frag(V i) : SV_Target
            {
                half3 v = normalize(_WorldSpaceCameraPos - i.ws); half3 n = normalize(i.n); if (dot(n, v) < -.05) n = normalize(n - v * dot(n, v) * 1.1); BSurf b = (BSurf)0; b.albedo = saturate(i.c.rgb); b.normal = n; b.smooth = lerp(.10, .30, i.c.a) * lerp(1, .6, _BWater.w - .5); b.ao = lerp(1, lerp(.30, 1, i.c.a), LAB_AO); b.through = .75 * i.c.a; b.throughCol = i.c.rgb * half3(1.35, 1.45, .55) * 1.5; half3 c = BLight(b, i.ws, v); return half4(BFogged(c, i.ws), 1);
            }
            ENDHLSL
        }
    }
}

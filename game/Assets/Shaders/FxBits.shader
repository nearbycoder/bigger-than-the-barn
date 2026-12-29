// Every small thing in the air, in one draw call: smoke, dust, fire, feathers, leaves, spray, rings, wind, lanterns. Blending is premultiplied, so light and matter mix in the same mesh and stay sorted. Built by Render/Fx.cs. OWNER: fx agent.
Shader "Bttb/FxBits"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+30" "IgnoreProjector"="True" }
        Pass
        {
            Name "Bits" Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Common.hlsl"
            #include "FxLight.hlsl"
            struct A { float3 p : POSITION; half4 r : NORMAL; half4 u : TANGENT; half4 c : COLOR; float4 a : TEXCOORD0; float4 b : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; half4 c : COLOR; float4 a : TEXCOORD0; float4 b : TEXCOORD1; float3 ws : TEXCOORD2; half3 r : TEXCOORD3; half3 u : TEXCOORD4; };
            // a: u, v, kind, seed.   b: age 0..1, how far it has crumbled, glow, height over the ground in units of its own softness
            V vert(A v) { V o; o.ws = v.p; o.cs = TransformWorldToHClip(v.p); o.c = v.c; o.a = v.a; o.b = v.b; o.r = v.r.xyz; o.u = v.u.xyz; return o; }
            half4 N(float2 u) { return SAMPLE_TEXTURE2D_LOD(_BNoise, sampler_BNoise, u, 1); }
            static float px = 1; // size of a pixel in units of q. Asked for once, before anything is thrown away or skipped: derivatives do not work after that
            half Edge(float d) { return saturate(d / px + .5); }

            /// A thin two-sided thing (leaf, feather, petal): sun on it, sun through it, sky round it.
            half3 Thin(half3 al, half3 n, half3 v, float3 ws, half sh, half through, half gloss)
            {
                n *= dot(n, v) < 0 ? -1 : 1; half nl = dot(n, _BSunDir.xyz); half3 sun = _BSunCol.rgb * sh; half3 c = al * (sun * saturate(nl) + BAmbient(n) + BFireLight(ws, n));
                c += al * al * sun * (saturate(-nl * .8 + .2) * through * 1.15 * LAB_SSS); half3 h = normalize(v + _BSunDir.xyz + 1e-3); c += sun * (pow(saturate(dot(n, h)), 28) * gloss * .5); return c;
            }
            half4 frag(V i) : SV_Target
            {
                int k = (int)(i.a.z + .5); float2 uv = i.a.xy, q = uv * 2 - 1; float seed = i.a.w; float r2 = dot(q, q); half age = i.b.x, ero = i.b.y, glow = i.b.z, soft = saturate(i.b.w); half al = i.c.a * soft; px = clamp(max(fwidth(q.x), fwidth(q.y) * .6), 1e-4, 2); if (al < .002) discard;
                float3 tv = _WorldSpaceCameraPos - i.ws; half3 v = tv * rsqrt(max(dot(tv, tv), 1e-8)); half3 L = _BSunDir.xyz; float2 sd = float2(seed * 7.31, seed * 3.17); float t = _BScale.z;
                half3 lit = 0, add = 0; half a = 0; // lit: colour of matter (times a). add: light on top.
                half into = saturate(dot(-v, L)); half fs = into * into; fs = fs * fs * fs * 1.6 + into * .12; // looking into the sun: thin things light up

                [branch] if (k == 0 || k == 10) // smoke, dust, steam · spray sheets (long strands)
                {
                    bool wet = k == 10; float2 nu = (wet ? float2(q.x * .17, q.y * .055 - age * .16) : q * .13) + sd; half4 n1 = N(nu + age * .05); half4 n2 = N(nu * 2.3 - age * .09 + .37); half n = n1.r * .74 + n2.g * .26;
                    half body = saturate(1 - r2); half d = smoothstep(.02, wet ? .62 : .85, body * 1.1 + (n - .5) * (wet ? 1.9 : 1.7) - ero * 1.1); d *= saturate(body * 5); if (d < .003) discard;
                    half2 qn = q + (half2(n1.g, n2.r) - .5) * 1.3; half3 nn = normalize(i.r * qn.x + i.u * qn.y + v * sqrt(saturate(1 - r2 * .8)) + 1e-4);
                    half sh = BShadow(i.ws) * BClouds(i.ws); half w = saturate(dot(nn, L) * .5 + .5); half thin = 1 - d * i.c.a * .75; half3 sun = _BSunCol.rgb * sh;
                    lit = i.c.rgb * (sun * (w * w * (wet ? .55 : .62) + fs * thin * (wet ? 1.5 : 1.1)) + BAmbient(nn) * lerp(.7, 1.05, saturate(nn.y * .5 + .5)) + BFireLight(i.ws, nn) * .8);
                    if (wet) lit += sun * (pow(saturate(n2.b * 1.5 - .35), 6) * d * .8); // glints on the drops in it
                    lit += BBlackbody(1 - age * 2.4) * (glow * saturate(1 - age * 2.4) * d); a = d * al;
                }
                else [branch] if (k == 1) // fire
                {
                    float2 fu = float2(q.x * .17, q.y * .10 - age * .4) + sd; half4 n1 = N(fu - float2(0, t * .55)); half4 n2 = N(fu * 2.3 - float2(.2, t * .9)); half n = n1.r * .66 + n2.g * .34; float2 e = q * float2(1.05, .92);
                    half body = 1 - dot(e, e); half d = smoothstep(.0, .72, body * 1.1 + (n - .5) * 1.9 - ero * 1.2) * saturate(body * 4); if (d < .003) discard;
                    half heat = saturate(d * (.86 - age * .62) + (n - .5) * .75 - age * .10); half hold = .80 - age * .35; /* fire hides fire: layers replace each other instead of adding up to white */ add = BBlackbody(heat) * i.c.rgb * (d * glow * al * .72); a = d * al * hold; lit = 0;
                }
                else [branch] if (k == 2 || k == 15) // soft light · light lying on the ground
                {
                    half g = saturate(1 - r2); if (k == 2) g = g * g * exp2(-r2 * 5) + exp2(-r2 * 60) * 1.6 * g; else { half n = N(i.ws.xz * .23 * max(_BScale.y, .02) + sd).g; g = g * g * exp2(-r2 * 2.2) * lerp(.7, 1.25, n); } add = i.c.rgb * (g * glow * al);
                }
                else [branch] if (k == 14) // glint: a small star
                {
                    float2 m = abs(q); half g = exp2(-m.x * 30 - m.y * m.y * 6) + exp2(-m.y * 30 - m.x * m.x * 6) + exp2(-r2 * 70) * 2; add = i.c.rgb * (g * saturate(1 - r2) * glow * al);
                }
                else [branch] if (k >= 3 && k <= 8) // leaf, feather, petal, blade of grass, flake of old skin, straw
                {
                    float y = saturate(uv.y), x = q.x; half d = 0, thr = .9, gl = .15; half3 c = i.c.rgb; half3 n = normalize(cross(i.u, i.r) + i.r * (x * .55));
                    if (k == 3) { x += sin(y * 3.1) * .12 * (seed - .5); float w = .62 * pow(saturate(sin(3.1416 * pow(y, .78))), .8); d = w - abs(x) - .02; float vein = abs(frac((y - abs(x) * .55) * 7) - .5); c *= lerp(.82, 1.08, smoothstep(.02, .16, vein)) * (abs(x) < .045 ? 1.35 : 1); d = max(d, min(.035 - abs(x), .5 - abs(y - .06) * 9)); gl = .35; }
                    else if (k == 4) { x += (y - .5) * (y - .5) * .5 - .06; float w = .34 * pow(saturate(sin(3.1416 * pow(y * .97 + .02, .62))), .6); float barb = sin((y * 1.1 - abs(x) * .9) * 120 + seed * 9) * .5 + .5; d = w - abs(x) - barb * .05 * smoothstep(.45, .0, y) - (y < .3 ? (N(float2(x, y) * .8 + sd).g - .4) * .2 : 0); d = max(d, min(.022 - abs(x), y * .5)); c *= lerp(.8, 1.06, barb) * (abs(x) < .022 ? 1.25 : 1); c = lerp(c * 1.25 + .06, c, smoothstep(0, .4, y)); }
                    else if (k == 5) { float w = .66 * pow(saturate(sin(3.1416 * pow(y * .94 + .03, 1.35))), .75); d = min(w - abs(x), 1.0 - y + abs(x) * .28 - .10); c = lerp(lerp(half3(.95, .86, .74), c, .35), c, smoothstep(.0, .6, y)); c *= 1 - .12 * smoothstep(.1, .0, abs(frac(x * 5) - .5)); thr = 1.1; }
                    else if (k == 6) { x += (y * y) * (seed - .5) * 1.1; d = .17 * (1 - y * .92) - abs(x); c *= lerp(.75, 1.15, y); }
                    else if (k == 7) { float2 m = abs(float2(x, q.y)); d = .82 - max(m.x * .9 + m.y * .5, m.y * .92); d -= (N(q * .3 + sd).r - .5) * .5; half fr = pow(saturate(1 - abs(dot(n, v))), 3); c = lerp(c, .5 + .5 * cos(6.28 * (half3(0, .33, .67) + fr * .9 + seed)), .10) + fr * .3; al *= .82; thr = 1.3; gl = .8; }
                    else { x += sin(y * 4 + seed * 6) * .06; d = min(.10 - abs(x), .5 - abs(y - .5)); c *= .85 + .3 * N(float2(x * .5, y * .05) + sd).g; gl = .3; }
                    a = Edge(d) * al; if (a < .004) discard; half sh = BShadow(i.ws) * BClouds(i.ws); lit = Thin(c, n, v, i.ws, sh, thr, gl) + c * glow;
                }
                else [branch] if (k == 9 || k == 16) // drop of water · rain
                {
                    half b = saturate(1 - r2); half3 n = normalize(i.r * q.x + i.u * q.y + v * sqrt(b) + 1e-4); half fr = .04 + .96 * pow(1 - saturate(dot(n, v)), 5); half sh = BShadow(i.ws); half3 rf = BSky(reflect(-v, n)); half3 th = BSky(-v + n * .6);
                    lit = lerp(th * .8, rf, saturate(fr + .15)) * i.c.rgb; half3 h = normalize(v + L + 1e-3); add = _BSunCol.rgb * sh * (pow(saturate(dot(n, h)), 90) * 3 + fs * .5 * b) * al * i.c.rgb; a = (k == 9 ? smoothstep(0, .25, b) * (.26 + fr + .35 * smoothstep(.45, .0, b)) : b * b * .5) * al; add *= smoothstep(0, .2, b);
                }
                else [branch] if (k == 11) // clean ring: a bright line with a soft glow behind it. u runs across, outwards
                {
                    half m = (uv.x - .66) * 9; half g = exp2(-m * m) + smoothstep(0, .66, uv.x) * smoothstep(.95, .6, uv.x) * .28; add = i.c.rgb * (g * glow * al); a = g * al * .22; lit = i.c.rgb;
                }
                else [branch] if (k == 19 || k == 20 || k == 18) // band of pressure · foam on the water · vapour. u runs across, v along
                {
                    half c = saturate(1 - q.x * q.x); half4 n1 = N(float2(q.x * .12, uv.y * .5) + sd + age * .06);
                    if (k == 19) { half em = (uv.x - .80) * 13, edge = exp2(-em * em); half back = smoothstep(0, .75, uv.x) * smoothstep(1, .8, uv.x); add = (BSky(half3(0, .3, 0) - v) * .5 + i.c.rgb * glow) * (edge * al * lerp(.7, 1.2, n1.r)); a = (back * .30 + edge * .25) * al; lit = BSky(-v) * i.c.rgb * .62; }
                    else if (k == 20) { half4 n2 = N(i.ws.xz * .35 * max(_BScale.y * .4, .02) + sd); half d = smoothstep(.25, .7, c * .9 + (n2.b - .5) * 1.1 + (n1.g - .5) * .9 - ero); a = d * al; half sh = BShadow(i.ws); lit = i.c.rgb * (_BSunCol.rgb * sh * (saturate(L.y) * .8 + fs * .5) + BAmbient(half3(0, 1, 0))); }
                    else { half d = c * c * saturate(.45 + (n1.r - .3) * 1.5); half sh = BShadow(i.ws); a = d * al; lit = i.c.rgb * (_BSunCol.rgb * sh * (.45 + fs * 2.2) + BAmbient(half3(0, .7, 0)) * .9); }
                }
                else [branch] if (k == 12) // a line of wind
                {
                    half g = exp2(-q.x * q.x * 7) * saturate(1 - q.x * q.x) * sin(3.1416 * uv.y); a = g * al; lit = i.c.rgb * (_BSunCol.rgb * (.35 + fs * 1.4) + BAmbient(half3(0, .6, 0)));
                }
                else [branch] if (k == 13) // dandelion clock seed: a parasol of hairs, a stalk, a seed
                {
                    float2 p = q - float2(0, .28); float rr = length(p), an = atan2(p.x, p.y + .05); half hair = pow(abs(cos(an * 8 + seed)), 26) * smoothstep(.0, .12, rr) * smoothstep(.66, .52, rr) * step(-.45, p.y + abs(p.x) * .3); hair += smoothstep(.10, .0, rr) + exp2(-(rr - .56) * (rr - .56) * 256) * .22 * step(-.2, p.y);
                    half stalk = Edge(.018 - abs(q.x + sin(q.y * 3) * .02)) * step(-.86, q.y) * step(q.y, .28); half pip = Edge(.10 - length((q - float2(0, -.84)) * float2(1.9, .75))); half sh = BShadow(i.ws); a = saturate(hair * .75 + stalk * .8 + pip) * al; if (a < .004) discard;
                    half3 c = lerp(i.c.rgb, half3(.20, .12, .06), pip); lit = c * (_BSunCol.rgb * sh * (.5 + fs * 2.6 * (1 - pip)) + BAmbient(half3(0, 1, 0)));
                }
                else [branch] if (k == 17) // paper lantern with a small flame in it
                {
                    float2 m = float2(abs(q.x) * (1.22 - q.y * .20), abs(q.y)); half body = Edge(.80 - pow(pow(m.x, 5) + pow(m.y, 5), .2)); half low = exp2(-dot(q - float2(0, -.55), (q - float2(0, -.55)) * float2(2.0, .8)) * 1.6); half rib = .82 + .18 * smoothstep(.0, .12, abs(frac(q.x * 2.5 + .5) - .5)); half halo = exp2(-r2 * 4) * saturate(1 - r2) * .10;
                    half fl = .9 + .1 * sin(t * 9 + seed * 60); a = body * al; lit = i.c.rgb * (low * 2.3 + .42) * rib * glow * fl; add = i.c.rgb * (halo * glow * al * fl);
                }
                half3 air; half hz = BHaze(i.ws, air); return half4(lerp(air, lit, hz) * a + add * hz, a);
            }
            ENDHLSL
        }
    }
}

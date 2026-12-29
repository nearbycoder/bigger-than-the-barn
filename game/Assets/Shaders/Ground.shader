// The ground of the valley: grass and flowers, a patchwork of crops, trodden roads, shores, rock, snow, and the moss on somebody's back. OWNER: land agent.
Shader "Bttb/Ground"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
        HLSLINCLUDE
        #pragma target 3.5
        #include "Land.hlsl"
        /// A corner of the net: snapped to the world, sliding onto the next coarser net towards the edge of its ring, so that there is never a crack or a jump.
        float3 Net(float3 v)
        {
            float cell = UNITY_MATRIX_M[0][0]; float2 mid = float2(UNITY_MATRIX_M[0][3], UNITY_MATRIX_M[2][3]), p = v.xz * cell + mid; float n = _LCell.z, d = max(abs(p.x - _LEye.x), abs(p.y - _LEye.z)) / cell, k = saturate((d - (n - 5) * .72) / ((n - 5) * .28)); if (cell < _LCell.x * 1.01) k = max(k, _LCell.y);
            float2 odd = frac(v.xz * .5) * 2; p = (v.xz - odd * k) * cell + mid; return float3(p.x, LHeight(p) - LDug(p), p.y);
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 far : TEXCOORD1; /* slope outside the square, how far outside */ };
            V vert(float3 p : POSITION)
            {
                V o; o.ws = Net(p); o.cs = TransformWorldToHClip(o.ws); o.far = 0; float d = LOut(o.ws.xz); if (d > 0) { float e = 60; o.far = float3((LHeight(o.ws.xz + float2(e, 0)) - LHeight(o.ws.xz - float2(e, 0))) / (2 * e), (LHeight(o.ws.xz + float2(0, e)) - LHeight(o.ws.xz - float2(0, e))) / (2 * e), saturate(d / 90)); } return o;
            }

            struct S { half3 c; half h; half3 n; half smooth, ao; }; // colour, height of the pattern, how it leans, shine, corners
            static float2 gx, gy; static float3 wx, wy; static float pix; static half away;
            /// One pattern at two sizes: the fine one close by, a big turned copy that shows from the air.
            S Pat(float2 p, float layer, float tile, half3 tint, half bump, half smooth)
            {
                S s; half4 a = SAMPLE_TEXTURE2D_ARRAY_GRAD(_BSurface, sampler_BSurface, p / tile, layer, gx / tile, gy / tile), b = SAMPLE_TEXTURE2D_ARRAY_GRAD(_BBump, sampler_BBump, p / tile, layer, gx / tile, gy / tile);
                float T = tile * 6.7; float2 q = float2(p.x * .82 - p.y * .572, p.x * .572 + p.y * .82) / T + .31, qx = float2(gx.x * .82 - gx.y * .572, gx.x * .572 + gx.y * .82) / T, qy = float2(gy.x * .82 - gy.y * .572, gy.x * .572 + gy.y * .82) / T; half4 A = SAMPLE_TEXTURE2D_ARRAY_GRAD(_BSurface, sampler_BSurface, q, layer, qx, qy); half2 N = 0;
                if (_LEye.w > .5) { N = SAMPLE_TEXTURE2D_ARRAY_GRAD(_BBump, sampler_BBump, q, layer, qx, qy).xy * 2 - 1; N = half2(N.x * .82 + N.y * .572, -N.x * .572 + N.y * .82); }
                half3 d = a.rgb * 2 * lerp(half3(1, 1, 1), A.rgb * 2, .35 + .4 * away); d = lerp(half3(1, 1, 1), d, LAB_NOISE); half2 n = (b.xy * 2 - 1) * (1 - .35 * away) + N * (.35 + .5 * away); s.c = tint * d; s.h = lerp(.5, a.a * .75 + A.a * .25, LAB_NOISE); s.n = half3(n.x, 0, n.y) * bump * LAB_NORMAL; s.smooth = lerp(smooth, saturate(smooth + (1 - b.a - .5) * .5), LAB_ROUGH); s.ao = lerp(1, b.b, LAB_AO); return s;
            }
            /// Rock is papered from the sides, so that cliffs do not smear.
            S Cliff(float3 w, half3 n, float layer, float tile, half3 tint, half bump)
            {
                half3 k = abs(n); k = max(k - .18, .001); k *= k; k /= k.x + k.y + k.z; S s = (S)0; float3 dx = wx, dy = wy; half4 a = 0; half3 q = 0; half4 b = 0;
                [unroll] for (int i = 0; i < 3; i++)
                {
                    half m = i == 0 ? k.x : i == 1 ? k.y : k.z; if (m < .04) continue; float2 u = i == 0 ? w.zy : i == 1 ? w.xz : w.xy, ux = i == 0 ? dx.zy : i == 1 ? dx.xz : dx.xy, uy = i == 0 ? dy.zy : i == 1 ? dy.xz : dy.xy;
                    half4 A = SAMPLE_TEXTURE2D_ARRAY_GRAD(_BSurface, sampler_BSurface, u / tile, layer, ux / tile, uy / tile), B = SAMPLE_TEXTURE2D_ARRAY_GRAD(_BBump, sampler_BBump, u / tile, layer, ux / tile, uy / tile), C = SAMPLE_TEXTURE2D_ARRAY_GRAD(_BSurface, sampler_BSurface, u / (tile * 9.3) + .4, layer, ux / (tile * 9.3), uy / (tile * 9.3)); half2 N = B.xy * 2 - 1;
                    A.rgb *= lerp(half3(1, 1, 1), C.rgb * 2, .75); A.a = A.a * .6 + C.a * .4; a += A * m; b += B * m; q += m * (i == 0 ? half3(0, N.y, N.x) : i == 1 ? half3(N.x, 0, N.y) : half3(N.x, N.y, 0));
                }
                s.c = tint * lerp(half3(1, 1, 1), a.rgb * 2, LAB_NOISE); s.h = a.a; s.n = q * bump * LAB_NORMAL; s.smooth = lerp(.16, saturate(.42 - b.a * .35), LAB_ROUGH); s.ao = lerp(1, b.b, LAB_AO); return s;
            }
            /// Lays b over a: the high parts of each win where they meet.
            S Over(S a, S b, half w) { half t = smoothstep(.22, .78, w + (b.h - a.h) * 1.3 * saturate(4 * w * (1 - w))); S s; s.c = lerp(a.c, b.c, t); s.h = lerp(a.h, b.h, t); s.n = lerp(a.n, b.n, t); s.smooth = lerp(a.smooth, b.smooth, t); s.ao = lerp(a.ao, b.ao, t); return s; }

            half4 frag(V i) : SV_Target
            {
                float3 ws = i.ws; float2 p = ws.xz; wx = ddx(ws); wy = ddy(ws); gx = wx.xz; gy = wy.xz; pix = max(length(gx), length(gy)); lpix = pix; float3 toEye = _WorldSpaceCameraPos - ws; float dist = length(toEye); half3 v = toEye / max(dist, 1e-3); away = saturate(log2(max(pix, 1e-5) * 90) * .2);
                float under = max(-ws.y, 0); half3 absorb = 1; if (under > 0 && _WorldSpaceCameraPos.y > 0) { p += LN(p + (_BScale.z * .05) / .23, .23).rg * under * .22 - under * .11; absorb = exp(-under * (1 + 1 / max(v.y, .22)) * half3(.40, .125, .21)); }
                LMask m = LMasks(p); half4 n1 = LN(p, .0273), n2 = LN(p, .00471), n3 = LN(p + (.37) / .00083, .00083), n0 = LN(p, .19); m.slope = lerp(m.slope, i.far.xy, i.far.z); m.road *= 1 - i.far.z; m.field *= 1 - i.far.z;
                // The net is wide out there: gullies and ribs of the far mountains are drawn, not built.
                [branch] if (i.far.z > .01) { const float e = 26; float a = LN(p, .0023).r, b = LN(p + 41, .0071).g; float2 g1 = float2(LN(p + float2(e, 0), .0023).r, LN(p + float2(0, e), .0023).r) - a, g2 = float2(LN(p + 41 + float2(e * .5, 0), .0071).g, LN(p + 41 + float2(0, e * .5), .0071).g) - b; m.slope += (g1 * (190 / e) + g2 * (62 / (e * .5))) * i.far.z; }
                half3 N0 = normalize(half3(-m.slope.x, 1, -m.slope.y)); half steep = length(m.slope); half rag = (n1.r - .5) + (n0.r - .5) * .6; half h = ws.y;

                // grass, and flowers in drifts
                half3 petals; half drift = LDrift(n2, n3, petals); half3 gt = LGrassTint(p, n2, n3) * lerp(.80, 1.22, n1.g); S s = Pat(p, 4, 2.4, gt, .75, .12); half meadow = saturate(1 - m.field * 4) * saturate(1 - steep * 1.6);
                half spots = smoothstep(.60, .74, LN(p, .61).b); spots = lerp(spots, .30, saturate(pix * 3)); s.c = lerp(s.c, petals * (.7 + .6 * s.h), drift * spots * meadow * .75 * LAB_NOISE);
                half gust = LGust(p); s.c *= 1 + (gust - .4) * .22 * meadow;
                half blades = _LGrassR.y * saturate(1.15 - dist / max(_LGrassR.x, .01)) * _LGrassR.z; half through = .18;

                // crops
                LField f = LFields(p); half fw = smoothstep(.34, .60, m.field + rag * .25) * saturate(1.6 - steep) * step(.5, (half)f.crop);
                [branch] if (fw > .003)
                {
                    half3 t = LCropTint(f.crop, f.tone); half lean = 0, lean2 = 0, r = .5; S c; float2 q = float2(f.row, f.along); half sweep = (n1.r - .5) * .35 + (n2.g - .5) * .5;
                    if (f.crop == CROP_WHEAT) { r = LRow(f.row, .55, pix, lean); c = Pat(p, 22, 3, t, .8, .16); c.c *= (.78 + .44 * r) * (1 + (gust - .35) * .42); through = .5; float tr = abs(frac(f.row / 15) * 15 - 7.5); c.c *= 1 - .38 * smoothstep(.30 + pix * .5, .12, abs(tr - .9)); }
                    else if (f.crop == CROP_GREENS) { r = LRow(f.row, 1.1, pix, lean); half clump = smoothstep(.35, .6, LN(p, .45).r * .6 + r * .5); c = Pat(p, lerp(5, 3, step(.5, clump)), 2.2, lerp(half3(.115, .070, .040), t, lerp(.62, clump, saturate(1.2 - pix * 1.5))), .9, .2); c.ao *= .6 + .4 * r; through = .3; }
                    else if (f.crop == CROP_PLOUGH) { r = LRow(f.row, .9, pix, lean); c = Pat(p, 5, 2.8, t, 1, .14); c.c *= .66 + .68 * r; lean *= 1.5; c.c *= 1 + sweep * .6; half fresh = smoothstep(.45, .6, frac(f.row / 260 + f.tone)); c.c *= lerp(1, .72, fresh); }
                    else if (f.crop == CROP_STUBBLE) { r = LRow(f.row, .32, pix, lean); c = Pat(p, 14, 2, t, .7, .14); half sw = LRow(f.row, 7, pix, lean2); c.c *= (.86 + .28 * r) * (.86 + .28 * smoothstep(.3, .7, sw)); }
                    else if (f.crop == CROP_RAPE) { r = LRow(f.row, .7, pix, lean); c = Pat(p, 3, 1.7, lerp(half3(.11, .19, .03), t, smoothstep(.15, .5, r * .4 + LN(p, .8).g * .7)), .8, .16); c.c *= 1 + (gust - .35) * .25; through = .5; }
                    else if (f.crop == CROP_HAY) { half sw = LRow(f.row, 11, pix, lean2); c = Pat(p, 4, 2.4, t * lerp(.80, 1.24, smoothstep(.42, .58, sw)), .7, .13); through = .3; }
                    else { r = LRow(f.row, 1.9, pix, lean); c = Pat(p, 3, 1.5, lerp(half3(.115, .105, .045), t, smoothstep(.25, .6, r)), .8, .14); c.ao *= .6 + .4 * r; through = .35; }
                    c.c *= 1 + sweep * .5 * LAB_NOISE; c.n += half3(f.dir.x, 0, f.dir.y) * (lean * .5 + lean2 * .06) * LAB_NORMAL; s = Over(s, c, fw);
                }
                half green = 1, wood = smoothstep(.25, .8, f.wood + rag * .5) * (1 - fw);
                [branch] if (wood > .004) { S c = Pat(p, 5, 2.8, lerp(half3(.150, .098, .046), half3(.060, .085, .022), smoothstep(.4, .62, n1.b * .5 + n0.r * .5)), .9, .12); S l = Pat(p, 3, 1.3, half3(.210, .120, .040), .9, .16); c = Over(c, l, smoothstep(.35, .65, n0.g)); s = Over(s, c, wood * .85); s.ao *= 1 - .3 * wood; green *= 1 - wood * .6; through *= 1 - wood; }

                // moss and buried scales on the hill that breathes
                [branch] if (m.mother > .004)
                {
                    S c = Cliff(ws, N0, 23, 5, lerp(half3(.115, .165, .040), half3(.215, .225, .085), n1.r), .9); half bare = smoothstep(.45, 1.1, steep + rag * .6); c.c = lerp(c.c, c.c * half3(1.15, .92, .95) + .02, bare);
                    float2 q = (p - _LMother.xy) / float2(27, 21); q.x += frac(floor(q.y) * .5); float2 g = frac(q) - .5; half r = length(float2(g.x, g.y * .5 - .27)) * 2, edge = smoothstep(.13 + pix * .03, 0, abs(r - .92)) * smoothstep(-.42, .1, g.y); half show = saturate(.25 + away * .75) * smoothstep(.10, .45, steep) * (.55 + .45 * n2.r);
                    c.c *= 1 - edge * .42 * show; c.ao *= 1 - edge * .35 * show; c.n += half3(g.x, 0, g.y + .15) * show * .55 * LAB_NORMAL; s = Over(s, c, m.mother); through *= 1 - m.mother; green *= 1 - m.mother * .7;
                }

                // earth: roads with two ruts and a grass strip, yards, places where something used to stand
                half road = smoothstep(.24, .52, m.road + rag * .22), yard = saturate(smoothstep(.25, .75, m.built + rag * .5)), gone = smoothstep(.3, .6, m.bare + rag * .35), earth = max(road, max(yard, gone));
                [branch] if (earth > .004)
                {
                    half worn = saturate(road - max(yard, gone)); half3 t = lerp(half3(.225, .150, .088), half3(.33, .245, .155), n1.g); t = lerp(t, half3(.115, .070, .042), gone * .8); S c = Pat(p, 5, 2.8, t, .85, .14); S g = Pat(p, 6, 2.2, half3(.33, .285, .22), .9, .16); c = Over(c, g, saturate(worn * .55 + (n1.b - .5) * .8));
                    half rut = smoothstep(.17, .04, abs(m.road - .74)) * worn, mid = smoothstep(.88, .97, m.road + rag * .12) * worn; c.c *= 1 - .36 * rut; c.smooth += rut * (.10 + .35 * _BWater.w); c.ao *= 1 - .2 * rut; S gr = s; gr.c *= .92; s = Over(s, c, earth); s = Over(s, gr, mid * .62 * saturate(1.2 - pix)); green *= 1 - earth; through *= 1 - earth;
                }

                // shore: gravel, then mud that keeps its shine, then the bed
                half shore = smoothstep(1.15, .30, h + rag * .9) * saturate(1.4 - steep * .5), sand = max(shore, smoothstep(.35, .7, m.wet + rag * .3) * step(h, 3)) * (1 - i.far.z);
                [branch] if (sand > .004)
                {
                    S c = Pat(p, 6, 2.2, lerp(half3(.36, .30, .215), half3(.27, .235, .185), n1.r), 1, .18); half mud = smoothstep(.30, .02, h + rag * .35); S d = Pat(p, 5, 3.4, half3(.165, .125, .078), .7, .3); c = Over(c, d, mud * (.55 + .45 * smoothstep(.35, .6, n1.g))); half wetline = smoothstep(.34, .06, h + (n0.g - .5) * .16);
                    c.c *= lerp(1, .55, wetline); c.smooth = lerp(c.smooth, .80, wetline * LAB_ROUGH); c.n *= 1 - .45 * wetline; half weed = under > .2 ? smoothstep(.52, .72, n1.r * .6 + n0.g * .4) * saturate(under) : 0; c.c = lerp(c.c, half3(.050, .095, .025), weed * .7); s = Over(s, c, sand); green *= 1 - sand; through *= 1 - sand;
                }

                // rock where it is steep, in beds that tilt and wander
                half cliff = max(smoothstep(.72, 1.12, steep + rag * .55), smoothstep(.35, .65, m.rock + rag * .4)) * (1 - m.mother * .85);
                [branch] if (cliff > .004)
                {
                    float bed = ws.y * .085 + n2.r * 2.6 + n1.r * .5 + p.x * .004; half4 z = LN(float2(bed, 2.05), .21); half3 t = lerp(half3(.235, .200, .160), half3(.140, .124, .112), smoothstep(.38, .62, z.g)); t = lerp(t, half3(.36, .275, .185), smoothstep(.56, .70, z.r) * .7); S c = Cliff(ws, N0, 7, 5, t, 1.1);
                    half ledge = saturate(N0.y * 1.5 - .75) * smoothstep(.42, .62, n1.g + c.h * .3); c.c = lerp(c.c, half3(.12, .165, .04) * (.6 + .8 * c.h), ledge * .75 * smoothstep(430, 300, h)); c.n.y -= (z.g - .5) * .5; s = Over(s, c, cliff); green *= 1 - cliff; through *= 1 - cliff;
                }

                // snow on the high rim
                half near = 1 - away; /* what is smaller than a few pixels would only be salt and pepper */ half snow = smoothstep(lerp(330, 300, away), lerp(395, 430, away), h + (n2.r - .5) * 150 + rag * 24 * near - max(steep - .8, 0) * lerp(90, 45, away)) * (1 - m.mother); snow *= 1 - lerp(.45, .92, i.far.z) * lerp(1, .62, away) * smoothstep(lerp(.62, .45, away), lerp(1.15, 1.75, away), steep + rag * .7 * near); half snowy = 0;
                [branch] if (snow > .004) { S c = Pat(p, 8, 4, half3(.60, .66, .76), .6, .35); s = Over(s, c, snow); snowy = snow; green *= 1 - snow; through = max(through * (1 - snow), .35 * snow); }

                s.c *= lerp(1, lerp(.62, .9, s.h), blades * green * saturate(1.3 - steep)); // it is dark down between the blades
                s.c *= absorb * lerp(1, .8, _BWater.w); s.smooth = saturate(s.smooth + _BWater.w * .18);
                BSurf b = (BSurf)0; b.albedo = saturate(s.c); b.normal = normalize(N0 + s.n * lerp(1, .55, away)); b.smooth = s.smooth; b.ao = lerp(1, s.ao * m.ao, LAB_AO); b.through = through * .6; b.throughCol = snowy > .5 ? half3(.25, .42, .62) : s.c * half3(1.1, 1.25, .5) * 1.4; b.rim = snowy * .3;
                BScreenAO(i.cs);
                half3 c = BLight(b, ws, v); return half4(BFogged(c, ws), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 vert(float3 p : POSITION) : SV_POSITION { float3 w = Net(p); float2 g = float2(LHeight(w.xz + float2(.5, 0)) - w.y, LHeight(w.xz + float2(0, .5)) - w.y) * 2; float4 c = TransformWorldToHClip(ApplyShadowBias(w, normalize(float3(-g.x, 1, -g.y)), _LightDirection)); return ApplyShadowClamping(c); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float3 p : POSITION) : SV_POSITION { return TransformWorldToHClip(Net(p)); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
            struct V { float4 cs : SV_POSITION; float2 p : TEXCOORD0; };
            V vert(float3 p : POSITION) { V o; float3 w = Net(p); o.cs = TransformWorldToHClip(w); o.p = w.xz; return o; }
            half4 frag(V i) : SV_Target { float2 g = SAMPLE_TEXTURE2D(_LSlope, sampler_LSlope, i.p / 4096 + .5).xy; return half4(PackNormalWSToTexture(normalize(half3(-g.x, 1, -g.y))), 0); }
            ENDHLSL
        }
    }
}

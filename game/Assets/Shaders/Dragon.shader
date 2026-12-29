// The dragon. Same light as everything else, plus: scales that stay a believable size while it grows, four skin colours, sun through the wings with veins and the shadow of the finger bones, a hint of beetle colour, edge light, a hot throat and hot claws. OWNER: surface agent.
Shader "Bttb/Dragon"
{
    Properties
    {
        _Back("Back scales", Color) = (.247,.498,.353,1) _Belly("Belly scales", Color) = (.886,.769,.541,1) _Membrane("Wings", Color) = (.851,.404,.227,1) _Horn("Horn and claws", Color) = (.894,.827,.682,1)
        _Metres("Body length in metres", Float) = .4 _Rim("Edge light", Range(0, 3)) = 1.15 _Sheen("Beetle colour", Range(0, 1)) = .35 _Age("0 hatchling, 1 giant", Range(0, 1)) = 0
        _Hot("Hot claws", Range(0, 1)) = 0 _Breath("Fire on its way up: 0 none, 1 at the mouth", Range(0, 1)) = 0 _Wet("Just out of the water", Range(0, 1)) = 0 _Dead("Shed skin: pale, empty, see-through", Range(0, 1)) = 0 _Flash("Flash", Color) = (0,0,0,0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Surface.hlsl"
        #include "FxLight.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _Back, _Belly, _Membrane, _Horn, _Flash; float _Metres, _Rim, _Sheen, _Age, _Hot, _Breath, _Wet, _Dead, _Cull;
        CBUFFER_END
        struct A { float3 pos : POSITION; float4 nor : NORMAL; half4 col : COLOR; half4 mat : TEXCOORD0; half4 tr : TEXCOORD1; float4 rest : TEXCOORD2; /* w: how shut in, since skinning keeps only three numbers of NORMAL */ };
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            struct V { float4 cs : SV_POSITION; centroid float4 ws : TEXCOORD0; centroid float3 os : TEXCOORD1; centroid half3 n : TEXCOORD2; centroid half3 on : TEXCOORD3; centroid half4 col : TEXCOORD4; half4 mat : TEXCOORD5; half4 tr : TEXCOORD6; };
            V vert(A v) { V o; o.ws = float4(TransformObjectToWorld(v.pos), v.rest.w); o.cs = TransformWorldToHClip(o.ws.xyz); o.os = v.rest.xyz; o.n = TransformObjectToWorldNormal(v.nor.xyz); o.on = v.nor.xyz; o.col = half4(BLinear(v.col.rgb), v.col.a); o.mat = v.mat; o.tr = v.tr; return o; }
            float Seg(float2 p, float2 a, float2 b) { float2 d = b - a, q = p - a; return length(q - d * saturate(dot(q, d) / dot(d, d))); }
            /// The skin's own pattern: about fifty scales from nose to tail on a hatchling, a hundred and sixty on a giant. Laid at two sizes, one twice the other, so growing swaps scales instead of stretching them.
            void Hide(float3 p, half3 rn, float L, float3 dx, float3 dy, out half4 a, out half4 b, out half3 bn)
            { float k = 1.32 + .167 * log2(max(_Metres, .05) / .4), f = floor(k), w = smoothstep(.55, .95, k - f), m = exp2(f); BTri(p * m, rn, L, 0, 0, dx * m, dy * m, a, b, bn); [branch] if (w > .001) { half4 c, d; half3 e; m *= 2; BTri(p * m, rn, L, 0, 0, dx * m, dy * m, c, d, e); a = lerp(a, c, w); b = lerp(b, d, w); bn = lerp(bn, e, w); } }
            half4 frag(V i, bool face : SV_IsFrontFace) : SV_Target
            {
                BScreenAO(i.cs); float3 ws = i.ws.xyz, v = normalize(_WorldSpaceCameraPos - ws), dx = ddx(i.os), dy = ddy(i.os), wx = ddx(ws), wy = ddy(ws); half3 n = BUnit(i.n); if (_Cull < .5 && !face) n = -n; float3 r = i.os; float ax = abs(r.x);
                // the rest-pose normal, for projecting the pattern: from how the rest position changes over the screen
                float3 rc = cross(dy, dx); float rl = dot(rc, rc); half3 rn = rl > 1e-24 ? rc * rsqrt(max(rl, 1e-24)) : BUnit(i.on);
                float L = BLayerOf(i.mat.x); half smooth = i.mat.z, thr = i.tr.x, ao = 1 - saturate(i.ws.w); half3 alb = max(i.col.rgb, 0); BSurf s = (BSurf)0; float part = floor(i.tr.w * 255 + .5); bool belly = part == 2, scaly = part == 1 || belly, wing = part == 3, horn = part == 4;
                // The mesh is painted as if it wore its first skin (DragonRig.Body.cs, Undo); here those colours become the skin it wears now. was = the first skin, linear.
                half3 now = belly ? _Belly.rgb : scaly ? _Back.rgb : wing ? _Membrane.rgb : horn ? _Horn.rgb : alb, was = belly ? half3(.7605, .5521, .2542) : scaly ? half3(.0497, .2122, .1022) : wing ? half3(.6939, .1356, .0423) : half3(.7758, .6514, .4233); if (scaly || wing || horn) alb = min(alb * (now / was), 1);
                half4 big = SAMPLE_TEXTURE2D(_BNoise, sampler_BNoise, float2(r.x + r.z * .8, r.y + r.z * .5) * 1.7), mid = SAMPLE_TEXTURE2D(_BNoise, sampler_BNoise, float2(r.x - r.z * .6, r.y * .9 + r.z * .7) * 7.3); alb *= lerp(1, (.74 + .52 * big.r) * (.86 + .28 * mid.g), LAB_NOISE); half rough = 0, tip = .5; half3 fire = 0;
                [branch] if (L < 24)
                {
                    half4 a, b; half3 bn; Hide(r, rn, L, dx, dy, a, b, bn); half3 g = BLinear(a.rgb) * 4.67; tip = a.a; alb *= lerp(half3(1, 1, 1), min(g, 2.6), (wing ? .35 : .9) * LAB_NOISE); n = BLean(n, bn * ((wing ? .35 : 1.05) * LAB_NORMAL), dx, dy, wx, wy); rough = (.62 - b.w) * .6; ao *= lerp(1, b.z, .85);
                    // darker saddle along the spine with broken bars down the flanks, warm where back meets belly
                    if (scaly && !belly) { half bars = smoothstep(.42, .68, big.r * .6 + .4 * (.5 + .5 * sin(r.z * 62 + big.g * 5))); half top = smoothstep(-.03, .09, r.y + .02 * mid.r); alb *= lerp(1.12, .62, top * (.35 + .65 * bars)); alb = lerp(alb, lerp(alb, _Belly.rgb * .6, .35), saturate(1 - top * 2.2) * .5); alb *= lerp(.55, 1.22, smoothstep(.25, .85, tip)); }
                    if (belly) alb *= lerp(.72, 1.1, smoothstep(.2, .7, tip));
                }
                else if (horn) { half ring = SAMPLE_TEXTURE2D_GRAD(_BNoise, sampler_BNoise, float2(r.x * .7 + r.y, r.z * 9), float2(dx.x * .7 + dx.y, dx.z * 9), float2(dy.x * .7 + dy.y, dy.z * 9)).g; alb *= .62 + .62 * ring; alb = lerp(alb, alb * half3(.35, .28, .24), smoothstep(.35, .0, ao) + .25 * mid.r); rough = (ring - .5) * .4; }
                smooth = saturate(smooth + rough * LAB_ROUGH + _Wet * .3); alb *= 1 - .3 * _Wet; float nv = saturate(dot(n, v)); s.metal = i.mat.w; s.rim = _Rim; s.through = thr * (belly ? .7 : .45); half3 deep = alb * alb / max(BLum(alb), .03); s.throughCol = lerp(alb, deep, .7) * 1.2; bThin = .012 * _BDragon.w;
                if (wing)
                {   // Held against the sun a wing is a lantern: thin skin glows, bones and veins stay dark.
                    float2 q = float2(ax, r.z), sh = float2(.055, .10), el = float2(.20, .06), wr = float2(.36, .13), f1 = float2(.72, .06), f2 = float2(.64, -.14), f3 = float2(.47, -.24), rt = float2(.05, -.14); float arm = min(Seg(q, sh, el), Seg(q, el, wr)), bone = min(min(Seg(q, wr, f1), Seg(q, wr, f2)), Seg(q, wr, f3)), d = min(arm * .62, bone);
                    half shade = smoothstep(.003, .024, d); float2 far = q - wr + 1e-5; float an = atan2(far.x, -far.y) /* jumps ahead of the wrist, where there is no wing */, rr = length(far);
                    half n1 = SAMPLE_TEXTURE2D(_BNoise, sampler_BNoise, float2(an * .62, rr * .55) + big.g * .05).r, n2 = SAMPLE_TEXTURE2D(_BNoise, sampler_BNoise, float2(an * 1.7 + n1 * .2, rr * 1.9)).r, w1 = max(fwidth(n1), .001), w2 = max(fwidth(n2), .001);
                    half vein = max((1 - smoothstep(.010, .022 + w1, abs(n1 - .52))) * .9, (1 - smoothstep(.012, .030 + w2, abs(n2 - .5))) * .55 * smoothstep(.12, .02, w2)); vein *= smoothstep(.34, .06, d) * .8 + .2; half folds = .5 + .5 * sin(an * 46 + n1 * 5); folds = lerp(.5, folds, smoothstep(.02, .10, rr) * saturate(1 - fwidth(an) * 30));
                    alb *= (.84 + .26 * folds * LAB_NOISE) * lerp(.72, 1, shade) * (1 - vein * .25); half edge = smoothstep(.0, .05, d); half3 glowC = now * now / max(BLum(now), .05); s.through = lerp(.18, 1, shade) * (1 - vein * .62) * (.84 + .22 * folds); s.throughCol = lerp(half3(.75, .10, .03), lerp(now, glowC, .55), .35 + .65 * edge) * lerp(1.15, 1.75, edge) * (.8 + .4 * big.r); bThin = .035 * _BDragon.w; s.rim = _Rim * .55; smooth *= lerp(.8, 1.1, folds); ao = lerp(ao, 1, .5);
                }
                // scale edges shift colour as they turn, like a beetle's back
                if (scaly && !belly) { half3 hue = .5 + .5 * cos(6.2832 * (nv * 1.15 + tip * .30 + big.r * .4 + float3(.02, .35, .68))); alb = lerp(alb, alb * (.55 + 1.35 * hue), _Sheen * (1 - nv * .5)); s.metal = max(s.metal, _Sheen * .30 * smoothstep(.45, .9, tip)); }
                // fire on its way from the chest to the mouth, seen between the scales; claws like a poker out of the coals
                [branch] if (_Breath > .003 && !wing) { float at = lerp(.04, .36, _Breath), z = r.z - at, up = smoothstep(.10, .0, ax) * exp(-z * z * 160); half gap = scaly ? 1.25 - smoothstep(.25, .7, tip) : .35; fire += half3(1, .30, .05) * (up * gap * (belly ? 9 : 4.5) * (.85 + .15 * sin(_BScale.z * 31 + r.z * 40))); }
                [branch] if (_Hot > .003 && horn) { half paw = smoothstep(-.075, -.135, r.y), flick = .8 + .4 * SAMPLE_TEXTURE2D_LOD(_BNoise, sampler_BNoise, float2(r.x * 9 + r.z * 7, _BScale.z * .12), 0).r; half heat = paw * _Hot * flick; fire += half3(1, .26 + .30 * heat, .04 + .12 * heat * heat) * (heat * heat * 7); alb *= 1 - .7 * paw * _Hot; }
                [branch] if (_Dead > .003) { half3 pale = lerp(half3(.62, .55, .42), now, .30) * (.6 + .6 * BLum(alb) / max(BLum(now), .05)); alb = lerp(alb, pale, _Dead); s.through = lerp(s.through, .8, _Dead); s.throughCol = lerp(s.throughCol, half3(1, .72, .38), _Dead); smooth = lerp(smooth, .38, _Dead); s.metal *= 1 - _Dead; s.rim *= 1 - .5 * _Dead; }
                s.albedo = saturate(alb); s.normal = n; s.smooth = BCalm(smooth, n); s.ao = ao; s.glow = i.col.a; half3 c = BLight(s, ws, v) + s.albedo * BFireLight(ws, n) + fire; if (L > 23 && smooth > .9) { float3 rd = reflect(-v, n); c += pow(saturate(dot(rd, _BSunDir.xyz)), 220) * _BSunCol.rgb * .8 + BSky(rd) * .05; }
                c = lerp(BFogged(min(c, 90), ws), _Flash.rgb, _Flash.a); return half4(max(c, 0), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 vert(A v) : SV_POSITION { return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(v.pos), TransformObjectToWorldNormal(v.nor.xyz), _LightDirection))); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(A v) : SV_POSITION { return TransformObjectToHClip(v.pos); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 cs : SV_POSITION; half3 n : TEXCOORD0; };
            V vert(A v) { V o; o.cs = TransformObjectToHClip(v.pos); o.n = TransformObjectToWorldNormal(v.nor.xyz); return o; }
            half4 frag(V i, bool face : SV_IsFrontFace) : SV_Target { half3 n = normalize(i.n); return half4(face ? n : -n, 0); }
            ENDHLSL
        }
    }
}

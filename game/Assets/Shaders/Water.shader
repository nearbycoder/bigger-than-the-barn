// One level sheet of water for river, lake and moat: a true mirror, green-gold where it is shallow, deep blue-green where it is not, rings from everything that touches it. OWNER: land agent.
Shader "Bttb/Water"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-60" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite On Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Land.hlsl"
            float4 _LMirror; // x how much to believe the mirror
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };
            V vert(float3 p : POSITION) { V o; o.ws = float3(p.x + _LEye.x, 0, p.z + _LEye.z); o.cs = TransformWorldToHClip(o.ws); return o; }
            half4 frag(V i) : SV_Target
            {
                float2 p = i.ws.xz, u = p / 4096 + .5; float h = SAMPLE_TEXTURE2D_LOD(_LSlope, sampler_LSlope, u, 0).z; clip(.6 - h); clip(2046 - max(abs(p.x), abs(p.y))); float2 dx = ddx(p), dy = ddy(p); float pix = max(length(dx), length(dy)); lpix = pix;
                float3 e = _WorldSpaceCameraPos - i.ws; float dist = max(length(e), 1e-3); half3 v = e / dist; bool below = _WorldSpaceCameraPos.y < 0; if (below) v.y = -v.y; float depth = max(-h, 0);
                float2 flow = LFlow(p); float wind = .55 + .75 * saturate(_BWind.z), calm = lerp(.30, 1, smoothstep(.05, 1.6, depth)); half patch = LN(p + _BScale.z * .6 * _BWind.xy, .0061).r; float rough = wind * calm * lerp(.45, 1.25, smoothstep(.36, .64, patch)); float3 w = LWaves(p, flow, pix, dx, dy); float3 ring = _LRipN.x > 0 ? LRings(p) : 0;
                float2 g = w.xy * rough * .30 + ring.xy; half3 n = normalize(half3(-g.x, 1, -g.y)); half nv = saturate(dot(n, v)); float graze = saturate(v.y); half fr = .02 + .98 * pow(1 - nv, 5); fr = lerp(fr, .02 + .74 * pow(1 - graze, 3.2), saturate(pix * .6));
                half shadow = BShadow(i.ws) * LClouds(i.ws); half3 sun = _BSunCol.rgb * shadow, amb = BAmbient(half3(0, 1, 0));

                // what comes up out of the water: thin and gold at the edge, thick and green-blue in the middle
                float path = depth * (.7 + .5 / max(graze, .22)); half body = 1 - exp(-path * .62); half3 thin = half3(.150, .185, .045), thick = half3(.010, .070, .068); half3 deep = lerp(thin, thick, saturate(1 - exp(-depth * .55))) * (sun * (.22 + .5 * saturate(_BSunDir.y)) + amb * .55);
                deep += half3(.05, .16, .07) * sun * saturate(w.z * .35 + .1) * pow(saturate(dot(-v.xz, _BSunDir.xz)), 2) * .5 * saturate(depth) * LAB_SSS;

                // the mirror
                half3 r = reflect(-v, n); r.y = abs(r.y) + .004; r = normalize(r); half3 sky = BSky(r); half cl = BCloudMap(p + r.xz * ((BCLOUD_LOW) / max(r.y, .09)), 2.2); float ed = BCloudEdge(); sky = lerp(sky, _BCloudLit.rgb, smoothstep(ed, ed + .22, cl) * .7 * smoothstep(.03, .25, r.y));
                float mir = _LMirror.x * LAB_MIRROR * (below ? 0 : 1); [branch] if (mir > .001)
                {
                    float2 s = GetNormalizedScreenSpaceUV(i.cs); s.x = 1 - s.x; float2 o = mul((float3x3)UNITY_MATRIX_V, float3(n.x, 0, n.z)).xy; o.y += (n.x * v.x + n.z * v.z) * .35; s += float2(-o.x * .16, o.y * .30) * (.35 + .65 * saturate(6 * _LEye.y / dist)); half3 m = SAMPLE_TEXTURE2D_LOD(_BMirrorTex, sampler_BMirrorTex, saturate(s), saturate(log2(1 + rough * 2.2)) * 1.6).rgb; sky = lerp(sky, m, mir);
                }
                half3 hv = normalize(v + _BSunDir.xyz); half nh = saturate(dot(n, hv)); half far = saturate(pix * 1.4); half3 glit = sun * (pow(nh, lerp(900, 110, far)) * lerp(9, 1.6, far) + pow(nh, 60) * .10);
                half2 fine = LN(p + _BScale.z * .23, .53).rg - .5; half3 nf = normalize(half3(n.x + fine.x * .34, 1, n.z + fine.y * .34)); half sp = pow(saturate(dot(nf, hv)), 520); glit += sun * sp * step(.45, LN(p - _BScale.z * .4, .91).a) * 22 * saturate(1.2 - pix * 3); glit = min(glit, 14);

                // foam: a lace that breathes along the shore, and whatever the rings have churned up
                half lace = LN(p + flow * _BScale.z * .4, .33).g * .55 + LN(p - flow * _BScale.z * .2, .087).r * .3 + w.z * .10; float edge = depth + (patch - .5) * .12; half band = smoothstep(.34, .02, edge) * .75 + smoothstep(.10, 0, abs(edge - .16 - .10 * sin(_BScale.z * .55 + patch * 19))) * .55; half foam = saturate(smoothstep(.50, .72, lace + band * .40) * band + smoothstep(.35, .8, ring.z + lace * .5 - .2) * saturate(ring.z * 1.4)); foam *= lerp(1, .5, saturate(pix * .8));
                half3 white = half3(.80, .82, .80) * (sun * (.35 + .6 * saturate(_BSunDir.y)) + amb * .9);

                fr = saturate(fr); half3 c = deep * body * (1 - fr) + sky * fr; half a = 1 - (1 - body) * (1 - fr); c = lerp(c, white, foam * .8) + glit * (1 - foam) * lerp(1, .6, below); a = lerp(a, 1, foam * .8); half soft = smoothstep(.0, .05 + pix * .4, depth + .012); c *= soft; a *= soft;
                half3 air; half k = BHaze(i.ws, air); c = lerp(air * a, c, k); return half4(c, saturate(a));
            }
            ENDHLSL
        }
    }
}

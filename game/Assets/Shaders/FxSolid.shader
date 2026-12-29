// Broken boards, stones and coins: tumbling pieces with real corners, patterns from the same sheets as the buildings they came from, lit like everything else. Built by Render/Fx.Solid.cs. OWNER: fx agent.
Shader "Bttb/FxSolid"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Surface.hlsl"
        struct A { float3 p : POSITION; half4 n : NORMAL; half4 c : COLOR; float4 a : TEXCOORD0; }; // c.a smooth. a: u, v (metres of pattern), layer (-1 none), metal
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "FxLight.hlsl"
            struct V { float4 cs : SV_POSITION; half4 c : COLOR; float4 a : TEXCOORD0; float3 ws : TEXCOORD1; half3 n : TEXCOORD2; };
            V vert(A v) { V o; o.ws = v.p; o.cs = TransformWorldToHClip(v.p); o.n = v.n.xyz; o.c = v.c; o.a = v.a; return o; }
            half4 frag(V i) : SV_Target
            {
                BSurf s = (BSurf)0; half3 v = normalize(_WorldSpaceCameraPos - i.ws); s.normal = normalize(i.n); s.albedo = i.c.rgb; s.ao = .9; s.smooth = i.c.a; s.metal = i.a.w; s.rim = .4; s.throughCol = i.c.rgb;
                float2 u = i.a.xy; float la = max(i.a.z, 0); half4 t = SAMPLE_TEXTURE2D_ARRAY(_BSurface, sampler_BSurface, u, la), b = SAMPLE_TEXTURE2D_ARRAY(_BBump, sampler_BBump, u, la);
                if (i.a.z >= -.5) { s.albedo *= lerp(1, t.rgb * 2, LAB_NOISE); s.ao *= lerp(1, b.b, LAB_AO); s.smooth *= lerp(1, saturate(1.35 - b.a), LAB_ROUGH); half2 d = (b.xy * 2 - 1) * LAB_NORMAL; half3 up = abs(s.normal.y) > .9 ? half3(1, 0, 0) : half3(0, 1, 0); half3 tx = normalize(cross(up, s.normal)), ty = cross(s.normal, tx); s.normal = normalize(s.normal + tx * d.x + ty * d.y); }
                half3 c = BLight(s, i.ws, v) + s.albedo * BFireLight(i.ws, s.normal); return half4(BFogged(c, i.ws), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 vert(A v) : SV_POSITION { float4 c = TransformWorldToHClip(ApplyShadowBias(v.p, v.n.xyz, _LightDirection)); return ApplyShadowClamping(c); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(A v) : SV_POSITION { return TransformWorldToHClip(v.p); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 cs : SV_POSITION; half3 n : TEXCOORD0; };
            V vert(A v) { V o; o.cs = TransformWorldToHClip(v.p); o.n = v.n.xyz; return o; }
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}

// Everything solid that is an ordinary object: things being carried, the den, folk, landmarks. Colour, pattern, gloss and metal come from the mesh, so one material does it all. OWNER: surface agent.
Shader "Bttb/World"
{
    Properties { _Weather("How much weather it has seen", Range(0, 1)) = .35 _Seed("Own shade", Range(0, 1)) = .5 _Warm("Highlight", Range(0, 1)) = 0 _Glint("Sweep of light", Range(0, 1)) = 0 _Rim("Edge light", Range(0, 2)) = 0 _Flash("Flash", Color) = (0,0,0,0) _Cook("Roasted", Range(0, 1)) = 0 _Cloth("Cloth: flies, hangs, top", Vector) = (0,0,0,0) [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Surface.hlsl"
        #include "FxLight.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _Flash, _Cloth; float _Weather, _Seed, _Warm, _Glint, _Rim, _Cook, _Cull;
        CBUFFER_END
        float3 Place(BAttr v) { return BSway(TransformObjectToWorld(v.pos), v.pos, v.mat, v.tr, v.pos.y, _Cloth); }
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
            struct V { float4 cs : SV_POSITION; centroid float4 ws : TEXCOORD0; centroid float3 os : TEXCOORD1; centroid half3 n : TEXCOORD2; centroid half3 on : TEXCOORD3; centroid half4 col : TEXCOORD4; half4 mat : TEXCOORD5; half4 tr : TEXCOORD6; /* the same at all three corners. Not nointerpolation: flat varyings are slow in WebGL */ };
            V vert(BAttr v) { V o; o.ws = float4(Place(v), v.nor.w); o.cs = TransformWorldToHClip(o.ws.xyz); o.os = v.pos; o.on = v.nor.xyz; o.n = TransformObjectToWorldNormal(v.nor.xyz); o.col = half4(BLinear(v.col.rgb), v.col.a); o.mat = v.mat; o.tr = v.tr; return o; }
            half4 frag(V i, bool face : SV_IsFrontFace) : SV_Target
            {
                BScreenAO(i.cs); BPoint p; p.ws = i.ws.xyz; p.os = i.os; p.v = normalize(_WorldSpaceCameraPos - p.ws); p.n = BUnit(i.n); p.on = i.on; if (_Cull < .5 && !face) p.n = -p.n; p.col = max(i.col, 0); p.mat = i.mat; p.tr = i.tr; p.shut = i.ws.w; p.seed = _Seed; p.weather = _Weather; p.glint = _Glint; p.warm = _Warm; p.top = max(_Cloth.z, 1);
                if (_Cook > 0) { half b = SAMPLE_TEXTURE2D(_BNoise, sampler_BNoise, i.os.xy * 2.3 + i.os.z).r; p.col.rgb = lerp(p.col.rgb, p.col.rgb * half3(.62, .36, .18) * (1.3 - b * .9), _Cook * .85); p.mat.z = lerp(p.mat.z, .62, _Cook * .6); }
                BSurf s = BObject(p, ddx(i.os), ddy(i.os), ddx(p.ws), ddy(p.ws)); s.rim = max(s.rim, _Rim); half3 c = BNotice(p, s, BLight(s, p.ws, p.v) + s.albedo * BFireLight(p.ws, s.normal)); c = lerp(BFogged(min(c, 90), p.ws), _Flash.rgb, _Flash.a); return half4(max(c, 0), 1);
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
            float4 vert(BAttr v) : SV_POSITION { return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(Place(v), TransformObjectToWorldNormal(v.nor.xyz), _LightDirection))); }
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
            float4 vert(BAttr v) : SV_POSITION { return TransformWorldToHClip(Place(v)); }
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
            V vert(BAttr v) { V o; o.cs = TransformWorldToHClip(Place(v)); o.n = TransformObjectToWorldNormal(v.nor.xyz); return o; }
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}

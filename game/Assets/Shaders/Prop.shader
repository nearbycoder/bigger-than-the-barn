// The valley's things by the thousand: the same surface as Bttb/World, drawn instanced by World/Props.cs. OWNER: surface agent.
// Per thing: the matrix (turn, lean, hop, pop and fade-out by size are already in it) and _PI: own shade 0..1, warmth of the mark, sweep of light, fade between levels (1 none, >0 going, <0 coming).
Shader "Bttb/Prop"
{
    Properties { _Weather("How much weather it has seen", Range(0, 1)) = 1 _PKind("Set per kind: cloth flies, hangs, top; weather", Vector) = (0,0,1,1) [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Surface.hlsl"
        #include "FxLight.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float _Weather, _Cull; float4 _PKind;
        CBUFFER_END
        UNITY_INSTANCING_BUFFER_START(PropBits)
        UNITY_DEFINE_INSTANCED_PROP(float4, _PI)
        UNITY_INSTANCING_BUFFER_END(PropBits)
        #define BITS UNITY_ACCESS_INSTANCED_PROP(PropBits, _PI)
        float3 Place(BAttr v) { float3 ws = TransformObjectToWorld(v.pos); return BSway(ws, v.pos, v.mat, v.tr, ws.y - UNITY_MATRIX_M._m13, _PKind); }
        /// Two levels of detail stand in the same place for a moment; each keeps the pixels the other leaves out.
        void Fade(float4 cs, half f)
        {
            #if defined(_FADE)
            float d = BDither(cs.xy); clip(f > 0 ? f - d : d + f);
            #endif
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            #pragma multi_compile_local_fragment _ _FADE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            struct V { float4 cs : SV_POSITION; centroid float4 ws : TEXCOORD0; centroid float3 os : TEXCOORD1; centroid half3 n : TEXCOORD2; centroid half3 on : TEXCOORD3; centroid half4 col : TEXCOORD4; half4 mat : TEXCOORD5; half4 tr : TEXCOORD6; float4 bits : TEXCOORD7; /* the same at all three corners. Not nointerpolation: flat varyings are slow in WebGL */ };
            V vert(BAttr v) { V o; UNITY_SETUP_INSTANCE_ID(v); o.ws = float4(Place(v), v.nor.w); o.cs = TransformWorldToHClip(o.ws.xyz); o.os = v.pos; o.on = v.nor.xyz; o.n = TransformObjectToWorldNormal(v.nor.xyz); o.col = half4(BLinear(v.col.rgb), v.col.a); o.mat = v.mat; o.tr = v.tr; o.bits = BITS; o.bits.x = floor(o.bits.x * 1023 + .5); return o; }
            half4 frag(V i, bool face : SV_IsFrontFace) : SV_Target
            {
                if (_Cull < .5 && !face) { i.n = -i.n; i.on = -i.on; } Fade(i.cs, i.bits.w); BScreenAO(i.cs); BPoint p; p.ws = i.ws.xyz; p.os = i.os; p.v = normalize(_WorldSpaceCameraPos - p.ws); p.n = BUnit(i.n); p.on = i.on; p.col = max(i.col, 0); p.mat = i.mat; p.tr = i.tr; p.shut = i.ws.w; p.seed = floor(i.bits.x + .5) / 1023; /* whole numbers, or the hashes made of it would sparkle */ p.warm = i.bits.y; p.glint = i.bits.z; p.top = _PKind.z; p.weather = _Weather * _PKind.w;
                BSurf s = BObject(p, ddx(i.os), ddy(i.os), ddx(p.ws), ddy(p.ws)); half3 c = BNotice(p, s, BLight(s, p.ws, p.v) + s.albedo * BFireLight(p.ws, s.normal)); return half4(max(BFogged(min(c, 90), p.ws), 0), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 vert(BAttr v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(Place(v), TransformObjectToWorldNormal(v.nor.xyz), _LightDirection))); }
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
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            #pragma multi_compile_local_fragment _ _FADE
            struct V { float4 cs : SV_POSITION; half f : TEXCOORD0; };
            V vert(BAttr v) { V o; UNITY_SETUP_INSTANCE_ID(v); o.cs = TransformWorldToHClip(Place(v)); o.f = BITS.w; return o; }
            half4 frag(V i) : SV_Target { Fade(i.cs, i.f); return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            #pragma multi_compile_local_fragment _ _FADE
            struct V { float4 cs : SV_POSITION; half3 n : TEXCOORD0; half f : TEXCOORD1; };
            V vert(BAttr v) { V o; UNITY_SETUP_INSTANCE_ID(v); o.cs = TransformWorldToHClip(Place(v)); o.n = TransformObjectToWorldNormal(v.nor.xyz); o.f = BITS.w; return o; }
            half4 frag(V i, bool face : SV_IsFrontFace) : SV_Target { Fade(i.cs, i.f); return half4(normalize(_Cull < .5 && !face ? -i.n : i.n), 0); }
            ENDHLSL
        }
    }
}

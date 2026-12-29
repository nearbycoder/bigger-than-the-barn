// Soft lights in the air of the den: halos, twinkles, motes and beams, all quads in one mesh. uv.xy -1..1, uv.z shape (0 soft disc, 1 star, 2 ring, 3 mote). OWNER: den agent.
Shader "Bttb/DenGlow"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ColorMask RGB
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex V
            #pragma fragment F
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float3 p : POSITION; half4 c : COLOR; float3 u : TEXCOORD0; };
            struct O { float4 h : SV_POSITION; half4 c : COLOR; float3 u : TEXCOORD0; };
            O V(A i) { O o; o.h = TransformWorldToHClip(i.p); o.c = i.c; o.u = i.u; return o; }
            half4 F(O i) : SV_Target
            {
                float2 u = i.u.xy; float r = length(u); half a;
                if (i.u.z < .5) { a = saturate(1 - r); a = a * a * a + .06h * saturate(1 - r); }
                else if (i.u.z < 1.5) { float2 q = abs(u); a = saturate(1 - r) * (.0125 / (q.x * q.y * 6 + .0125)) + saturate(1 - r * 5) * 1.5; }
                else if (i.u.z < 2.5) { a = saturate(1 - abs(r - .78) * 5); a *= a; }
                else { a = saturate(1 - r); a *= a; }
                return half4(i.c.rgb * a * i.c.a * 6, 0);
            }
            ENDHLSL
        }
    }
}

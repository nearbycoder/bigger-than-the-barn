// Lamp light in the den: a second look at a Models-format mesh. Adds up to four lamps and a warm edge, and can darken what was drawn before (rgb is added, alpha multiplies what is there). OWNER: den agent.
Shader "Bttb/DenLight"
{
    Properties { _K("x lamps, y warm edge, z keep of what is under, w pulse", Vector) = (1,0,1,0) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-60" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One SrcAlpha
            ColorMask RGB
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex V
            #pragma fragment F
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _DenL[4]; // xyz place, w range
            float4 _DenC[4]; // linear colour
            float4 _K;
            struct A { float3 p : POSITION; float4 n : NORMAL; half4 c : COLOR; half4 m : TEXCOORD0; half4 t : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct O { float4 h : SV_POSITION; float3 ws : TEXCOORD0; float4 n : TEXCOORD1; half4 c : TEXCOORD2; half4 m : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            O V(A i)
            {
                O o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws = TransformObjectToWorld(i.p); o.h = TransformWorldToHClip(o.ws); o.n = float4(TransformObjectToWorldNormal(i.n.xyz), i.n.w);
                o.c = half4(i.c.rgb * i.c.rgb * (i.c.rgb * .305h + .695h), i.c.a); o.m = half4(i.m.zw, i.t.x, 0); return o;
            }
            half4 F(O i) : SV_Target
            {
                float3 n = normalize(i.n.xyz), v = normalize(_WorldSpaceCameraPos - i.ws); half open = 1 - .75h * saturate(i.n.w); half metal = i.m.y, smooth = i.m.x; half3 add = 0; float sh = exp2(2 + smooth * 6);
                for (int k = 0; k < 4; k++)
                {
                    float3 l = _DenL[k].xyz - i.ws; float d2 = dot(l, l), r2 = max(_DenL[k].w * _DenL[k].w, 1e-6), q = d2 / r2; float f = saturate(1 - q); f = f * f / (1 + q * 9); l *= rsqrt(max(d2, 1e-8));
                    float nl = dot(n, l); half dif = saturate(nl * .72 + .28) * (1 - .55h * metal) + i.m.z * .35h * saturate(-nl); half sp = pow(saturate(dot(n, normalize(l + v))), sh) * (smooth * smooth) * (1 + metal * 5) * saturate(nl * 4);
                    add += _DenC[k].rgb * f * (i.c.rgb * dif + lerp(half3(.05, .05, .05), i.c.rgb, metal) * sp);
                }
                half fr = 1 - saturate(dot(n, v)); add = add * _K.x * open + (fr * fr * 1.5h + .10h) * _K.y * (1 + .35h * _K.w) * half3(1, .58, .2) * (.35h + i.c.rgb);
                return half4(min(add, 12), _K.z);
            }
            ENDHLSL
        }
    }
}

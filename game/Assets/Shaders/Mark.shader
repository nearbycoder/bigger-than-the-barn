// The warm line round the thing the claws are about to take. Drawn twice by World/Props.cs: a wide soft glow, then a thin clear line (dashed while it is still too heavy). OWNER: surface agent.
Shader "Bttb/Mark"
{
    Properties { _MarkCol("Colour", Color) = (2.6,1.6,.4,1) _MarkP("Pixels, strength, dashed, top", Vector) = (3,1,0,1) _MarkMid("Middle, radius", Vector) = (0,0,0,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "IgnoreProjector"="True" }
        Pass
        {
            Name "Mark" Tags { "LightMode"="UniversalForward" } Cull Front ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Surface.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _MarkCol, _MarkP, _MarkMid;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };
            V vert(BAttr v)
            {
                V o; float3 ws = TransformObjectToWorld(v.pos); ws = BSway(ws, v.pos, v.mat, v.tr, ws.y - UNITY_MATRIX_M._m13, float4(0, 0, _MarkP.w, 0)); float3 n = TransformObjectToWorldNormal(v.nor.xyz), away = SafeNormalize(ws - _MarkMid.xyz);
                // Hard edges have one normal per side; leaning them away from the middle closes the gaps at the corners.
                n = SafeNormalize(n + away * .9); float4 cs = TransformWorldToHClip(ws); float2 d = mul((float3x3)UNITY_MATRIX_VP, n).xy; float l = length(d); d = l > 1e-5 ? d / l : 0; float px = _MarkP.x * max(_ScreenParams.y / 1080, .6); cs.xy += d * px * 2 / _ScreenParams.xy * cs.w; o.cs = cs; o.ws = ws; return o;
            }
            half4 frag(V i) : SV_Target
            {
                half a = _MarkP.y; if (_MarkP.z > .5) { float3 q = (i.ws - _MarkMid.xyz) / max(_MarkMid.w, .01); float s = atan2(q.x, q.z) * 4.5 + q.y * 9 + _BScale.z * 1.5; a *= smoothstep(-.1, .1, sin(s)); } return half4(_MarkCol.rgb, a);
            }
            ENDHLSL
        }
    }
}

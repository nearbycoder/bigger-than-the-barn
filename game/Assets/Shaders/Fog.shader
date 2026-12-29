// Air you can see: walks from the eye through the haze at half size, asks the shadow map and the clouds at every step whether the sun gets there, and lays the answer over the picture. OWNER: atmosphere agent.
Shader "Hidden/Bttb/Fog"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" } ZWrite Off ZTest Always Cull Off
        HLSLINCLUDE
        #pragma target 3.5
        #include "Common.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        float3 WorldAt(float2 uv)
        {
            float raw = SampleSceneDepth(uv);
            #if !UNITY_REVERSED_Z
            raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
            #endif
            return ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
        }
        ENDHLSL
        Pass
        {   // x sunlight in the air, y drifting mist, z how much of the picture is left behind it, w distance of this pixel
            Name "Walk"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            float4 frag(Varyings i) : SV_Target
            {
                float3 eye = _WorldSpaceCameraPos, v = WorldAt(i.texcoord) - eye; float len = max(length(v), 1e-3); v /= len; float S = _BScale.x, reach = min(len, clamp(S * 70 + 90, 100, 4200)); int n = (int)_BQual.z;
                float jit = SAMPLE_TEXTURE2D_LOD(_BNoise, sampler_BNoise, (floor(i.positionCS.xy) + .5) / _BQual.w, 0).a, sun = 0, mist = 0, T = 1, was = 0;
                [loop] for (int k = 0; k < 40; k++)
                {   // short steps near the eye, long ones far away
                    if (k >= n) break; float q = (k + 1.0) / n, end = reach * q * q, wide = end - was, at = was + wide * jit; was = end; float3 p = eye + v * at; float y = max(p.y - _BFog.z, 0);
                    float lit = 1; if (MainLightShadowsAvailable()) { float4 sc = TransformWorldToShadowCoord(p, false); lit = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, sc.xyz); lit = (sc.z <= 0 || sc.z >= 1) ? 1 : lit; } lit = lerp(1, lit, LAB_SHADOW) * BClouds(p);
                    float2 drift = _BWind.xy * _BScale.z * (.35 + _BWind.z * .5); float a = SAMPLE_TEXTURE2D_LOD(_BNoise, sampler_BNoise, (p.xz + drift) * _BMist.z + p.y * _BMist.z * .7, 0).r, b = SAMPLE_TEXTURE2D_LOD(_BNoise, sampler_BNoise, (p.zx - drift * 1.7) * _BMist.z * 3.1 - p.y * _BMist.z * 1.9, 0).r; float patch = smoothstep(.34, .80, a * .66 + b * .34);
                    float thin = _BFog.x * exp(-y * _BFog.y), low = _BMist.x * exp(-y * _BMist.y) * patch * 2.2, near_ = saturate(at / (S * 1.6 + .2)); sun += (thin * (.4 + 1.0 * patch) + low) * lit * wide * T * near_; float ex = low * wide * .8 * near_; mist += (1 - exp(-ex)) * T; T *= exp(-ex);
                }
                return float4(sun, mist, T, min(len, 60000));
            }
            ENDHLSL
        }
        Pass
        {   // rubs out the grain without rubbing over edges
            Name "Soften"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            float4 frag(Varyings i) : SV_Target
            {
                float2 px = _BlitTexture_TexelSize.xy; float4 m = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_PointClamp, i.texcoord, 0); float3 s = m.xyz; float w = 1, tol = rcp(.05 * m.w + .1 * _BScale.x);
                for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) { if (x == 0 && y == 0) continue; float4 q = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_PointClamp, i.texcoord + px * float2(x, y), 0); float k = exp(-abs(q.w - m.w) * tol - (x * x + y * y) * .12); s += q.xyz * k; w += k; } return float4(s / w, m.w);
            }
            ENDHLSL
        }
        Pass
        {   // full size again, each pixel asking the neighbours that are as far away as it is
            Name "Lay"
            Blend One SrcAlpha, Zero One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target
            {
                float3 v = WorldAt(i.texcoord) - _WorldSpaceCameraPos; float len = max(length(v), 1e-3), w = 1e-4, tol = rcp(.05 * len + .1 * _BScale.x); v /= len; float2 px = _BlitTexture_TexelSize.xy, f = i.texcoord * _BlitTexture_TexelSize.zw - .5, b = floor(f); f -= b; float3 s = float3(0, 0, 1e-4);
                for (int y = 0; y < 2; y++) for (int x = 0; x < 2; x++) { float4 q = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_PointClamp, (b + float2(x, y) + .5) * px, 0); float k = (x ? f.x : 1 - f.x) * (y ? f.y : 1 - f.y) * exp(-abs(q.w - min(len, 60000)) * tol) + 1e-4; s += q.xyz * k; w += k; } s /= w;
                float c = dot(v, _BSunDir.xyz), g = .66, ph = min((1 - g * g) / pow(max(1 + g * g - 2 * g * c, .02), 1.5) * .15, 1.0) + .035; half3 air = BSky(normalize(float3(v.x, max(v.y, .03), v.z)));
                half3 col = _BSunCol.rgb * (1 - exp(-s.x * 1.6)) * ph * _BMist.w + air * .96 * s.y; float grain = InterleavedGradientNoise(i.positionCS.xy, 0) - .5; return half4(max(col * (1 + grain * .03), 0), saturate(s.z));
            }
            ENDHLSL
        }
    }
}

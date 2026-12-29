// The sun in the lens: what is bright near the sun is smeared away from it, so wings, clouds, towers and ridges throw beams at any size and any distance, far past the end of the shadow map. OWNER: atmosphere agent.
Shader "Hidden/Bttb/Post"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" } ZWrite Off ZTest Always Cull Off
        HLSLINCLUDE
        #pragma target 3.5
        #include "Common.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        float4 _BRay; // xy where the sun is on the screen, z strength, w width over height
        half4 Smear(float2 uv, float reach, float jit) { float2 to = (_BRay.xy - uv) * reach / 8, u = uv + to * jit; half3 s = 0; half w = 0, k = 1; for (int n = 0; n < 8; n++) { s += SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_LinearClamp, u, 0).rgb * k; w += k; k *= .93; u += to; } return half4(s / w, 1); }
        ENDHLSL
        Pass
        {   // only open sky near the sun counts
            Name "Bright"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target
            {
                float raw = SampleSceneDepth(i.texcoord);
                #if UNITY_REVERSED_Z
                half open = raw < 1e-6 ? 1 : 0;
                #else
                half open = raw > .999999 ? 1 : 0;
                #endif
                float2 q = (i.texcoord - _BRay.xy) * float2(_BRay.w, 1); half3 c = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_LinearClamp, i.texcoord, 0).rgb; half l = max(c.r, max(c.g, c.b)); c *= saturate((l - .55) * 1.4) * min(1, 3 / max(l, 1e-3)); return half4(c * open * exp(-dot(q, q) * 9), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Smear"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target { return Smear(i.texcoord, .85, InterleavedGradientNoise(i.positionCS.xy, 0)); }
            ENDHLSL
        }
        Pass
        {
            Name "Smooth"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target { return Smear(i.texcoord, .85 / 8, .5); }
            ENDHLSL
        }
        Pass
        {
            Name "Add"
            Blend One One, Zero One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target { return half4(SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_LinearClamp, i.texcoord, 0).rgb * _BRay.z, 0); }
            ENDHLSL
        }
    }
}

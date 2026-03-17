Shader "Custom/URP/RealFog"
{
    Properties
    {
        _FogColor ("Fog Color", Color) = (0.6,0.7,0.8,1)
        _FogDensity ("Fog Density", Float) = 0.05
        _HeightDensity ("Height Density", Float) = 0.2
        _HeightStart ("Fog Height", Float) = 5
    }

    SubShader
    {
        Tags { 
            "RenderPipeline"="UniversalPipeline"
            "RenderType"="Opaque"
        }

        Pass
        {
            Name "Fog"

            ZTest Always
            ZWrite Off
            Cull Off
            Blend Off

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            TEXTURE2D(_BlitTexture);
            SAMPLER(sampler_BlitTexture);

            float4 _FogColor;
            float _FogDensity;
            float _HeightDensity;
            float _HeightStart;

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv;

                // Fix 1: Handle UV flip on DX platforms
                #if UNITY_UV_STARTS_AT_TOP
                    float2 depthUV = float2(uv.x, 1.0 - uv.y);
                #else
                    float2 depthUV = uv;
                #endif

                float4 col = SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv);

                float depth = SampleSceneDepth(depthUV);

                // Fix 2: Robust sky masking for both reversed and standard Z
                #if defined(UNITY_REVERSED_Z)
                    if (depth <= 0.0001)
                        return col;
                #else
                    if (depth >= 0.9999)
                        return col;
                #endif

                float3 worldPos = ComputeWorldSpacePosition(depthUV, depth, UNITY_MATRIX_I_VP);

                float dist = distance(_WorldSpaceCameraPos, worldPos);

                // Fix 3: Standard exponential fog (remove squared density/dist)
                float distFog = 1.0 - exp(-_FogDensity * dist);

                // Fix 4: Height fog is additive density, not a multiplier gate
                // Fog increases below _HeightStart, fades to 0 above it
                float heightFog = saturate((_HeightStart - worldPos.y) * _HeightDensity);

                // Fix 5: Combine so distance fog always shows; height fog boosts it below threshold
                // Use max so fog appears even above the height start
                float fog = saturate(max(distFog, heightFog * distFog + heightFog * 0.5));

                col.rgb = lerp(col.rgb, _FogColor.rgb, fog);
                return float4(1, 0, 0, 1);
                //return col;
            }

            ENDHLSL
        }
    }
}
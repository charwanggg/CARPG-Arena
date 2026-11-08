Shader "Hidden/VolumetricFog"
{
    Properties {
        _Color("Color", Color) = (1, 1, 1, 1)
        _AmbientContribution("Ambient Contribution", Float) = 1.0
        _MaxDistance("Max Distance", Float) = 100
        _StepSize("Step Size", Range(0, 20)) = 0.1
        _DensityMultiplier("Density", Float) = 1
        _ExtinctionStrength("Extinction Strength", Range(0, 2)) = 1
        _SunScatteringStrength("Sun Scattering Strength", Range(0, 10)) = 1
        _NoiseOffset("NoiseOffset", Float) = 0
        _NoisePower("NoisePower", Float) = 1

        _FogNoise("Fog Noise", 3D) = "white" {}
        _NoiseTiling("Noise Tiling", Float) = 1
        _DensityThreshold("Density Threshold", Range(0, 1)) = 0.1
        _CylinderPosition("Cone First Circle Position", Vector) = (0, 0, 0, 0)
        _CylinderRadius("Cone First Circle Radius", Float) = 0
        _ConeEndPosition("Cone Second Circle Position", Vector) = (0, 20, 0, 0)
        _ConeEndRadius("Cone Second Circle Radius", Float) = 10
        _CylinderSoftness("Cone Softness", Float) = 0
        _OutsideNegativeXDensityMult("Outside Negative X Density", Float) = 1
        _OutsidePositiveXDensityMult("Outside Positive X Density", Float) = 1
        _OutsideDensityThreshold("Outside Density Threshold", Range(0, 1)) = 0.1
        _OutsideNegativeXLightScattering("Outside Negative X Light Scattering", Float) = 0.2
        _OutsidePositiveXLightScattering("Outside Positive X Light Scattering", Float) = 0.2
        _OutsideXBlendSoftness("Outside X Blend Softness", Float) = 0
        
        [HDR]_LightContribution("Light", Color) = (1, 1, 1, 1)
        _LightScattering("Light Scattering", Float) = 0.2

    }
    
    SubShader 
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
        }

        pass
        {
            Name "VolumetricFog"

            HLSLPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            
            float _MaxDistance;
            float _StepSize;
            float _DensityMultiplier;
            float _ExtinctionStrength;
            float _SunScatteringStrength;
            float4 _Color;
            float _AmbientContribution;
            float _NoiseOffset;
            float _NoisePower;
            TEXTURE3D(_FogNoise);
            float _DensityThreshold;
            float _NoiseTiling;
            float4 _LightContribution;
            float _LightScattering;
            float4 _CylinderPosition;
            float _CylinderRadius;
            float4 _ConeEndPosition;
            float _ConeEndRadius;
            float _CylinderSoftness;
            float _OutsideNegativeXDensityMult;
            float _OutsidePositiveXDensityMult;
            float _OutsideDensityThreshold;
            float _OutsideNegativeXLightScattering;
            float _OutsidePositiveXLightScattering;
            float _OutsideXBlendSoftness;

            float GetDensity(float3 worldPos, float densityMultiplier, float densityThreshold)
            {
                float4 noise = _FogNoise.SampleLevel(sampler_TrilinearRepeat, worldPos * 0.01 * _NoiseTiling, 0);
                float density = noise.r * _NoisePower;
                density = saturate(density - densityThreshold) * densityMultiplier;
                // density += sin(worldPos.x * 0.1) ;
                // density += sin(worldPos.y * 0.1) ;
                // density += sin(worldPos.z * 0.1);
                return density;
            }
            

            float henyey_greenstein(float angle, float scattering) {
                return (1.0 - scattering * scattering) / (4.0 * PI * pow(1.0 + scattering * scattering - (2.0 * scattering) * angle, 1.5f));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float4 col = SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, input.texcoord);
                float depth = SampleSceneDepth(input.texcoord);

                #if UNITY_REVERSED_Z
                    if (depth <= 0.0) return col;
                #else
                    if (depth >= 1.0) return col;
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, depth);
                #endif

                float3 worldPos = ComputeWorldSpacePosition(input.texcoord, depth, UNITY_MATRIX_I_VP);
                
                float3 entryPos = _WorldSpaceCameraPos;
                float3 viewDir = worldPos - entryPos;
                float viewDist = length(viewDir);
                float3 rayDir = normalize(viewDir);
                
                float2 pixelCoords = input.positionCS.xy;
                float distLimit = min(viewDist, _MaxDistance);
                float stepSize = max(_StepSize, 0.01);
                float distTraveled = InterleavedGradientNoise(pixelCoords, (int) (_Time.y / max(HALF_EPS, unity_DeltaTime.x)) * _NoiseOffset) * stepSize;
                float transmittance = 1.0;
                float3 fogScattering = 0.0;
                float3 coneAxis = _ConeEndPosition.xyz - _CylinderPosition.xyz;
                float coneLength = length(coneAxis);
                float3 axisDirection = coneAxis / max(coneLength, 0.0001);
                float coneSoftness = max(_CylinderSoftness, 0.0);
                float xBlendSoftness = max(_OutsideXBlendSoftness, 0.0);

                while(distTraveled < distLimit)
                {
                    float3 samplePos = entryPos + rayDir * distTraveled;
                    float outsideWeight = 1.0;
                    if (coneLength > 0.0001 && (_CylinderRadius > 0.0 || _ConeEndRadius > 0.0))
                    {
                        float3 fromFirstCircle = samplePos - _CylinderPosition.xyz;
                        float axialDistance = dot(fromFirstCircle, axisDirection);
                        float clampedAxialDistance = clamp(axialDistance, 0.0, coneLength);
                        float coneRadius = lerp(max(_CylinderRadius, 0.0), max(_ConeEndRadius, 0.0),
                            clampedAxialDistance / coneLength);
                        float radialDistance = length(fromFirstCircle - axisDirection * axialDistance);
                        float coneSdf = max(radialDistance - coneRadius,
                            max(-axialDistance, axialDistance - coneLength));
                        if (coneSoftness > 0.0)
                            outsideWeight = smoothstep(-0.5 * coneSoftness, 0.5 * coneSoftness, coneSdf);
                        else
                            outsideWeight = step(0.0, coneSdf);
                    }
                    float relativeX = samplePos.x - _CylinderPosition.x;
                    float positiveXWeight = xBlendSoftness > 0.0
                        ? smoothstep(-0.5 * xBlendSoftness, 0.5 * xBlendSoftness, relativeX)
                        : step(0.0, relativeX);
                    float outsideDensityMultiplier = lerp(_OutsideNegativeXDensityMult,
                        _OutsidePositiveXDensityMult, positiveXWeight);
                    float densityMultiplier = lerp(_DensityMultiplier, outsideDensityMultiplier, outsideWeight);
                    float densityThreshold = lerp(_DensityThreshold, _OutsideDensityThreshold, outsideWeight);
                    float density = GetDensity(samplePos, densityMultiplier, densityThreshold);
                    if (density > 0)
                    {
                        Light mainLight = GetMainLight(TransformWorldToShadowCoord(samplePos));

                        float sigmaT = density * max(_ExtinctionStrength, 0.0);
                        float segmentLength = min(stepSize, distLimit - distTraveled);
                        float segmentTransmittance = exp(-sigmaT * segmentLength);
                        float integratedDistance = sigmaT > 0.0001
                            ? (1.0 - segmentTransmittance) / sigmaT
                            : segmentLength;

                        float cosTheta = dot(rayDir, mainLight.direction);
                        float outsideLightScattering = lerp(_OutsideNegativeXLightScattering,
                            _OutsidePositiveXLightScattering, positiveXWeight);
                        float lightScattering = lerp(_LightScattering, outsideLightScattering, outsideWeight);
                        float phase = henyey_greenstein(cosTheta, lightScattering);
                        float3 ambientScattering = density * _Color.rgb * _AmbientContribution;
                        float3 sunScattering = density * max(_SunScatteringStrength, 0.0)
                            * mainLight.color.rgb * _LightContribution.rgb
                            * mainLight.shadowAttenuation * phase;
                        fogScattering += transmittance * integratedDistance
                            * (ambientScattering + sunScattering);
                        transmittance *= segmentTransmittance;
                    }
                    distTraveled += stepSize;
                }

                return half4(col.rgb * transmittance + fogScattering, col.a);
            }
            ENDHLSL
        }
    }
}

Shader "Unlit/Painterly"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        [Header(Primary)]
        _BaseColor ("Base Color", Color) = (0.2, 0.5, 1, 1)
        _SecondaryColor ("Secondary Color", Color) = (0.2, 0.5, 1, 1)
        _Noise1 ("Noise 1", float) = 0.015
        _Noise2 ("Noise 2", float) = 0.02
        _Noise3 ("Noise 3", float) = 0.04
        _Noise4 ("Noise 4", float) = 0.1
        _WorldPosScale("WorldPosScale", float) = 0.1
        _VoronoiScale ("VoronoiScale", float) = 10
        _DarkVoronoiScale ("DarkVoronoiScale", float) = 12
        _Ambient ("Ambient", float) = 1
        [Toggle(_MainLightEnabled)] _MainLight ("MainLight", Float) = 0
        [Toggle(_DarkSpots)] _DarkSpots ("DarkSpots", Float) = 1
        [Toggle(_AdditionalLights)] _AdditionalLights ("AdditionalLights", Float) = 1
        [Toggle(_ZachNormals)] _ZachNormals ("ZachNormals", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
        LOD 100

        Pass
        {
            Name "ShadowCaster"
            Tags{"LightMode" = "ShadowCaster"}

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull[_Cull]

            HLSLPROGRAM
            #pragma exclude_renderers gles gles3 glcore
            #pragma target 4.5

            // Universal Pipeline keywords
            // This is used during shadow map generation to differentiate between directional and punctual light shadows, as they use different formulas to apply Normal Bias
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            #include "Packages/com.unity.render-pipelines.universal/Shaders/SimpleLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _FORWARD_PLUS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Input.hlsl"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float4 vertex : SV_POSITION;

                float3 normalWS    : TEXCOORD2;
                float3 tangentWS   : TEXCOORD3;
                float3 bitangentWS : TEXCOORD4;
                float fogFactor : TEXCOORD5;
                float4 shadowCoord : TEXCOORD6;
            };


            sampler2D _MainTex;
            float4 _MainTex_ST;

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _SecondaryColor;
                float _Noise1; float _Noise2; float _Noise3; float _Noise4;   
                float _DarkSpots;
                float _WorldPosScale;
                float _VoronoiScale; float _DarkVoronoiScale;
                float _Ambient;
                float _MainLight;
                float _AdditionalLights;
                float _ZachNormals;
            CBUFFER_END

            //---------------------------------------
            // Vertex
            //---------------------------------------

            v2f vert(appdata IN)
            {
                v2f OUT;

                OUT.vertex = TransformObjectToHClip(IN.vertex.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.positionWS = TransformObjectToWorld(IN.vertex.xyz);

                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.tangentWS = TransformObjectToWorldDir(IN.tangentOS.xyz);
                float sign = IN.tangentOS.w * GetOddNegativeScale();
                OUT.bitangentWS = cross(OUT.normalWS, OUT.tangentWS) * sign;

                OUT.fogFactor = ComputeFogFactor(OUT.vertex.z);

                OUT.shadowCoord = TransformWorldToShadowCoord(OUT.positionWS);

                return OUT;
            }

            float hash31(float3 p)
            {
                float n = dot(p, float3(127.1,311.7,74.7));
                return frac(sin(n)*43758.5453123);
            }

            float3 hash33(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yzz) * p.zyx);
            }

            float noise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);

                float3 u = f*f*(3.0-2.0*f);

                float n000 = hash31(i + float3(0,0,0));
                float n100 = hash31(i + float3(1,0,0));
                float n010 = hash31(i + float3(0,1,0));
                float n110 = hash31(i + float3(1,1,0));
                float n001 = hash31(i + float3(0,0,1));
                float n101 = hash31(i + float3(1,0,1));
                float n011 = hash31(i + float3(0,1,1));
                float n111 = hash31(i + float3(1,1,1));

                float nx00 = lerp(n000,n100,u.x);
                float nx10 = lerp(n010,n110,u.x);
                float nx01 = lerp(n001,n101,u.x);
                float nx11 = lerp(n011,n111,u.x);

                float nxy0 = lerp(nx00,nx10,u.y);
                float nxy1 = lerp(nx01,nx11,u.y);

                return lerp(nxy0,nxy1,u.z);
            }

            float fbm3D(float3 p)
            {
                float value = 0;
                float amplitude = 0.5;
                float frequency = 1;

                for(int i=0;i<5;i++)
                {
                    value += amplitude * noise3D(p*frequency);
                    frequency *= 2.0;
                    amplitude *= 0.5;
                }

                return value;
            }

            float3 fbmVec3(float3 p) {
                float r = fbm3D(p * 2.0);
                float g = fbm3D(p * 2.0 + 17.0);
                float b = fbm3D(p * 2.0 + 43.0);

                return float3(r,g,b);
            }


            float hash21(float2 p)
            {
                float n = dot(p, float2(127.1, 311.7));
                return frac(sin(n) * 43758.5453123);
            }
            float2 fade2(float2 t)
            {
                return t * t * t * (t * (t * 6.0 - 15.0) + 10.0);
            }
            float noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);

                float2 u = fade2(f);

                float a = hash21(i + float2(0, 0));
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));

                float x1 = lerp(a, b, u.x);
                float x2 = lerp(c, d, u.x);
                return lerp(x1, x2, u.y);
            }

            float fbm2D(float2 p, int octaves, float lacunarity, float gain)
            {
                float sum = 0.0;
                float amp = 0.5;
                float freq = 1.0;
                float norm = 0.0;

                [unroll]
                for (int o = 0; o < 16; o++)
                {
                    if (o >= octaves) break;

                    sum  += amp * noise2D(p * freq);
                    norm += amp;

                    freq *= lacunarity;
                    amp  *= gain;
                }

                return (norm > 0.0) ? (sum / norm) : 0.0;
            }

            float2 hash22(float2 p)
            {
                p = frac(p * float2(5.3983, 5.4427));
                p += dot(p, p + 3.5453123);
                return frac(float2(p.x * p.y, p.x + p.y));
            }

            float minkowskiDistance(float2 a, float2 b, float p)
            {
                float2 d = abs(a - b);
                return pow(pow(d.x, p) + pow(d.y, p), 1.0 / p);
            }

            float3 voronoiMinkowski2D(float2 p, float minkowskiP)
            {
                float2 cell = floor(p);
                float2 local = frac(p);

                float minDist = 1e9;
                float2 bestCell = 0;

                for(int y = -1; y <= 1; y++)
                for(int x = -1; x <= 1; x++)
                {
                    float2 neighbor = float2(x,y);
                    float2 id = cell + neighbor;

                    float2 feature = hash22(id);
                    float2 featurePos = neighbor + feature;

                    float dist = minkowskiDistance(local, featurePos, minkowskiP);

                    if(dist < minDist)
                    {
                        minDist = dist;
                        bestCell = id;
                    }
                }

                // stable color per cell
                float2 h = hash22(bestCell * 17.0);
                return float3(h, frac(h.x + h.y));
            }

            float softLight(float base, float blend)
            {
                return (blend < 0.5)
                    ? base - (1.0 - 2.0 * blend) * base * (1.0 - base)
                    : base + (2.0 * blend - 1.0) * (sqrt(base) - base);
            }

            float3 softLight(float3 A, float3 B)
            {
                float3 R;

                R.r = (B.r < 0.5)
                    ? A.r - (1.0 - 2.0 * B.r) * A.r * (1.0 - A.r)
                    : A.r + (2.0 * B.r - 1.0) * (sqrt(A.r) - A.r);

                R.g = (B.g < 0.5)
                    ? A.g - (1.0 - 2.0 * B.g) * A.g * (1.0 - A.g)
                    : A.g + (2.0 * B.g - 1.0) * (sqrt(A.g) - A.g);

                R.b = (B.b < 0.5)
                    ? A.b - (1.0 - 2.0 * B.b) * A.b * (1.0 - A.b)
                    : A.b + (2.0 * B.b - 1.0) * (sqrt(A.b) - A.b);

                return R;
            }

            float3 softLightBlend(float3 A, float3 B, float Factor)
            {
                float3 soft = softLight(A, B);
                return lerp(A, soft, Factor);
            }

            float2 minkowskiVoronoiPosition(float2 p, float minkowskiP)
            {
                float2 cell = floor(p);
                float2 local = frac(p);

                float minDist = 1e9;
                float2 bestFeature = 0;

                // search 3x3 neighbor cells
                for(int y = -1; y <= 1; y++)
                for(int x = -1; x <= 1; x++)
                {
                    float2 neighbor = float2(x,y);
                    float2 id = cell + neighbor;

                    float2 feature = hash22(id);     // random point in cell
                    float2 featurePos = neighbor + feature;

                    float dist = minkowskiDistance(local, featurePos, minkowskiP);

                    if(dist < minDist)
                    {
                        minDist = dist;
                        bestFeature = id + feature;  // WORLD POSITION of feature
                    }
                }

                return bestFeature;
            }

            struct PrincipledParams
            {
                float3 baseColor;
                float metallic;
                float roughness;
                float specular;
            };

            float CustomD_GGX(float NdotH, float a)
            {
                float a2 = a * a;
                float denom = (NdotH * NdotH * (a2 - 1.0) + 1.0);
                return a2 / (PI * denom * denom);
            }

            float G_Smith(float NdotV, float NdotL, float a)
            {
                float k = (a + 1.0);
                k = (k * k) / 8.0;

                float Gv = NdotV / (NdotV * (1.0 - k) + k);
                float Gl = NdotL / (NdotL * (1.0 - k) + k);

                return Gv * Gl;
            }

            float3 F_Schlick(float cosTheta, float3 F0)
            {
                return F0 + (1.0 - F0) * pow(1.0 - cosTheta, 5.0);
            }

            float3 PrincipledBSDF(float3 N, float3 V, float3 L, float AO, float3 lightColor, PrincipledParams mat)
            {
                float3 H = normalize(V + L);

                float NdotL = saturate(dot(N, L));
                float NdotV = saturate(dot(N, V));
                float NdotH = saturate(dot(N, H));
                float VdotH = saturate(dot(V, H));

                float roughness = max(mat.roughness, 0.04);
                float alpha = roughness * roughness;

                float3 F0 = lerp(0.04 * mat.specular, mat.baseColor, mat.metallic);
                float3 F  = F_Schlick(VdotH, F0);
                float D   = CustomD_GGX(NdotH, alpha);
                float G   = G_Smith(NdotV, NdotL, alpha);

                float3 spec = (D * G * F) / max(4.0 * NdotV * NdotL, 0.001);

                float3 kd = (1.0 - F) * (1.0 - mat.metallic);
                float3 diffuse = kd * mat.baseColor / PI;

                float3 ambient = SampleSH(N) * mat.baseColor * AO * _Ambient;

                return ambient + (diffuse + spec) * lightColor * NdotL;
            }

            half4 frag(v2f IN) : SV_Target
            {
                float3 worldPos = IN.positionWS;
                float3 viewDir = normalize(_WorldSpaceCameraPos - worldPos);

                float2 uv = IN.uv;
                float3 normalWS = IN.normalWS;
                float3 tangentWS = IN.tangentWS;
                float3 bitangentWS = IN.bitangentWS;

                Light mainLight = GetMainLight(IN.shadowCoord);
                float3 lightDir = normalize(mainLight.direction);

                float3 noiseColor = fbmVec3(worldPos);
                float3 noiseColor2 = fbmVec3(worldPos + 17);

                float3 color = lerp(float3(uv, 1.0), noiseColor, _Noise1);
                color = lerp(color, noiseColor2, _Noise2);
                
                
                float2 pos = minkowskiVoronoiPosition(color.xy * _VoronoiScale , 1000);
                color = voronoiMinkowski2D(color.xy * _VoronoiScale + abs(worldPos) * _WorldPosScale, 1000);

                float dist = length(frac(color * _VoronoiScale) - frac(pos));
            
                float3 nor = normalize(color.x * tangentWS + color.y * bitangentWS + normalWS + color.z * normalWS);
                if (_ZachNormals) {
                    nor = normalize(pos.x * tangentWS + pos.y * bitangentWS + normalWS);
                }
                float AO = saturate(dot(nor, float3(0,1,0)) * 0.5 + 0.5);

                float NdotL = saturate(dot(nor, lightDir));
                PrincipledParams mat;

                mat.baseColor = _BaseColor.rgb;
                mat.metallic = 0.0;
                mat.roughness = 0.5;
                mat.specular = 0.5;
                
                float3 result = float3(0,0,0);
                
                if (_MainLight > 0.5)
                {
                    result += PrincipledBSDF(
                        nor,
                        viewDir,
                        lightDir,
                        AO,
                        mainLight.color * mainLight.shadowAttenuation,
                        mat
                    );
                }

                // Additional lights
                InputData inputData = (InputData)0;

                inputData.positionWS = worldPos;
                inputData.normalWS = normalize(nor);
                inputData.viewDirectionWS = normalize(viewDir);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.vertex);

                //uint pixelLightCount = GetAdditionalLightsCount();
                
                if (_AdditionalLights) {
                    LIGHT_LOOP_BEGIN(GetAdditionalLightsCount())

                        Light light = GetAdditionalLight(lightIndex, worldPos);

                        float3 L = normalize(light.direction);

                        result += PrincipledBSDF(
                            inputData.normalWS,
                            inputData.viewDirectionWS,
                            L,
                            AO,
                            light.color * light.distanceAttenuation * light.shadowAttenuation,
                            mat
                        );
                    LIGHT_LOOP_END
                }

                float3 shadedColor = result;

                float3 colorLighting = softLightBlend(shadedColor, color, 0.1);
                
                float3 outColor = shadedColor;
                if (_DarkSpots == 1) {
                    float3 darkSpots = softLightBlend(float3(uv, 1.0), noiseColor, _Noise3);
                    darkSpots = softLightBlend(darkSpots, noiseColor2, _Noise4);
                    darkSpots = voronoiMinkowski2D(darkSpots * _DarkVoronoiScale, 1000);
                    darkSpots = smoothstep(0.8, 0.9, darkSpots.x) * 0.5;
                    
                    float3 testColor =(0.0, 0.0, 0.0);
                    outColor = lerp(shadedColor, _SecondaryColor.rgb, darkSpots);
                }

                outColor = MixFog(outColor, IN.fogFactor);
                return float4(outColor, 1.0);
            }

            ENDHLSL
        }

    }

    
}

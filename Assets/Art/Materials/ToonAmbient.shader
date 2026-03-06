Shader "Unlit/ToonAmbient"
{
        Properties
    {
        _Color ("Base Color", Color) = (1,1,1,1)
        _MainTex ("Texture", 2D) = "white" {}
        _UseTexture ("Use Texture (0 = Color, 1 = Texture)", Float) = 0
        _Steps ("Toon Steps", Range(1,6)) = 3
    }

    SubShader
    {
        Tags 
        { 
            "RenderType"="Opaque"
            "Queue"="Geometry"
            "RenderPipeline"="UniversalPipeline"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            float4 _MainTex_ST;

            float4 _Color;
            float _UseTexture;
            float _Steps;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS    : TEXCOORD0;
                float2 uv          : TEXCOORD1;
                float3 positionWS  : TEXCOORD2;
            };

            Varyings vert (Attributes IN)
            {
                Varyings OUT;

                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(OUT.positionWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);

                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                float3 normal = normalize(IN.normalWS);

                // Get main light
                Light mainLight = GetMainLight();

                float3 lightDir = normalize(mainLight.direction);
                float NdotL = saturate(dot(normal, lightDir));

                // Toon banding
                float steps = max(1.0, _Steps);
                float light = floor(NdotL * steps) / steps;

                float4 baseColor = (_UseTexture > 0.5)
                    ? SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv)
                    : _Color;

                // Direct light
                float3 direct = baseColor.rgb * light * mainLight.color;

                // Ambient (SH lighting)
                float3 ambient = SampleSH(normal) * baseColor.rgb;

                return float4(direct + ambient, baseColor.a);
            }

            ENDHLSL
        }
    }

}

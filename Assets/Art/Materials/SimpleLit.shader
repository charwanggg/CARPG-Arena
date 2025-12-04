Shader "Unlit/SimpleLit"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color Tint", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            // --- Properties ---
            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Color;

            // --- Vertex → Fragment struct ---
            struct appdata {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f {
                float2 uv : TEXCOORD0;
                float3 normalDir : TEXCOORD1;
                float4 pos : SV_POSITION;
            };

            // --- Vertex shader ---
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);

                // Convert object normal → world normal
                o.normalDir = normalize(UnityObjectToWorldNormal(v.normal));
                return o;
            }

            // --- Fragment shader ---
            fixed4 frag (v2f i) : SV_Target
            {
                // Basic Lambert lighting
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float NdotL = max(0, dot(i.normalDir, lightDir));

                // Sample texture
                float4 tex = tex2D(_MainTex, i.uv);

                // Final color = texture * tint * light
                return tex * _Color * NdotL;
            }
            ENDCG
        }
    }
}

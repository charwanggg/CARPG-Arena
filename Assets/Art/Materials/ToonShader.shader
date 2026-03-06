Shader "Unlit/NewUnlitShader"
{
    Properties
    {
        _Color ("Base Color", Color) = (1,1,1,1)
        _MainTex ("Texture", 2D) = "white" {}
        _UseTexture ("Use Texture (0 = Color, 1 = Texture)", Float) = 0
        _Steps ("Toon Steps", Range(1, 6)) = 3.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            // make fog work
            #pragma multi_compile_fog

            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST;

            float4 _Color;
            float _UseTexture;
            float _Steps;
                        

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                UNITY_FOG_COORDS(1)
                float4 vertex : SV_POSITION;
                half3 worldNormal : NORMAL;
            };

            float Toon(float3 normal, float3 lightDir) 
            {
                float3 n = normalize(normal);
                float3 l = normalize(lightDir);

                float NdotL = saturate(dot(n, l));

                float steps = _Steps;
                float stepped = floor(NdotL * steps) / steps;

                return stepped;
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                UNITY_TRANSFER_FOG(o,o.vertex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // sample the texture
                fixed4 col = tex2D(_MainTex, i.uv);

                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);

                float light = Toon(i.worldNormal, lightDir);

                fixed4 baseColor;

                if (_UseTexture > 0.5)
                    baseColor = tex2D(_MainTex, i.uv);
                else
                    baseColor = _Color;

                baseColor.rgb *= light;

                UNITY_APPLY_FOG(i.fogCoord, baseColor);
                // col *= Toon(i.worldNormal, _WorldSpaceLightPos0.xyz);
                return baseColor;
            }
            ENDCG
        }
    }
}

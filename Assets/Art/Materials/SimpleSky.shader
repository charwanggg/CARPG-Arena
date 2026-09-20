Shader "Skybox/Simple Gradient"
{
    Properties
    {
        _TopColor ("Top Color", Color) = (0.5, 0.7, 1, 1)
        _BottomColor ("Bottom Color", Color) = (0.05, 0.05, 0.1, 1)
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            float4 _TopColor;
            float4 _BottomColor;

            v2f vert(appdata v)
            {
                v2f o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.direction = v.vertex.xyz;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float y = normalize(i.direction).y;
                float t = y * 0.5 + 0.5;

                return lerp(_BottomColor, _TopColor, t);
            }

            ENDHLSL
        }
    }
}
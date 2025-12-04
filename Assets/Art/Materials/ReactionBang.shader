Shader "Unlit/NewUnlitShader"
{
     Properties
    {
        _MainTex ("Main Tex", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _WipeDirection ("Wipe Direction", Vector) = (1,0,0,0)
        _WipeProgress ("Wipe Progress", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            float4 _MainTex_ST;
            float4 _Color;
            float4 _WipeDirection;
            float  _WipeProgress;

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                float2 uv = IN.uv;

                // Solid wipe (no edge color)
                float2 dir = normalize(_WipeDirection.xy);
                float mask = dot(uv, dir);

                // mask > progress → invisible
                float visible = step(mask, _WipeProgress);

                float texA = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a;
                half4 col = half4(_Color.rgb, round(texA));

                // apply solid wipe alpha
                col.a *= visible;

                return col;
            }
            ENDHLSL
        }
    }
}

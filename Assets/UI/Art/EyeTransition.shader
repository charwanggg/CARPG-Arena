Shader "UI/EyeTransition"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _EyeCenter ("Eye Center (local UI units, relative to pivot)", Vector) = (0, 0, 0, 0)
        _EyeOpenController ("EyeOpenController", Range(0, 1)) = 1
        _EyeClosedWidth ("EyeClosedWidth (UI units)", Float) = 100
        _EyeOpenWidth ("EyeOpenWidth (UI units)", Float) = 200
        _EyeWidthHeightRatio ("EyeWidthHeightRatio (width / height)", Float) = 2
        _FullOpenT ("FullOpenT", Range(0, 1)) = 0.5
        _EdgeSoftness ("Edge Softness (UI units)", Float) = 1
        [HDR] _LightSphere1Color ("Light Sphere 1 Color", Color) = (2, 0.8, 0.3, 1)
        [HDR] _LightSphere2Color ("Light Sphere 2 Color", Color) = (0.3, 0.8, 2, 1)
        _LightSphere1Radius ("Light Sphere 1 Radius (UI units)", Float) = 80
        _LightSphere2Radius ("Light Sphere 2 Radius (UI units)", Float) = 80
        _LightSphere1PulseSpeed ("Light Sphere 1 Pulse Speed (cycles/sec)", Float) = 0.2
        _LightSphere1PulsePhase ("Light Sphere 1 Pulse Phase (radians)", Float) = 0
        _LightSphere1MinRadiusMultiplier ("Light Sphere 1 Min Radius Multiplier", Range(0, 1)) = 0.7
        _LightSphere1MinIntensity ("Light Sphere 1 Min Intensity", Float) = 0.5
        _LightSphere1MaxIntensity ("Light Sphere 1 Max Intensity", Float) = 1.5
        _LightSphere2PulseSpeed ("Light Sphere 2 Pulse Speed (cycles/sec)", Float) = 0.27
        _LightSphere2PulsePhase ("Light Sphere 2 Pulse Phase (radians)", Float) = 3.141593
        _LightSphere2MinRadiusMultiplier ("Light Sphere 2 Min Radius Multiplier", Range(0, 1)) = 0.7
        _LightSphere2MinIntensity ("Light Sphere 2 Min Intensity", Float) = 0.5
        _LightSphere2MaxIntensity ("Light Sphere 2 Max Intensity", Float) = 1.5
        _LightSphereFloatArea ("Light Sphere Float Area (half width / height, UI units)", Vector) = (400, 200, 0, 0)
        _LightSphereFloatSpeed ("Light Sphere Float Speed", Float) = 0.2
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 localPosition : TEXCOORD0;
                half4 mask : TEXCOORD1;
                float4 sphereCenters : TEXCOORD2;
                float4 sphereRadiusIntensity : TEXCOORD3;
                fixed alpha : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float4 _EyeCenter;
            float _EyeOpenController;
            float _EyeClosedWidth;
            float _EyeOpenWidth;
            float _EyeWidthHeightRatio;
            float _FullOpenT;
            float _EdgeSoftness;
            half4 _LightSphere1Color;
            half4 _LightSphere2Color;
            float _LightSphere1Radius;
            float _LightSphere2Radius;
            float _LightSphere1PulseSpeed;
            float _LightSphere1PulsePhase;
            float _LightSphere1MinRadiusMultiplier;
            float _LightSphere1MinIntensity;
            float _LightSphere1MaxIntensity;
            float _LightSphere2PulseSpeed;
            float _LightSphere2PulsePhase;
            float _LightSphere2MinRadiusMultiplier;
            float _LightSphere2MinIntensity;
            float _LightSphere2MaxIntensity;
            float4 _LightSphereFloatArea;
            float _LightSphereFloatSpeed;
            float4 _ClipRect;
            float _UIMaskSoftnessX;
            float _UIMaskSoftnessY;

            float2 RandomSpherePoint(float index, float seed)
            {
                return frac(sin(float2(index + seed, index + seed + 37.7))
                    * float2(43758.5453, 22578.1459)) * 2.0 - 1.0;
            }

            float2 FloatingSphereCenter(float time, float seed)
            {
                float index = floor(time);
                float t = frac(time);
                // Quintic interpolation keeps velocity and acceleration smooth at waypoints.
                t = t * t * t * (t * (t * 6.0 - 15.0) + 10.0);
                return lerp(RandomSpherePoint(index, seed), RandomSpherePoint(index + 1.0, seed), t)
                    * max(_LightSphereFloatArea.xy, float2(0.0, 0.0));
            }

            half SphereGlow(float2 position, float2 center, float radius)
            {
                float distanceFromCenter = length(position - center);
                float normalizedDistance = distanceFromCenter / max(radius, 0.0001);
                // A bright rounded core and a soft halo, fading to zero at three radii.
                return radius > 0.0
                    ? exp2(-2.0 * normalizedDistance * normalizedDistance)
                        * (1.0 - smoothstep(2.0, 3.0, normalizedDistance))
                    : 0.0;
            }

            float2 SphereRadiusIntensity(float baseRadius, float speed, float phase,
                float minRadiusMultiplier, float minIntensity, float maxIntensity)
            {
                float pulse = 0.5 + 0.5 * sin(_Time.y * max(0.0, speed) * 6.2831853 + phase);
                float radius = max(0.0, baseRadius) * lerp(saturate(minRadiusMultiplier), 1.0, pulse);
                // Use the same pulse and an ordered intensity range: smaller always means dimmer.
                float lowIntensity = max(0.0, minIntensity);
                float intensity = lerp(lowIntensity, max(lowIntensity, maxIntensity), pulse);
                return float2(radius, intensity);
            }

            v2f vert(appdata_t input)
            {
                v2f output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.localPosition = input.vertex.xy;
                output.alpha = input.color.a;
                float floatTime = _Time.y * max(0.0, _LightSphereFloatSpeed);
                output.sphereCenters = float4(
                    FloatingSphereCenter(floatTime, 11.3),
                    FloatingSphereCenter(floatTime + 0.43, 73.1));
                output.sphereRadiusIntensity = float4(
                    SphereRadiusIntensity(_LightSphere1Radius, _LightSphere1PulseSpeed,
                        _LightSphere1PulsePhase, _LightSphere1MinRadiusMultiplier,
                        _LightSphere1MinIntensity, _LightSphere1MaxIntensity),
                    SphereRadiusIntensity(_LightSphere2Radius, _LightSphere2PulseSpeed,
                        _LightSphere2PulsePhase, _LightSphere2MinRadiusMultiplier,
                        _LightSphere2MinIntensity, _LightSphere2MaxIntensity));

                float2 pixelSize = output.vertex.w;
                pixelSize /= abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
                float4 clampedRect = clamp(_ClipRect, -2e10, 2e10);
                output.mask = half4(
                    input.vertex.xy * 2 - clampedRect.xy - clampedRect.zw,
                    0.25 / (0.25 * half2(_UIMaskSoftnessX, _UIMaskSoftnessY) + abs(pixelSize.xy))
                );
                return output;
            }

            half4 frag(v2f input) : SV_Target
            {
                // Ignore sprite colors and alpha: cover the entire Image geometry.
                float2 position = input.localPosition - _EyeCenter.xy;
                // Clamp in the shader too, including values assigned from scripts.
                float controller = saturate(_EyeOpenController);
                float width = lerp(max(0.0, _EyeClosedWidth), max(0.0, _EyeOpenWidth), controller);
                // FullOpenT = 0 opens immediately after zero; zero stays fully closed.
                float fullOpenT = saturate(_FullOpenT);
                float openness = controller > 0.0
                    ? (fullOpenT > 0.0 ? saturate(controller / max(fullOpenT, 0.000001)) : 1.0)
                    : 0.0;
                float maxHeight = width / max(_EyeWidthHeightRatio, 0.0001);
                float halfWidth = width * 0.5;
                float halfHeight = maxHeight * 0.5 * openness;
                float x = abs(position.x) / max(halfWidth, 0.0001);
                // Two parabolic eyelids meet at x = +/- halfWidth.
                float eyeHeight = halfHeight * (1.0 - x * x);
                // Positive inside; constrain both dimensions to keep pointed corners.
                float insideDistance = min(halfWidth - abs(position.x), eyeHeight - abs(position.y));
                float outsideEye = 1.0 - step(0.0, insideDistance);
                if (_EdgeSoftness > 0.0)
                    outsideEye = 1.0 - smoothstep(0.0, _EdgeSoftness, insideDistance);
                // Closing completely must leave no transparent line at the center.
                fixed alpha = (halfWidth > 0.0 && halfHeight > 0.0 ? outsideEye : 1.0) * input.alpha;

                #ifdef UNITY_UI_CLIP_RECT
                half2 clipFactor = saturate(
                    (_ClipRect.zw - _ClipRect.xy - abs(input.mask.xy)) * input.mask.zw
                );
                alpha *= clipFactor.x * clipFactor.y;
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(alpha - 0.001);
                #endif

                // Color the opaque overlay only; the eye opening remains transparent.
                half glow1 = SphereGlow(position, input.sphereCenters.xy, input.sphereRadiusIntensity.x)
                    * input.sphereRadiusIntensity.y;
                half glow2 = SphereGlow(position, input.sphereCenters.zw, input.sphereRadiusIntensity.z)
                    * input.sphereRadiusIntensity.w;
                half3 lightColor = _LightSphere1Color.rgb * saturate(_LightSphere1Color.a) * glow1
                    + _LightSphere2Color.rgb * saturate(_LightSphere2Color.a) * glow2;
                return half4(lightColor, alpha);
            }
            ENDCG
        }
    }
}

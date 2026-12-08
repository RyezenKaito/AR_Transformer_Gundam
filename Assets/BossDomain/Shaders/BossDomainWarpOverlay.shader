Shader "GundamBoss/DomainWarpOverlay"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _WarpIntensity ("Warp Intensity", Range(0, 1)) = 0
        _FlashIntensity ("Flash Intensity", Range(0, 1)) = 0
        _RipplePhase ("Ripple Phase", Float) = 0
        _AccentColor ("Accent Color", Color) = (0.14, 0.84, 1.0, 1.0)
        _DangerColor ("Danger Color", Color) = (1.0, 0.16, 0.30, 1.0)
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            Name "BossDomainWarpOverlay"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            CBUFFER_START(UnityPerMaterial)
                float _WarpIntensity;
                float _FlashIntensity;
                float _RipplePhase;
                half4 _AccentColor;
                half4 _DangerColor;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 centered = IN.uv * 2.0 - 1.0;
                centered.x *= 1.7777; // 16:9 aspect correction
                float dist = length(centered);
                float angle = atan2(centered.y, centered.x);

                // Radial shockwave rings + cyber tunnel speed lines
                float ripple = sin(dist * 18.0 - _RipplePhase * 9.0) * 0.5 + 0.5;
                float ringMask = smoothstep(0.15, 0.95, dist) * pow(ripple, 2.2);
                float rays = pow(abs(sin(angle * 16.0 + _RipplePhase * 3.0)), 6.0) * smoothstep(0.2, 1.4, dist);

                // Horizontal cyber scanlines
                float scan = 0.5 + 0.5 * sin(IN.uv.y * 280.0 + _RipplePhase * 22.0);
                float vig = smoothstep(0.35, 1.55, dist);

                half3 darkVoid = half3(0.02, 0.04, 0.08);
                half3 energy = lerp(_AccentColor.rgb, _DangerColor.rgb, smoothstep(0.25, 1.25, dist));
                half3 col = lerp(darkVoid, energy, saturate(ringMask * 0.72 + rays * 0.55));
                col *= (0.86 + 0.14 * scan);

                // Intense white-cyan domain swap flash at peak
                half3 flashCol = lerp(_AccentColor.rgb, half3(1.0, 0.97, 0.92), 0.78);
                col = lerp(col, flashCol, saturate(_FlashIntensity));

                float alpha = saturate(_WarpIntensity * (0.48 + 0.52 * vig + ringMask * 0.25) + _FlashIntensity * 0.98);
                return half4(col, alpha * IN.color.a);
            }
            ENDHLSL
        }
    }
}

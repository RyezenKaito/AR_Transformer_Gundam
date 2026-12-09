Shader "GundamLobby/BattleHologram"
{
    Properties
    {
        _BaseColor("Tint", Color) = (0.16, 0.90, 1.0, 0.88)
        _GlowIntensity("Glow Intensity", Range(0.5, 3.0)) = 1.45
        _ScanSpeed("Radar Scan Speed", Range(0.0, 2.0)) = 0.34
        _ContourDensity("Elevation Contour Density", Range(0.0, 8.0)) = 3.2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _GlowIntensity;
            half _ScanSpeed;
            half _ContourDensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float3 world : TEXCOORD0;
                float3 localPos : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.localPos = input.positionOS.xyz;
                o.world = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.world);
                o.color = input.color * _BaseColor;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Crisp subtle elevation contour rings across ridges
                half contourWave = abs(sin(input.localPos.y * 3.14159h * _ContourDensity));
                half contour = smoothstep(0.90h, 0.995h, contourWave) * 0.28h;

                // Outward-sweeping tactical radar wave across the hologram table
                half radial = length(input.localPos.xz * half2(0.10h, 0.15h));
                half sweepPhase = frac(radial - (half)_Time.y * _ScanSpeed);
                half sweep = pow(saturate(1.0h - sweepPhase), 7.0h) * 0.42h;

                // Fine high-frequency holographic scanline micro-shimmer
                half shimmer = 0.94h + 0.06h * sin((half)_Time.y * 2.2h + input.world.y * 22.0h + input.world.z * 1.4h);

                half boost = _GlowIntensity + contour + sweep;
                half3 rgb = input.color.rgb * boost + half3(0.18h, 0.34h, 0.42h) * (sweep + contour * 0.6h);
                half alpha = saturate(input.color.a * shimmer + sweep * 0.25h * input.color.a);
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
}

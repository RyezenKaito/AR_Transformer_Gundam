Shader "Campaign/Cartographic Terrain"
{
    Properties { _BaseColor("Tint",Color)=(1,1,1,1) _Water("Water motion",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor; float _Water;
            CBUFFER_END
            struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 color:COLOR;};
            struct V {float4 positionCS:SV_POSITION;float3 normalWS:TEXCOORD0;float4 color:COLOR;float3 world:TEXCOORD1;};
            V vert(A i)
            {
                V o;float3 p=i.positionOS.xyz;
                p.y+=_Water*(sin(p.x*.7+_Time.y*.55)+cos(p.z*.9+_Time.y*.35))*.055;
                o.positionCS=TransformObjectToHClip(p);o.normalWS=TransformObjectToWorldNormal(i.normalOS);o.color=i.color*_BaseColor;o.world=TransformObjectToWorld(p);return o;
            }
            half4 frag(V i):SV_Target
            {
                Light light=GetMainLight();float l=saturate(dot(normalize(i.normalWS),light.direction));
                float ripple=_Water*pow(saturate(sin(i.world.x*2.3+i.world.z*.6+_Time.y*.6)*cos(i.world.z*1.9-_Time.y*.4)),9)*.13;
                return half4(i.color.rgb*(.55+l*.45)*lerp(1,light.color,.25)+ripple,1);
            }
            ENDHLSL
        }
    }
}

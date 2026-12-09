Shader "Hidden/Campaign/TransitionBlur"
{
    Properties { _MainTex("Image",2D)="white"{} _Radius("Radius",Float)=1 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _Direction; float _Radius;
            float4 frag(v2f_img i):SV_Target
            {
                float2 d=_Direction.xy*_Radius;
                float4 c=tex2D(_MainTex,i.uv)*.227027;
                c+=(tex2D(_MainTex,i.uv+d*1.384615)+tex2D(_MainTex,i.uv-d*1.384615))*.316216;
                c+=(tex2D(_MainTex,i.uv+d*3.230769)+tex2D(_MainTex,i.uv-d*3.230769))*.070270;
                return c;
            }
            ENDHLSL
        }
    }
}

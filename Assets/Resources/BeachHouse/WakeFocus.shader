Shader "Hidden/CulturalRoaming/WakeFocus"
{
    Properties { _MainTex ("Scene", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _MainTex_ST;
            float _Defocus;

            fixed4 frag(v2f_img input) : SV_Target
            {
                float2 uv = UnityStereoScreenSpaceUVAdjust(input.uv, _MainTex_ST);
                float2 offset = abs(_MainTex_TexelSize.xy) * _Defocus;
                fixed4 sum = tex2D(_MainTex, uv) * .2;
                sum += tex2D(_MainTex, UnityStereoClamp(uv + float2(offset.x, 0), _MainTex_ST)) * .1;
                sum += tex2D(_MainTex, UnityStereoClamp(uv - float2(offset.x, 0), _MainTex_ST)) * .1;
                sum += tex2D(_MainTex, uv + float2(0, offset.y)) * .1;
                sum += tex2D(_MainTex, uv - float2(0, offset.y)) * .1;
                sum += tex2D(_MainTex, UnityStereoClamp(uv + offset * .7, _MainTex_ST)) * .1;
                sum += tex2D(_MainTex, UnityStereoClamp(uv - offset * .7, _MainTex_ST)) * .1;
                offset.y = -offset.y;
                sum += tex2D(_MainTex, UnityStereoClamp(uv + offset * .7, _MainTex_ST)) * .1;
                sum += tex2D(_MainTex, UnityStereoClamp(uv - offset * .7, _MainTex_ST)) * .1;
                return sum;
            }
            ENDCG
        }
    }
}

Shader "FYP2/TaiChi White Cloth"
{
    Properties
    {
        _MainTex("Original fabric detail",2D)="white"{}
        _BumpMap("Fabric normal",2D)="bump"{}
        _BumpScale("Normal strength",Range(0,1))=.5
        _Color("White linen",Color)=(.96,.965,.94,1)
    }
    SubShader
    {
        Tags {"RenderType"="Opaque"}
        LOD 250
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        #include "UnityStandardUtils.cginc"
        sampler2D _MainTex,_BumpMap;
        fixed4 _Color;half _BumpScale;
        struct Input{float2 uv_MainTex;float2 uv_BumpMap;};
        void surf(Input IN,inout SurfaceOutputStandard o)
        {
            fixed3 detail=tex2D(_MainTex,IN.uv_MainTex).rgb;
            half luminance=dot(detail,half3(.2126,.7152,.0722));
            o.Albedo=lerp(.72,.96,saturate(luminance/.75))*_Color.rgb;
            o.Normal=UnpackScaleNormal(tex2D(_BumpMap,IN.uv_BumpMap),_BumpScale);
            o.Smoothness=.18;o.Metallic=0;o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Standard"
}

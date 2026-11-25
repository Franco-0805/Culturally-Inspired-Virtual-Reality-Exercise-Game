Shader "Cultural Roaming/Refectory Two Sided" {
Properties {
_Color ("Tint",Color)=(1,1,1,1)
_MainTex ("Color",2D)="white"{}
_Glossiness ("Smoothness",Range(0,1))=.2
}
SubShader {
Tags {"RenderType"="Opaque"}
Cull Off
CGPROGRAM
#pragma surface surf Standard fullforwardshadows
#pragma target 3.0
sampler2D _MainTex;
fixed4 _Color;
half _Glossiness;
struct Input {float2 uv_MainTex; float facing : VFACE;};
void surf(Input IN,inout SurfaceOutputStandard o){
o.Albedo=tex2D(_MainTex,IN.uv_MainTex).rgb*_Color.rgb;
o.Normal=float3(0,0,IN.facing>=0?1:-1);
o.Smoothness=_Glossiness;
}
ENDCG
}
Fallback "Diffuse"
}

Shader "Cultural Roaming/Bamboo Foliage" {
Properties{_MainTex("Colour and cutout",2D)="white"{} _BumpMap("Normal",2D)="bump"{} _Cutoff("Cutout",Range(0,1))=.4}
SubShader{Tags{"RenderType"="TransparentCutout" "Queue"="AlphaTest"} Cull Off
CGPROGRAM
#pragma surface surf Standard alphatest:_Cutoff addshadow
#pragma target 3.0
sampler2D _MainTex,_BumpMap;struct Input{float2 uv_MainTex;};
void surf(Input IN,inout SurfaceOutputStandard o){fixed4 c=tex2D(_MainTex,IN.uv_MainTex);o.Albedo=c.rgb;o.Alpha=c.a;o.Normal=UnpackNormal(tex2D(_BumpMap,IN.uv_MainTex));o.Smoothness=.1;}
ENDCG
}FallBack "Transparent/Cutout/Diffuse"
}

Shader "Cultural Roaming/Garden Window" {
Properties { _MainTex("Wood colour",2D)="white"{} _Mask("Cutout mask",2D)="white"{} _Cutoff("Cutout",Range(0,1))=.4 }
SubShader { Tags {"RenderType"="TransparentCutout" "Queue"="AlphaTest"} Cull Off
CGPROGRAM
#pragma surface surf Standard alphatest:_Cutoff addshadow
#pragma target 3.0
sampler2D _MainTex,_Mask;
struct Input {float2 uv_MainTex;float2 uv_Mask;};
void surf(Input IN,inout SurfaceOutputStandard o){o.Albedo=tex2D(_MainTex,IN.uv_MainTex).rgb;o.Alpha=1-tex2D(_Mask,IN.uv_Mask).r;o.Smoothness=.15;}
ENDCG
} FallBack "Transparent/Cutout/Diffuse"
}

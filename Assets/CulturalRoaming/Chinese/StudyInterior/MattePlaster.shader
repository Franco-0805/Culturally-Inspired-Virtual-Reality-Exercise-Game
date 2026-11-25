Shader "Cultural Roaming/Study Matte Plaster" {
Properties{_Color("Warm lime plaster",Color)=(.69,.66,.58,1)}
SubShader{Tags{"RenderType"="Opaque"} Cull Off
CGPROGRAM
#pragma surface surf Standard fullforwardshadows
#pragma target 3.0
fixed4 _Color;struct Input{float3 worldPos;float facing:VFACE;};
float hash(float3 p){return frac(sin(dot(p,float3(127.1,311.7,74.7)))*43758.5453);}
void surf(Input IN,inout SurfaceOutputStandard o){float broad=sin(IN.worldPos.x*1.3+IN.worldPos.z*.6)*sin(IN.worldPos.y*1.8)*.014;float grain=(hash(floor(IN.worldPos*170))-.5)*.018;o.Albedo=_Color.rgb*(1+broad+grain);o.Smoothness=.035;o.Normal=float3(0,0,IN.facing>=0?1:-1);}
ENDCG
}Fallback "Diffuse"
}

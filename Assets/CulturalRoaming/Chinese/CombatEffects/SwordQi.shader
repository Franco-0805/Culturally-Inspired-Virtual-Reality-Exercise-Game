Shader "CulturalRoaming/SwordQi" {
 Properties { _MainTex ("Texture",2D)="white"{} }
 SubShader {Tags {"Queue"="Transparent" "RenderType"="Transparent"} Blend SrcAlpha One Cull Off ZWrite Off
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct input {float4 vertex:POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;};
 struct output {float4 position:SV_POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;};
 output vert(input v){output o;o.position=UnityObjectToClipPos(v.vertex);o.color=v.color;o.uv=v.uv;return o;}
 sampler2D _MainTex;
 fixed4 frag(output i):SV_Target {return i.color*tex2D(_MainTex,i.uv);}
 ENDCG }
 }
}

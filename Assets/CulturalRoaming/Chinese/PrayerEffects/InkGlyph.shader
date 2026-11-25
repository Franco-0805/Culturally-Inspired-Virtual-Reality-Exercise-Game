Shader "Cultural Roaming/Golden Ink Glyphs" {
 Properties { _MainTex ("Script reference", 2D) = "white" {} _Color ("Ink color", Color) = (1,0.77,0.34,0.9) }
 SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" } Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex; float4 _MainTex_ST; fixed4 _Color;
 struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; }; struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
 v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=TRANSFORM_TEX(v.uv,_MainTex);return o;}
 fixed4 frag(v2f i):SV_Target { fixed3 c=tex2D(_MainTex,i.uv).rgb; float ink=1.0-dot(c,fixed3(.299,.587,.114)); return fixed4(_Color.rgb,_Color.a*smoothstep(.12,.68,ink)); }
 ENDCG } } }

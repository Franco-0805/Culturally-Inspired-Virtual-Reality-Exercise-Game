Shader "Cultural Roaming/Chinese Exit Portal"
{
    Properties { _Color("Portal tint",Color)=(.48,.16,.95,.48) }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
            v2f vert(appdata v){v2f o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
            fixed4 frag(v2f i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p=i.uv;float t=_Time.y;
                float ceiling=1-.13*pow(abs(p.x*2-1),5);
                float border=min(min(p.x,1-p.x),min(p.y,ceiling-p.y));
                float mask=smoothstep(0,.025,border);
                float ripple=sin(p.y*25+sin(p.x*14+t*.65)*2.4-t*1.1);
                float swirl=sin(length((p-float2(.5,.52))*float2(1,1.35))*34-t*1.6+sin(p.x*12+p.y*9+t*.6));
                float mist=.5+.25*ripple+.25*swirl;
                float rim=exp(-max(0,border)*23);
                float3 col=lerp(float3(.17,.055,.42),_Color.rgb,mist)+float3(.4,.15,.5)*rim;
                float alpha=mask*(_Color.a+mist*.13+rim*.2);
                return fixed4(col,alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}

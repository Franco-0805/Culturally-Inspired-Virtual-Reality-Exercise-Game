Shader "Cultural Roaming/Moon Surface"
{
    Properties { _Color("Moon tint",Color)=(0.91,0.94,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct appdata { float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 normal:TEXCOORD1;float3 world:TEXCOORD2; };
            v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.normal=UnityObjectToWorldNormal(v.normal);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;return o;}
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
            fixed4 frag(v2f i):SV_Target
            {
                float maria=noise(i.uv*12)*.6+noise(i.uv*27)*.28+noise(i.uv*65)*.12;
                float limb=lerp(.6,1,sqrt(saturate(dot(normalize(i.normal),normalize(_WorldSpaceCameraPos-i.world)))));
                return fixed4(_Color.rgb*lerp(.58,1.18,smoothstep(.24,.78,maria))*limb,1);
            }
            ENDCG
        }
    }
}

Shader "Cultural Roaming/Prayer Ghost"
{
    Properties { _Aligned ("Hand aligned", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Input {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output {
                float4 pos : SV_POSITION;
                half rim : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Output vert(Input v)
            {
                Output o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 eye = normalize(UnityWorldSpaceViewDir(mul(unity_ObjectToWorld, v.vertex).xyz));
                o.rim = 1 - saturate(dot(UnityObjectToWorldNormal(v.normal), eye));
                return o;
            }
            half _Aligned;
            half4 frag(Output i) : SV_Target
            {
                half3 waiting = half3(1,.78+.18*i.rim,.32+.35*i.rim);
                half3 ready = half3(.23,.96,.58) + .26*i.rim;
                return half4(lerp(waiting,ready,_Aligned),.28 + .54*i.rim*i.rim + .12*_Aligned);
            }
            ENDCG
        }
    }
}

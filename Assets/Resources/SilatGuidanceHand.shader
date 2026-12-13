Shader "CulturalPark/Silat Guidance Hand"
{
    Properties
    {
        _Tint ("Guide Tint", Color) = (.25,.75,1,.54)
    }

    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "IgnoreProjector"="True" }
        // Mirroring reverses the original triangles' winding.
        Cull Front
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            float4x4 _PracticeFromCoach;
            float4x4 _NormalFromCoach;
            fixed4 _Tint;

            struct Input
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 forearm : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float2 forearm : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Input input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.world = mul(_PracticeFromCoach, mul(unity_ObjectToWorld, input.vertex)).xyz;
                output.position = UnityWorldToClipPos(output.world);
                output.normal = mul((float3x3)_NormalFromCoach, UnityObjectToWorldNormal(input.normal));
                output.forearm = input.forearm;
                return output;
            }

            fixed4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                if (input.forearm.y < .5) clip(.10 - input.forearm.x);
                float forearmFade = 1.0 - smoothstep(.29, .48, input.forearm.x);
                clip(forearmFade - .015);
                float3 normal = normalize(input.normal);
                float3 viewDirection = normalize(UnityWorldSpaceViewDir(input.world));
                float rim = pow(1.0 - saturate(dot(normal, viewDirection)), 2.8);
                float light = .65 + .22 * saturate(dot(normal, normalize(float3(.35, .8, -.5))));
                fixed3 color = lerp(_Tint.rgb * light, saturate(_Tint.rgb + .33), rim);
                return fixed4(color, _Tint.a * (.81 + rim * .19) * forearmFade);
            }
            ENDCG
        }
    }
}

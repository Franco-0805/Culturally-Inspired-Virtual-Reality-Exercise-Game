Shader "FYP2/LanternNightSky"
{
    Properties
    {
        _MoonTex ("NASA lunar albedo", 2D) = "white" {}
        _MoonDirection ("Moon direction", Vector) = (.29,.53,.80,0)
        _MoonRadius ("Apparent radius in degrees", Range(1,10)) = 5.5
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _MoonTex;
            float4 _MoonDirection;
            float _MoonRadius;
            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 position : SV_POSITION; float3 direction : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata v)
            {
                v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.position = UnityObjectToClipPos(v.vertex); o.direction = v.vertex.xyz; return o;
            }
            float hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            half4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.direction);
                float3 color = lerp(float3(.055,.092,.16), float3(.008,.018,.050), saturate(d.y*1.35));
                #ifndef UNITY_COLORSPACE_GAMMA
                color = GammaToLinearSpace(color);
                #endif
                // Fixed points on the celestial sphere: no translation parallax in VR.
                float2 grid = float2(atan2(d.x,d.z), asin(d.y))*12;
                float2 cell = floor(grid);
                float seed = hash(cell);
                float2 center = .15 + .7*float2(hash(cell+17.3),hash(cell+49.7));
                float dist = length(frac(grid)-center);
                float aa = max(length(fwidth(grid)), .002);
                float star = step(.965,seed)*(1-smoothstep(.013,.013+aa,dist))*smoothstep(.05,.22,d.y);
                color += star*lerp(float3(.45,.55,.78),float3(.8,.78,.65),hash(cell+81));
                float3 moon = normalize(_MoonDirection.xyz);
                float radius = sin(radians(_MoonRadius));
                float3 right = normalize(cross(float3(0,1,0),moon));
                float3 up = cross(moon,right);
                float2 p = float2(dot(d,right),dot(d,up))/radius;
                float r2 = dot(p,p);
                float aaMoon = max(fwidth(r2),.0001);
                float disk = (1-smoothstep(1-aaMoon,1+aaMoon,r2))*step(0,dot(d,moon));
                float nz = sqrt(saturate(1-r2));
                float2 uv = float2(atan2(p.x,nz)/(2*UNITY_PI)+.5, asin(clamp(p.y,-1,1))/UNITY_PI+.5);
                float3 albedo = tex2D(_MoonTex,uv).rgb;
                float shade = .72+.28*saturate(dot(float3(p,nz),normalize(float3(-.23,.18,1))));
                float3 lunar = albedo*1.65*shade*float3(1,.96,.86);
                float angular = acos(clamp(dot(d,moon),-1,1))/radians(_MoonRadius);
                color += exp(-max(0,angular-1)*4)*.012*float3(.75,.83,1)*step(1,angular);
                return half4(lerp(color,lunar,disk),1);
            }
            ENDCG
        }
    }
    Fallback Off
}

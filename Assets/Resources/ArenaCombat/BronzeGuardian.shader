Shader "Cultural Roaming/Bronze Guardian"
{
    Properties
    {
        _Color ("Impact tint", Color) = (1,1,1,1)
        _Glow ("Core light", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "UnityImageBasedLighting.cginc"
            struct Input {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
                float3 surface : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output {
                float4 pos : SV_POSITION;
                half metal : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float3 worldPosition : TEXCOORD2;
                float3 surface : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Output vert(Input v)
            {
                Output o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.worldPosition = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.metal = v.color.r;
                o.surface = v.surface;
                return o;
            }
            half4 _Color;
            half _Glow;

            float Hash(float3 p)
            {
                p = frac(p * .1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Grain(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3 - 2 * f);
                float a = lerp(Hash(i), Hash(i + float3(1,0,0)), f.x);
                float b = lerp(Hash(i + float3(0,1,0)), Hash(i + float3(1,1,0)), f.x);
                float c = lerp(Hash(i + float3(0,0,1)), Hash(i + float3(1,0,1)), f.x);
                float d = lerp(Hash(i + float3(0,1,1)), Hash(i + 1), f.x);
                return lerp(lerp(a,b,f.y),lerp(c,d,f.y),f.z);
            }
            half3 BronzeReflection(half3 normal, half3 view, half roughness, half3 tint, half day)
            {
                Unity_GlossyEnvironmentData gloss = UnityGlossyEnvironmentSetup(1 - roughness, view, normal, tint);
                half3 direction = gloss.reflUVW;
                half3 probe = Unity_GlossyEnvironment(UNITY_PASS_TEXCUBE(unity_SpecCube0), unity_SpecCube0_HDR, gloss);
                half sky = smoothstep(-.16,.47,direction.y);
                half3 ground = lerp(half3(.025,.014,.010),half3(.14,.081,.037),day);
                half3 skyColor = lerp(half3(.10,.20,.38),half3(.55,.68,.80),day);
                half3 reflected = lerp(ground,skyColor,sky) + min(probe,2) * lerp(.15,.6,day);

                // Two broad reflections represent the open sky and the light over the arena deck.
                // The low-frequency layer also works on a track with no baked reflection probe.
                half upper = pow(saturate(dot(direction,half3(-.62,.70,.35))),lerp(19,5,roughness));
                half warm = pow(saturate(dot(direction,half3(.77,.59,-.24))),lerp(24,7,roughness));
                reflected += skyColor * (1.32 * upper);
                reflected += half3(1,.61,.27) * (warm * lerp(1.26,.82,day));
                half grazing = 1-saturate(dot(normal,view));
                half fresnel = grazing*grazing*grazing*grazing*grazing;
                return reflected * lerp(tint,half3(.92,.83,.71),fresnel);
            }

            half4 frag(Output i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 n = normalize(i.normal);
                half3 v = normalize(UnityWorldSpaceViewDir(i.worldPosition));
                half3 l = normalize(UnityWorldSpaceLightDir(i.worldPosition) + half3(.001,.001,.001));
                half3 fill = half3(-.61,.47,-.45);
                half key = saturate(dot(n,l));
                half rim = 1-saturate(dot(n,v));
                half3 sunlight = min(_LightColor0.rgb,2);
                half day = smoothstep(.12,.72,sunlight.g);
                half cloth = step(.42,i.metal);
                half copper = step(.12,i.metal);
                half recess = step(.25,i.metal);
                half eyes = step(.34,i.metal)*(1-cloth);
                half wear = lerp(.5, Grain(i.surface*31), 1-saturate(length(fwidth(i.surface*31))));

                half3 color;
                if (cloth > .5)
                {
                    half3 textile = half3(.52,.31,.10);
                    textile = lerp(textile,half3(.241,.132,.067),smoothstep(.48,.575,i.metal));
                    textile = lerp(textile,half3(.65,.538,.378),smoothstep(.58,.67,i.metal));
                    textile = lerp(textile,half3(.139,.095,.057),smoothstep(.69,.77,i.metal));
                    textile = lerp(textile,half3(.65,.39,.133),smoothstep(.79,.87,i.metal));
                    float3 threads = i.surface * float3(120,164,120);
                    half3 textileDetail = cos(threads * 6.283185) * (1-smoothstep(.25,.65,fwidth(threads)));
                    half weave = (textileDetail.x*textileDetail.y + textileDetail.z*textileDetail.y) * .035;
                    half3 fabricLight = half3(.34,.28,.22) + sunlight*(.66*key) +
                        half3(.30,.23,.15)*saturate(dot(n,fill));
                    color = textile*(.88 + .17*wear + weave)*fabricLight;
                    color += textile*(.06*rim*rim);
                }
                else
                {
                    half grain = lerp(.5, Grain(i.surface*180), 1-saturate(length(fwidth(i.surface*180))));
                    half patina = smoothstep(.38,.81,wear*.83+.17*grain);
                    half roughness = lerp(.29,.63,patina) + .13*recess;
                    half3 tint = lerp(half3(.23,.19,.11),half3(.82,.48,.205),copper);
                    tint = lerp(tint,half3(.21,.32,.205),patina*.73);
                    tint *= lerp(1,.51,recess);
                    half3 diffuse = lerp(half3(.035,.042,.033),half3(.225,.102,.035),copper);
                    diffuse = lerp(diffuse,half3(.055,.073,.047),patina*.68) * lerp(1,.63,recess);
                    half3 metalLight = half3(.32,.29,.27) + sunlight*(.34*key);
                    color = diffuse*metalLight + BronzeReflection(n,v,roughness,tint,day);
                    half highlight = pow(saturate(dot(n,normalize(l+v))),lerp(92,20,roughness));
                    color += sunlight*tint*highlight*(.27*key);
                    color *= .94 + .12*grain;
                    // Recessed pupils remain dark cast bronze beneath the eyelids.
                    color *= lerp(1,.32,eyes);
                }
                half thread = smoothstep(.81,.89,i.metal);
                color += half3(1,.56,.18) * (eyes*(.008 + .055*saturate(_Glow-.4)) + thread*.21*_Glow);
                return half4(color * _Color.rgb,1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}

Shader "FYP2/Forest Foliage"
{
    Properties { _MainTex("Leaves",2D)="white"{} _BumpMap("Normal",2D)="bump"{} _Color("Tint",Color)=(1,1,1,1) _Cutoff("Cutout",Range(0,1))=.42 }
    SubShader
    {
        Tags {"Queue"="AlphaTest" "RenderType"="TransparentCutout"} LOD 200 Cull Off
        CGPROGRAM
        #pragma surface surf Standard alphatest:_Cutoff addshadow fullforwardshadows
        #pragma target 3.0
        #pragma multi_compile_instancing
        sampler2D _MainTex,_BumpMap;fixed4 _Color;
        struct Input {float2 uv_MainTex;};
        void surf(Input IN,inout SurfaceOutputStandard o){fixed4 c=tex2D(_MainTex,IN.uv_MainTex)*_Color;o.Albedo=c.rgb;o.Alpha=c.a;o.Normal=UnpackNormal(tex2D(_BumpMap,IN.uv_MainTex));o.Smoothness=.12;}
        ENDCG
    }
    FallBack "Transparent/Cutout/Diffuse"
}

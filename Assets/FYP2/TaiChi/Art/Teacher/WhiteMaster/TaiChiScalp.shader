Shader "FYP2/TaiChi Scalp"
{
    SubShader
    {
        Tags {"RenderType"="Opaque"}
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0
        struct Input{float4 scalpColor;};
        void vert(inout appdata_full v,out Input o){UNITY_INITIALIZE_OUTPUT(Input,o);o.scalpColor=v.color;}
        void surf(Input IN,inout SurfaceOutputStandard o){o.Albedo=IN.scalpColor.rgb;o.Smoothness=.22;o.Metallic=0;o.Alpha=1;}
        ENDCG
    }
    Fallback "Standard"
}

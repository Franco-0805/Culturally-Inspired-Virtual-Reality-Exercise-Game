Shader "Cultural Roaming/Generals Unlit Two Sided" {
Properties { _MainTex ("Texture", 2D) = "white" {} }
SubShader { Tags { "RenderType"="Opaque" } Cull Off Pass { SetTexture [_MainTex] { combine texture } } }
}

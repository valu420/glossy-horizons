Shader "GlossyHorizons/EV_Particula"
{
    Properties
    {
        _MainTex ("Textura", 2D) = "white" {}
        _Tint ("Tinte", Color) = (1,1,1,1)
        [Enum(Alpha,10,Aditivo,1)] _DstB ("Mezcla", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha [_DstB]
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _Tint;
            struct appdata { float4 v : POSITION; float2 uv : TEXCOORD0; float4 col : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 col : COLOR; };
            v2f vert (appdata a) { v2f o; o.pos = UnityObjectToClipPos(a.v); o.uv = a.uv; o.col = a.col; return o; }
            fixed4 frag (v2f i) : SV_Target { fixed4 t = tex2D(_MainTex, i.uv); return t * i.col * _Tint; }
            ENDCG
        }
    }
}

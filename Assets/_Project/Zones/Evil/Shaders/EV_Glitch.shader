Shader "GlossyHorizons/EV_Glitch"
{
    Properties
    {
        _MainTex ("Textura", 2D) = "white" {}
        _Tint ("Tinte", Color) = (1,1,1,1)
        _Brillo ("Brillo", Float) = 1.1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _Tint; float _Brillo; float _EVCorrupcion;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
            float hash (float n) { return frac(sin(n) * 43758.5453); }
            fixed4 frag (v2f i) : SV_Target
            {
                float c = saturate(_EVCorrupcion);
                float t = floor(_Time.y * 8.0);
                float banda = floor(i.uv.y * 18.0);
                float activa = step(0.86, hash(banda * 3.1 + t)) * c;
                float2 uv = i.uv; uv.x += activa * (hash(banda + t) - 0.5) * 0.12;
                float2 sep = float2(0.006 * c, 0);
                float r = tex2D(_MainTex, uv + sep).r;
                float g = tex2D(_MainTex, uv).g;
                float b = tex2D(_MainTex, uv - sep).b;
                float a = tex2D(_MainTex, uv).a;
                float3 col = float3(r, g, b) * _Tint.rgb * _Brillo;
                col += activa * float3(0.5, 0.0, 0.4);
                return fixed4(col, a * _Tint.a);
            }
            ENDCG
        }
    }
}

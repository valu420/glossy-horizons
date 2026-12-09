Shader "GlossyHorizons/DA_Agua"
{
    Properties
    {
        _Profundo ("Color profundo", Color) = (0.01, 0.10, 0.15, 1)
        _Claro ("Color claro", Color) = (0.08, 0.62, 0.72, 1)
        _Brillo ("Color de destellos", Color) = (0.7, 1, 0.95, 1)
        _Escala ("Escala de ondas", Float) = 0.4
        _Vel ("Velocidad", Float) = 0.35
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
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; };
            float4 _Profundo, _Claro, _Brillo; float _Escala, _Vel; float _DANivel;
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
            float alt (float2 p, float t)
            {
                return sin(p.x * 1.7 + t * 1.1) + sin(p.y * 2.3 - t * 0.9) + sin((p.x + p.y) * 1.1 + t * 0.7) + sin((p.x - p.y) * 2.9 - t * 1.3);
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float t = _Time.y * _Vel * 3.0;
                float2 p = i.wp.xz * _Escala;
                float e = 0.05;
                float h0 = alt(p, t), hx = alt(p + float2(e, 0), t), hz = alt(p + float2(0, e), t);
                float3 n = normalize(float3(-(hx - h0) / e * 0.05, 1.0, -(hz - h0) / e * 0.05));
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                float fres = pow(1.0 - saturate(dot(n, v)), 3.0);
                float3 col = lerp(_Profundo.rgb, _Claro.rgb, saturate(0.10 + fres * 0.9 + h0 * 0.025));
                float3 l = normalize(float3(0.3, 0.8, 0.2));
                float spec = pow(saturate(dot(reflect(-l, n), v)), 80.0);
                float sp = pow(saturate(sin(p.x * 9.0 + t * 3.0) * sin(p.y * 8.0 - t * 2.3)), 14.0);
                col += _Brillo.rgb * (spec * 0.9 + sp * 0.55);
                col *= clamp(max(_DANivel, 0.35), 0.35, 1.3);
                return fixed4(col, lerp(0.86, 0.97, fres));
            }
            ENDCG
        }
    }
}

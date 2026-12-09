Shader "GlossyHorizons/EV_Agua"
{
    Properties
    {
        _Profundo ("Color profundo", Color) = (0.10, 0.0, 0.02, 1)
        _Claro ("Color claro", Color) = (0.62, 0.03, 0.07, 1)
        _Brillo ("Color de destellos", Color) = (1, 0.45, 0.40, 1)
        _Normal ("Ondas (normal)", 2D) = "gray" {}
        _Caustica ("Caustica", 2D) = "black" {}
        _Escala ("Escala de ondas", Float) = 0.12
        _Vel ("Velocidad", Float) = 0.30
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
            float4 _Profundo, _Claro, _Brillo; float _Escala, _Vel;
            sampler2D _Normal, _Caustica;
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
            // entorno rojo: gradiente de oficina y paneles de luz del techo vistos en el reflejo
            float3 cielo (float3 r, float3 wp)
            {
                float3 c = lerp(float3(0.05, 0.004, 0.02), float3(0.40, 0.035, 0.085), saturate(r.y * 1.4 + 0.25));
                if (r.y > 0.12)
                {
                    float2 p = wp.xz + r.xz / r.y * 4.2; float2 f = frac(p / 7.0);
                    float pan = smoothstep(0.15, 0.22, f.x) * smoothstep(0.85, 0.78, f.x) * smoothstep(0.25, 0.32, f.y) * smoothstep(0.75, 0.68, f.y);
                    c = lerp(c, float3(1.0, 0.25, 0.32), pan * saturate(r.y * 3.0));
                }
                return c;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float t = _Time.y * _Vel;
                float2 uv = i.wp.xz * _Escala;
                float3 a = tex2D(_Normal, uv + float2(t * 0.06, t * 0.04)).rgb * 2 - 1;
                float3 b = tex2D(_Normal, uv * 1.9 + float2(-t * 0.05, t * 0.07)).rgb * 2 - 1;
                float2 g = a.xy + b.xy * 0.6;
                float3 n = normalize(float3(g.x * 0.30, 1.0, g.y * 0.30));
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                if (v.y < 0) n.y = -n.y;
                float ndv = saturate(dot(n, v));
                float fres = saturate((0.04 + 0.96 * pow(1.0 - ndv, 5.0)) * 1.6 + 0.05);
                float3 refl = reflect(-v, n);
                float3 env = cielo(refl, i.wp);
                float3 body = lerp(_Profundo.rgb, _Claro.rgb, 0.15 + 0.5 * ndv * ndv);
                float caus = tex2D(_Caustica, uv * 0.9 + float2(t * 0.03, -t * 0.02)).r * tex2D(_Caustica, uv * 1.4 + float2(-t * 0.025, t * 0.03)).r;
                body += _Brillo.rgb * caus * 1.1 * ndv;
                float3 l = normalize(float3(0.3, 0.8, 0.2));
                float spec = pow(saturate(dot(reflect(-l, n), v)), 160.0) * 1.6;
                float3 col = lerp(body, env, fres) + _Brillo.rgb * spec;
                return fixed4(col, saturate(lerp(0.55, 0.95, fres) + spec));
            }
            ENDCG
        }
    }
}

// Holograma de Dark Aero (el pez koi gigante del cielo).
// Aditivo y sin luces: se ve como luz proyectada, no como un objeto.
//   - borde brillante (Fresnel) y centro casi transparente
//   - lineas de escaneo que recorren el cuerpo, y lineas finas fijas como una pantalla
//   - manchas de koi que cambian de color (naranja -> cian)
//   - nado: el cuerpo ondula hacia la cola y las aletas se mecen (el mesh guarda el peso en el color de vertice)
//   - parpadeo y glitch (bandas que se desplazan) controlados por PezHologramaGigante
Shader "GlossyHorizons/DA_Holograma"
{
    Properties
    {
        _ColorA ("Color del cuerpo", Color) = (1, 0.42, 0.06, 1)
        _ColorB ("Color del borde", Color) = (0.1, 0.9, 1, 1)
        _Intensidad ("Intensidad (activa el bloom)", Range(0.5, 5)) = 2.2
        _Alfa ("Opacidad", Range(0, 1)) = 0.6
        _Fresnel ("Fuerza del borde", Range(0.3, 6)) = 1.6
        _Escaneo ("Bandas de escaneo", Float) = 14
        _VelEscaneo ("Velocidad del escaneo", Float) = 0.35
        _Lineas ("Lineas finas", Float) = 90
        _Ondulacion ("Ondulacion del nado", Float) = 0.1
        _Frecuencia ("Frecuencia de la ola", Float) = 7
        _VelNado ("Velocidad del nado", Float) = 2.1
        _Parpadeo ("Parpadeo (0-1)", Range(0, 1)) = 0
        _Glitch ("Glitch (0-1)", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _ColorA, _ColorB;
            float _Intensidad, _Alfa, _Fresnel, _Escaneo, _VelEscaneo, _Lineas, _Ondulacion, _Frecuencia, _VelNado, _Parpadeo, _Glitch;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 wpos : TEXCOORD0; float3 wnor : TEXCOORD1; float3 opos : TEXCOORD2; float4 col : COLOR; float2 uv : TEXCOORD3; };

            float hash(float n) { return frac(sin(n) * 43758.5453); }

            v2f vert (appdata v)
            {
                v2f o;
                float3 p = v.vertex.xyz;
                float t = _Time.y;
                float fase = p.z * _Frecuencia - t * _VelNado;
                p.x += sin(fase) * _Ondulacion * v.color.g;                        // cuerpo y cola
                p.x += sin(fase + 1.3) * _Ondulacion * 0.8 * v.color.r;            // aletas
                p.y += sin(fase * 0.7 + 0.6) * _Ondulacion * 0.35 * v.color.r;
                // glitch: bandas horizontales que saltan de lado
                float banda = step(0.82, hash(floor(p.y * 26.0 + t * 9.0)));
                p.x += banda * _Glitch * (hash(floor(t * 14.0)) - 0.5) * 0.12;
                o.opos = p;
                o.pos = UnityObjectToClipPos(float4(p, 1));
                o.wpos = mul(unity_ObjectToWorld, float4(p, 1)).xyz;
                o.wnor = UnityObjectToWorldNormal(v.normal);
                o.col = v.color; o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 V = normalize(_WorldSpaceCameraPos - i.wpos);
                float3 N = normalize(i.wnor);
                float borde = pow(1.0 - saturate(abs(dot(N, V))), _Fresnel);
                float esAleta = i.col.b;

                // escaneo: una banda de luz que recorre el pez de la cabeza a la cola
                float escaneo = 0.5 + 0.5 * sin(i.opos.z * _Escaneo - _Time.y * _VelEscaneo * 6.2832);
                escaneo = pow(escaneo, 3.0);
                float lineas = 0.72 + 0.28 * step(0.5, frac(i.opos.y * _Lineas + _Time.y * 0.6));
                float rayos = lerp(1.0, 0.55 + 0.45 * sin(i.uv.y * 70.0), esAleta);     // las aletas tienen rayos

                // manchas de koi
                float m = sin(i.opos.z * 12.0 + sin(i.opos.y * 22.0) * 1.8) * sin(i.opos.x * 20.0 + i.opos.z * 8.0);
                float mancha = smoothstep(0.35, 0.75, m);

                float mezcla = saturate(borde * 1.1 + mancha * 0.5 + escaneo * 0.25);
                float3 col = lerp(_ColorA.rgb, _ColorB.rgb, mezcla) * _Intensidad;
                col += escaneo * 0.5 * _ColorB.rgb;

                float parp = 1.0 - _Parpadeo * step(0.5, hash(floor(_Time.y * 22.0)));
                float respira = 0.97 + 0.03 * sin(_Time.y * 2.5);
                float alfa = _Alfa * (0.22 + 0.78 * borde + 0.30 * escaneo) * lineas * rayos * parp * respira;
                alfa *= lerp(1.0, 0.7, esAleta);
                return fixed4(col, saturate(alfa));
            }
            ENDCG
        }
    }
}

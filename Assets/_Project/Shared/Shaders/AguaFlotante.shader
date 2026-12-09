// Agua flotando en el aire (mariposario): gotas grandes de agua que ondulan como líquido en gravedad cero.
//   - Vértices: la superficie se deforma con ondas suaves que viajan (varía por gota según su posición).
//   - Se ve líquida: borde brillante (Fresnel), reflejo del cielo, destello del sol y luz que juega por dentro.
Shader "Glossy/AguaFlotante"
{
    Properties
    {
        _Color ("Color del agua", Color) = (0.55, 0.9, 1, 1)
        _Opacidad ("Opacidad", Range(0, 1)) = 0.3
        _Borde ("Brillo del borde", Range(0, 3)) = 1.3
        _Ondas ("Tamaño de las ondas", Range(0, 0.4)) = 0.12
        _Frecuencia ("Frecuencia de las ondas", Float) = 2.6
        _Velocidad ("Velocidad", Float) = 1.1
        _Destello ("Destello del sol", Range(0, 4)) = 2
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color; half _Opacidad, _Borde, _Destello; float _Ondas, _Frecuencia, _Velocidad;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct V { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float fog : TEXCOORD2; };

            float Onda(float3 p, float fase)
            {
                float t = _Time.y * _Velocidad + fase, f = _Frecuencia;
                return sin(dot(p, float3(0.9, 0.4, 0.2)) * f + t * 1.3) * 0.5
                     + sin(dot(p, float3(-0.3, 0.8, 0.5)) * f * 1.7 + t * 1.9) * 0.3
                     + sin(dot(p, float3(0.4, -0.2, 0.9)) * f * 2.9 - t * 2.6) * 0.2;
            }

            V vert (A v)
            {
                V o;
                float3 centro = TransformObjectToWorld(float3(0, 0, 0));
                float fase = dot(centro, float3(1.3, 0.7, 2.1));                  // cada gota ondula distinto
                float3 p = v.positionOS.xyz, n = normalize(v.normalOS);
                float3 t1 = normalize(cross(n, abs(n.y) < 0.95 ? float3(0, 1, 0) : float3(1, 0, 0)));
                float3 t2 = cross(n, t1);
                const float e = 0.03;
                float3 p0 = p + n * (_Ondas * Onda(p, fase));
                float3 p1 = (p + t1 * e) + n * (_Ondas * Onda(p + t1 * e, fase));
                float3 p2 = (p + t2 * e) + n * (_Ondas * Onda(p + t2 * e, fase));
                float3 nn = normalize(cross(p1 - p0, p2 - p0));
                if (dot(nn, n) < 0) nn = -nn;
                VertexPositionInputs pi = GetVertexPositionInputs(p0);
                o.positionCS = pi.positionCS; o.positionWS = pi.positionWS;
                o.normalWS = TransformObjectToWorldNormal(nn);
                o.fog = ComputeFogFactor(pi.positionCS.z);
                return o;
            }

            half4 frag (V i) : SV_Target
            {
                float3 n = SafeNormalize(i.normalWS);
                float3 vista = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half nv = saturate(dot(n, vista));
                half fresnel = pow(1 - nv, 2.5);
                half3 reflejo = GlossyEnvironmentReflection(reflect(-vista, n), 0.03, 1);
                Light sol = GetMainLight();
                half destello = pow(saturate(dot(reflect(-vista, n), sol.direction)), 140) * _Destello;
                half suave = pow(saturate(dot(reflect(-vista, n), sol.direction)), 12) * 0.25;
                // luz que juega por dentro (cáusticas)
                float3 w = i.positionWS * 3.0;
                float t = _Time.y * 0.8;
                half causticas = saturate(sin(w.x + sin(w.y * 1.3 + t)) * sin(w.z * 1.1 + sin(w.x * 0.7 - t * 1.2)));
                causticas = pow(causticas, 4) * 0.5;
                half3 c = _Color.rgb * (0.35 + causticas) + reflejo * (0.25 + fresnel * _Borde) + sol.color * (destello + suave);
                half a = _Opacidad * (0.45 + causticas) + fresnel * 0.75 + destello;
                c = MixFog(c, i.fog);
                return half4(min(c, 4), saturate(a));
            }
            ENDHLSL
        }
    }
}

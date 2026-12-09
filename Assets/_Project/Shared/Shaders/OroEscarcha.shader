// Oro con escarcha (Mariposa Dorada): oro pulido que brilla siempre (no depende de que haya reflejos en la escena)
// con escarcha dorada: miles de puntitos que destellan según desde dónde se mire y titilan al moverse.
//   - Reflejo falso: cielo claro arriba, oro hondo abajo, franja brillante en el horizonte, borde (Fresnel) luminoso.
//   - Escarcha: el espacio se divide en celditas; cada una tiene una "lentejuela" con su propia orientación que
//     destella cuando refleja la luz hacia la cámara.
Shader "Glossy/OroEscarcha"
{
    Properties
    {
        _ColorOscuro ("Oro hondo", Color) = (0.42, 0.22, 0.02, 1)
        _ColorClaro ("Oro claro", Color) = (1, 0.82, 0.35, 1)
        _ColorBrillo ("Brillo", Color) = (1, 0.97, 0.82, 1)
        _Escarcha ("Densidad de la escarcha", Float) = 90
        _Intensidad ("Fuerza de la escarcha", Range(0, 6)) = 3
        _Emision ("Luz propia", Range(0, 1)) = 0.22
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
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
                half4 _ColorOscuro, _ColorClaro, _ColorBrillo; float _Escarcha; half _Intensidad, _Emision;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct V { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionOS : TEXCOORD2; float fog : TEXCOORD3; };

            float3 hash3(float3 p)
            {
                p = float3(dot(p, float3(127.1, 311.7, 74.7)), dot(p, float3(269.5, 183.3, 246.1)), dot(p, float3(113.5, 271.9, 124.6)));
                return frac(sin(p) * 43758.5453);
            }

            V vert (A v)
            {
                V o; VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS; o.positionWS = p.positionWS; o.positionOS = v.positionOS.xyz;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fog = ComputeFogFactor(p.positionCS.z); return o;
            }

            half4 frag (V i, bool frente : SV_IsFrontFace) : SV_Target
            {
                float3 n = SafeNormalize(i.normalWS) * (frente ? 1 : -1);
                float3 vista = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float nv = saturate(dot(n, vista));
                float3 r = reflect(-vista, n);
                Light sol = GetMainLight();

                // reflejo falso de oro
                half3 env = lerp(_ColorOscuro.rgb, _ColorClaro.rgb, saturate(r.y * 0.6 + 0.55));
                env += _ColorBrillo.rgb * pow(1 - abs(r.y), 6) * 0.55;
                half fres = pow(1 - nv, 3);
                half3 col = lerp(env, _ColorBrillo.rgb, fres * 0.55);
                half luz = saturate(dot(n, sol.direction)) * 0.45 + 0.6;
                col *= luz;
                col += sol.color * pow(saturate(dot(r, sol.direction)), 70) * 2.2;

                // escarcha: lentejuelas en el espacio del objeto (se mueven con la mariposa) que destellan
                float3 celda = floor(i.positionOS * _Escarcha);
                float3 h = hash3(celda);
                float3 dir = normalize(h * 2 - 1);
                float3 medio = normalize(vista + sol.direction);
                half destello = pow(saturate(dot(dir, medio)), 60);
                half titila = 0.5 + 0.5 * sin(_Time.y * (3 + h.x * 6) + h.y * 30);
                destello *= step(0.55, h.z) * (0.6 + 0.4 * titila);
                col += _ColorBrillo.rgb * destello * _Intensidad;
                // escarcha suave también en la sombra (oro que "chispea" desde cualquier ángulo)
                col += _ColorClaro.rgb * step(0.985, frac(h.x * 13 + _Time.y * 0.35 * (0.5 + h.y))) * 0.6;

                col += _ColorClaro.rgb * _Emision;
                col = MixFog(col, i.fog);
                return half4(min(col, 6), 1);
            }
            ENDHLSL
        }
    }
}

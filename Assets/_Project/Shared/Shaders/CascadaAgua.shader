// Cascada: lámina de agua que cae. Usa las UV de la malla: U a lo ancho, V a lo largo de la caída (0 = arriba).
//   - Hilos de agua que bajan a distintas velocidades (ruido por columnas), más rápidos abajo (aceleran al caer).
//   - Espuma blanca en el labio de arriba y donde golpea el pozo; bordes laterales que se deshilachan.
//   - Brillo del borde (Fresnel) y destello del sol.
Shader "Glossy/CascadaAgua"
{
    Properties
    {
        _Color ("Color del agua", Color) = (0.62, 0.88, 1, 1)
        _Opacidad ("Opacidad", Range(0, 1)) = 0.6
        _Velocidad ("Velocidad", Float) = 1.4
        _Hilos ("Cantidad de hilos", Float) = 26
        _Espuma ("Espuma", Range(0, 2)) = 1
        _Borde ("Brillo del borde", Range(0, 2)) = 0.7
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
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
                half4 _Color; half _Opacidad, _Espuma, _Borde; float _Velocidad, _Hilos;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; float fog : TEXCOORD3; };

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float ruido(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }

            V vert (A v)
            {
                V o; VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS; o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv; o.fog = ComputeFogFactor(p.positionCS.z); return o;
            }

            half4 frag (V i, bool frente : SV_IsFrontFace) : SV_Target
            {
                float u = i.uv.x, v = i.uv.y, t = _Time.y * _Velocidad;
                // el agua acelera al caer: el recorrido crece más rápido abajo
                float caida = v + v * v * 0.8;
                float col = u * _Hilos;
                float velCol = 0.8 + hash(float2(floor(col), 3.1)) * 0.6;
                float hilo = ruido(float2(col * 1.0, caida * 3.0 - t * velCol * 3.0));
                float fino = ruido(float2(u * _Hilos * 3.3, caida * 9.0 - t * velCol * 6.0));
                float vetas = saturate(hilo * 0.7 + fino * 0.5);
                vetas = smoothstep(0.35, 0.95, vetas);
                // espuma: arriba (labio) y abajo (golpe contra el pozo), con ruido que se mueve
                float espumaArriba = (1 - smoothstep(0.0, 0.08, v)) * (0.6 + 0.4 * ruido(float2(u * 20, t * 2)));
                float espumaAbajo = smoothstep(0.78, 1.0, v) * (0.5 + 0.5 * ruido(float2(u * 14, v * 10 - t * 4)));
                float espuma = saturate((espumaArriba + espumaAbajo) * _Espuma);
                // bordes laterales que se deshilachan
                float borde = min(u, 1 - u);
                float flecos = smoothstep(0.0, 0.12 + 0.06 * ruido(float2(v * 8 - t * 2, u * 5)), borde);

                float3 n = SafeNormalize(i.normalWS) * (frente ? 1 : -1);
                float3 vista = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half fresnel = pow(1 - saturate(abs(dot(n, vista))), 3);
                Light sol = GetMainLight();
                half destello = pow(saturate(dot(reflect(-vista, n), sol.direction)), 40) * vetas * 1.2;

                half3 c = _Color.rgb * (0.7 + 0.6 * vetas) + espuma * 0.9 + fresnel * _Borde + sol.color * destello;
                half a = (_Opacidad * (0.35 + 0.75 * vetas) + espuma * 0.8 + fresnel * 0.3) * flecos;
                c = MixFog(c, i.fog);
                return half4(min(c, 4), saturate(a));
            }
            ENDHLSL
        }
    }
}

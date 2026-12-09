// Pantalla LED del letrero del mariposario: el texto (tira blanca sobre transparente) se desplaza hacia la izquierda
// sobre un fondo azul con aurora aqua que se mueve; puntitos de LED, línea de brillo que barre y destello en el texto.
// UV de la pantalla: U a lo ancho (0 izquierda), V a lo alto.
Shader "Glossy/LetreroLED"
{
    Properties
    {
        _Texto ("Tira de texto (alfa)", 2D) = "black" {}
        _Repetir ("Ancho visible de la tira (0..1)", Float) = 0.25
        _Velocidad ("Velocidad del texto", Float) = 0.035
        _ColorTexto ("Color del texto", Color) = (0.85, 1, 1, 1)
        _ColorFondo ("Fondo", Color) = (0.02, 0.16, 0.45, 1)
        _ColorAurora ("Aurora", Color) = (0.1, 0.9, 0.95, 1)
        _Brillo ("Brillo", Range(0, 4)) = 1.6
        _Puntos ("Puntos de LED (por alto)", Float) = 46
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Texto); SAMPLER(sampler_Texto);
            CBUFFER_START(UnityPerMaterial)
                float4 _Texto_ST; float _Repetir, _Velocidad, _Puntos; half4 _ColorTexto, _ColorFondo, _ColorAurora; half _Brillo;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };
            V vert (A v) { V o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.uv = v.uv; o.fog = ComputeFogFactor(o.positionCS.z); return o; }

            half4 frag (V i) : SV_Target
            {
                float t = _Time.y;
                float2 uv = i.uv;
                // texto que corre hacia la izquierda
                float2 tu = float2(uv.x * _Repetir + t * _Velocidad, uv.y);
                half texto = SAMPLE_TEXTURE2D(_Texto, sampler_Texto, tu).a;
                // resplandor del texto (muestras alrededor)
                half halo = 0;
                [unroll] for (int k = -2; k <= 2; k++)
                    halo += SAMPLE_TEXTURE2D(_Texto, sampler_Texto, tu + float2(k * 0.0012, 0)).a
                          + SAMPLE_TEXTURE2D(_Texto, sampler_Texto, tu + float2(0, k * 0.04)).a;
                halo = saturate(halo / 10.0);
                // fondo: degradé azul + aurora que ondula
                float onda = sin(uv.x * 6.0 + t * 0.6) * 0.18 + sin(uv.x * 13.0 - t * 1.1) * 0.06;
                half aurora = exp(-pow((uv.y - 0.5 - onda) * 4.0, 2)) * (0.55 + 0.45 * sin(uv.x * 3.0 - t * 0.4));
                half3 fondo = lerp(_ColorFondo.rgb * 0.6, _ColorFondo.rgb * 1.3, uv.y) + _ColorAurora.rgb * aurora * 0.35;
                // barrido de brillo
                half barrido = smoothstep(0.08, 0.0, abs(frac(uv.x * 0.5 - t * 0.12) - 0.5) - 0.42) * 0.25;
                half3 c = fondo + _ColorAurora.rgb * halo * 0.6 + _ColorTexto.rgb * texto * 1.4 + barrido;
                // puntitos de LED
                float2 celda = frac(float2(uv.x * _Puntos * 4.3, uv.y * _Puntos)) - 0.5;
                half led = 0.72 + 0.28 * smoothstep(0.5, 0.2, length(celda));
                c *= led * _Brillo;
                // borde un poco más oscuro (vidrio de la pantalla)
                float b = min(min(uv.x, 1 - uv.x) * 4.3, min(uv.y, 1 - uv.y));
                c *= 0.75 + 0.25 * smoothstep(0.0, 0.08, b);
                c = MixFog(c, i.fog);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}

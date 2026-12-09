// Orbe de cristal brillante (estilo botón "Web 2.0"): borde oscuro, cuerpo con degradado y reflejos blancos.
// Usa un matcap: la textura (RGB = cuerpo en grises, A = reflejos) se mira según hacia dónde apunta la superficie
// respecto a la cámara, así el brillo grande siempre queda arriba aunque la esfera gire.
Shader "Glossy/OrbeCristal"
{
    Properties
    {
        [NoScaleOffset] _Matcap ("Matcap (RGB cuerpo, A reflejos)", 2D) = "white" {}
        _Tint ("Color del cristal", Color) = (0.0, 0.82, 0.10, 1)
        _Cuerpo ("Brillo del cuerpo", Range(0, 3)) = 1.25
        _Reflejo ("Brillo de los reflejos", Range(0, 3)) = 0.8
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "OrbeCristal"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Matcap); SAMPLER(sampler_Matcap);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Cuerpo;
                half _Reflejo;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(i.normalOS);
                float3 nVS = mul((float3x3)UNITY_MATRIX_V, nWS);
                o.uv = nVS.xy * 0.5 + 0.5;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 m = SAMPLE_TEXTURE2D(_Matcap, sampler_Matcap, i.uv);
                half3 c = _Tint.rgb * m.rgb * _Cuerpo + m.a * _Reflejo;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}

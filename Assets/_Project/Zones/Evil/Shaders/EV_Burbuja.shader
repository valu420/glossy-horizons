Shader "GlossyHorizons/EV_Burbuja"
{
    Properties
    {
        _Tint ("Tinte", Color) = (0.90, 0.05, 0.08, 1)
        _Rim ("Borde", Float) = 2.2
        _Alpha ("Transparencia base", Float) = 0.14
        _Irid ("Irisado", Float) = 0.75
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Tint; float _Rim, _Alpha, _Irid;
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 wp : TEXCOORD1; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.n = UnityObjectToWorldNormal(v.normal); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                float fres = pow(1.0 - saturate(dot(n, v)), _Rim);
                float k1 = 0.5 + 0.5 * cos(6.2831 * (fres * 1.2 + n.y * 0.4 + _Time.y * 0.05)); float k2 = 0.5 + 0.5 * cos(6.2831 * (fres * 0.9 - n.x * 0.3 + _Time.y * 0.04 + 0.4));
                float3 irid = float3(0.95, 0.06 + 0.28 * k1, 0.10 + 0.22 * k2);
                float3 col = lerp(_Tint.rgb, irid, saturate(_Irid * (0.25 + fres)));
                float3 l = normalize(float3(-0.4, 0.8, 0.3));
                float spec = pow(saturate(dot(reflect(-l, n), v)), 70.0);
                float spec2 = pow(saturate(dot(reflect(-normalize(float3(0.5, 0.3, -0.6)), n), v)), 40.0) * 0.35;
                col += (spec + spec2);
                float a = saturate(_Alpha + fres * 0.75 + spec + spec2);
                return fixed4(col, a);
            }
            ENDCG
        }
    }
}

using UnityEngine;

namespace GlossyHorizons.Evil
{
    /// <summary>Luz de oficina roja y opaca que parpadea o se apaga por momentos (panel emisivo + Light opcional).</summary>
    public class LuzParpadeante : MonoBehaviour
    {
        public Light luz;
        public Renderer panel;
        public Color colorEmision = new Color(0.78f, 0.035f, 0.08f);
        public float fuerza = 1.2f;
        public float agitacion = 1f;     // 0 = estable
        public static float Multiplicador = 1.6f;   // brillo global de las luces de oficina
        float baseLuz, semilla;
        MaterialPropertyBlock bloque;

        void Start()
        {
            semilla = Random.value * 100f; bloque = new MaterialPropertyBlock();
            if (luz != null) baseLuz = luz.intensity;
        }

        void Update()
        {
            float f = 1f;
            if (agitacion > 0f)
            {
                float n = Mathf.PerlinNoise(Time.time * 6f * agitacion, semilla);
                if (n < 0.22f) f = 0.1f; else if (n < 0.35f) f = 0.55f;
            }
            f *= 0.93f + 0.07f * Mathf.Sin(Time.time * 50f + semilla);
            if (luz != null) luz.intensity = baseLuz * Multiplicador * f;
            if (panel != null)
            {
                bloque.SetColor("_EmissionColor", colorEmision * fuerza * Mathf.Lerp(1f, Multiplicador, 0.5f) * f);
                panel.SetPropertyBlock(bloque);
            }
        }
    }
}

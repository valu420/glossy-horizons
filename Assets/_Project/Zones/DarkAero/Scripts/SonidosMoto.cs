using UnityEngine;

namespace GlossyHorizons.DarkAero
{
    /// <summary>
    /// Sonidos de la moto generados por código (no necesitan archivos):
    ///   - Rugido: bucle grave del motor (explosiones del cilindro + armónicos); se acelera con el pitch.
    ///   - Arranque: el motor despierta y acelera al subirse.
    ///   - Apagado: baja de vueltas al bajarse.
    ///   - Derrape: chirrido de llanta al frenar fuerte con Espacio.
    /// </summary>
    public static class SonidosMoto
    {
        const int F = 44100;
        static AudioClip rugido, arranque, apagado, derrape;

        public static AudioClip Rugido => rugido ??= CrearRugido();
        public static AudioClip Arranque => arranque ??= CrearArranque();
        public static AudioClip Apagado => apagado ??= CrearApagado();
        public static AudioClip Derrape => derrape ??= CrearDerrape();

        // motor: pulso de explosión a "hz" con armónicos y un poco de ruido; fase continua para poder variar la frecuencia
        static float Motor(ref float fase, float hz, float t, System.Random r)
        {
            fase += hz / F; if (fase > 1f) fase -= 1f;
            float pulso = Mathf.Exp(-fase * 9f);                                    // golpe de cada explosión
            float tono = Mathf.Sin(2f * Mathf.PI * fase) * 0.6f + Mathf.Sin(4f * Mathf.PI * fase) * 0.3f + Mathf.Sin(6f * Mathf.PI * fase) * 0.15f;
            float ruido = (float)(r.NextDouble() * 2 - 1);
            return tono * 0.55f + pulso * 0.5f + ruido * pulso * 0.25f;
        }

        static AudioClip Clip(string nombre, float[] b, float vol)
        {
            float max = 0f; foreach (var v in b) max = Mathf.Max(max, Mathf.Abs(v));
            if (max > 0f) for (int i = 0; i < b.Length; i++) b[i] *= vol / max;
            var c = AudioClip.Create(nombre, b.Length, 1, F, false);
            c.SetData(b, 0);
            return c;
        }

        static AudioClip CrearRugido()
        {
            // 1 s exacto a 42 Hz: el bucle cierra sin chasquido
            var b = new float[F]; var r = new System.Random(7); float fase = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)F;
                b[i] = Motor(ref fase, 42f, t, r) * (0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 3f * t));
            }
            // filtro suave (quita lo áspero)
            for (int i = 1; i < b.Length; i++) b[i] = b[i - 1] * 0.55f + b[i] * 0.45f;
            return Clip("Moto_Rugido", b, 0.8f);
        }

        static AudioClip CrearArranque()
        {
            var b = new float[(int)(1.3f * F)]; var r = new System.Random(3); float fase = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)F;
                // arranque: tose, sube de vueltas (rrrRRRM) y se asienta
                float hz = t < 0.25f ? 18f + t * 60f : t < 0.7f ? Mathf.Lerp(33f, 95f, (t - 0.25f) / 0.45f) : Mathf.Lerp(95f, 45f, Mathf.Clamp01((t - 0.7f) / 0.5f));
                float env = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((1.3f - t) / 0.35f);
                b[i] = Motor(ref fase, hz, t, r) * env;
            }
            for (int i = 1; i < b.Length; i++) b[i] = b[i - 1] * 0.5f + b[i] * 0.5f;
            return Clip("Moto_Arranque", b, 0.85f);
        }

        static AudioClip CrearApagado()
        {
            var b = new float[(int)(0.9f * F)]; var r = new System.Random(5); float fase = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)F;
                float hz = Mathf.Lerp(45f, 12f, t / 0.9f);
                float env = Mathf.Clamp01(t / 0.03f) * Mathf.Pow(1f - t / 0.9f, 1.5f);
                b[i] = Motor(ref fase, hz, t, r) * env;
            }
            for (int i = 1; i < b.Length; i++) b[i] = b[i - 1] * 0.5f + b[i] * 0.5f;
            return Clip("Moto_Apagado", b, 0.7f);
        }

        static AudioClip CrearDerrape()
        {
            var b = new float[(int)(0.7f * F)]; var r = new System.Random(11); float lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)F;
                float ruido = (float)(r.NextDouble() * 2 - 1);
                lp = lp * 0.7f + ruido * 0.3f;
                float chirrido = Mathf.Sin(2f * Mathf.PI * (1450f + 120f * Mathf.Sin(t * 37f)) * t);
                float env = Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((0.7f - t) / 0.3f);
                b[i] = (chirrido * 0.35f + (ruido - lp) * 0.65f) * env;
            }
            return Clip("Moto_Derrape", b, 0.6f);
        }
    }
}

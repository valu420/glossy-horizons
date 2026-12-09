using UnityEngine;

namespace GlossyHorizons.Evil
{
    /// <summary>
    /// Sonidos del minijuego "Limpia el sistema", generados por código (no necesitan archivos):
    ///   - Obtener: campanita brillante que sube, al atrapar una ventana emergente.
    ///   - Trampa: zumbido de error que baja, cuando la ventana era una trampa y se multiplica.
    ///   - Completo: fanfarria corta al cerrar todas las ventanas.
    /// Suenan en 2D (se oyen igual en toda la zona) desde un objeto oculto que se crea solo.
    /// </summary>
    public static class SonidosEvil
    {
        const int Frecuencia = 44100;
        static AudioClip obtener, trampa, completo;
        static AudioSource fuente;

        public static void Obtener() => Tocar(obtener ??= CrearObtener(), 0.75f);
        public static void Trampa() => Tocar(trampa ??= CrearTrampa(), 0.55f);
        public static void Completo() => Tocar(completo ??= CrearCompleto(), 0.8f);

        static void Tocar(AudioClip clip, float volumen)
        {
            if (fuente == null)
            {
                var go = new GameObject("SonidosEvil") { hideFlags = HideFlags.HideInHierarchy };
                fuente = go.AddComponent<AudioSource>();
                fuente.playOnAwake = false; fuente.spatialBlend = 0f;
            }
            fuente.PlayOneShot(clip, volumen);
        }

        // nota con armónicos que se apaga sola
        static void Nota(float[] buf, float inicio, float hz, float dur, float vol, float caida)
        {
            int a = (int)(inicio * Frecuencia), n = (int)(dur * Frecuencia);
            for (int i = 0; i < n && a + i < buf.Length; i++)
            {
                float t = i / (float)Frecuencia;
                float env = Mathf.Min(1f, t / 0.004f) * Mathf.Exp(-t * caida);
                float s = Mathf.Sin(2f * Mathf.PI * hz * t) + 0.35f * Mathf.Sin(4f * Mathf.PI * hz * t) + 0.12f * Mathf.Sin(6f * Mathf.PI * hz * t);
                buf[a + i] += s * env * vol;
            }
        }

        static AudioClip Clip(string nombre, float[] buf)
        {
            float max = 0f; foreach (var v in buf) max = Mathf.Max(max, Mathf.Abs(v));
            if (max > 0.95f) for (int i = 0; i < buf.Length; i++) buf[i] *= 0.95f / max;
            var c = AudioClip.Create(nombre, buf.Length, 1, Frecuencia, false);
            c.SetData(buf, 0);
            return c;
        }

        static AudioClip CrearObtener()
        {
            var b = new float[(int)(0.75f * Frecuencia)];
            float[] notas = { 1318.5f, 1661.2f, 1975.5f, 2637f };          // Mi, Sol#, Si, Mi (sube)
            for (int i = 0; i < notas.Length; i++) Nota(b, i * 0.055f, notas[i], 0.55f, 0.32f, 7f);
            // destello: un brillo muy agudo que tintinea al final
            Nota(b, 0.22f, 3951f, 0.4f, 0.1f, 10f);
            Nota(b, 0.27f, 5274f, 0.35f, 0.06f, 12f);
            return Clip("Evil_Obtener", b);
        }

        static AudioClip CrearTrampa()
        {
            var b = new float[(int)(0.5f * Frecuencia)];
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Frecuencia;
                float hz = Mathf.Lerp(420f, 180f, t / 0.5f);
                float cuadrada = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * hz * t)) * 0.5f + Mathf.Sign(Mathf.Sin(2f * Mathf.PI * hz * 1.01f * t)) * 0.5f;
                float temblor = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 22f * t);
                float env = Mathf.Min(1f, t / 0.01f) * Mathf.Clamp01((0.5f - t) / 0.12f);
                b[i] = cuadrada * temblor * env * 0.22f;
            }
            return Clip("Evil_Trampa", b);
        }

        static AudioClip CrearCompleto()
        {
            var b = new float[(int)(1.6f * Frecuencia)];
            float[] notas = { 523.3f, 659.3f, 784f, 1046.5f };                // Do, Mi, Sol, Do (arpegio)
            for (int i = 0; i < notas.Length; i++) Nota(b, i * 0.12f, notas[i], 1.2f, 0.3f, 3.2f);
            Nota(b, 0.5f, 1318.5f, 1.1f, 0.18f, 2.6f);
            Nota(b, 0.5f, 1568f, 1.1f, 0.14f, 2.6f);
            Nota(b, 0.62f, 2093f, 0.9f, 0.08f, 4f);
            return Clip("Evil_Completo", b);
        }
    }
}

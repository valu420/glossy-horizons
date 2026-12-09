using UnityEngine;
using UnityEngine.InputSystem;

namespace GlossyHorizons.DarkAero
{
    /// <summary>
    /// Sonido de Dark Aero: musica ambiental, ruido de ciudad y efectos (orbe, final). M silencia/activa la musica.
    /// </summary>
    public class AmbienteSonoro : MonoBehaviour
    {
        public AudioClip musica, ciudad, orbe, final;
        [Range(0, 1)] public float volumenMusica = 0.32f;
        [Range(0, 1)] public float volumenCiudad = 0.25f;
        [Range(0, 1)] public float volumenEfectos = 0.8f;

        static AmbienteSonoro instancia;
        AudioSource srcMusica, srcCiudad, srcEfectos;
        bool musicaOn = true;

        void Awake()
        {
            instancia = this;
            srcMusica = Crear(musica, volumenMusica, true);
            srcCiudad = Crear(ciudad, volumenCiudad, true);
            srcEfectos = Crear(null, volumenEfectos, false);
        }

        void OnDestroy() { if (instancia == this) instancia = null; }

        AudioSource Crear(AudioClip clip, float vol, bool bucle)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clip; s.volume = vol; s.loop = bucle; s.spatialBlend = 0f; s.playOnAwake = false;
            if (clip != null && bucle) s.Play();
            return s;
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k != null && k.mKey.wasPressedThisFrame)
            {
                musicaOn = !musicaOn;
                if (srcMusica != null) srcMusica.mute = !musicaOn;
            }
        }

        public static void Orbe(int n = 0) { if (instancia != null && instancia.orbe != null) { instancia.srcEfectos.pitch = 0.9f + 0.07f * Mathf.Clamp(n, 0, 10); instancia.srcEfectos.PlayOneShot(instancia.orbe, 0.9f); } }
        public static void Final() { if (instancia != null && instancia.final != null) { instancia.srcEfectos.pitch = 1f; instancia.srcEfectos.PlayOneShot(instancia.final, 1f); } }
    }
}

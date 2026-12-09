using UnityEngine;

namespace GlossyHorizons.DarkAero
{
    /// <summary>Letrero de neon: pulsa y parpadea de vez en cuando. Funciona con TextMesh.</summary>
    public class LetreroNeon : MonoBehaviour
    {
        public Color color = new Color(0.35f, 1f, 0.5f);
        public float pulso = 0.25f;
        public float velocidad = 1.6f;
        public bool parpadea = true;

        TextMesh texto;
        float fase, proxParpadeo, finParpadeo;

        void Start()
        {
            texto = GetComponent<TextMesh>();
            fase = Random.value * 6.28f;
            proxParpadeo = Time.time + Random.Range(3f, 9f);
        }

        void Update()
        {
            if (texto == null) return;
            float a = 1f - pulso + pulso * (0.5f + 0.5f * Mathf.Sin(Time.time * velocidad + fase));
            if (parpadea)
            {
                if (Time.time > proxParpadeo) { finParpadeo = Time.time + 0.18f; proxParpadeo = Time.time + Random.Range(4f, 11f); }
                if (Time.time < finParpadeo && Random.value < 0.6f) a *= 0.15f;
            }
            a *= Mathf.Min(1f, CiudadIluminada.Nivel);
            texto.color = new Color(color.r * a, color.g * a, color.b * a, 1f);
        }
    }
}

using UnityEngine;

namespace GlossyHorizons.Evil
{
    /// <summary>Letrero de gel: flota apenas y respira de brillo, como los neones del Lobby.</summary>
    public class LetreroGel : MonoBehaviour
    {
        public Renderer lienzo;
        public float amplitud = 0.06f, velocidad = 1.1f, brilloMin = 1.0f, brilloMax = 1.3f;
        Vector3 origen; float fase; MaterialPropertyBlock bloque;

        void Start() { origen = transform.position; fase = Random.value * 6.28f; bloque = new MaterialPropertyBlock(); }

        void Update()
        {
            float t = Time.time * velocidad + fase;
            transform.position = origen + Vector3.up * Mathf.Sin(t) * amplitud;
            if (lienzo == null) return;
            float b = Mathf.Lerp(brilloMin, brilloMax, 0.5f + 0.5f * Mathf.Sin(t * 1.7f));
            lienzo.GetPropertyBlock(bloque);
            bloque.SetColor("_Tint", new Color(b, b, b, 1f));
            lienzo.SetPropertyBlock(bloque);
        }
    }
}

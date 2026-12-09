using UnityEngine;

namespace GlossyHorizons.Evil
{
    /// <summary>Burbuja estilo Frutiger Aero: flota, se mece y se desplaza apenas.</summary>
    public class BurbujaFlotante : MonoBehaviour
    {
        public float amplitud = 0.25f, velocidad = 0.5f, deriva = 0.6f;
        Vector3 origen; float fase;

        void Start() { origen = transform.position; fase = Random.value * 6.28f; }

        void Update()
        {
            float t = Time.time * velocidad + fase;
            transform.position = origen + new Vector3(Mathf.Sin(t * 0.7f) * deriva, Mathf.Sin(t) * amplitud, Mathf.Cos(t * 0.6f) * deriva);
            transform.Rotate(0, 6f * Time.deltaTime, 0, Space.World);
        }
    }
}

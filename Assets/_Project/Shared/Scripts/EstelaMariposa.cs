// Estela ondulada de una mariposa: varias cintas (TrailRenderer) cuyos puntos de salida oscilan alrededor de la
// mariposa, así al avanzar dibujan olas que se cruzan y se entrelazan (como las ondas de luz del estilo Frutiger).
// La arma LookFrutiger.Mariposario (editor); cada cinta es un hijo con su TrailRenderer.
using UnityEngine;

public class EstelaMariposa : MonoBehaviour
{
    [System.Serializable]
    public class Cinta
    {
        public Transform punto;
        public Vector3 base_;                 // posición de reposo (local a la mariposa)
        public float amplitudLado = 0.1f;     // oscilación a los lados
        public float amplitudAlto = 0.05f;    // oscilación arriba/abajo
        public float frecuencia = 6f;         // radianes por segundo
        public float fase;
        public bool helice;                   // gira en espiral (lado y alto desfasados 90°)
    }

    public Cinta[] cintas = new Cinta[0];
    float desfase;

    void Start() => desfase = Random.value * 20f;

    void Update()
    {
        float t = Time.time + desfase;
        foreach (var c in cintas)
        {
            if (c == null || c.punto == null) continue;
            float a = t * c.frecuencia + c.fase;
            float lado = Mathf.Sin(a) * c.amplitudLado;
            float alto = (c.helice ? Mathf.Cos(a) : Mathf.Sin(a * 0.5f + 1.3f)) * c.amplitudAlto;
            c.punto.localPosition = c.base_ + new Vector3(lado, alto, 0f);
        }
    }
}

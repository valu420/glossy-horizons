using UnityEngine;

namespace GlossyHorizons.Evil
{
    /// <summary>Esqueleto de pez que nada en circulos dentro de una burbuja, ondulando la columna.</summary>
    public class PezEsqueleto : MonoBehaviour
    {
        public Transform[] columna;
        public float radioNado = 0.14f, velocidadNado = 1.2f, ondulacion = 10f, frecuencia = 5f, vertical = 0.04f;
        public bool escalaInicial = true;
        float ang, fase;

        void Start() { fase = Random.value * 6.28f; ang = fase; if (escalaInicial) { transform.localScale *= 1.4f; radioNado *= 1.15f; } }

        void Update()
        {
            ang += velocidadNado * Time.deltaTime;
            Vector3 p = new Vector3(Mathf.Cos(ang) * radioNado, Mathf.Sin(ang * 0.7f + fase) * vertical, Mathf.Sin(ang) * radioNado);
            Vector3 t = new Vector3(-Mathf.Sin(ang), 0f, Mathf.Cos(ang)) * Mathf.Sign(velocidadNado);
            transform.localPosition = p;
            transform.localRotation = Quaternion.LookRotation(t, Vector3.up);
            for (int i = 0; i < columna.Length; i++)
                if (columna[i] != null)
                    columna[i].localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * frecuencia - i * 0.55f + fase) * ondulacion, 0);
        }
    }
}

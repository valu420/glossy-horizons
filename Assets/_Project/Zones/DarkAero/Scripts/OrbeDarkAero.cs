using UnityEngine;

namespace GlossyHorizons.DarkAero
{
    /// <summary>
    /// Orbe coleccionable de la ciudad Dark Aero. Flota y gira; al tocarlo el jugador suma 1 al contador y se desvanece.
    /// Necesita un collider trigger en el mismo objeto (lo pone el constructor de la ciudad).
    /// </summary>
    public class OrbeDarkAero : MonoBehaviour
    {
        public Transform visual;
        public float amplitud = 0.18f;
        public float velocidadGiro = 70f;

        Vector3 posBase;
        float fase;
        bool tomada;
        float tFin;
        Vector3 escalaInicial;

        void Start()
        {
            if (visual == null) visual = transform;
            posBase = visual.localPosition;
            escalaInicial = visual.localScale;
            fase = Random.value * 6.28f;
        }

        void Update()
        {
            if (visual == null) return;
            if (!tomada)
            {
                visual.localPosition = posBase + Vector3.up * (Mathf.Sin(Time.time * 1.8f + fase) * amplitud);
                visual.Rotate(0f, velocidadGiro * Time.deltaTime, 0f, Space.World);
            }
            else
            {
                tFin += Time.deltaTime / 0.35f;
                visual.localScale = escalaInicial * Mathf.Lerp(1f, 2.2f, tFin);
                visual.Rotate(0f, 500f * Time.deltaTime, 0f, Space.World);
                if (tFin >= 1f) Destroy(gameObject);
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (tomada) return;
            if (other.GetComponentInParent<ControladorJugador>() == null) return;
            tomada = true;
            var col = GetComponent<Collider>(); if (col != null) col.enabled = false;
            var luz = GetComponentInChildren<Light>(); if (luz != null) luz.intensity *= 2.5f;
            ContadorOrbes.Recoger();
        }
    }
}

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
        public float radioIman = 5.5f;
        public float radioTomar = 1.4f;
        bool atraida;
        Transform jugadorT;
        MotoConducible moto;

        Vector3 posBase;
        float fase;
        bool tomada;
        float tFin;
        Vector3 escalaInicial;

        public static readonly System.Collections.Generic.List<OrbeDarkAero> activas = new System.Collections.Generic.List<OrbeDarkAero>();
        public bool Tomada => tomada;
        void OnEnable() { if (!activas.Contains(this)) activas.Add(this); }
        void OnDisable() { activas.Remove(this); }

        void Start()
        {
            if (visual == null) visual = transform;
            posBase = visual.localPosition;
            escalaInicial = visual.localScale;
            fase = Random.value * 6.28f;
            var cj = FindFirstObjectByType<ControladorJugador>(); if (cj != null) jugadorT = cj.transform;
            moto = FindFirstObjectByType<MotoConducible>();
        }

        bool Objetivo(out Vector3 pos, out float dist)
        {
            pos = Vector3.zero; dist = float.MaxValue;
            Vector3 o = visual != null ? visual.position : transform.position;
            if (jugadorT != null) { var p = jugadorT.position + Vector3.up * 0.9f; float d = Vector3.Distance(o, p); if (d < dist) { dist = d; pos = p; } }
            if (moto != null) { var p = moto.transform.position + Vector3.up * 0.9f; float d = Vector3.Distance(o, p); if (d < dist) { dist = d; pos = p; } }
            return dist < float.MaxValue;
        }

        void Update()
        {
            if (visual == null) return;
            if (!tomada && Objetivo(out var objPos, out var dist))
            {
                if (dist < radioIman) atraida = true;
                if (atraida)
                {
                    float vel = 3f + 14f * Mathf.Clamp01(1f - dist / radioIman);
                    visual.position = Vector3.MoveTowards(visual.position, objPos, vel * Time.deltaTime);
                    visual.Rotate(0f, velocidadGiro * 3f * Time.deltaTime, 0f, Space.World);
                    if (dist < radioTomar) Tomar();
                    return;
                }
            }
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
            Tomar();
        }

        void Tomar()
        {
            if (tomada) return;
            tomada = true;
            var col = GetComponent<Collider>(); if (col != null) col.enabled = false;
            var luz = GetComponentInChildren<Light>(); if (luz != null) luz.intensity *= 2.5f;
            ContadorOrbes.Recoger(visual != null ? visual.position : transform.position);
        }
    }
}

using UnityEngine;

namespace GlossyHorizons.Evil
{
    /// <summary>
    /// Ventana emergente flotante (pop-up estilo Windows XP/Vista). El jugador la cierra al acercarse.
    /// Si <see cref="esTrampa"/> es true, cerrarla genera mas ventanas en lugar de contarla.
    /// Necesita un Collider con "Is Trigger" activado.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class VentanaEmergente : MonoBehaviour
    {
        public bool esTrampa;
        public GameObject prefabTrampa;     // ventana que aparece al cerrar una trampa
        public int copiasTrampa = 2;
        public float flotacion = 0.15f;
        Vector3 origen;

        void Start()
        {
            origen = transform.position;
            var c = GetComponent<Collider>(); if (c != null) c.isTrigger = true;
        }

        void Update()
        {
            transform.position = origen + Vector3.up * (Mathf.Sin(Time.time * 1.6f + origen.x) * flotacion);
            // la ventana siempre mira al jugador (si hay camara)
            var cam = Camera.main;
            if (cam != null)
            {
                var dir = transform.position - cam.transform.position; dir.y = 0;
                if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(dir);
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<ControladorJugador>() == null) return;
            Cerrar();
        }

        void Cerrar()
        {
            if (esTrampa && prefabTrampa != null)
                for (int i = 0; i < copiasTrampa; i++)
                    Instantiate(prefabTrampa, origen + Random.insideUnitSphere * 4f + Vector3.up, Quaternion.identity, transform.parent);
            else
                LimpiezaSistema.VentanaCerrada();
            Destroy(gameObject);
        }
    }
}

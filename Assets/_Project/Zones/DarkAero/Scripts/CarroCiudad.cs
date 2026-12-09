using UnityEngine;

namespace GlossyHorizons.DarkAero
{
    /// <summary>Auto decorativo que recorre una ruta cerrada de la ciudad con colision: el jugador y la moto no lo atraviesan y el auto frena si los tiene delante o si hay otro carro adelante. Aparece y desaparece escalando.</summary>
    public class CarroCiudad : MonoBehaviour
    {
        public Vector3[] ruta;
        public float velocidad = 9f;
        public float inicio;   // fraccion 0..1 de la ruta donde arranca

        int destino;
        Vector3 escala0;
        float[] acumulada;
        float total;
        BoxCollider caja;
        float vel;
        public float distanciaFreno = 6f;

        void Start()
        {
            escala0 = transform.localScale;
            CrearColision();
            vel = velocidad;
            if (ruta == null || ruta.Length < 2) { enabled = false; return; }
            acumulada = new float[ruta.Length];
            for (int i = 1; i < ruta.Length; i++) { total += Vector3.Distance(ruta[i - 1], ruta[i]); acumulada[i] = total; }
            Colocar(Mathf.Clamp01(inicio) * total);
        }

        void CrearColision()
        {
            caja = GetComponent<BoxCollider>();
            if (caja == null) caja = gameObject.AddComponent<BoxCollider>();
            var rot = transform.rotation; transform.rotation = Quaternion.identity;
            Bounds b = default; bool primero = true;
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer) continue;
                if (primero) { b = r.bounds; primero = false; } else b.Encapsulate(r.bounds);
            }
            transform.rotation = rot;
            if (!primero)
            {
                caja.center = transform.InverseTransformPoint(b.center);
                var ls = transform.lossyScale;
                caja.size = new Vector3(b.size.x / Mathf.Max(0.0001f, ls.x), b.size.y / Mathf.Max(0.0001f, ls.y), b.size.z / Mathf.Max(0.0001f, ls.z));
            }
            var rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true; rb.useGravity = false;
        }

        bool ObstaculoAdelante()
        {
            if (caja == null) return false;
            var centro = transform.TransformPoint(caja.center);
            var mitad = Vector3.Scale(caja.size, transform.lossyScale) * 0.5f;
            mitad.x *= 0.95f; mitad.y *= 0.8f; mitad.z = 0.1f;
            if (!Physics.BoxCast(centro + transform.forward * (Vector3.Scale(caja.size, transform.lossyScale).z * 0.5f), mitad, transform.forward, out var hit, transform.rotation, distanciaFreno, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (hit.collider.transform.IsChildOf(transform)) return false;
            if (hit.collider.GetComponentInParent<ControladorJugador>() != null || hit.collider.GetComponentInParent<MotoConducible>() != null) return true;
            var otro = hit.collider.GetComponentInParent<CarroCiudad>();
            // frena detras de otro carro que va en el mismo sentido (los de sentido contrario se cruzan sin frenar)
            return otro != null && otro != this && Vector3.Dot(otro.transform.forward, transform.forward) > 0.5f;
        }

        float dist;
        void Colocar(float d)
        {
            dist = d;
            int i = 1; while (i < ruta.Length - 1 && acumulada[i] < d) i++;
            float seg = acumulada[i] - acumulada[i - 1];
            float t = seg > 0 ? (d - acumulada[i - 1]) / seg : 0f;
            Vector3 p = Vector3.Lerp(ruta[i - 1], ruta[i], t);
            Vector3 dir = ruta[i] - ruta[i - 1]; dir.y = 0;
            transform.position = p;
            if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 0.5f);
            float f = Mathf.Min(1f, Mathf.Min(d, total - d) / 6f);
            transform.localScale = escala0 * Mathf.SmoothStep(0f, 1f, f);
        }

        void Update()
        {
            float objetivo = ObstaculoAdelante() ? 0f : velocidad;
            vel = Mathf.MoveTowards(vel, objetivo, (objetivo < vel ? 25f : 8f) * Time.deltaTime);
            float d = dist + vel * Time.deltaTime;
            if (d >= total) { d -= total; transform.rotation = Quaternion.LookRotation(ruta[1] - ruta[0]); }
            Colocar(d);
        }
    }
}

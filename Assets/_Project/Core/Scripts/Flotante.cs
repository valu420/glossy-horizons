using UnityEngine;

namespace GlossyHorizons.Core
{
    /// <summary>
    /// Juguete de piscina con física: flota en AguaPiscina (sube y baja con las ondas), se endereza solo
    /// (pato, aro) y se puede empujar caminando contra él; la pelota además salta un poco al patearla.
    /// Al moverse deja ondas en el agua y al caer hace un chapoteo. No sale de la piscina (borde suave).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Flotante : MonoBehaviour
    {
        public float tamano = 0.45f;          // radio aproximado (m)
        public float flotacion = 2.2f;        // >1: flota (con 2 queda medio hundido)
        public float enderezar = 3f;          // 0 = puede girar libre (pelota)
        public float empuje = 4.5f;           // velocidad máxima a la que lo lleva el jugador al empujarlo
        public float patada = 0f;             // impulso hacia arriba al empujarlo (pelota)
        public float margenBorde = 0.6f;

        Rigidbody rb;
        static CharacterController jugador;
        static Vector3 jugadorAntes, velJugador;
        static int frameJugador = -1;
        float siguienteOnda, siguienteAnillo;
        Collider[] cols;
        bool ignorando;
        bool mojadoAntes, tocandoAntes;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            cols = GetComponentsInChildren<Collider>();
        }

        /// <summary>El jugador no choca "duro" con el juguete: lo empuja este script (como algo que flota).</summary>
        void NoChocarConJugador()
        {
            if (ignorando || jugador == null) return;
            foreach (var c in cols) if (c != null) Physics.IgnoreCollision(jugador, c, true);
            ignorando = true;
        }

        /// <summary>Distancia horizontal del jugador a la superficie del juguete (sirve para cualquier forma).</summary>
        float DistanciaJugador(Vector3 pj, out Vector3 dir)
        {
            float mejor = float.MaxValue; dir = Vector3.zero;
            foreach (var c in cols)
            {
                if (c == null) continue;
                var q = c.ClosestPoint(new Vector3(pj.x, c.bounds.center.y, pj.z));
                var d = q - pj; d.y = 0f;
                if (d.magnitude < mejor) { mejor = d.magnitude; dir = d; }
            }
            var centro = rb.worldCenterOfMass - pj; centro.y = 0f;
            dir = centro.sqrMagnitude > 1e-4f ? centro.normalized : (dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.forward);
            return mejor;
        }

        static void SeguirJugador()
        {
            if (frameJugador == Time.frameCount) return;
            frameJugador = Time.frameCount;
            if (jugador == null) { jugador = FindAnyObjectByType<CharacterController>(); if (jugador != null) jugadorAntes = jugador.transform.position; return; }
            var p = jugador.transform.position;
            velJugador = (p - jugadorAntes) / Mathf.Max(1e-4f, Time.deltaTime);
            jugadorAntes = p;
        }

        void Update() { SeguirJugador(); }

        void FixedUpdate()
        {
            var agua = AguaPiscina.Instancia;
            var pos = rb.worldCenterOfMass;
            float sumergido = 0f;
            if (agua != null && agua.Dentro(pos))
            {
                float nivel = agua.Altura(pos);
                sumergido = Mathf.Clamp01((nivel - (pos.y - tamano)) / (2f * tamano));
                if (sumergido > 0f)
                {
                    rb.AddForce(Vector3.up * (-Physics.gravity.y) * flotacion * sumergido, ForceMode.Acceleration);
                    // el agua frena (más hundido, más freno) y lo arrastra un poco con las ondas
                    // el agua frena: casi sin rebote al subir y bajar, se desliza despacio y deja de girar
                    var v = rb.linearVelocity;
                    float freno = Mathf.Max(sumergido, 0.4f);
                    rb.AddForce(new Vector3(-v.x * 0.55f, -v.y * 4f, -v.z * 0.55f) * freno, ForceMode.Acceleration);
                    rb.AddTorque(-rb.angularVelocity * 1.4f * freno, ForceMode.Acceleration);
                    if (enderezar > 0f)
                    {
                        var eje = Vector3.Cross(transform.up, Vector3.up);
                        rb.AddTorque(eje * enderezar * 6f * freno, ForceMode.Acceleration);
                    }
                    // borde suave: no se sale de la piscina
                    var d = pos - agua.transform.position; d.y = 0f;
                    float r = agua.radio - margenBorde - tamano;
                    if (d.magnitude > r) rb.AddForce(-d.normalized * (d.magnitude - r) * 12f, ForceMode.Acceleration);

                    float rapidez = new Vector2(v.x, v.z).magnitude;
                    // estela: al deslizarse empuja el agua por delante y deja ondas detrás
                    if (rapidez > 0.15f && Time.time >= siguienteOnda)
                    {
                        siguienteOnda = Time.time + 0.08f;
                        var hacia = new Vector3(v.x, 0f, v.z) / rapidez;
                        agua.Perturbar(pos + hacia * tamano * 0.6f, Mathf.Min(0.05f, rapidez * 0.02f), tamano * 1.6f);
                    }
                    if (rapidez > 0.3f && Time.time >= siguienteAnillo)
                    {
                        siguienteAnillo = Time.time + Mathf.Lerp(0.6f, 0.3f, Mathf.InverseLerp(0.3f, 3f, rapidez));
                        agua.Anillo(pos, tamano * 3.2f + rapidez * 0.3f, 1.3f, 0f, Mathf.Clamp(0.25f + rapidez * 0.12f, 0.25f, 0.6f));
                    }
                }
                bool mojado = sumergido > 0.05f;
                if (mojado && !mojadoAntes && rb.linearVelocity.y < -1.5f)
                    { agua.Perturbar(pos, Mathf.Min(0.1f, -rb.linearVelocity.y * 0.025f), tamano * 2f); agua.Anillo(pos, tamano * 4f, 1.5f, 0f, 0.7f); }   // chapoteo al caer
                mojadoAntes = mojado;
            }

            // empujado por el jugador: mientras lo toca lo lleva por delante (como empujar algo que flota);
            // al soltarlo sigue deslizándose y se frena poco a poco. La pelota salta un poco al primer toque.
            bool tocando = false;
            if (jugador != null)
            {
                NoChocarConJugador();
                var pj = jugador.transform.position + jugador.center;
                float alto = jugador.height * 0.5f + tamano + 0.3f;
                if (Mathf.Abs(pos.y - pj.y) < alto && DistanciaJugador(pj, out var dir) < jugador.radius + 0.3f)
                {
                    tocando = true;
                    var vj = new Vector3(velJugador.x, 0f, velJugador.z);
                    float rapJ = Mathf.Max(0f, Vector3.Dot(vj, dir));             // cuánto va el jugador hacia el objeto
                    float objetivo = Mathf.Min(empuje, 0.7f + rapJ * 1.2f);   // va un poco más rápido que el jugador: queda por delante
                    var v = rb.linearVelocity;
                    float actual = Vector3.Dot(new Vector3(v.x, 0f, v.z), dir);
                    if (actual < objetivo) rb.linearVelocity = v + dir * (objetivo - actual);
                    if (!tocandoAntes)
                    {
                        if (patada > 0f) rb.linearVelocity += Vector3.up * patada * (0.5f + 0.5f * Mathf.Clamp01(rapJ / 4f));
                        rb.AddTorque(Vector3.Cross(Vector3.up, dir) * (0.5f + rapJ * 0.4f), ForceMode.VelocityChange);
                        var ag = AguaPiscina.Instancia;
                        if (ag != null && ag.Dentro(pos)) { ag.Perturbar(pos, Mathf.Min(0.07f, 0.03f + rapJ * 0.01f), tamano * 1.8f); ag.Anillo(pos, tamano * 4f, 1.4f, 0f, 0.65f); }
                    }
                }
            }
            tocandoAntes = tocando;
        }
    }
}

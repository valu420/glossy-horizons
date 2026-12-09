using UnityEngine;

namespace GlossyHorizons.Core
{
    /// <summary>
    /// Cardumen de peces que recorre la costa del Hub a poca profundidad (Oceano da el contorno). El grupo
    /// avanza junto, se acerca y se aleja un poco de la orilla, sube y baja; cada pez guarda su lugar dentro
    /// del grupo con un vaivén propio y gira suave hacia donde va. Sin sonido.
    /// </summary>
    public class CardumenPeces : MonoBehaviour
    {
        public float angulo;                 // posición en la costa (grados)
        public float distancia = 10f;        // metros mar adentro desde la orilla
        public float profundidad = 1.2f;     // metros bajo el agua
        public float velocidad = 1.3f;       // m/s
        public int sentido = 1;              // 1 antihorario, -1 horario
        public float dispersion = 2.2f;      // tamaño del grupo
        public Transform[] peces;

        Vector3[] lugar, vel;
        float[] semilla;
        PezNado[] nados;
        float sem;

        void Start()
        {
            int n = peces != null ? peces.Length : 0;
            lugar = new Vector3[n]; vel = new Vector3[n]; semilla = new float[n]; nados = new PezNado[n];
            sem = Random.value * 100f;
            for (int i = 0; i < n; i++)
            {
                var u = Random.insideUnitSphere;
                lugar[i] = new Vector3(u.x * dispersion, u.y * dispersion * 0.35f, u.z * dispersion * 1.4f);
                semilla[i] = Random.value * 100f;
                nados[i] = peces[i] != null ? peces[i].GetComponent<PezNado>() : null;
            }
            Mover(0f, true);
        }

        void Update() { Mover(Time.deltaTime, false); }

        void Mover(float dt, bool colocar)
        {
            var oc = Oceano.Instancia;
            if (oc == null || peces == null) return;
            float t = Time.time;
            float d = distancia + 3f * Mathf.Sin(t * 0.06f + sem);
            float r = oc.RadioCosta(angulo) + d;
            angulo = Mathf.Repeat(angulo + sentido * velocidad / Mathf.Max(5f, r) * Mathf.Rad2Deg * dt, 360f);
            var c = oc.Punto(angulo, d);
            var sig = oc.Punto(angulo + sentido * 1f, d);
            var adelante = sig - c; adelante.y = 0f;
            adelante = adelante.sqrMagnitude > 1e-4f ? adelante.normalized : Vector3.forward;
            c.y = oc.nivel - profundidad + 0.35f * Mathf.Sin(t * 0.25f + sem);
            c.y = Mathf.Max(c.y, oc.AlturaFondo(c) + 0.6f);
            var marco = Quaternion.LookRotation(adelante, Vector3.up);

            for (int i = 0; i < peces.Length; i++)
            {
                var p = peces[i];
                if (p == null) continue;
                float s = semilla[i];
                var vaiven = new Vector3(Mathf.PerlinNoise(s, t * 0.25f) - 0.5f, (Mathf.PerlinNoise(t * 0.2f, s) - 0.5f) * 0.4f, Mathf.PerlinNoise(t * 0.22f + s, s) - 0.5f) * 1.6f;
                var objetivo = c + marco * (lugar[i] + vaiven);
                objetivo.y = Mathf.Min(objetivo.y, oc.nivel - 0.3f);
                if (colocar)
                {
                    p.position = objetivo; p.rotation = marco; vel[i] = adelante * velocidad;
                    continue;
                }
                var deseada = (objetivo - p.position) * 1.1f + adelante * velocidad;
                vel[i] = Vector3.Lerp(vel[i], deseada, dt * 2.2f);
                p.position += vel[i] * dt;
                if (vel[i].sqrMagnitude > 1e-4f)
                {
                    var mirar = vel[i]; mirar.y *= 0.5f;
                    p.rotation = Quaternion.Slerp(p.rotation, Quaternion.LookRotation(mirar.normalized, Vector3.up), dt * 4f);
                }
                if (nados[i] != null) nados[i].velocidad = vel[i].magnitude;
            }
        }
    }
}

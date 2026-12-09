using UnityEngine;

namespace GlossyHorizons.Core
{
    /// <summary>
    /// Orca que da la vuelta a la isla siguiendo la costa (Oceano). Nada bajo el agua un rato, sube a respirar
    /// (saca el lomo y la aleta, resopla con un chorrito de agua) y vuelve a bajar; de vez en cuando salta
    /// fuera del agua. Hace llamados de orca en 3D; las dos orcas se turnan para no sonar a la vez.
    /// </summary>
    public class OrcaNado : MonoBehaviour
    {
        public float angulo;
        public float distancia = 35f;
        public float velocidad = 2.2f;
        public float giroMax = 9f;               // grados por segundo
        public int sentido = 1;
        public float largo = 6.5f;
        public float profundidad = 2.6f;
        public float retrasoCiclo;               // la segunda orca respira un poco después de la primera
        public AudioClip[] llamados, resoplidos;

        enum Estado { Buceo, Superficie, Salto }
        Estado estado;
        float hasta, yVel, saltoVy;
        int ciclos;
        Vector3 velAnterior, rumbo, rumboAnterior;
        float inclinacion;
        PezNado nado;
        AudioSource voz;
        float proximoLlamado;

        static float vozLibreDesde;
        static int ultimaQueLlamo = -1, siguienteId;
        int id;

        void Start()
        {
            id = ++siguienteId;
            nado = GetComponent<PezNado>();
            voz = gameObject.AddComponent<AudioSource>();
            voz.playOnAwake = false; voz.spatialBlend = 1f; voz.dopplerLevel = 0f;
            voz.rolloffMode = AudioRolloffMode.Linear; voz.minDistance = 5f; voz.maxDistance = 42f; voz.volume = 0.7f;   // solo se oye de cerca
            estado = Estado.Buceo;
            hasta = Time.time + Random.Range(6f, 10f) + retrasoCiclo;
            proximoLlamado = Time.time + Random.Range(3f, 9f) + retrasoCiclo;
            Colocar();
        }

        void Colocar()
        {
            var oc = Oceano.Instancia;
            if (oc == null) return;
            var p = oc.Punto(angulo, distancia); p.y = oc.nivel - profundidad;
            transform.position = p;
            var sig = oc.Punto(angulo + sentido, distancia); sig.y = p.y;
            transform.rotation = Quaternion.LookRotation((sig - p).normalized, Vector3.up);
            rumbo = rumboAnterior = (sig - p).normalized;
        }

        void Update()
        {
            var oc = Oceano.Instancia;
            if (oc == null) return;
            float dt = Time.deltaTime, t = Time.time;

            // nado tranquilo: avanza siempre hacia adelante y gira poco a poco hacia un punto de la costa
            // (suavizada) que va unos 25 m por delante; así no copia las curvas bruscas de la orilla
            float v = velocidad * (estado == Estado.Salto ? 1.2f : estado == Estado.Superficie ? 0.85f : 1f);
            float d = distancia + 4f * Mathf.Sin(t * 0.02f + retrasoCiclo);
            var pos = transform.position;
            angulo = Oceano.Angulo(oc.centro, pos);
            float r = oc.RadioSuave(angulo, 20f) + d;
            float adelanteGrados = 25f / Mathf.Max(20f, r) * Mathf.Rad2Deg;
            float ang2 = (angulo + sentido * adelanteGrados) * Mathf.Deg2Rad;
            float r2 = oc.RadioSuave(angulo + sentido * adelanteGrados, 20f) + d;
            var meta = new Vector3(oc.centro.x + Mathf.Cos(ang2) * r2, 0f, oc.centro.z + Mathf.Sin(ang2) * r2);
            var hacia = meta - new Vector3(pos.x, 0f, pos.z);
            if (rumbo.sqrMagnitude < 0.5f) rumbo = hacia.normalized;
            if (hacia.sqrMagnitude > 0.01f)
                rumbo = Vector3.RotateTowards(rumbo, hacia.normalized, giroMax * Mathf.Deg2Rad * dt, 0f).normalized;
            var plano = pos + rumbo * v * dt;

            // ciclo: bucear, subir a respirar, a veces saltar
            float y = transform.position.y;
            switch (estado)
            {
                case Estado.Buceo:
                    y = Mathf.SmoothDamp(y, oc.nivel - profundidad - 0.5f * Mathf.Sin(t * 0.15f), ref yVel, 3f);
                    if (t >= hasta)
                    {
                        ciclos++;
                        if (ciclos % 4 == 0 && Random.value < 0.5f)
                        {
                            estado = Estado.Salto; saltoVy = 9f;
                            AguaDelfin.Salpicar(new Vector3(transform.position.x, oc.nivel, transform.position.z), transform.forward * v, 1.3f);
                        }
                        else { estado = Estado.Superficie; hasta = t + Random.Range(5f, 7f); Resoplar(oc); }
                    }
                    break;
                case Estado.Superficie:
                    // el lomo y la aleta fuera del agua (el centro del cuerpo queda justo bajo la superficie)
                    y = Mathf.SmoothDamp(y, oc.nivel - largo * 0.03f + 0.06f * Mathf.Sin(t * 1.4f), ref yVel, 1.8f);
                    if (t >= hasta) { estado = Estado.Buceo; hasta = t + Random.Range(14f, 22f); }
                    break;
                case Estado.Salto:
                    saltoVy -= 9.81f * dt;
                    y += saltoVy * dt;
                    if (saltoVy < 0f && y < oc.nivel - largo * 0.1f)
                    {
                        estado = Estado.Buceo; hasta = t + Random.Range(12f, 18f); yVel = saltoVy * 0.3f;
                        var pa = new Vector3(transform.position.x, oc.nivel, transform.position.z);
                        AguaDelfin.Salpicar(pa, transform.forward * v, 1.8f);
                        AguaDelfin.Onda(pa, largo * 1.6f, 2.4f, 0f, 0.8f);
                        AguaDelfin.Onda(pa, largo * 2.4f, 3f, 0.3f, 0.5f);
                        if (AguaViva.Instancia != null) AguaViva.Instancia.Perturbar(pa, 0.4f, largo * 0.5f);
                    }
                    break;
            }
            if (estado != Estado.Salto) y = Mathf.Max(y, oc.AlturaFondo(plano) + 1.2f);
            var nueva = new Vector3(plano.x, y, plano.z);
            var vel = dt > 0f ? (nueva - transform.position) / dt : velAnterior;
            transform.position = nueva;

            // mirar hacia donde va, con un cabeceo suave al subir y bajar
            var mirar = rumbo * v; mirar.y = Mathf.Clamp(vel.y, -v * 0.45f, v * (estado == Estado.Salto ? 1.2f : 0.5f));
            var giro = Quaternion.LookRotation(mirar.normalized, Vector3.up);
            // se inclina un poco hacia el lado del giro
            float curva = dt > 0f ? Vector3.SignedAngle(rumboAnterior, rumbo, Vector3.up) / dt : 0f;
            rumboAnterior = rumbo;
            inclinacion = Mathf.Lerp(inclinacion, Mathf.Clamp(-curva * 0.8f, -14f, 14f), dt * 1.5f);
            transform.rotation = Quaternion.Slerp(transform.rotation, giro * Quaternion.Euler(0f, 0f, inclinacion), dt * 1.8f);
            velAnterior = vel;
            if (nado != null) nado.velocidad = vel.magnitude;

            // estela cuando va por la superficie
            if (estado == Estado.Superficie && Random.value < dt * 1.2f)
                AguaDelfin.Onda(new Vector3(nueva.x, oc.nivel, nueva.z) - transform.forward * largo * 0.3f, largo * 0.9f, 2f, 0f, 0.45f);

            Llamar(t);
        }

        void Resoplar(Oceano oc)
        {
            var sopla = transform.position + transform.forward * largo * 0.2f;
            sopla.y = oc.nivel + 0.1f;
            AguaDelfin.Salpicar(sopla, Vector3.up, 0.55f);
            if (resoplidos != null && resoplidos.Length > 0) voz.PlayOneShot(resoplidos[Random.Range(0, resoplidos.Length)], 0.8f);
        }

        void Llamar(float t)
        {
            if (llamados == null || llamados.Length == 0 || t < proximoLlamado) return;
            // turnos: si la otra está llamando, esperar; y no repetir siempre la misma orca
            if (t < vozLibreDesde || (ultimaQueLlamo == id && Random.value < 0.6f))
            { proximoLlamado = t + Random.Range(1.5f, 3f); return; }
            var clip = llamados[Random.Range(0, llamados.Length)];
            voz.pitch = Random.Range(0.94f, 1.06f);
            voz.PlayOneShot(clip, estado == Estado.Buceo ? 0.75f : 1f);
            ultimaQueLlamo = id;
            vozLibreDesde = t + clip.length / voz.pitch + Random.Range(1.2f, 2.5f);
            proximoLlamado = t + Random.Range(7f, 15f);
        }
    }
}

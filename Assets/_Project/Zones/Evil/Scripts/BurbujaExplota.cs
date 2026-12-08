using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GlossyHorizons.Evil
{
    /// <summary>
    /// Burbuja que explota al chocar: con el jugador o con otra burbuja. Suelta un chorro de gotas rojas, suena un "pop",
    /// el esqueleto de pez que llevaba dentro cae al piso, y pasados unos segundos la burbuja reaparece (si nadie esta cerca).
    /// </summary>
    public class BurbujaExplota : MonoBehaviour
    {
        public Material matParticula;
        public float tiempoReaparicion = 14f;

        static readonly List<BurbujaExplota> todas = new List<BurbujaExplota>();
        static AudioClip sonido;

        Renderer[] cascara; Light[] luces; PezEsqueleto pez;
        Vector3 centroLocal; float radioLocal;
        float radioMundo { get { return radioLocal * Mathf.Max(transform.lossyScale.x, 0.0001f); } }
        Vector3 escalaOriginal; bool explotada; float inmuneHasta;
        Transform pezPadre; Vector3 pezPos, pezEsc; Quaternion pezRot; bool pezGuardado;
        ControladorJugador jugador;

        void Awake()
        {
            escalaOriginal = transform.localScale;
            pez = GetComponentInChildren<PezEsqueleto>(true);
            var lista = new List<Renderer>(); Bounds b = default; bool hay = false;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                if (pez != null && r.transform.IsChildOf(pez.transform)) continue;
                lista.Add(r);
                if (!hay) { b = r.bounds; hay = true; } else b.Encapsulate(r.bounds);
            }
            cascara = lista.ToArray(); luces = GetComponentsInChildren<Light>(true);
            centroLocal = transform.InverseTransformPoint(b.center);
            radioLocal = Mathf.Max(b.extents.x, b.extents.y, b.extents.z) / Mathf.Max(transform.lossyScale.x, 0.0001f);
            inmuneHasta = Time.time + 2f;
        }

        void OnEnable() { todas.Add(this); }
        void OnDisable() { todas.Remove(this); }

        Vector3 Centro => transform.TransformPoint(centroLocal);

        void Update()
        {
            if (explotada || Time.time < inmuneHasta) return;
            if (jugador == null) jugador = FindAnyObjectByType<ControladorJugador>();
            var c = Centro; float r = radioMundo;
            if (jugador != null)
            {
                var p = jugador.transform.position;
                for (int i = 0; i < 3; i++)
                    if (Vector3.Distance(p + Vector3.up * (0.2f + i * 0.7f), c) < r + 0.35f) { Explotar(); return; }
            }
            foreach (var o in todas)
            {
                if (o == this || o.explotada || Time.time < o.inmuneHasta) continue;
                if (Vector3.Distance(c, o.Centro) < (r + o.radioMundo) * 0.9f) { o.Explotar(); Explotar(); return; }
            }
        }

        public void Explotar()
        {
            if (explotada) return;
            explotada = true;
            var c = Centro;
            foreach (var r in cascara) r.enabled = false;
            foreach (var l in luces) l.enabled = false;
            Chorro(c);
            if (sonido == null) sonido = CrearSonido();
            AudioSource.PlayClipAtPoint(sonido, c, 0.9f);
            if (pez != null) { GuardarPez(); StartCoroutine(CaidaPez()); }
            StartCoroutine(Reaparecer());
        }

        void GuardarPez()
        {
            if (pezGuardado) return;
            var t = pez.transform; pezPadre = t.parent; pezPos = t.localPosition; pezRot = t.localRotation; pezEsc = t.localScale; pezGuardado = true;
        }

        IEnumerator CaidaPez()
        {
            var t = pez.transform; pez.enabled = false; t.SetParent(null, true);
            float suelo = 0.08f; RaycastHit h;
            if (Physics.Raycast(t.position + Vector3.up * 0.2f, Vector3.down, out h, 20f, ~0, QueryTriggerInteraction.Ignore)) suelo = h.point.y + 0.1f;
            float v = 0f; var giro = Random.onUnitSphere * 120f;
            while (t != null && t.position.y > suelo)
            {
                v += 9.8f * Time.deltaTime; t.position += Vector3.down * v * Time.deltaTime; t.Rotate(giro * Time.deltaTime);
                yield return null;
            }
            yield return new WaitForSeconds(3f);
            var e0 = t != null ? t.localScale : Vector3.one;
            for (float k = 0; k < 1f && t != null; k += Time.deltaTime / 0.6f) { t.localScale = e0 * (1f - k); yield return null; }
            if (t != null) t.gameObject.SetActive(false);
        }

        IEnumerator Reaparecer()
        {
            yield return new WaitForSeconds(tiempoReaparicion);
            while (true)
            {
                bool libre = jugador == null || Vector3.Distance(jugador.transform.position + Vector3.up, Centro) > radioMundo + 3f;
                if (libre) foreach (var o in todas) if (o != this && !o.explotada && Vector3.Distance(Centro, o.Centro) < (radioMundo + o.radioMundo) * 1.3f) libre = false;
                if (libre) break;
                yield return new WaitForSeconds(1f);
            }
            if (pez != null && pezGuardado)
            {
                var t = pez.transform; t.gameObject.SetActive(true);
                t.SetParent(pezPadre, false); t.localPosition = pezPos; t.localRotation = pezRot; t.localScale = pezEsc; pez.enabled = true;
            }
            foreach (var r in cascara) r.enabled = true;
            foreach (var l in luces) l.enabled = true;
            explotada = false; inmuneHasta = Time.time + 1.5f;
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.7f)
            {
                float s = Mathf.SmoothStep(0f, 1f, k); transform.localScale = escalaOriginal * (0.2f + 0.8f * s); yield return null;
            }
            transform.localScale = escalaOriginal;
        }

        void Chorro(Vector3 pos)
        {
            var go = new GameObject("Pop_Burbuja"); go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop();
            var m = ps.main; m.duration = 1f; m.loop = false; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f); m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4.2f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.28f); m.startColor = new Color(1f, 0.28f, 0.34f, 0.85f); m.gravityModifier = 0.35f;
            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 70) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = Mathf.Max(0.1f, radioMundo * 0.8f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                                              new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.6f), new Keyframe(0.25f, 1f), new Keyframe(1, 0.2f)));
            var rd = go.GetComponent<ParticleSystemRenderer>(); if (matParticula != null) rd.sharedMaterial = matParticula;
            ps.Play(); Destroy(go, 2.5f);
        }

        static AudioClip CrearSonido()
        {
            int rate = 44100, n = (int)(rate * 0.22f); var d = new float[n]; var rnd = new System.Random(3);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n; float env = Mathf.Exp(-t * 14f);
                float ruido = (float)(rnd.NextDouble() * 2 - 1) * 0.5f; float tono = Mathf.Sin(2f * Mathf.PI * (900f - 600f * t) * i / rate) * 0.6f;
                d[i] = (ruido * (1f - t) + tono) * env;
            }
            var c = AudioClip.Create("pop", n, 1, rate, false); c.SetData(d, 0); return c;
        }
    }
}

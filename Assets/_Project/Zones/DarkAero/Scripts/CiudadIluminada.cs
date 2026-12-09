using System.Collections.Generic;
using UnityEngine;

namespace GlossyHorizons.DarkAero
{
    /// <summary>
    /// La ciudad empieza casi apagada y se ilumina a medida que se recogen los orbes.
    /// Escala la emision de los materiales, las luces y los letreros. Restaura todo al salir de Play.
    /// </summary>
    public class CiudadIluminada : MonoBehaviour
    {
        public float nivelInicial = 0.07f;
        public float nivelFinal = 1.3f;

        public static float Nivel { get; private set; } = 1f;
        static CiudadIluminada instancia;

        struct Mat { public Material m; public int prop; public Color orig; }
        struct Luz { public Light l; public float i; public bool direccional; }
        readonly List<Mat> mats = new List<Mat>();
        readonly List<Luz> luces = new List<Luz>();

        static readonly string[] excluidos = { "Orbes", "Moto_Conducible", "Player_Gel", "Pantalla_Informatica", "Portal_Volver_Hub", "HUD_Jugador", "Autos", "Brillos_Aire", "Textos_Profundidad", "Animales_Nocturnos" };
        float actual, flash, aplicado = -1f;

        public static void Pulso() { if (instancia != null) instancia.flash = Mathf.Max(instancia.flash, 0.4f); }

        static bool Excluido(Transform t)
        {
            for (var p = t; p != null; p = p.parent)
                foreach (var n in excluidos) if (p.name == n) return true;
            return t.GetComponentInParent<ControladorJugador>() != null;
        }

        void Awake() { instancia = this; Nivel = nivelInicial; }

        void Start()
        {
            var prohibidos = new HashSet<Material>();
            var vistos = new HashSet<Material>();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) { foreach (var m in r.sharedMaterials) if (m) prohibidos.Add(m); continue; }
                if (r.GetComponent<TextMesh>() != null) continue;
                bool ex = Excluido(r.transform);
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    if (ex) prohibidos.Add(m); else vistos.Add(m);
                }
            }
            foreach (var m in vistos)
            {
                if (prohibidos.Contains(m)) continue;
                int idE = Shader.PropertyToID("_EmissionColor"), idB = Shader.PropertyToID("_BaseColor");
                bool unlit = m.shader != null && m.shader.name.Contains("Unlit");
                if (!unlit && m.HasProperty(idE) && m.IsKeywordEnabled("_EMISSION") && m.GetColor(idE).maxColorComponent > 0.02f)
                    mats.Add(new Mat { m = m, prop = idE, orig = m.GetColor(idE) });
                else if (unlit && m.HasProperty(idB) && m.GetColor(idB).maxColorComponent > 0.3f)
                    mats.Add(new Mat { m = m, prop = idB, orig = m.GetColor(idB) });
            }
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (Excluido(l.transform)) continue;
                luces.Add(new Luz { l = l, i = l.intensity, direccional = l.type == LightType.Directional });
            }
            actual = nivelInicial;
            Aplicar(nivelInicial);
        }

        void Update()
        {
            int rec = ContadorOrbes.Recogidas, tot = Mathf.Max(1, FindTotal());
            float p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((float)rec / tot));
            float objetivo = rec >= tot ? nivelFinal : Mathf.Lerp(nivelInicial, 1f, p);
            actual = Mathf.Lerp(actual, objetivo, 1f - Mathf.Exp(-1.6f * Time.deltaTime));
            flash *= Mathf.Exp(-2.5f * Time.deltaTime);
            float n = actual + flash;
            if (Mathf.Abs(n - aplicado) > 0.003f) Aplicar(n);
        }

        int FindTotal() { return ContadorOrbes.Total; }

        void Aplicar(float n)
        {
            aplicado = n; Nivel = n; Shader.SetGlobalFloat("_DANivel", n);
            foreach (var x in mats) if (x.m != null)
                x.m.SetColor(x.prop, new Color(x.orig.r * n, x.orig.g * n, x.orig.b * n, x.orig.a));
            foreach (var x in luces) if (x.l != null)
                x.l.intensity = x.direccional ? x.i * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(n)) : x.i * n;
        }

        void Restaurar()
        {
            foreach (var x in mats) if (x.m != null) x.m.SetColor(x.prop, x.orig);
            foreach (var x in luces) if (x.l != null) x.l.intensity = x.i;
            mats.Clear(); luces.Clear();
            Nivel = 1f; Shader.SetGlobalFloat("_DANivel", 1f);
        }

        void OnDestroy() { Restaurar(); if (instancia == this) instancia = null; }
        void OnApplicationQuit() { Restaurar(); }
    }
}

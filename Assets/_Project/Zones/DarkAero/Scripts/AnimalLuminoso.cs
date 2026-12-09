using UnityEngine;

namespace GlossyHorizons.DarkAero
{
    public enum TipoAnimal { Pez, Medusa, Delfin, Mariposa }

    /// <summary>
    /// Animales luminosos de Dark Aero (inspirados en los peces, delfines y mariposas del Frutiger Aero).
    /// Peces: nadan en el aire en circulos. Medusas: flotan y laten. Delfines: saltan desde la laguna. Mariposas: revolotean.
    /// </summary>
    public class AnimalLuminoso : MonoBehaviour
    {
        public TipoAnimal tipo;
        public Vector3 centro;
        public float radio = 8f;
        public float altura = 2f;
        public float velocidad = 1.2f;
        public float sentido = 1f;
        public float fase;
        public Transform cola, alaIzq, alaDer, campana;
        public Transform[] tentaculos;

        // delfin
        public float pico = 3.8f, duracion = 2.3f, cordon = 10f, pausaMin = 3f, pausaMax = 8f;
        float tProximo, tInicioSalto; bool saltando; Vector3 ini, fin;
        Vector3 anterior; bool sobreAgua;
        public Material materialOnda;

        void Start()
        {
            if (fase == 0f) fase = Random.value * 6.28f;
            if (tipo == TipoAnimal.Delfin) { tProximo = Time.time + Random.Range(0f, pausaMax); Ocultar(); }
            else Update();
        }

        void Ocultar() { transform.position = centro + Vector3.down * 8f; }

        void Update()
        {
            float t = Time.time;
            switch (tipo)
            {
                case TipoAnimal.Pez: Pez(t); break;
                case TipoAnimal.Medusa: Medusa(t); break;
                case TipoAnimal.Delfin: Delfin(t); break;
                case TipoAnimal.Mariposa: Mariposa(t); break;
            }
        }

        void Pez(float t)
        {
            float a = fase + sentido * t * velocidad / Mathf.Max(1f, radio);
            float r = radio * (1f + 0.15f * Mathf.Sin(t * 0.5f + fase));
            var p = centro + new Vector3(Mathf.Cos(a) * r, altura + Mathf.Sin(t * 1.3f + fase) * 0.4f, Mathf.Sin(a) * r);
            var dir = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * sentido;
            transform.position = p;
            if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(dir);
            if (cola != null) cola.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 8f + fase) * 28f, 0f);
        }

        void Medusa(float t)
        {
            transform.position = centro + new Vector3(Mathf.Cos(t * 0.15f * velocidad + fase) * radio, altura + Mathf.Sin(t * 0.5f + fase) * 1.5f, Mathf.Sin(t * 0.12f * velocidad + fase) * radio);
            transform.rotation = Quaternion.Euler(0f, t * 8f + fase * 20f, 0f);
            if (campana != null)
            {
                float s = Mathf.Sin(t * 2.2f + fase);
                campana.localScale = new Vector3(1f + 0.12f * s, 1f - 0.16f * s, 1f + 0.12f * s);
            }
            if (tentaculos != null)
                for (int i = 0; i < tentaculos.Length; i++)
                    if (tentaculos[i] != null)
                        tentaculos[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 1.5f + i) * 14f, 0f, Mathf.Cos(t * 1.2f + i * 1.7f) * 14f);
        }

        void Delfin(float t)
        {
            if (!saltando)
            {
                if (t < tProximo) return;
                float ang = Random.value * 6.28f;
                var d = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                ini = centro - d * cordon * 0.5f; fin = centro + d * cordon * 0.5f;
                saltando = true; tInicioSalto = t; anterior = ini + Vector3.down * 2f; sobreAgua = false;
            }
            float u = (t - tInicioSalto) / duracion;
            if (u >= 1f) { saltando = false; tProximo = t + Random.Range(pausaMin, pausaMax); Ocultar(); return; }
            float parab = 4f * u * (1f - u);
            var p = Vector3.Lerp(ini, fin, u);
            p.y = centro.y - 2f + (pico + 2f) * parab;
            bool arriba = p.y > centro.y + 0.15f;
            if (arriba != sobreAgua) { sobreAgua = arriba; OndaAgua.Crear(new Vector3(p.x, centro.y + 0.03f, p.z), materialOnda); }
            var v = p - anterior;
            transform.position = p;
            if (v.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(v), 0.4f);
            anterior = p;
            if (cola != null) cola.localRotation = Quaternion.Euler(Mathf.Sin(t * 10f) * 18f, 0f, 0f);
        }

        void Mariposa(float t)
        {
            var p = centro + new Vector3(
                Mathf.Sin(t * 0.4f * velocidad + fase) * radio + Mathf.Sin(t * 1.1f + fase * 2f) * 2f,
                altura + Mathf.Sin(t * 0.9f + fase) * 1.2f,
                Mathf.Cos(t * 0.33f * velocidad + fase * 1.3f) * radio + Mathf.Cos(t * 0.9f + fase) * 2f);
            var v = p - transform.position;
            transform.position = p;
            v.y = 0f;
            if (v.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(v), 0.15f);
            float ang = 12f + 55f * Mathf.Abs(Mathf.Sin(t * 14f + fase));
            if (alaIzq != null) alaIzq.localRotation = Quaternion.Euler(0f, 0f, ang);
            if (alaDer != null) alaDer.localRotation = Quaternion.Euler(0f, 0f, -ang);
        }
    }

    /// <summary>Anillo que se expande sobre el agua cuando un delfin entra o sale.</summary>
    public class OndaAgua : MonoBehaviour
    {
        LineRenderer lr; float t0; const float Dur = 1.8f; Color color = new Color(0.7f, 1f, 0.95f, 1f);

        public static void Crear(Vector3 pos, Material mat)
        {
            var g = new GameObject("Onda_Agua"); g.transform.position = pos;
            var o = g.AddComponent<OndaAgua>(); o.lr = g.AddComponent<LineRenderer>();
            o.lr.useWorldSpace = true; o.lr.loop = true; o.lr.positionCount = 48; o.lr.widthMultiplier = 0.14f;
            o.lr.alignment = LineAlignment.TransformZ; o.lr.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            o.lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (mat != null) o.lr.sharedMaterial = mat;
            o.t0 = Time.time;
        }

        void Update()
        {
            float u = (Time.time - t0) / Dur;
            if (u >= 1f) { Destroy(gameObject); return; }
            float r = Mathf.Lerp(0.5f, 4.8f, 1f - (1f - u) * (1f - u));
            for (int i = 0; i < lr.positionCount; i++)
            {
                float a = i / (float)lr.positionCount * 6.2832f;
                lr.SetPosition(i, transform.position + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
            }
            var c = color; c.a = (1f - u) * 0.9f;
            lr.startColor = c; lr.endColor = c;
        }
    }
}

using UnityEngine;

namespace GlossyHorizons.Evil
{
    /// <summary>Murcielago decorativo: da vueltas en una zona, sube y baja, y bate las alas.</summary>
    public class Murcielago : MonoBehaviour
    {
        public Transform alaDer, alaIzq;
        public Vector3 centro;
        public float radio = 5f, altura = 2.8f, velocidad = 4.5f;
        public float aleteo = 13f;
        float ang, fase;

        void Start()
        {
            transform.localScale = Vector3.one * 1.6f;
            // que se vean: pelaje con brillo rojizo y una luz propia que los acompana
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                var m = r.material;
                if (m.IsKeywordEnabled("_EMISSION") && m.GetColor("_EmissionColor").maxColorComponent > 1f) continue;   // ojos
                m.SetColor("_BaseColor", new Color(0.30f, 0.15f, 0.20f));
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(0.55f, 0.07f, 0.10f));
            }
            var lg = new GameObject("LuzMurcielago"); lg.transform.SetParent(transform, false); lg.transform.localPosition = new Vector3(0, 0.1f, 0);
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.3f, 0.2f); l.range = 6f; l.intensity = 1.6f; l.shadows = LightShadows.None;
            fase = Random.value * 6.28f; ang = fase;
            transform.position = Posicion(ang);
        }

        Vector3 Posicion(float a)
        {
            float r = radio * (0.8f + 0.2f * Mathf.Sin(a * 0.7f + fase));
            return centro + new Vector3(Mathf.Cos(a) * r, altura + Mathf.Sin(a * 2f + fase) * 0.45f, Mathf.Sin(a) * r * 0.8f);
        }

        void Update()
        {
            ang += velocidad / Mathf.Max(1f, radio) * Time.deltaTime;
            var antes = transform.position;
            var ahora = Posicion(ang);
            transform.position = ahora;
            var dir = ahora - antes;
            if (dir.sqrMagnitude > 1e-6f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized) * Quaternion.Euler(0, 0, Mathf.Sin(ang + fase) * 12f), 8f * Time.deltaTime);
            float a = Mathf.Sin(Time.time * aleteo + fase) * 55f;
            if (alaDer != null) alaDer.localRotation = Quaternion.Euler(0, 0, a);
            if (alaIzq != null) alaIzq.localRotation = Quaternion.Euler(0, 0, -a);
        }
    }
}

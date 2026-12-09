using UnityEngine;

namespace GlossyHorizons.DarkAero
{
    /// <summary>
    /// Pez koi holografico gigante que nada en el cielo de Dark Aero, en una elipse enorme sobre la ciudad.
    /// El movimiento (recorrido, cabeceo y ladeo en las curvas) esta aqui; la ondulacion del cuerpo, el escaneo y el
    /// brillo los hace el shader GlossyHorizons/DA_Holograma. Cada cierto tiempo el holograma "falla" (parpadeo + glitch).
    /// </summary>
    public class PezHologramaGigante : MonoBehaviour
    {
        [Header("Recorrido")]
        public Vector3 centro = new Vector3(0f, 180f, -58f);
        public Vector2 radios = new Vector2(40f, 60f);   // semieje en X y en Z (metros)
        public float velocidad = 8f;                       // metros por segundo
        public float sentido = 1f;
        public float faseInicial = 0.6f;
        [Header("Vuelo")]
        public float alturaOnda = 14f;                     // sube y baja suavemente
        public float periodoOnda = 22f;
        public float ladeoEnCurva = 14f;                  // grados que se ladea al girar
        public float suavidadGiro = 2.5f;
        [Header("Falla del holograma")]
        public bool activarFallas = false;                 // apagado: sin titileo
        public Vector2 segundosEntreFallas = new Vector2(6f, 14f);
        public float duracionFalla = 0.45f;

        static readonly int IdParpadeo = Shader.PropertyToID("_Parpadeo");
        static readonly int IdGlitch = Shader.PropertyToID("_Glitch");
        Renderer[] renderers;
        MaterialPropertyBlock bloque;
        float angulo, proximaFalla, finFalla;

        void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            bloque = new MaterialPropertyBlock();
            angulo = faseInicial;
            proximaFalla = Time.time + Random.Range(segundosEntreFallas.x, segundosEntreFallas.y);
            Colocar(0f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Colocar(dt);
            Fallas();
        }

        void Colocar(float dt)
        {
            float perimetro = Mathf.PI * (radios.x + radios.y);
            angulo += sentido * velocidad / Mathf.Max(1f, perimetro) * 2f * Mathf.PI * dt;
            float t = Time.time;
            float dy = Mathf.Sin(t * 2f * Mathf.PI / Mathf.Max(1f, periodoOnda));
            Vector3 pos = centro + new Vector3(Mathf.Cos(angulo) * radios.x, dy * alturaOnda, Mathf.Sin(angulo) * radios.y);
            // direccion de avance (tangente) con un poco de cabeceo segun sube o baja
            Vector3 tangente = new Vector3(-Mathf.Sin(angulo) * radios.x, 0f, Mathf.Cos(angulo) * radios.y) * sentido;
            float subida = Mathf.Cos(t * 2f * Mathf.PI / Mathf.Max(1f, periodoOnda)) * alturaOnda * 2f * Mathf.PI / Mathf.Max(1f, periodoOnda);
            Vector3 dir = tangente.normalized * Mathf.Max(0.1f, velocidad) + Vector3.up * subida;
            // ladeo: mas fuerte donde la elipse gira mas cerrado
            float giro = Mathf.Sign(sentido) * (radios.x * radios.y) / Mathf.Pow(Mathf.Pow(radios.y * Mathf.Cos(angulo), 2f) + Mathf.Pow(radios.x * Mathf.Sin(angulo), 2f), 1.5f);
            float ladeo = -Mathf.Clamp(giro * 85f, -1f, 1f) * ladeoEnCurva;
            Quaternion objetivo = Quaternion.LookRotation(dir.normalized, Vector3.up) * Quaternion.AngleAxis(ladeo, Vector3.forward);
            transform.position = pos;
            transform.rotation = dt > 0f ? Quaternion.Slerp(transform.rotation, objetivo, 1f - Mathf.Exp(-suavidadGiro * dt)) : objetivo;
        }

        void Fallas()
        {
            if (!activarFallas) return;
            float t = Time.time;
            if (t >= proximaFalla)
            {
                finFalla = t + duracionFalla;
                proximaFalla = finFalla + Random.Range(segundosEntreFallas.x, segundosEntreFallas.y);
            }
            float intensidad = t < finFalla ? 1f : 0f;
            foreach (var r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(bloque);
                bloque.SetFloat(IdParpadeo, intensidad);
                bloque.SetFloat(IdGlitch, intensidad);
                r.SetPropertyBlock(bloque);
            }
        }
    }
}

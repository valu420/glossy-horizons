using UnityEngine;

namespace GlossyHorizons.Core
{
    /// <summary>
    /// Agua de la piscina con física de ondas (ecuación de onda sobre una malla circular de alturas).
    /// En Play reemplaza al disco plano: el agua se mueve cuando el jugador camina o salta dentro y cuando
    /// los flotadores (Flotante) se mueven o caen. Las ondas rebotan en la pared y se calman solas.
    /// Brillos: el mapa de normales de ondulitas se desplaza (destellos que bailan) y la red de cáusticas
    /// del fondo se mueve como la luz del sol a través del agua.
    /// </summary>
    public class AguaPiscina : MonoBehaviour
    {
        public static AguaPiscina Instancia { get; private set; }

        public float radio = 11f;
        public float amortiguar = 0.986f;          // más bajo = se calma antes
        public float velocidadOnda = 0.16f;          // 0..0.5 (estable); bajo = ondas lentas que se ven viajar
        public Renderer aguaPlana;                   // el disco plano del constructor: se apaga en Play
        public Renderer causticas;                   // disco del fondo con la red de luz (aditivo)
        public Vector2 desplazarOndas = new Vector2(0.018f, 0.011f);
        public Vector2 desplazarCausticas = new Vector2(0.012f, -0.008f);
        public float alturaMaxima = 0.14f;           // las ondas nunca pasan de esto (agua de piscina, no mar)
        [Header("Sonidos")]
        public AudioClip[] entrar, salir, chapoteos;

        const int N = 88;
        float[] h, hAntes, dentro;
        Vector3[] vs;
        Mesh malla;
        float acumulado, paso;
        Renderer rend;
        MaterialPropertyBlock mpb, mpbC;
        Vector4 stOndas = new Vector4(1, 1, 0, 0), stCaus = new Vector4(1, 1, 0, 0);
        CharacterController jugador;
        Vector3 jugadorAntes;
        float siguienteJugador, siguienteOnda, siguientePaso, siguienteAnillo, ultimoCambio;
        bool jugadorEnAgua;
        AudioSource voz;

        void Awake()
        {
            if (!Application.isPlaying) return;
            Instancia = this;
            rend = GetComponent<Renderer>();
            mpb = new MaterialPropertyBlock(); mpbC = new MaterialPropertyBlock();
            if (rend != null && rend.sharedMaterial != null && rend.sharedMaterial.HasProperty("_BaseMap"))
            { var s = rend.sharedMaterial.GetTextureScale("_BaseMap"); stOndas = new Vector4(s.x, s.y, 0, 0); }
            if (causticas != null && causticas.sharedMaterial != null && causticas.sharedMaterial.HasProperty("_BaseMap"))
            { var s = causticas.sharedMaterial.GetTextureScale("_BaseMap"); stCaus = new Vector4(s.x, s.y, 0, 0); }
            Armar();
            if (aguaPlana != null) aguaPlana.enabled = false;
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        void Armar()
        {
            int n = N + 1;
            paso = radio * 2f / N;
            h = new float[n * n]; hAntes = new float[n * n]; dentro = new float[n * n];
            vs = new Vector3[n * n];
            var uv = new Vector2[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int i = y * n + x;
                    var p = new Vector3(x * paso - radio, 0f, y * paso - radio);
                    float r = new Vector2(p.x, p.z).magnitude;
                    // los vértices de afuera se pegan al borde: el disco queda redondo, sin escalones
                    if (r > radio) p *= radio / r;
                    vs[i] = p;
                    uv[i] = new Vector2(p.x, p.z) / 4f;
                    dentro[i] = r < radio - paso ? 1f : 0f;
                }
            var tris = new System.Collections.Generic.List<int>();
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int i = y * n + x;
                    var c = (vs[i] + vs[i + n + 1]) * 0.5f;
                    if (new Vector2(x * paso - radio + paso * 0.5f, y * paso - radio + paso * 0.5f).magnitude > radio + paso * 0.8f) continue;
                    tris.Add(i); tris.Add(i + n); tris.Add(i + 1);
                    tris.Add(i + 1); tris.Add(i + n); tris.Add(i + n + 1);
                }
            malla = new Mesh { name = "AguaPiscina" };
            malla.MarkDynamic();
            malla.vertices = vs; malla.uv = uv; malla.SetTriangles(tris, 0);
            malla.RecalculateNormals(); malla.RecalculateTangents();
            malla.bounds = new Bounds(Vector3.zero, new Vector3(radio * 2f, 3f, radio * 2f));
            var mf = GetComponent<MeshFilter>();
            if (mf == null) mf = gameObject.AddComponent<MeshFilter>();
            mf.sharedMesh = malla;
        }

        /// <summary>Altura del agua (mundo) en un punto, con las ondas.</summary>
        public float Altura(Vector3 mundo)
        {
            if (h == null) return transform.position.y;
            var p = mundo - transform.position;
            int n = N + 1;
            float fx = (p.x + radio) / paso, fy = (p.z + radio) / paso;
            int x = Mathf.Clamp(Mathf.FloorToInt(fx), 0, N - 1), y = Mathf.Clamp(Mathf.FloorToInt(fy), 0, N - 1);
            float tx = Mathf.Clamp01(fx - x), ty = Mathf.Clamp01(fy - y);
            float a = Mathf.Lerp(h[y * n + x], h[y * n + x + 1], tx), b = Mathf.Lerp(h[(y + 1) * n + x], h[(y + 1) * n + x + 1], tx);
            return transform.position.y + Mathf.Lerp(a, b, ty);
        }

        public bool Dentro(Vector3 mundo, float margen = 0f)
        {
            var p = mundo - transform.position;
            return new Vector2(p.x, p.z).magnitude < radio - margen;
        }

        /// <summary>Hunde el agua (fuerza &gt; 0) en un círculo; la onda sale sola hacia afuera.</summary>
        public void Perturbar(Vector3 mundo, float fuerza, float r)
        {
            if (h == null) return;
            int n = N + 1;
            var p = mundo - transform.position;
            int cx = Mathf.RoundToInt((p.x + radio) / paso), cy = Mathf.RoundToInt((p.z + radio) / paso);
            int rc = Mathf.CeilToInt(r / paso) + 1;
            for (int y = cy - rc; y <= cy + rc; y++)
                for (int x = cx - rc; x <= cx + rc; x++)
                {
                    if (x < 1 || y < 1 || x >= N || y >= N) continue;
                    int i = y * n + x;
                    if (dentro[i] == 0f) continue;
                    float d = new Vector2((x - cx) * paso, (y - cy) * paso).magnitude;
                    if (d > r) continue;
                    h[i] -= fuerza * (0.5f + 0.5f * Mathf.Cos(d / r * Mathf.PI));
                }
        }

        void Update()
        {
            if (!Application.isPlaying || h == null) return;

            // el jugador: al caminar o caer dentro del agua la mueve
            if (jugador == null && Time.time >= siguienteJugador)
            {
                siguienteJugador = Time.time + 2f;
                jugador = FindAnyObjectByType<CharacterController>();
                if (jugador != null) jugadorAntes = jugador.transform.position;
            }
            if (jugador != null)
            {
                var pj = jugador.transform.position;
                var v = (pj - jugadorAntes) / Mathf.Max(1e-4f, Time.deltaTime);
                jugadorAntes = pj;
                float pies = pj.y + jugador.center.y - jugador.height * 0.5f;
                float nivel = transform.position.y;
                // entra / sale (con un margen para no repetir el sonido en el borde)
                bool ahora = jugadorEnAgua
                    ? Dentro(pj, 0.1f) && pies < nivel + 0.1f
                    : Dentro(pj, 0.3f) && pies < nivel - 0.05f;
                if (ahora != jugadorEnAgua && Time.time - ultimoCambio > 0.35f)
                {
                    jugadorEnAgua = ahora; ultimoCambio = Time.time;
                    float caida = Mathf.Max(0f, -v.y);
                    if (ahora)
                    {
                        Sonar(entrar, pj, Mathf.Clamp(0.55f + caida * 0.08f, 0.55f, 1f), Random.Range(0.93f, 1.07f));
                        Perturbar(pj, Mathf.Clamp(0.06f + caida * 0.015f, 0.06f, 0.12f), 1.3f);
                        Anillo(pj, 2.6f, 1.6f, 0f, 0.8f); Anillo(pj, 4f, 2.2f, 0.25f, 0.55f);
                        var sup = new Vector3(pj.x, nivel, pj.z);
                        AguaDelfin.Salpicar(sup, new Vector3(v.x, -Mathf.Max(2f, caida), v.z), Mathf.Clamp(0.5f + caida * 0.1f, 0.5f, 1f));
                    }
                    else { Sonar(salir, pj, 0.55f, Random.Range(0.95f, 1.05f)); Anillo(pj, 2f, 1.4f, 0f, 0.6f); }
                }
                if (jugadorEnAgua)
                {
                    float rapidez = new Vector2(v.x, v.z).magnitude;
                    // estela suave: unas pocas ondas por segundo (no una por fotograma)
                    if (rapidez > 0.3f && Time.time >= siguienteOnda)
                    {
                        siguienteOnda = Time.time + 0.12f;
                        Perturbar(pj, Mathf.Min(0.045f, rapidez * 0.01f), 0.9f);
                        if (Time.time >= siguienteAnillo)
                        {
                            siguienteAnillo = Time.time + Mathf.Lerp(0.5f, 0.28f, Mathf.InverseLerp(0.5f, 6f, rapidez));
                            Anillo(pj, 1.8f, 1.3f, 0f, 0.55f);
                        }
                    }
                    if (rapidez > 1f && Time.time >= siguientePaso)
                    {
                        siguientePaso = Time.time + Mathf.Lerp(0.55f, 0.32f, Mathf.InverseLerp(1f, 6f, rapidez));
                        Sonar(chapoteos, pj, 0.28f, Random.Range(0.9f, 1.1f));
                    }
                }
            }

            acumulado += Time.deltaTime;
            float dt = 1f / 45f;
            int pasos = 0;
            while (acumulado >= dt && pasos < 4) { Paso(); acumulado -= dt; pasos++; }
            if (acumulado > dt) acumulado = 0f;
            if (pasos > 0)
            {
                for (int i = 0; i < vs.Length; i++) vs[i].y = h[i];
                malla.vertices = vs;
                malla.RecalculateNormals();
            }

            // brillos que bailan
            float t = Time.time;
            if (rend != null)
            {
                rend.GetPropertyBlock(mpb);
                mpb.SetVector("_BaseMap_ST", new Vector4(stOndas.x, stOndas.y, t * desplazarOndas.x, t * desplazarOndas.y));
                rend.SetPropertyBlock(mpb);
            }
            if (causticas != null)
            {
                float esc = 1f + 0.04f * Mathf.Sin(t * 0.7f);
                causticas.GetPropertyBlock(mpbC);
                mpbC.SetVector("_BaseMap_ST", new Vector4(stCaus.x * esc, stCaus.y * esc,
                    t * desplazarCausticas.x + 0.05f * Mathf.Sin(t * 0.43f), t * desplazarCausticas.y + 0.05f * Mathf.Cos(t * 0.37f)));
                causticas.SetPropertyBlock(mpbC);
            }
        }

        /// <summary>Anillo visible que se abre sobre la superficie (además de la onda de la malla).</summary>
        public void Anillo(Vector3 donde, float tamano, float duracion, float retraso = 0f, float alfa = 0.6f)
        {
            if (!Dentro(donde, 0.2f)) return;
            AguaDelfin.Onda(new Vector3(donde.x, Altura(donde) - 0.03f, donde.z), tamano, duracion, retraso, alfa);
        }

        void Sonar(AudioClip[] clips, Vector3 donde, float volumen, float tono)
        {
            if (clips == null || clips.Length == 0) return;
            var clip = clips[Random.Range(0, clips.Length)];
            if (clip == null) return;
            if (voz == null)
            {
                var go = new GameObject("Sonido_Agua");
                go.transform.SetParent(transform, false);
                voz = go.AddComponent<AudioSource>();
                voz.playOnAwake = false; voz.spatialBlend = 0.7f; voz.dopplerLevel = 0f;
                voz.rolloffMode = AudioRolloffMode.Linear; voz.minDistance = 3f; voz.maxDistance = 30f;
            }
            voz.transform.position = donde;
            voz.pitch = tono;
            voz.PlayOneShot(clip, volumen);
        }

        void Paso()
        {
            int n = N + 1;
            float c = velocidadOnda;
            for (int y = 1; y < N; y++)
            {
                int fila = y * n;
                for (int x = 1; x < N; x++)
                {
                    int i = fila + x;
                    if (dentro[i] == 0f) { hAntes[i] = 0f; continue; }
                    float lap = h[i - 1] + h[i + 1] + h[i - n] + h[i + n] - 4f * h[i];
                    hAntes[i] = Mathf.Clamp((2f * h[i] - hAntes[i] + c * lap) * amortiguar, -alturaMaxima, alturaMaxima);
                }
            }
            var tmp = h; h = hAntes; hAntes = tmp;
        }
    }
}

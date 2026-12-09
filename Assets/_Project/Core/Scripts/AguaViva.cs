using UnityEngine;

namespace GlossyHorizons.Core
{
    /// <summary>
    /// Parche de agua con física de ondas (ecuación de onda sobre una malla de alturas) encima del mar plano.
    /// Los delfines lo perturban (Perturbar): al salir y al entrar del agua levantan un golpe que se propaga
    /// en anillos y rebota suave; al nadar dejan una estela. En los bordes las ondas se apagan, así el parche
    /// se funde con el mar. Usa el mismo material del mar (Isla/Mar) para que no se note la costura.
    /// Se crea solo en Play (Crear), una vez por centro.
    /// </summary>
    public class AguaViva : MonoBehaviour
    {
        public static AguaViva Instancia { get; private set; }

        const int N = 112;             // celdas por lado
        public float tamano = 44f;     // metros por lado
        public float amortiguar = 0.975f;   // el agua se calma pronto: ondas suaves, no un oleaje
        public float velocidadOnda = 0.48f;   // 0..0.5 (estable)
        public float pasosPorSegundo = 40f;

        float[] h, hAntes, borde;
        Vector3[] vs;
        Mesh malla;
        float acumulado;
        float seaY;

        public static AguaViva Crear(Vector3 centro, float y, float tamano)
        {
            if (Instancia != null) return Instancia;
            var go = new GameObject("AguaViva_Delfines");
            go.transform.position = new Vector3(centro.x, y + 0.03f, centro.z);
            var a = go.AddComponent<AguaViva>();
            a.tamano = tamano; a.seaY = y;
            a.Armar();
            return a;
        }

        void Awake() { if (Instancia == null) Instancia = this; }
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        void Armar()
        {
            int n = N + 1;
            h = new float[n * n]; hAntes = new float[n * n]; borde = new float[n * n];
            vs = new Vector3[n * n];
            var uv = new Vector2[n * n];
            float paso = tamano / N, mitad = tamano * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int i = y * n + x;
                    vs[i] = new Vector3(x * paso - mitad, 0f, y * paso - mitad);
                    uv[i] = UvMar(transform.position + vs[i]);
                    // las ondas se apagan cerca del borde: el parche se funde con el mar plano
                    float dx = Mathf.Min(x, N - x) / (N * 0.18f), dy = Mathf.Min(y, N - y) / (N * 0.18f);
                    borde[i] = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(dx, dy)));
                }
            var tris = new int[N * N * 6];
            int t = 0;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int i = y * n + x;
                    tris[t++] = i; tris[t++] = i + n; tris[t++] = i + 1;
                    tris[t++] = i + 1; tris[t++] = i + n; tris[t++] = i + n + 1;
                }
            malla = new Mesh { name = "AguaViva" };
            malla.MarkDynamic();
            malla.vertices = vs; malla.uv = uv; malla.triangles = tris;
            malla.RecalculateNormals();
            malla.bounds = new Bounds(Vector3.zero, new Vector3(tamano, 6f, tamano));
            gameObject.AddComponent<MeshFilter>().sharedMesh = malla;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // mismo material del mar (para fundirse); si no hay, un agua azul brillante
            Material mat = null;
            var mar = GameObject.Find("Isla/Mar");
            if (mar != null && mar.TryGetComponent<Renderer>(out var rm)) mat = rm.sharedMaterial;
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.SetColor("_BaseColor", new Color(0.1f, 0.55f, 0.95f));
                mat.SetFloat("_Smoothness", 0.95f);
            }
            r.sharedMaterial = mat;
        }

        // coordenadas de textura del mar en un punto del mundo (ajuste lineal sobre la malla del mar):
        // así el parche muestra el mismo dibujo y no se nota dónde empieza
        bool uvListo; Vector3 uvU, uvV;
        Vector2 UvMar(Vector3 w)
        {
            if (!uvListo)
            {
                uvListo = true; uvU = new Vector3(1f / tamano, 0f, 0.5f); uvV = new Vector3(0f, 1f / tamano, 0.5f);
                var mar = GameObject.Find("Isla/Mar");
                if (mar != null && mar.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
                {
                    var mv = mf.sharedMesh.vertices; var mu = mf.sharedMesh.uv;
                    if (mu != null && mu.Length == mv.Length && mv.Length >= 3)
                    {
                        // mínimos cuadrados: u = a·x + b·z + c (igual para v), con los vértices de la cara de arriba
                        double sxx = 0, sxz = 0, szz = 0, sx = 0, sz = 0, s1 = 0, ux = 0, uz = 0, u1 = 0, vx = 0, vz = 0, v1 = 0;
                        float arriba = float.MinValue;
                        foreach (var v in mv) arriba = Mathf.Max(arriba, v.y);
                        int paso = Mathf.Max(1, mv.Length / 4000);
                        for (int i = 0; i < mv.Length; i += paso)
                        {
                            if (mv[i].y < arriba - 1e-3f) continue;
                            var p = mar.transform.TransformPoint(mv[i]);
                            double x = p.x, z = p.z;
                            sxx += x * x; sxz += x * z; szz += z * z; sx += x; sz += z; s1 += 1;
                            ux += mu[i].x * x; uz += mu[i].x * z; u1 += mu[i].x;
                            vx += mu[i].y * x; vz += mu[i].y * z; v1 += mu[i].y;
                        }
                        var m = new Matrix4x4(new Vector4((float)sxx, (float)sxz, (float)sx, 0), new Vector4((float)sxz, (float)szz, (float)sz, 0),
                                              new Vector4((float)sx, (float)sz, (float)s1, 0), new Vector4(0, 0, 0, 1));
                        if (s1 >= 3 && Mathf.Abs(m.determinant) > 1e-12f)
                        {
                            var inv = m.inverse;
                            uvU = inv.MultiplyVector(new Vector3((float)ux, (float)uz, (float)u1));
                            uvV = inv.MultiplyVector(new Vector3((float)vx, (float)vz, (float)v1));
                        }
                    }
                }
            }
            return new Vector2(uvU.x * w.x + uvU.y * w.z + uvU.z, uvV.x * w.x + uvV.y * w.z + uvV.z);
        }

        /// <summary>Empuja el agua hacia abajo (fuerza &gt; 0) o arriba en un círculo; la onda se propaga sola.</summary>
        public void Perturbar(Vector3 mundo, float fuerza, float radio)
        {
            if (h == null) return;
            int n = N + 1;
            float paso = tamano / N, mitad = tamano * 0.5f;
            var p = mundo - transform.position;
            int cx = Mathf.RoundToInt((p.x + mitad) / paso), cy = Mathf.RoundToInt((p.z + mitad) / paso);
            int rc = Mathf.CeilToInt(radio / paso) + 1;
            for (int y = cy - rc; y <= cy + rc; y++)
                for (int x = cx - rc; x <= cx + rc; x++)
                {
                    if (x < 1 || y < 1 || x >= N || y >= N) continue;
                    float d = new Vector2((x - cx) * paso, (y - cy) * paso).magnitude;
                    if (d > radio) continue;
                    float k = 0.5f + 0.5f * Mathf.Cos(d / radio * Mathf.PI);
                    h[y * n + x] -= fuerza * k;
                }
        }

        void Update()
        {
            if (h == null) return;
            acumulado += Time.deltaTime;
            float dt = 1f / pasosPorSegundo;
            int pasos = 0;
            while (acumulado >= dt && pasos < 4) { Paso(); acumulado -= dt; pasos++; }
            if (acumulado > dt) acumulado = 0f;
            if (pasos == 0) return;

            for (int i = 0; i < vs.Length; i++) vs[i].y = h[i] * borde[i];
            malla.vertices = vs;
            malla.RecalculateNormals();
        }

        void Paso()
        {
            int n = N + 1;
            float c = velocidadOnda;
            // h' = 2h - hAntes + c·(vecinos - 4h), luego amortiguado; se guarda en hAntes y se intercambia
            for (int y = 1; y < N; y++)
            {
                int fila = y * n;
                for (int x = 1; x < N; x++)
                {
                    int i = fila + x;
                    float lap = h[i - 1] + h[i + 1] + h[i - n] + h[i + n] - 4f * h[i];
                    hAntes[i] = (2f * h[i] - hAntes[i] + c * lap) * amortiguar * (0.9f + 0.1f * borde[i]);
                }
            }
            var tmp = h; h = hAntes; hAntes = tmp;
        }
    }
}

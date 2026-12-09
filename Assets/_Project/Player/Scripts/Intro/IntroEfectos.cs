// Efectos de la intro hechos en código (sin assets nuevos):
//   - nubes de algodón para el vuelo,
//   - la "nube de pelea" de caricatura mientras el HelperBot rebusca (con estrellitas y piezas que salen volando),
//   - el chispazo eléctrico cuando el HelperBot se conecta a la cámara y a la Aeropedia,
//   - sonidos sintetizados: bip de voz robot, rebuscar, pop y chispas.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class IntroEfectos
{
    public static Material Lit(Color c, float suavidad, Color emision)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", suavidad);
        if (emision.maxColorComponent > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emision);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        return m;
    }

    /// <summary>Material sin luz con transparencia y color por vértice (rayos, estelas de viento).</summary>
    public static Material Linea() => new Material(Shader.Find("Sprites/Default"));

    public static Transform Esfera(Transform padre, Vector3 pos, Vector3 tam, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(go.GetComponent<Collider>());
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos; go.transform.localScale = tam;
        return go.transform;
    }

    public static Transform Caja(Transform padre, Vector3 pos, Vector3 tam, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(go.GetComponent<Collider>());
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos; go.transform.localScale = tam;
        return go.transform;
    }

    /// <summary>Nube de algodón: un racimo de esferas achatadas, más gordas al centro.</summary>
    public static Transform Nube(Transform padre, Vector3 centro, float tam, Material m)
    {
        var raiz = new GameObject("Nube").transform;
        raiz.SetParent(padre, false);
        raiz.position = centro;
        raiz.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        int n = Random.Range(6, 10);
        for (int i = 0; i < n; i++)
        {
            float x = (i / (float)(n - 1) * 2f - 1f) * tam * 0.85f + Random.Range(-0.15f, 0.15f) * tam;
            float centrado = 1f - Mathf.Abs(x) / (tam * 1.3f);
            var p = new Vector3(x, Random.Range(0f, 0.25f) * tam * centrado, Random.Range(-0.3f, 0.3f) * tam);
            float d = tam * Random.Range(0.55f, 0.85f) * centrado;
            Esfera(raiz, p, new Vector3(d, d * 0.72f, d * 0.9f), m);
        }
        return raiz;
    }

    // ------------------------------------------------------------------ nubes realistas
    /// <summary>
    /// Textura de una "bocanada" de nube: ruido fractal con borde suave, más clara arriba y gris azulada abajo.
    /// Muchas de estas, de frente a la cámara y superpuestas, forman una nube esponjosa.
    /// </summary>
    public static Texture2D TexturaNube(int tam, int semilla)
    {
        var tex = new Texture2D(tam, tam, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
        var px = new Color[tam * tam];
        float ox = semilla * 17.3f, oy = semilla * 31.7f;
        for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
            {
                float u = (x + 0.5f) / tam * 2f - 1f, v = (y + 0.5f) / tam * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                // ruido fractal (4 octavas) que "muerde" el borde
                float n = 0f, a = 0.5f, f = 2.2f;
                for (int o = 0; o < 4; o++) { n += a * Mathf.PerlinNoise(ox + u * f, oy + v * f); a *= 0.5f; f *= 2.1f; }
                float borde = Mathf.Clamp01((1f - r) * 1.6f + (n - 0.47f) * 1.5f);
                float alfa = Mathf.SmoothStep(0f, 1f, borde) * Mathf.Clamp01(0.55f + n * 0.7f);
                // luz: arriba blanco, abajo sombra azulada; el ruido da relieve
                float luz = Mathf.Clamp01(0.62f + v * 0.28f + (n - 0.5f) * 0.55f);
                var c = Color.Lerp(new Color(0.66f, 0.74f, 0.86f), Color.white, luz);
                c.a = alfa;
                px[y * tam + x] = c;
            }
        tex.SetPixels(px); tex.Apply(true);
        return tex;
    }

    static Mesh quad;
    static Mesh Quad()
    {
        if (quad != null) return quad;
        quad = new Mesh { name = "QuadNube" };
        quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
        quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
        quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        quad.RecalculateBounds();
        return quad;
    }

    /// <summary>
    /// Cúmulo: 14-24 bocanadas en un elipsoide de base plana; las de abajo más grises y las de arriba más blancas.
    /// Las bocanadas se giran hacia la cámara con <see cref="NubesDeFrente"/>.
    /// </summary>
    public static Transform NubeRealista(Transform padre, Vector3 centro, float tam, Material[] mats, NubesDeFrente frente)
    {
        var raiz = new GameObject("Nube").transform;
        raiz.SetParent(padre, false);
        raiz.position = centro;
        int n = Random.Range(10, 16);
        var bloque = new MaterialPropertyBlock();
        for (int i = 0; i < n; i++)
        {
            // más ancha que alta, abultada arriba y con la base casi plana
            Vector3 p = Random.insideUnitSphere;
            p = new Vector3(p.x * tam * 1.25f, Mathf.Abs(p.y) * tam * 0.45f, p.z * tam * 0.8f);
            float alto = p.y / (tam * 0.45f);
            float d = tam * Random.Range(0.55f, 0.95f) * (1f - 0.35f * new Vector2(p.x / (tam * 1.25f), p.z / (tam * 0.8f)).magnitude);
            var go = new GameObject("Bocanada", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(raiz, false);
            go.transform.localPosition = p;
            go.transform.localScale = Vector3.one * d;
            go.GetComponent<MeshFilter>().sharedMesh = Quad();
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mats[Random.Range(0, mats.Length)];
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            float tono = Mathf.Lerp(0.8f, 1f, alto) * Random.Range(0.96f, 1.02f);
            bloque.SetColor("_Color", new Color(tono * 0.97f, tono * 0.985f, Mathf.Min(1f, tono * 1.02f), Random.Range(0.75f, 0.95f)));
            r.SetPropertyBlock(bloque);
            frente.Agregar(go.transform, Random.Range(0f, 360f));
        }
        return raiz;
    }

    // ------------------------------------------------------------------ sonidos sintetizados
    const int F = 44100;

    static AudioClip Clip(string nombre, float[] datos)
    {
        var c = AudioClip.Create(nombre, datos.Length, 1, F, false);
        c.SetData(datos, 0);
        return c;
    }

    /// <summary>Bip corto de voz de robot (se repite mientras habla, con tono al azar).</summary>
    public static AudioClip Bip()
    {
        int n = (int)(F * 0.065f);
        var d = new float[n];
        double fase = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)F, u = i / (float)n;
            float f = Mathf.Lerp(560f, 720f, u) + 40f * Mathf.Sin(t * 2f * Mathf.PI * 38f);
            fase += 2.0 * Mathf.PI * f / F;
            float env = Mathf.Min(1f, t / 0.006f) * Mathf.Pow(1f - u, 1.6f);
            d[i] = (float)(System.Math.Sin(fase) + 0.25 * System.Math.Sin(fase * 2.0) + 0.12 * System.Math.Sin(fase * 3.0)) * 0.42f * env;
        }
        return Clip("IntroBip", d);
    }

    /// <summary>Rebuscar entre cosas: ruido de tela y golpecitos, en bucle.</summary>
    public static AudioClip Rebuscar()
    {
        var r = new System.Random(7);
        int n = F;                                  // 1 s, en bucle
        var d = new float[n];
        float lp = 0f;
        var golpes = new List<int>();
        for (int k = 0; k < 9; k++) golpes.Add(r.Next(0, n - 4000));
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)F;
            float ruido = (float)(r.NextDouble() * 2.0 - 1.0);
            lp += (ruido - lp) * 0.18f;
            float am = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f * 7f + Mathf.Sin(t * 13f)));
            float v = lp * am * 0.55f;
            foreach (int g in golpes)
            {
                int j = i - g;
                if (j >= 0 && j < 3500) v += Mathf.Sin(j / (float)F * 2f * Mathf.PI * (190f - j * 0.02f)) * Mathf.Exp(-j / 500f) * 0.4f;
            }
            float borde = Mathf.Min(1f, Mathf.Min(i, n - 1 - i) / 400f);   // sin clic en el bucle
            d[i] = v * borde;
        }
        return Clip("IntroRebuscar", d);
    }

    /// <summary>"¡Pop!" al aparecer un objeto.</summary>
    public static AudioClip Pop()
    {
        int n = (int)(F * 0.18f);
        var d = new float[n];
        double fase = 0;
        for (int i = 0; i < n; i++)
        {
            float u = i / (float)n;
            float f = Mathf.Lerp(260f, 1150f, Mathf.Sqrt(u));
            fase += 2.0 * Mathf.PI * f / F;
            d[i] = (float)System.Math.Sin(fase) * Mathf.Min(1f, i / 80f) * Mathf.Pow(1f - u, 2f) * 0.7f;
        }
        return Clip("IntroPop", d);
    }

    /// <summary>Chispas de cortocircuito: chasquidos y zumbido eléctrico.</summary>
    public static AudioClip Chispas()
    {
        var r = new System.Random(11);
        int n = (int)(F * 1.6f);
        var d = new float[n];
        float chasquido = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)F, u = i / (float)n;
            if (r.NextDouble() < 0.0016) chasquido = 1f;
            chasquido *= 0.9965f;
            float ruido = (float)(r.NextDouble() * 2.0 - 1.0);
            float zumbido = Mathf.Sign(Mathf.Sin(t * 2f * Mathf.PI * 120f)) * 0.08f + Mathf.Sin(t * 2f * Mathf.PI * 240f) * 0.05f;
            float env = Mathf.Min(1f, t / 0.02f) * (u > 0.8f ? (1f - u) / 0.2f : 1f);
            d[i] = (ruido * (0.12f + 0.7f * chasquido) + zumbido * (0.6f + 0.4f * Mathf.PerlinNoise(t * 20f, 0f))) * env * 0.8f;
        }
        return Clip("IntroChispas", d);
    }
}

/// <summary>Nube de pelea de caricatura: bolas de algodón que se agitan, estrellitas y piezas que salen disparadas.</summary>
public class NubePelea : MonoBehaviour
{
    float radio, t, tReventar = -1f, proximaPieza;
    Transform[] bolas; Vector3[] baseP; Vector3[] baseT; float[] fase;
    Material matNube, matEstrella; Material[] matPiezas;
    AudioSource bucle;

    struct Pieza { public Transform t; public Vector3 v, giro, escala; public float vida; }
    readonly List<Pieza> piezas = new List<Pieza>();

    public bool Terminada => tReventar >= 0f && t - tReventar > 0.45f;

    public static NubePelea Crear(Vector3 centro, float radio, AudioClip sonido)
    {
        var go = new GameObject("NubeDePelea");
        go.transform.position = centro;
        var n = go.AddComponent<NubePelea>();
        n.Armar(radio, sonido);
        return n;
    }

    void Armar(float r, AudioClip sonido)
    {
        radio = r;
        matNube = IntroEfectos.Lit(new Color(0.97f, 0.98f, 1f), 0.25f, new Color(0.32f, 0.34f, 0.38f));
        matEstrella = IntroEfectos.Lit(new Color(1f, 0.9f, 0.2f), 0.6f, new Color(1f, 0.75f, 0.1f) * 1.4f);
        matPiezas = new[]
        {
            IntroEfectos.Lit(new Color(0.3f, 0.8f, 1f), 0.85f, Color.black),
            IntroEfectos.Lit(new Color(0.65f, 0.95f, 0.25f), 0.85f, Color.black),
            IntroEfectos.Lit(new Color(1f, 0.55f, 0.75f), 0.85f, Color.black),
            IntroEfectos.Lit(new Color(0.85f, 0.88f, 0.92f), 0.9f, Color.black),
        };
        int n = 11;
        bolas = new Transform[n]; baseP = new Vector3[n]; baseT = new Vector3[n]; fase = new float[n];
        for (int i = 0; i < n; i++)
        {
            Vector3 dir = Random.onUnitSphere; dir.y *= 0.65f;
            baseP[i] = dir * radio * 0.55f;
            float d = radio * Random.Range(0.75f, 1.05f);
            baseT[i] = new Vector3(d, d * 0.9f, d);
            fase[i] = Random.value * 10f;
            bolas[i] = IntroEfectos.Esfera(transform, baseP[i], Vector3.zero, matNube);
        }
        if (sonido != null)
        {
            bucle = gameObject.AddComponent<AudioSource>();
            bucle.clip = sonido; bucle.loop = true; bucle.spatialBlend = 0f; bucle.volume = 0.55f; bucle.Play();
        }
    }

    public void Reventar() { if (tReventar < 0f) { tReventar = t; if (bucle != null) bucle.Stop(); } }

    void Update()
    {
        float dt = Time.deltaTime;
        t += dt;
        float entrada = Rebote(t / 0.3f);
        float salida = 1f;
        if (tReventar >= 0f)
        {
            float k = (t - tReventar) / 0.4f;
            salida = k < 0.25f ? 1f + k * 1.6f : Mathf.Max(0f, 1.4f * (1f - (k - 0.25f) / 0.75f));
            if (k >= 1f && piezas.Count == 0) { Destroy(gameObject); return; }
        }
        for (int i = 0; i < bolas.Length; i++)
        {
            float f = fase[i];
            Vector3 sacudir = new Vector3(Mathf.PerlinNoise(t * 9f, f) - 0.5f, Mathf.PerlinNoise(f, t * 9f) - 0.5f, Mathf.PerlinNoise(t * 9f + f, 3f) - 0.5f) * radio * 0.5f;
            bolas[i].localPosition = (baseP[i] + sacudir) * (tReventar >= 0f ? salida : 1f);
            float pulso = 1f + 0.2f * Mathf.Sin(t * 15f + f * 3f);
            bolas[i].localScale = baseT[i] * pulso * entrada * salida;
        }

        // piezas y estrellitas que salen disparadas de la pelea
        if (tReventar < 0f && t >= proximaPieza)
        {
            proximaPieza = t + Random.Range(0.06f, 0.14f);
            bool estrella = Random.value < 0.45f;
            Vector3 dir = Random.onUnitSphere; dir.y = Mathf.Abs(dir.y) * 0.8f + 0.4f;
            Transform p;
            if (estrella)
            {
                p = new GameObject("Estrella").transform; p.SetParent(transform, false);
                float s = radio * 0.22f;
                IntroEfectos.Caja(p, Vector3.zero, new Vector3(s, s * 0.22f, s * 0.22f), matEstrella);
                IntroEfectos.Caja(p, Vector3.zero, new Vector3(s * 0.22f, s, s * 0.22f), matEstrella);
                IntroEfectos.Caja(p, Vector3.zero, new Vector3(s * 0.7f, s * 0.18f, s * 0.18f), matEstrella).localRotation = Quaternion.Euler(0f, 0f, 45f);
                IntroEfectos.Caja(p, Vector3.zero, new Vector3(s * 0.7f, s * 0.18f, s * 0.18f), matEstrella).localRotation = Quaternion.Euler(0f, 0f, -45f);
            }
            else
            {
                var m = matPiezas[Random.Range(0, matPiezas.Length)];
                float s = radio * Random.Range(0.1f, 0.18f);
                p = Random.value < 0.5f ? IntroEfectos.Caja(transform, Vector3.zero, Vector3.one * s, m) : IntroEfectos.Esfera(transform, Vector3.zero, Vector3.one * s, m);
            }
            p.position = transform.position + dir * radio * 0.6f;
            piezas.Add(new Pieza { t = p, v = dir * radio * Random.Range(3.5f, 5.5f), giro = Random.insideUnitSphere * 720f, escala = p.localScale, vida = 0f });
        }
        for (int i = piezas.Count - 1; i >= 0; i--)
        {
            var q = piezas[i];
            q.vida += dt;
            q.v += Vector3.down * radio * 9f * dt;
            q.t.position += q.v * dt;
            q.t.Rotate(q.giro * dt, Space.Self);
            float s = q.vida < 0.6f ? 1f : Mathf.Max(0f, 1f - (q.vida - 0.6f) / 0.2f);
            q.t.localScale = q.escala * Mathf.Max(0.01f, s);
            if (q.vida > 0.8f) { Destroy(q.t.gameObject); piezas.RemoveAt(i); }
            else piezas[i] = q;
        }
    }

    static float Rebote(float x) { x = Mathf.Clamp01(x); return 1f + 2.7f * Mathf.Pow(x - 1f, 3f) + 1.7f * Mathf.Pow(x - 1f, 2f); }

    void OnDestroy()
    {
        Destroy(matNube); Destroy(matEstrella);
        if (matPiezas != null) foreach (var m in matPiezas) Destroy(m);
    }
}

/// <summary>Cortocircuito: rayos en zigzag del HelperBot a sus aparatos, chisporroteo y una luz que parpadea.</summary>
public class Chispazo : MonoBehaviour
{
    Transform origen; Vector3 alturaOrigen; Transform[] destinos;
    LineRenderer[] rayos; Light luz; Material mat;
    float duracion, t, proximo;

    public static Chispazo Crear(Transform origen, Vector3 alturaOrigen, Transform[] destinos, float duracion)
    {
        var go = new GameObject("Chispazo");
        var c = go.AddComponent<Chispazo>();
        c.origen = origen; c.alturaOrigen = alturaOrigen; c.destinos = destinos; c.duracion = duracion;
        c.Armar();
        return c;
    }

    void Armar()
    {
        mat = IntroEfectos.Linea();
        int n = destinos.Length * 2 + 4;                     // 2 rayos por aparato + chispitas alrededor del bot
        rayos = new LineRenderer[n];
        for (int i = 0; i < n; i++)
        {
            var go = new GameObject("Rayo"); go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = mat; lr.useWorldSpace = true; lr.positionCount = 12;
            lr.widthMultiplier = i < destinos.Length * 2 ? 0.035f : 0.02f;
            lr.numCapVertices = 2; lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false;
            Color c = i % 2 == 0 ? new Color(0.55f, 0.97f, 1f) : new Color(1f, 0.96f, 0.5f);
            lr.startColor = c; lr.endColor = c;
            rayos[i] = lr;
        }
        var l = new GameObject("Luz"); l.transform.SetParent(transform, false);
        luz = l.AddComponent<Light>(); luz.type = LightType.Point; luz.color = new Color(0.6f, 0.95f, 1f); luz.range = 4f; luz.intensity = 0f;
    }

    static Vector3 Centro(Transform x)
    {
        var rs = x.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return x.position;
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        return b.center;
    }

    void Update()
    {
        t += Time.deltaTime;
        if (origen == null || t >= duracion) { Destroy(gameObject); return; }
        Vector3 a = origen.position + alturaOrigen;
        luz.transform.position = a;
        luz.intensity = Random.Range(1.5f, 6f);
        if (t < proximo) return;
        proximo = t + 0.045f;
        int k = 0;
        foreach (var d in destinos)
        {
            Vector3 b = d != null ? Centro(d) : a;
            for (int j = 0; j < 2; j++, k++) Zigzag(rayos[k], a, b, 0.09f);
        }
        for (; k < rayos.Length; k++)
        {
            Vector3 b = a + Random.onUnitSphere * Random.Range(0.25f, 0.45f);
            Zigzag(rayos[k], a + (b - a) * 0.3f, b, 0.05f);
        }
    }

    static void Zigzag(LineRenderer lr, Vector3 a, Vector3 b, float amplitud)
    {
        lr.enabled = Random.value > 0.15f;
        Vector3 eje = b - a;
        Vector3 p1 = Vector3.Cross(eje, Vector3.up).normalized; if (p1.sqrMagnitude < 0.01f) p1 = Vector3.right;
        Vector3 p2 = Vector3.Cross(eje, p1).normalized;
        float largo = eje.magnitude;
        int n = lr.positionCount;
        for (int i = 0; i < n; i++)
        {
            float u = i / (float)(n - 1);
            float env = Mathf.Sin(u * Mathf.PI);
            Vector3 desvio = (p1 * Random.Range(-1f, 1f) + p2 * Random.Range(-1f, 1f)) * amplitud * largo * env;
            lr.SetPosition(i, a + eje * u + desvio);
        }
    }

    void OnDestroy() { if (mat != null) Destroy(mat); }
}

/// <summary>Gira cada bocanada de nube hacia la cámara (con su propio ángulo, para que no se repitan).</summary>
public class NubesDeFrente : MonoBehaviour
{
    readonly List<Transform> partes = new List<Transform>();
    readonly List<float> angulos = new List<float>();

    public void Agregar(Transform t, float angulo) { partes.Add(t); angulos.Add(angulo); }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 c = cam.transform.position;
        Vector3 arriba = cam.transform.up;
        for (int i = 0; i < partes.Count; i++)
        {
            var t = partes[i];
            if (t == null) continue;
            Vector3 hacia = t.position - c;
            if (hacia.sqrMagnitude < 1e-4f) continue;
            t.rotation = Quaternion.LookRotation(hacia, arriba) * Quaternion.Euler(0f, 0f, angulos[i]);
        }
    }
}

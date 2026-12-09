// Océano cristalino del Hub, con arrecife, cardúmenes y orcas.
//   - El mar (Isla/Mar) pasa a ser una superficie plana de agua transparente turquesa con ondulitas
//     brillantes; debajo, un fondo marino que sigue la costa: arena clara poco profunda junto a la isla que se
//     hunde y se oscurece hacia el azul profundo mar adentro, con cáusticas de luz que se mueven.
//   - Arrecife (ArteFuente/Oceano/arrecife_blender.py): manchones de coral ramificado, cerebro, abanicos,
//     esponjas de tubo, anémonas, estrellas y rocas cerca de la orilla; praderas de pasto marino en lo bajo y
//     bosques de algas altas (kelp) más afuera. Las algas se mecen (Oceano).
//   - Peces (ArteFuente/Oceano/peces_blender.py): cardúmenes de 9 especies que recorren la costa a poca
//     profundidad (CardumenPeces + PezNado). Sin sonido.
//   - 2 orcas que rodean la isla, salen a respirar, a veces saltan y se turnan para llamar (OrcaNado).
// Se aplica solo al dar Play con el Hub abierto (si falta la versión actual) o desde el menú
// Glossy Horizons > Hub > Océano > Mejorar. Lo nuevo queda en el objeto raíz "Oceano_Mejoras_vN".
using System;
using System.Collections.Generic;
using GlossyHorizons.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class LookFrutiger
{
    const int VersionOceano = 4;
    const string PrefijoOceano = "Oceano_Mejoras_v";
    const string CarpetaModelosOceano = "Assets/_Project/Shared/Models/Oceano";
    const string CarpetaMatsOceano = "Assets/_Project/Shared/Materials/Oceano";
    const string CarpetaTexOceano = "Assets/_Project/Shared/Textures/Oceano";
    const string CarpetaAudioOceano = "Assets/_Project/Shared/Audio/Oceano";

    [MenuItem("Glossy Horizons/Hub/Océano/Mejorar")]
    static void OceanoMenu()
    {
        var isla = BuscarIsla();
        if (isla == null) { EditorUtility.DisplayDialog("Océano", "No encontré la Isla en la escena abierta.", "OK"); return; }
        Oceano(isla);
        EditorSceneManager.MarkSceneDirty(isla.gameObject.scene);
        Debug.Log("[Océano] Listo. Guarda la escena (Ctrl+S).");
    }

    internal static void OceanoSiFalta()
    {
        var isla = BuscarIsla();
        if (isla == null) return;
        foreach (var go in isla.gameObject.scene.GetRootGameObjects())
            if (go.name == PrefijoOceano + VersionOceano && go.transform.Find("Huella_" + HuellaOceano()) != null) return;
        Oceano(isla);
        EditorSceneManager.MarkSceneDirty(isla.gameObject.scene);
        Debug.Log("[Océano] Mejoras aplicadas (versión " + VersionOceano + "). Guarda la escena para conservarlas.");
    }

    static Transform BuscarIsla()
    {
        var escena = EditorSceneManager.GetActiveScene();
        if (!escena.IsValid() || !escena.isLoaded) return null;
        foreach (var go in escena.GetRootGameObjects()) if (go.name == "Isla") return go.transform;
        return null;
    }

    static string HuellaOceano()
    {
        long ultimo = 0;
        void Mirar(string carpeta, string patron)
        {
            if (!System.IO.Directory.Exists(carpeta)) return;
            foreach (var a in System.IO.Directory.GetFiles(carpeta, patron, System.IO.SearchOption.AllDirectories))
                if (!a.EndsWith(".meta")) ultimo = Math.Max(ultimo, System.IO.File.GetLastWriteTimeUtc(a).Ticks);
        }
        Mirar("Assets/_Project/Shared/Scripts/Editor", "LookFrutiger.Oceano*.cs");
        Mirar(CarpetaModelosOceano, "*");
        Mirar(CarpetaTexOceano, "*");
        Mirar(CarpetaAudioOceano, "*");
        return VersionOceano + "_" + (ultimo / TimeSpan.TicksPerSecond).ToString("x");
    }

    // ================================================================== armado
    static void Oceano(Transform isla)
    {
        var mar = isla.Find("Mar");
        if (mar == null) { Debug.LogError("[Océano] No encontré Isla/Mar."); return; }
        AssetDatabase.Refresh();
        Carpeta(CarpetaMatsOceano);
        var escena = isla.gameObject.scene;
        foreach (var go in escena.GetRootGameObjects())
            if (go.name.StartsWith(PrefijoOceano)) Object.DestroyImmediate(go);
        var g = new GameObject(PrefijoOceano + VersionOceano).transform;
        EditorSceneManager.MoveGameObjectToScene(g.gameObject, escena);

        float nivel = mar.position.y;
        var centro = new Vector3(isla.position.x, nivel, isla.position.z);
        var costa = MedirCostaOceano(escena, centro, nivel, g);

        // ---------- superficie del mar: plana, transparente y brillante
        var oc = g.gameObject.AddComponent<Oceano>();
        oc.centro = centro; oc.nivel = nivel; oc.costa = costa;
        var malla = GuardarMalla(GlossyHorizons.Core.Oceano.Superficie(oc.medio, oc.uvMetros), $"{CarpetaModelosOceano}/Superficie_Mar.asset");
        mar.localScale = Vector3.one;
        var mf = mar.GetComponent<MeshFilter>();
        mf.sharedMesh = malla;
        var rMar = mar.GetComponent<Renderer>();
        rMar.sharedMaterial = MatAguaOceano();
        rMar.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        oc.mar = mf;
        // los discos blancos de espuma al pie del acantilado se ven como círculos raros (y sombrean el fondo)
        int apagados = 0;
        foreach (var tr in isla.GetComponentsInChildren<Transform>(true))
            if (tr.name == "Espuma" && tr.gameObject.activeSelf) { tr.gameObject.SetActive(false); apagados++; }
        Debug.Log($"[Océano] Discos de espuma de la orilla apagados: {apagados}.");

        // ---------- fondo marino
        var fondoGO = new GameObject("Fondo_Marino");
        fondoGO.transform.SetParent(g, false);
        fondoGO.AddComponent<MeshFilter>().sharedMesh = GuardarMalla(MallaFondo(centro, nivel, costa), $"{CarpetaModelosOceano}/Fondo_Marino.asset");
        var rf = fondoGO.AddComponent<MeshRenderer>();
        rf.sharedMaterials = new[] { MatFondoOceano(), MatCausticasOceano() };
        oc.fondo = rf;

        // ---------- arrecife, algas, peces y orcas
        var algas = new List<Transform>();
        int nArrecife = Arrecife(g, oc, algas);
        oc.algas = algas.ToArray();
        int nPeces = Cardumenes(g, oc);
        int nOrcas = Orcas(g, oc);

        new GameObject("Huella_" + HuellaOceano()).transform.SetParent(g, false);
        float rmin = float.MaxValue, rmax = 0f; foreach (var r in costa) { rmin = Mathf.Min(rmin, r); rmax = Mathf.Max(rmax, r); }
        Debug.Log($"[Océano] Agua cristalina sobre fondo marino (costa entre {rmin:0} y {rmax:0} m del centro), {nArrecife} piezas de arrecife " +
                  $"({algas.Count} algas que se mecen), {nPeces} peces en cardúmenes y {nOrcas} orcas.");
    }

    static void Carpeta(string ruta)
    {
        if (AssetDatabase.IsValidFolder(ruta)) return;
        int i = ruta.LastIndexOf('/');
        Carpeta(ruta.Substring(0, i));
        AssetDatabase.CreateFolder(ruta.Substring(0, i), ruta.Substring(i + 1));
    }

    static Mesh GuardarMalla(Mesh m, string ruta)
    {
        var vieja = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
        if (vieja != null)
        {
            vieja.Clear();
            EditorUtility.CopySerialized(m, vieja);
            vieja.name = System.IO.Path.GetFileNameWithoutExtension(ruta);
            EditorUtility.SetDirty(vieja);
            return vieja;
        }
        m.name = System.IO.Path.GetFileNameWithoutExtension(ruta);
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }

    /// <summary>Radio de la costa por grado: el punto de tierra (sobre el agua) más alejado del centro en esa dirección.</summary>
    static float[] MedirCostaOceano(UnityEngine.SceneManagement.Scene escena, Vector3 centro, float nivel, Transform excluir)
    {
        var costa = new float[360];
        foreach (var raiz in escena.GetRootGameObjects())
        {
            if (raiz.name != "Isla" && raiz.name != "Zona_Mirador") continue;
            foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || mf.name == "Mar" || mf.transform.IsChildOf(excluir)) continue;
                if (mf.GetComponentInParent<DolphinSwim>() != null || mf.name.StartsWith("Espuma")) continue;
                var r = mf.GetComponent<Renderer>();
                if (r == null || !r.enabled || r.bounds.size.x > 500f) continue;
                var mm = mf.transform.localToWorldMatrix;
                foreach (var v in mf.sharedMesh.vertices)
                {
                    var w = mm.MultiplyPoint3x4(v);
                    if (w.y < nivel + 0.15f) continue;
                    float rad = new Vector2(w.x - centro.x, w.z - centro.z).magnitude;
                    int k = Mathf.FloorToInt(GlossyHorizons.Core.Oceano.Angulo(centro, w)) % 360;
                    if (rad > costa[k]) costa[k] = rad;
                }
            }
        }
        // huecos sin vértices: interpolar con los vecinos
        for (int k = 0; k < 360; k++)
        {
            if (costa[k] > 0f) continue;
            int a = k, b = k;
            for (int i = 1; i < 180 && costa[(k - i + 360) % 360] <= 0f; i++) a = (k - i - 1 + 360) % 360;
            for (int i = 1; i < 180 && costa[(k + i) % 360] <= 0f; i++) b = (k + i + 1) % 360;
            costa[k] = Mathf.Max(costa[(k - 1 + 360) % 360], costa[(k + 1) % 360], (costa[a] + costa[b]) * 0.5f, 40f);
        }
        // suavizar: máximo de los vecinos (no meter el mar dentro de la tierra) y luego promedio
        var tmp = new float[360];
        for (int k = 0; k < 360; k++) { float m = 0f; for (int i = -3; i <= 3; i++) m = Mathf.Max(m, costa[(k + i + 360) % 360]); tmp[k] = m; }
        for (int k = 0; k < 360; k++) { float s = 0f; for (int i = -3; i <= 3; i++) s += tmp[(k + i + 360) % 360]; costa[k] = s / 7f; }
        return costa;
    }

    // ================================================================== fondo marino
    static Color ColorFondo(float prof)
    {
        var arena = new Color(1f, 1f, 1f); var turquesa = new Color(0.62f, 0.9f, 0.92f);
        var azul = new Color(0.18f, 0.45f, 0.64f); var hondo = new Color(0.04f, 0.14f, 0.3f);
        if (prof < 4f) return arena;
        if (prof < 9f) return Color.Lerp(arena, turquesa, (prof - 4f) / 5f);
        if (prof < 20f) return Color.Lerp(turquesa, azul, (prof - 9f) / 11f);
        return Color.Lerp(azul, hondo, Mathf.Clamp01((prof - 20f) / 30f));
    }

    static Mesh MallaFondo(Vector3 centro, float nivel, float[] costa)
    {
        float[] ds = { -8, -4, 0, 2, 4, 6, 9, 12, 16, 20, 25, 30, 36, 43, 50, 60, 70, 85, 100, 120, 145, 175, 210, 250, 300, 360, 430, 520, 620, 740, 880, 1050, 1300 };
        var vs = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color>(); var tri = new List<int>();
        vs.Add(new Vector3(centro.x, nivel - 3f, centro.z)); uv.Add(new Vector2(centro.x, centro.z) / 7f); col.Add(Color.white);
        int anillos = ds.Length;
        for (int k = 0; k < 360; k++)
        {
            float a = k * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            foreach (var d in ds)
            {
                float r = Mathf.Max(1f, costa[k] + d);
                float prof = GlossyHorizons.Core.Oceano.ProfundidadFondo(d);
                var p = centro + dir * r; p.y = nivel - prof;
                vs.Add(p); uv.Add(new Vector2(p.x, p.z) / 7f); col.Add(ColorFondo(prof));
            }
        }
        int V(int k, int j) => 1 + (k % 360) * anillos + j;
        for (int k = 0; k < 360; k++)
        {
            tri.Add(0); tri.Add(V(k + 1, 0)); tri.Add(V(k, 0));
            for (int j = 0; j < anillos - 1; j++)
            {
                tri.Add(V(k, j)); tri.Add(V(k + 1, j)); tri.Add(V(k, j + 1));
                tri.Add(V(k + 1, j)); tri.Add(V(k + 1, j + 1)); tri.Add(V(k, j + 1));
            }
        }
        var m = new Mesh { name = "Fondo_Marino" };
        m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(vs); m.SetUVs(0, uv); m.SetColors(col); m.SetTriangles(tri, 0);
        m.RecalculateNormals();
        // que las normales miren arriba (el orden de los triángulos depende del sentido del ángulo)
        var n = m.normals;
        if (n.Length > 10 && n[10].y < 0f) { tri.Reverse(); m.SetTriangles(tri, 0); m.RecalculateNormals(); }
        m.RecalculateTangents(); m.RecalculateBounds();
        return m;
    }

    // ================================================================== materiales
    static Material MatOceano(string nombre, string shader)
    {
        string ruta = $"{CarpetaMatsOceano}/{nombre}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        var sh = Shader.Find(shader);
        if (m == null) { m = new Material(sh) { name = nombre }; AssetDatabase.CreateAsset(m, ruta); }
        if (m.shader != sh) m.shader = sh;
        return m;
    }

    static Material MatAguaOceano()
    {
        var m = MatOceano("Oceano_Agua", "Universal Render Pipeline/Lit");
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        m.SetColor("_BaseColor", new Color(0.26f, 0.78f, 0.9f, 0.42f));
        m.SetTexture("_BaseMap", Texture2D.whiteTexture);
        m.SetTextureScale("_BaseMap", new Vector2(4f, 4f));
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Shared/Textures/Piscina/T_Piscina_Ondas_Normal.png"));
        m.SetFloat("_BumpScale", 0.55f); m.EnableKeyword("_NORMALMAP");
        m.SetFloat("_Smoothness", 0.97f); m.SetFloat("_Metallic", 0f);
        m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(0.02f, 0.07f, 0.09f));
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material MatFondoOceano()
    {
        // Particles/Lit: usa los colores de los vértices (la arena se vuelve azul profundo mar adentro)
        var m = MatOceano("Oceano_Fondo", "Universal Render Pipeline/Particles/Lit");
        m.SetFloat("_Surface", 0f);
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{CarpetaTexOceano}/T_Fondo_Arena.png"));
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{CarpetaTexOceano}/T_Fondo_Arena_Normal.png"));
        m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP");
        m.SetFloat("_Smoothness", 0.3f); m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material MatCausticasOceano()
    {
        var m = MatOceano("Oceano_Causticas", "Universal Render Pipeline/Particles/Unlit");
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f); m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 2990;
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Shared/Textures/Piscina/T_Piscina_Causticas.png"));
        m.SetTextureScale("_BaseMap", Vector2.one * 1.5f);
        m.SetColor("_BaseColor", new Color(0.42f, 0.68f, 0.72f, 1f));
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Material brillante tipo gel / caramelo para el arrecife.</summary>
    static Material Brillante(string nombre, Color c, float suave, float emision = 0f, bool dosCaras = false)
    {
        var m = MatOceano(nombre, "Universal Render Pipeline/Lit");
        m.SetColor("_BaseColor", c);
        m.SetTexture("_BaseMap", null);
        m.SetFloat("_Smoothness", suave); m.SetFloat("_Metallic", 0f);
        if (emision > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * emision); }
        else m.DisableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        m.SetFloat("_Cull", dosCaras ? 0f : 2f);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    // ================================================================== arrecife
    static GameObject ModeloArrecife(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"{CarpetaModelosOceano}/Arrecife/{n}.fbx");

    static int Arrecife(Transform g, Oceano oc, List<Transform> algas)
    {
        var mats = new Dictionary<string, Material>
        {
            { "Coral_Rosa", Brillante("Coral_Rosa", new Color(1f, 0.42f, 0.62f), 0.85f, 0.08f) },
            { "Coral_Lima", Brillante("Coral_Lima", new Color(0.62f, 0.95f, 0.3f), 0.8f, 0.06f) },
            { "Coral_Violeta", Brillante("Coral_Violeta", new Color(0.62f, 0.45f, 1f), 0.85f, 0.1f) },
            { "Coral_Naranja", Brillante("Coral_Naranja", new Color(1f, 0.55f, 0.18f), 0.8f, 0.06f) },
            { "Coral_Interior", Brillante("Coral_Interior", new Color(0.5f, 0.18f, 0.1f), 0.5f, 0f, true) },
            { "Anemona_Base", Brillante("Anemona_Base", new Color(0.3f, 0.85f, 0.92f), 0.9f, 0.05f) },
            { "Anemona_Tentaculo", Brillante("Anemona_Tentaculo", new Color(1f, 0.45f, 0.82f), 0.85f, 0.25f) },
            { "Alga_Verde", Brillante("Alga_Verde", new Color(0.14f, 0.55f, 0.26f), 0.7f, 0f, true) },
            { "Alga_Clara", Brillante("Alga_Clara", new Color(0.45f, 0.82f, 0.35f), 0.6f, 0f, true) },
            { "Estrella_Naranja", Brillante("Estrella_Naranja", new Color(1f, 0.48f, 0.15f), 0.75f, 0.05f) },
            { "Roca_Mar", Brillante("Roca_Mar", new Color(0.62f, 0.6f, 0.55f), 0.3f) },
        };
        Material PorNombre(Renderer r, int i)
        {
            var n = r.sharedMaterials[i] != null ? r.sharedMaterials[i].name : "";
            foreach (var kv in mats) if (n.StartsWith(kv.Key)) return kv.Value;
            return mats["Roca_Mar"];
        }
        var modelos = new Dictionary<string, GameObject>();
        foreach (var n in new[] { "Coral_Rama", "Coral_Cerebro", "Coral_Abanico", "Coral_Tubos", "Anemona", "Alga_Kelp", "Pasto_Marino", "Estrella_Mar", "Roca_Mar" })
        {
            var m = ModeloArrecife(n);
            if (m == null) { Debug.LogError($"[Océano] Falta el modelo {n}."); return 0; }
            modelos[n] = m;
        }
        var raiz = new GameObject("Arrecife").transform; raiz.SetParent(g, false);
        var rnd = new System.Random(77);
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        int total = 0;

        Transform Poner(string n, Transform padre, float ang, float d, float escala, float hundir = 0.05f)
        {
            var p = oc.Punto(ang, d);
            p.y = oc.nivel - GlossyHorizons.Core.Oceano.ProfundidadFondo(d) - hundir * escala;
            var go = Object.Instantiate(modelos[n], padre, false);
            go.name = n;
            go.transform.position = p;
            go.transform.rotation = Quaternion.Euler(0f, R(0f, 360f), 0f) * go.transform.rotation;
            go.transform.localScale = go.transform.localScale * escala;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var lista = r.sharedMaterials;
                for (int i = 0; i < lista.Length; i++) lista[i] = PorNombre(r, i);
                r.sharedMaterials = lista;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            total++;
            return go.transform;
        }

        // manchones de coral cerca de la orilla
        var gc = new GameObject("Corales").transform; gc.SetParent(raiz, false);
        string[] corales = { "Coral_Rama", "Coral_Rama", "Coral_Cerebro", "Coral_Abanico", "Coral_Abanico", "Coral_Tubos", "Anemona", "Anemona", "Roca_Mar" };
        for (int i = 0; i < 72; i++)
        {
            float ang = i * 5f + R(-2f, 2f), d0 = R(3f, 38f);
            int n = rnd.Next(4, 9);
            for (int k = 0; k < n; k++)
            {
                float a = ang + R(-1.4f, 1.4f), d = Mathf.Max(1.5f, d0 + R(-4f, 4f));
                var nom = corales[rnd.Next(corales.Length)];
                float esc = nom == "Coral_Abanico" ? R(1.6f, 2.6f) : nom == "Roca_Mar" ? R(0.8f, 1.8f) : R(1.1f, 2.1f);
                Poner(nom, gc, a, d, esc, nom == "Roca_Mar" ? 0.15f : 0.05f);
            }
            if (rnd.NextDouble() < 0.5) Poner("Estrella_Mar", gc, ang + R(-2f, 2f), Mathf.Max(1.5f, d0 + R(-5f, 5f)), R(1.6f, 2.6f), 0f);
        }
        // praderas de pasto marino en lo bajo
        var gp = new GameObject("Pasto_Marino").transform; gp.SetParent(raiz, false);
        for (int i = 0; i < 30; i++)
        {
            float ang = R(0f, 360f), d0 = R(1f, 16f);
            for (int k = 0; k < 7; k++)
                algas.Add(Poner("Pasto_Marino", gp, ang + R(-0.8f, 0.8f), Mathf.Max(0.8f, d0 + R(-3f, 3f)), R(1.4f, 2.4f), 0f));
        }
        // bosques de kelp más afuera (no llegan a la superficie)
        var gk = new GameObject("Kelp").transform; gk.SetParent(raiz, false);
        for (int i = 0; i < 16; i++)
        {
            float ang = i * 22.5f + R(-6f, 6f), d0 = R(28f, 70f);
            for (int k = 0; k < 6; k++)
            {
                float d = d0 + R(-6f, 6f);
                float prof = GlossyHorizons.Core.Oceano.ProfundidadFondo(d);
                float esc = Mathf.Min(R(1.3f, 2.1f), (prof - 1f) / 4.2f);
                if (esc < 0.6f) continue;
                algas.Add(Poner("Alga_Kelp", gk, ang + R(-1.5f, 1.5f), d, esc, 0f));
            }
        }
        // estrellas y rocas sueltas sobre la arena
        for (int i = 0; i < 40; i++) Poner("Estrella_Mar", gc, R(0f, 360f), R(1f, 22f), R(1.5f, 2.5f), 0f);
        for (int i = 0; i < 40; i++) Poner("Roca_Mar", gc, R(0f, 360f), R(4f, 50f), R(1f, 2.6f), 0.2f);
        return total;
    }

    // ================================================================== peces y orcas
    [Serializable] class OceanoMat { public string nombre; public float[] color; public string tex; public string normal; public float suave; public float metal; }
    [Serializable] class OceanoEspecie { public string nombre; public string tipo; public OceanoMat[] materiales; }
    [Serializable] class OceanoManifiesto { public OceanoEspecie[] especies; }

    static Dictionary<string, OceanoEspecie> especiesOceano;

    static Material MatPez(OceanoMat d)
    {
        var m = MatOceano(d.nombre, "Universal Render Pipeline/Lit");
        var c = d.color != null && d.color.Length >= 3 ? new Color(d.color[0], d.color[1], d.color[2]).gamma : Color.white;
        var tex = string.IsNullOrEmpty(d.tex) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>($"{CarpetaModelosOceano}/Texturas/{d.tex}");
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", tex != null ? Color.white * Mathf.Max(c.maxColorComponent, 0.85f) : c);
        var nrm = string.IsNullOrEmpty(d.normal) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>($"{CarpetaModelosOceano}/Texturas/{d.normal}");
        m.SetTexture("_BumpMap", nrm);
        if (nrm != null) { m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1f); } else m.DisableKeyword("_NORMALMAP");
        m.SetFloat("_Smoothness", Mathf.Clamp(Mathf.Max(d.suave, 0.72f), 0f, 0.92f));     // brillantes, estilo Frutiger
        m.SetFloat("_Metallic", Mathf.Min(d.metal, 0.2f));
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Pez (u orca) listo para nadar: un pivote que mira hacia +Z con el modelo adentro y PezNado.</summary>
    static Transform CrearPez(string especie, Transform padre, float largo)
    {
        var modelo = AssetDatabase.LoadAssetAtPath<GameObject>($"{CarpetaModelosOceano}/{especie}.fbx");
        if (modelo == null || especiesOceano == null || !especiesOceano.TryGetValue(especie, out var info)) return null;
        var mats = new Dictionary<string, Material>();
        foreach (var d in info.materiales) mats[d.nombre] = MatPez(d);

        var pivote = new GameObject(especie).transform;
        pivote.SetParent(padre, false);
        var go = Object.Instantiate(modelo, pivote, false);
        go.name = "Modelo";
        go.transform.localScale = go.transform.localScale * largo;
        // girar el modelo para que la cabeza quede hacia +Z del pivote
        var cabeza = FindDeep(go.transform, "Cabeza");
        if (cabeza != null)
        {
            var dir = pivote.InverseTransformPoint(cabeza.position); dir.y = 0f;
            if (dir.sqrMagnitude > 1e-6f) go.transform.localRotation = Quaternion.FromToRotation(dir.normalized, Vector3.forward) * go.transform.localRotation;
        }
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var lista = r.sharedMaterials;
            for (int i = 0; i < lista.Length; i++)
                if (lista[i] != null && mats.TryGetValue(lista[i].name, out var m)) lista[i] = m;
            r.sharedMaterials = lista;
            if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = false;
            r.shadowCastingMode = largo > 2f ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var nado = pivote.gameObject.AddComponent<PezNado>();
        if (info.tipo == "onda") nado.onda = go.GetComponentInChildren<SkinnedMeshRenderer>();
        else
        {
            nado.cola1 = FindDeep(go.transform, "Tail_1"); nado.cola2 = FindDeep(go.transform, "Tail_2");
            nado.aletaI = FindDeep(go.transform, "Fin_L") ?? FindDeep(go.transform, "Flipper_L");
            nado.aletaD = FindDeep(go.transform, "Fin_R") ?? FindDeep(go.transform, "Flipper_R");
        }
        return pivote;
    }

    static bool CargarEspeciesOceano()
    {
        var json = AssetDatabase.LoadAssetAtPath<TextAsset>($"{CarpetaModelosOceano}/Peces_Materiales.json");
        if (json == null) { Debug.LogError("[Océano] Falta Peces_Materiales.json (corre ArteFuente/Oceano/peces_blender.py)."); return false; }
        var man = JsonUtility.FromJson<OceanoManifiesto>(json.text);
        especiesOceano = new Dictionary<string, OceanoEspecie>();
        foreach (var e in man.especies) especiesOceano[e.nombre] = e;
        return true;
    }

    static int Cardumenes(Transform g, Oceano oc)
    {
        if (!CargarEspeciesOceano()) return 0;
        var raiz = new GameObject("Peces").transform; raiz.SetParent(g, false);
        // especie, cuántos por cardumen, largo (m), velocidad, profundidad, cardúmenes
        var tabla = new (string esp, int n, float largo, float vel, float prof, int grupos)[]
        {
            ("Pez_Neon", 18, 0.32f, 1.6f, 0.9f, 2),
            ("Pez_Payaso", 6, 0.42f, 1.1f, 1.1f, 2),
            ("Pez_Cirujano_Azul", 8, 0.55f, 1.4f, 1.3f, 2),
            ("Pez_Cirujano_Amarillo", 10, 0.5f, 1.4f, 1.0f, 2),
            ("Pez_Angel", 6, 0.62f, 0.9f, 1.6f, 1),
            ("Pez_Idolo", 6, 0.58f, 1.0f, 1.4f, 1),
            ("Pez_Mariposa", 7, 0.5f, 1.2f, 1.2f, 2),
            ("Pez_Loro", 5, 0.8f, 1.0f, 1.8f, 2),
            ("Pez_Leon", 3, 0.6f, 0.6f, 2.0f, 2),
        };
        var rnd = new System.Random(19);
        int total = 0, grupo = 0, totalGrupos = 0;
        foreach (var e in tabla) totalGrupos += e.grupos;
        foreach (var e in tabla)
            for (int k = 0; k < e.grupos; k++)
            {
                var c = new GameObject($"Cardumen_{e.esp}_{k + 1}").transform; c.SetParent(raiz, false);
                var cp = c.gameObject.AddComponent<CardumenPeces>();
                cp.angulo = (grupo * 360f / totalGrupos + (float)rnd.NextDouble() * 8f) % 360f;
                cp.distancia = 5f + (float)rnd.NextDouble() * 14f;
                cp.profundidad = e.prof; cp.velocidad = e.vel;
                cp.sentido = grupo % 2 == 0 ? 1 : -1;
                cp.dispersion = Mathf.Clamp(e.largo * Mathf.Sqrt(e.n) * 1.3f, 1f, 3.5f);
                var lista = new List<Transform>();
                var centro = oc.Punto(cp.angulo, cp.distancia); centro.y = oc.nivel - e.prof;
                for (int i = 0; i < e.n; i++)
                {
                    float largo = e.largo * (0.85f + (float)rnd.NextDouble() * 0.3f);
                    var pez = CrearPez(e.esp, c, largo);
                    if (pez == null) break;
                    pez.position = centro + new Vector3((float)rnd.NextDouble() - 0.5f, ((float)rnd.NextDouble() - 0.5f) * 0.4f, (float)rnd.NextDouble() - 0.5f) * cp.dispersion * 2f;
                    lista.Add(pez); total++;
                }
                cp.peces = lista.ToArray();
                grupo++;
            }
        return total;
    }

    static AudioClip[] ClipsOceano(string prefijo, int n)
    {
        var l = new List<AudioClip>();
        for (int i = 1; i <= n; i++)
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>($"{CarpetaAudioOceano}/{prefijo}_{i}.wav");
            if (c != null) l.Add(c);
        }
        return l.ToArray();
    }

    static int Orcas(Transform g, Oceano oc)
    {
        if (especiesOceano == null && !CargarEspeciesOceano()) return 0;
        var raiz = new GameObject("Orcas").transform; raiz.SetParent(g, false);
        var llamados = ClipsOceano("Orca_Llamado", 6); var resoplidos = ClipsOceano("Orca_Resoplido", 2);
        int n = 0;
        for (int i = 0; i < 2; i++)
        {
            float largo = i == 0 ? 6.6f : 5.4f;          // una más grande, otra más chica (pareja)
            var orca = CrearPez("Orca", raiz, largo);
            if (orca == null) break;
            orca.name = i == 0 ? "Orca_1" : "Orca_2";
            var nado = orca.GetComponent<PezNado>(); nado.vertical = true; nado.frecuencia = 0.42f;
            var on = orca.gameObject.AddComponent<OrcaNado>();
            on.angulo = 30f - i * 2.5f; on.distancia = 34f + i * 5f; on.velocidad = 2.2f; on.largo = largo;
            on.profundidad = 2.6f + i * 0.3f; on.retrasoCiclo = i * 1.6f;
            on.llamados = llamados; on.resoplidos = resoplidos;
            var p = oc.Punto(on.angulo, on.distancia); p.y = oc.nivel - on.profundidad;
            orca.position = p;
            n++;
        }
        return n;
    }
}

[InitializeOnLoad]
static class OceanoAlDarPlay
{
    static OceanoAlDarPlay()
    {
        EditorApplication.playModeStateChanged += estado =>
        {
            if (estado != PlayModeStateChange.ExitingEditMode) return;
            var escena = EditorSceneManager.GetActiveScene();
            if (!escena.IsValid() || !escena.isLoaded || escena.name != "Hub") return;
            LookFrutiger.MiradorSiFalta();       // el mirador mueve el mar: primero él, después el océano
            LookFrutiger.OceanoSiFalta();
        };
    }
}

/// <summary>Importación de los modelos, texturas y sonidos del océano.</summary>
public class ImportarOceano : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith("Assets/_Project/Shared/Models/Oceano/")) return;
        var mi = (ModelImporter)assetImporter;
        mi.importAnimation = false;
        mi.animationType = ModelImporterAnimationType.None;
        mi.importBlendShapes = true;
        mi.importCameras = false; mi.importLights = false;
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/_Project/Shared/Models/Oceano/Texturas/") && !assetPath.StartsWith("Assets/_Project/Shared/Textures/Oceano/")) return;
        var ti = (TextureImporter)assetImporter;
        if (assetPath.Contains("_Normal")) ti.textureType = TextureImporterType.NormalMap;
        ti.maxTextureSize = 1024;
        ti.anisoLevel = 8;
        ti.wrapMode = assetPath.Contains("/Textures/Oceano/") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
    }
}

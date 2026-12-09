// Parque Frutiger Aero (Zona_Juegos/Plaza, al norte del Hub): mejoras sobre lo que arma HubPlaygroundBuilder.
//   - Centro: fuente-planeta (ArteFuente/Parque/planeta_fuente.py): globo de vidrio azul con meridianos, roto
//     arriba a la derecha, lleno de agua que se desborda en un chorro hasta una pileta de perla (FuentePlaneta
//     anima el agua, la salpicadura, las ondas y el sonido). Reemplaza al orbe del centro.
//   - Piso de la plaza: perla con juntas, anillo de vidrio aqua alrededor de la fuente, burbujas y camino aqua
//     (T_Parque_Piso, ArteFuente/Parque/generar_parque.py).
//   - Juegos (tobogán, columpios, balancín, trampolines, arco) de gel brillante translúcido aqua / lima / azul
//     y perla blanca en lugar de los colores planos.
//   - Bancas de cristal lima, faroles y jardineras Æther (los mismos modelos del mariposario).
// Se aplica solo al dar Play con el Hub abierto (si falta la versión actual) o desde el menú
// Glossy Horizons > Hub > Parque > Mejorar. Lo nuevo queda dentro de "Parque_Mejoras_vN".
using System.Collections.Generic;
using GlossyHorizons.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HP = GlossyHorizons.Core.EditorTools.HubPlaygroundBuilder;
using Object = UnityEngine.Object;

public static partial class LookFrutiger
{
    const int VersionParque = 2;
    const string PrefijoParque = "Parque_Mejoras_v";
    const string CarpetaModelosParque = "Assets/_Project/Shared/Models/Parque";
    const string CarpetaTexParque = "Assets/_Project/Shared/Textures/Parque";
    const string CarpetaMatsParque = "Assets/_Project/Shared/Materials/Parque";

    [MenuItem("Glossy Horizons/Hub/Parque/Mejorar")]
    static void ParqueMenu()
    {
        var plaza = BuscarParque();
        if (plaza == null) { EditorUtility.DisplayDialog("Parque", "No encontré Zona_Juegos/Plaza en la escena abierta.", "OK"); return; }
        Parque(plaza);
        EditorSceneManager.MarkSceneDirty(plaza.gameObject.scene);
        Debug.Log("[Parque] Mejorado. Guarda la escena (Ctrl+S).");
    }

    internal static void ParqueSiFalta()
    {
        var plaza = BuscarParque();
        if (plaza == null) return;
        var hecho = plaza.Find(PrefijoParque + VersionParque);
        if (hecho != null && hecho.Find("Huella_" + HuellaParque()) != null) return;
        Parque(plaza);
        EditorSceneManager.MarkSceneDirty(plaza.gameObject.scene);
        Debug.Log("[Parque] Mejoras aplicadas (versión " + VersionParque + "). Guarda la escena para conservarlas.");
    }

    static Transform BuscarParque()
    {
        var escena = EditorSceneManager.GetActiveScene();
        if (!escena.IsValid() || !escena.isLoaded) return null;
        foreach (var go in escena.GetRootGameObjects())
            if (go.name == "Zona_Juegos") return go.transform.Find("Plaza");
        return null;
    }

    static string HuellaParque()
    {
        long ultimo = 0;
        void Mirar(string carpeta, string patron)
        {
            if (!System.IO.Directory.Exists(carpeta)) return;
            foreach (var a in System.IO.Directory.GetFiles(carpeta, patron))
                if (!a.EndsWith(".meta")) ultimo = System.Math.Max(ultimo, System.IO.File.GetLastWriteTimeUtc(a).Ticks);
        }
        Mirar("Assets/_Project/Shared/Scripts/Editor", "LookFrutiger.Parque*.cs");
        Mirar(CarpetaModelosParque, "*");
        Mirar(CarpetaTexParque, "*");
        Mirar("Assets/_Project/Shared/Audio/Parque", "*");
        return VersionParque + "_" + (ultimo / System.TimeSpan.TicksPerSecond).ToString("x");
    }

    static void Parque(Transform plaza)
    {
        HP.LoadMaterials();
        AssetDatabase.Refresh();
        if (!AssetDatabase.IsValidFolder(CarpetaMatsParque)) AssetDatabase.CreateFolder("Assets/_Project/Shared/Materials", "Parque");

        for (int i = plaza.childCount - 1; i >= 0; i--)
            if (plaza.GetChild(i).name.StartsWith(PrefijoParque)) Object.DestroyImmediate(plaza.GetChild(i).gameObject);
        var g = new GameObject(PrefijoParque + VersionParque).transform;
        g.SetParent(plaza, false);

        // ---------- piso
        var piso = MatParque("Parque_Piso");
        piso.SetColor("_BaseColor", Color.white);
        piso.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{CarpetaTexParque}/T_Parque_Piso.png"));
        piso.SetTextureScale("_BaseMap", Vector2.one);
        piso.SetFloat("_Smoothness", 0.78f); piso.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(piso);
        var pisoT = plaza.Find("Plaza_Piso");
        if (pisoT != null) pisoT.GetComponent<Renderer>().sharedMaterial = piso;

        // ---------- juegos de gel brillante
        var blanco = HP.Candy("Aether_Blanco", new Color(0.97f, 0.98f, 1f), 0.95f);
        var cambio = new Dictionary<string, Material>
        {
            { "Juego_Rosa", Gel("Parque_Gel_Aqua", new Color(0.3f, 0.88f, 1f)) },
            { "Juego_Amarillo", Gel("Parque_Gel_Lima", new Color(0.66f, 1f, 0.25f)) },
            { "Juego_Azul", Gel("Parque_Gel_Azul", new Color(0.2f, 0.55f, 1f)) },
            { "Juego_Verde", Gel("Parque_Gel_Verde", new Color(0.35f, 0.95f, 0.55f)) },
            { "M_MarcoBlanco", blanco },
        };
        int recoloreados = 0;
        foreach (var r in plaza.GetComponentsInChildren<Renderer>(true))
        {
            if (r.transform.IsChildOf(g)) continue;
            var lista = r.sharedMaterials; bool cambiado = false;
            for (int i = 0; i < lista.Length; i++)
                if (lista[i] != null && cambio.TryGetValue(lista[i].name, out var m)) { lista[i] = m; cambiado = true; }
            if (cambiado) { r.sharedMaterials = lista; recoloreados++; }
        }

        // ---------- fuente-planeta en el centro
        var orbe = plaza.Find("Orbe_Central");
        if (orbe != null) orbe.gameObject.SetActive(false);
        bool fuente = FuentePlanetaCentro(g, blanco);

        // ---------- bancas de cristal
        int bancasN = 0;
        var mBanca = ModeloMariposario("Banca_Cristal");
        var bancas = plaza.Find("Bancas");
        if (bancas != null && mBanca != null)
        {
            var lima = Cristal("Mariposario_CristalLima", new Color(0.62f, 1f, 0.22f), 0.55f, 0.15f);
            float giroBanca = GiroFrente(mBanca, go => -AltoHorizontal(go, "Asiento"));
            foreach (Transform b in bancas)
            {
                for (int i = b.childCount - 1; i >= 0; i--) Object.DestroyImmediate(b.GetChild(i).gameObject);
                foreach (var c in b.GetComponents<Collider>()) Object.DestroyImmediate(c);
                Instanciar(mBanca, b, Vector3.zero, giroBanca, 1f, n => n.StartsWith("Base") ? HP.mChrome : lima);
                var col = b.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.47f, 0f); col.size = new Vector3(2.3f, 0.14f, 0.7f);
                bancasN++;
            }
        }

        // ---------- faroles Æther (en lugar del poste con esfera)
        int farolesN = 0;
        var mFarol = ModeloMariposario("Farol_Aether");
        var faroles = plaza.Find("Faroles");
        if (faroles != null && mFarol != null)
        {
            var vidrio = Cristal("Mariposario_Farol", new Color(0.55f, 1f, 0.95f), 0.6f, 1.4f);
            float giroFarol = GiroFrente(mFarol, go => CentroHorizontal(go, "Orbe"));
            var gf = HP.Group("Faroles_Aether", g, Vector3.zero);
            foreach (Transform t in faroles)
            {
                if (!t.name.EndsWith("_Poste")) { t.gameObject.SetActive(false); continue; }
                t.gameObject.SetActive(false);
                var p = new Vector3(t.localPosition.x, 0f, t.localPosition.z);
                var f = HP.Group("Farol", gf, p);
                f.localRotation = Quaternion.LookRotation(-p.normalized, Vector3.up);       // el orbe hacia el centro
                Instanciar(mFarol, f, Vector3.zero, giroFarol, 1.25f, n => n.StartsWith("Orbe") ? vidrio : n.StartsWith("Base") ? HP.mChrome : blanco);
                var col = f.gameObject.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, 1.5f, 0f); col.radius = 0.15f; col.height = 3f;
                farolesN++;
            }
        }

        // ---------- jardineras Æther con monsteras (en lugar de maceta + esfera verde)
        int jardN = 0;
        var mJard = ModeloMariposario("Jardinera_Aether"); var mMonstera = ModeloMariposario("Planta_Monstera");
        var macetas = plaza.Find("Macetas");
        if (macetas != null && mJard != null)
        {
            var tierra = HP.Candy("Mariposario_Tierra", new Color(0.22f, 0.15f, 0.10f), 0.1f);
            var hojaM = HP.Candy("Monstera_Hoja", new Color(0.06f, 0.4f, 0.12f), 0.9f);
            var tallo = HP.Candy("Flor_Tallo", new Color(0.26f, 0.58f, 0.15f), 0.6f);
            var gj = HP.Group("Jardineras_Aether", g, Vector3.zero);
            var azar = new System.Random(8);
            foreach (Transform t in macetas)
            {
                t.gameObject.SetActive(false);
                if (!t.name.StartsWith("Maceta")) continue;
                var p = new Vector3(t.localPosition.x, 0f, t.localPosition.z);
                var j = HP.Group("Jardinera", gj, p);
                Instanciar(mJard, j, Vector3.zero, 0f, 1.5f, n => n.StartsWith("Aro") ? HP.mAqua : n.StartsWith("Tierra") ? tierra : blanco);
                var col = j.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.42f, 0f); col.size = new Vector3(2.15f, 0.84f, 2.15f);
                if (mMonstera != null)
                {
                    var pl = Instanciar(mMonstera, j, new Vector3(0f, 0.7f, 0f), (float)azar.NextDouble() * 360f, 1f, n => n.StartsWith("Hoja") ? hojaM : tallo);
                    AjustarAltura(pl, 1.4f + (float)azar.NextDouble() * 0.4f);
                }
                jardN++;
            }
        }

        new GameObject("Huella_" + HuellaParque()).transform.SetParent(g, false);
        Debug.Log($"[Parque] Piso Frutiger, {recoloreados} piezas de gel brillante, fuente-planeta {(fuente ? "en el centro" : "NO encontrada")}, " +
                  $"{bancasN} bancas de cristal, {farolesN} faroles y {jardN} jardineras Æther.");
    }

    static Material MatParque(string nombre)
    {
        string ruta = $"{CarpetaMatsParque}/{nombre}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nombre };
            AssetDatabase.CreateAsset(m, ruta);
        }
        return m;
    }

    static void Transparente(Material m)
    {
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
    }

    /// <summary>Gel translúcido muy brillante (juegos del parque): se ve como caramelo de vidrio.</summary>
    static Material Gel(string nombre, Color c)
    {
        var m = MatParque(nombre);
        Transparente(m);
        m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, 0.82f));
        m.SetTexture("_BaseMap", null);
        m.SetFloat("_Smoothness", 0.97f); m.SetFloat("_Metallic", 0f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c * 0.18f);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material AguaParque(string nombre, Color c, float bump)
    {
        var m = MatParque(nombre);
        Transparente(m);
        m.SetColor("_BaseColor", c);
        m.SetTexture("_BaseMap", Texture2D.whiteTexture);
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Shared/Textures/Piscina/T_Piscina_Ondas_Normal.png"));
        m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP");
        m.SetFloat("_Smoothness", 0.98f); m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Cull", 0f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", new Color(c.r, c.g, c.b) * 0.12f);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);
        return m;
    }

    static bool FuentePlanetaCentro(Transform g, Material perla)
    {
        var modelo = AssetDatabase.LoadAssetAtPath<GameObject>($"{CarpetaModelosParque}/Fuente_Planeta.fbx");
        if (modelo == null) { Debug.LogError($"[Parque] Falta {CarpetaModelosParque}/Fuente_Planeta.fbx."); return false; }

        var vidrio = MatParque("Planeta_Vidrio");
        vidrio.SetColor("_BaseColor", Color.white);
        vidrio.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{CarpetaTexParque}/T_Planeta_Vidrio.png"));
        vidrio.SetFloat("_Smoothness", 0.97f); vidrio.SetFloat("_Metallic", 0.05f);
        vidrio.EnableKeyword("_EMISSION"); vidrio.SetColor("_EmissionColor", new Color(0.02f, 0.1f, 0.25f));
        EditorUtility.SetDirty(vidrio);
        var interior = MatParque("Planeta_Interior");
        interior.SetColor("_BaseColor", new Color(0.06f, 0.32f, 0.75f)); interior.SetFloat("_Smoothness", 0.9f);
        EditorUtility.SetDirty(interior);
        var lineas = MatParque("Planeta_Lineas");
        lineas.SetColor("_BaseColor", new Color(0.85f, 0.96f, 1f)); lineas.SetFloat("_Smoothness", 0.95f);
        lineas.EnableKeyword("_EMISSION"); lineas.SetColor("_EmissionColor", new Color(0.45f, 0.8f, 1f));
        EditorUtility.SetDirty(lineas);
        var agua = AguaParque("Planeta_Agua", new Color(0.62f, 0.92f, 1f, 0.6f), 0.7f);
        agua.SetTextureScale("_BaseMap", new Vector2(1f, 1f));
        var aguaPileta = AguaParque("Planeta_Agua_Pileta", new Color(0.22f, 0.78f, 0.95f, 0.62f), 0.5f);
        var gota = AguaParque("Planeta_Gota", new Color(0.85f, 0.97f, 1f, 0.45f), 0f);
        // el chorro: vetas de agua y espuma que corren hacia abajo (FuentePlaneta desplaza la textura)
        var chorroM = AguaParque("Planeta_Chorro", new Color(1f, 1f, 1f, 0.92f), 0.35f);
        chorroM.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{CarpetaTexParque}/T_Agua_Chorro.png"));
        chorroM.SetTextureScale("_BaseMap", new Vector2(1f, 1f));
        chorroM.SetColor("_EmissionColor", new Color(0.08f, 0.2f, 0.28f));
        EditorUtility.SetDirty(chorroM);

        var f = (GameObject)PrefabUtility.InstantiatePrefab(modelo, g);
        f.name = "Fuente_Planeta";
        f.transform.localPosition = Vector3.zero;
        foreach (var r in f.GetComponentsInChildren<Renderer>())
        {
            var lista = r.sharedMaterials;
            for (int i = 0; i < lista.Length; i++)
            {
                string n = lista[i] != null ? lista[i].name : "";
                lista[i] = n.StartsWith("Planeta_Vidrio") ? vidrio : n.StartsWith("Planeta_Interior") ? interior : n.StartsWith("Planeta_Lineas") ? lineas
                         : n.StartsWith("Planeta_Agua_Pileta") ? aguaPileta : n.StartsWith("Planeta_Agua") ? agua : n.StartsWith("Planeta_Gota") ? gota
                         : n.StartsWith("Fuente_Cromo") ? HP.mChrome : perla;
            }
            if (r.name == "Chorro") for (int i = 0; i < lista.Length; i++) lista[i] = chorroM;
            r.sharedMaterials = lista;
            if (r.name.StartsWith("Agua") || r.name.StartsWith("Chorro") || r.name.StartsWith("Gotas"))
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        // la abertura (y el chorro) a la derecha de quien entra por el arco (entrada en -Z): se ve como en la imagen
        var labio = f.transform.Find("Labio"); var caida = f.transform.Find("Caida");
        if (labio != null)
        {
            var d = g.InverseTransformDirection(labio.position - f.transform.position); d.y = 0f;
            var objetivo = new Vector3(0.85f, 0f, -0.5f);
            if (d.sqrMagnitude > 1e-4f) f.transform.localRotation = Quaternion.Euler(0f, Vector3.SignedAngle(d, objetivo, Vector3.up), 0f) * f.transform.localRotation;
        }
        foreach (var n in new[] { "Pileta", "Pedestal", "Globo" })
        {
            var t = FindDeep(f.transform, n);
            if (t != null && t.TryGetComponent<MeshFilter>(out var mf)) t.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        }
        var fp = f.AddComponent<FuentePlaneta>();
        Renderer R(string n) { var t = FindDeep(f.transform, n); return t != null ? t.GetComponent<Renderer>() : null; }
        fp.chorro = R("Chorro"); fp.aguaDentro = R("Agua_Dentro"); fp.aguaPileta = R("Agua_Pileta");
        fp.caida = caida; fp.labio = labio;
        fp.sonido = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Shared/Audio/Parque/Fuente_Agua.wav");
        return true;
    }

    static Transform FindDeep(Transform t, string nombre)
    {
        foreach (var c in t.GetComponentsInChildren<Transform>(true)) if (c.name == nombre) return c;
        return null;
    }
}

[InitializeOnLoad]
static class ParqueAlDarPlay
{
    static ParqueAlDarPlay()
    {
        EditorApplication.playModeStateChanged += estado =>
        {
            if (estado != PlayModeStateChange.ExitingEditMode) return;
            var escena = EditorSceneManager.GetActiveScene();
            if (escena.IsValid() && escena.isLoaded && escena.name == "Hub") LookFrutiger.ParqueSiFalta();
        };
    }
}

/// <summary>Texturas del parque repetibles y con buen filtrado.</summary>
public class ImportarTexturasParque : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/_Project/Shared/Textures/Parque/")) return;
        var ti = (TextureImporter)assetImporter;
        ti.anisoLevel = 8;
        ti.maxTextureSize = assetPath.Contains("Piso") ? 2048 : 1024;
        if (assetPath.Contains("Piso")) ti.wrapMode = TextureWrapMode.Clamp;
    }
}

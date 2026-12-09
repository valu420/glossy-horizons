// Piscina tropical (Zona_Piscina/Piscina, al sur del Hub): mejoras sobre lo que arma HubPoolBuilder.
//   - Cubierta y escalones de arena blanca de playa (en lugar del piso de baldosas del Hub).
//   - Fondo y pared de mosaico de vidrio turquesa, con cáusticas de luz que se mueven en el fondo.
//   - Agua brillante con física de ondas (AguaPiscina): se mueve al caminar, saltar o mover los juguetes.
//   - Juguetes con física que flotan y se empujan (Flotante): patos de hule, pelotas de playa y aros
//     (modelados en ArteFuente/Piscina/piscina_blender.py -> Shared/Models/Piscina).
//   - Palmeras de coco realistas en lugar de las de primitivas y matas tropicales del mariposario
//     (bananos, monsteras, heliconias, hibiscos) alrededor de la cubierta.
//   - Escalera sumergida para salir del agua.
// Se aplica solo al dar Play con el Hub abierto (si falta la versión actual) o desde el menú
// Glossy Horizons > Hub > Piscina > Mejorar. Todo lo nuevo queda dentro de "Piscina_Mejoras_vN".
using System.Collections.Generic;
using GlossyHorizons.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HP = GlossyHorizons.Core.EditorTools.HubPlaygroundBuilder;
using Object = UnityEngine.Object;

public static partial class LookFrutiger
{
    const int VersionPiscina = 4;
    const string PrefijoPiscina = "Piscina_Mejoras_v";
    const string CarpetaModelosPiscina = "Assets/_Project/Shared/Models/Piscina";
    const string CarpetaTexPiscina = "Assets/_Project/Shared/Textures/Piscina";
    const string CarpetaMatsPiscina = "Assets/_Project/Shared/Materials/Piscina";
    const float RadioPiscina = 11f, RadioCubierta = 24f, AltoCubierta = 1.2f, NivelAgua = 0.95f;

    [MenuItem("Glossy Horizons/Hub/Piscina/Mejorar")]
    static void PiscinaMenu()
    {
        var plaza = BuscarPiscina();
        if (plaza == null) { EditorUtility.DisplayDialog("Piscina", "No encontré Zona_Piscina/Piscina en la escena abierta.", "OK"); return; }
        Piscina(plaza);
        EditorSceneManager.MarkSceneDirty(plaza.gameObject.scene);
        Debug.Log("[Piscina] Mejorada. Guarda la escena (Ctrl+S).");
    }

    internal static void PiscinaSiFalta()
    {
        var plaza = BuscarPiscina();
        if (plaza == null) return;
        var hecho = plaza.Find(PrefijoPiscina + VersionPiscina);
        if (hecho != null && hecho.Find("Huella_" + HuellaPiscina()) != null) return;
        Piscina(plaza);
        EditorSceneManager.MarkSceneDirty(plaza.gameObject.scene);
        Debug.Log("[Piscina] Mejoras aplicadas (versión " + VersionPiscina + "). Guarda la escena para conservarlas.");
    }

    static Transform BuscarPiscina()
    {
        var escena = EditorSceneManager.GetActiveScene();
        if (!escena.IsValid() || !escena.isLoaded) return null;
        foreach (var go in escena.GetRootGameObjects())
            if (go.name == "Zona_Piscina") return go.transform.Find("Piscina");
        return null;
    }

    static string HuellaPiscina()
    {
        long ultimo = 0;
        void Mirar(string carpeta, string patron)
        {
            if (!System.IO.Directory.Exists(carpeta)) return;
            foreach (var a in System.IO.Directory.GetFiles(carpeta, patron))
                if (!a.EndsWith(".meta")) ultimo = System.Math.Max(ultimo, System.IO.File.GetLastWriteTimeUtc(a).Ticks);
        }
        Mirar("Assets/_Project/Shared/Scripts/Editor", "LookFrutiger.Piscina*.cs");
        Mirar(CarpetaModelosPiscina, "*");
        Mirar(CarpetaTexPiscina, "*");
        return VersionPiscina + "_" + (ultimo / System.TimeSpan.TicksPerSecond).ToString("x");
    }

    static void Piscina(Transform plaza)
    {
        HP.LoadMaterials();
        AssetDatabase.Refresh();
        if (!AssetDatabase.IsValidFolder(CarpetaMatsPiscina)) AssetDatabase.CreateFolder("Assets/_Project/Shared/Materials", "Piscina");

        for (int i = plaza.childCount - 1; i >= 0; i--)
            if (plaza.GetChild(i).name.StartsWith(PrefijoPiscina)) Object.DestroyImmediate(plaza.GetChild(i).gameObject);
        var g = new GameObject(PrefijoPiscina + VersionPiscina).transform;
        g.SetParent(plaza, false);
        var cubierta = plaza.Find("Cubierta");

        // ---------- materiales
        var arena = MatPiscina("Piscina_Arena", "T_Piscina_Arena", "T_Piscina_Arena_Normal", 10f / 3.5f, 0.2f, Color.white);
        var mosaico = MatPiscina("Piscina_Mosaico", "T_Piscina_Mosaico", "T_Piscina_Mosaico_Normal", 1f, 0.92f, Color.white);
        var mosaicoFondo = MatPiscina("Piscina_Mosaico_Fondo", "T_Piscina_Mosaico", "T_Piscina_Mosaico_Normal", 6f, 0.92f, Color.white);
        var agua = MatAguaPiscina();
        var luz = MatCausticas();

        void Poner(string nombre, Material m) { var t = plaza.Find(nombre); if (t != null && t.TryGetComponent<Renderer>(out var r)) r.sharedMaterial = m; }
        Poner("Cubierta_Piso", arena);
        Poner("Escalon_1", arena); Poner("Escalon_2", arena); Poner("Escalon_3", arena);
        Poner("Pared_Piscina", mosaico);
        Poner("Fondo_Piscina", mosaicoFondo);
        Poner("Agua", agua);

        // ---------- cáusticas en el fondo y agua viva
        var fondoLuz = HP.Prim(PrimitiveType.Cylinder, "Causticas", g, new Vector3(0f, 0.115f, 0f),
                               new Vector3(RadioPiscina * 2f - 0.3f, 0.001f, RadioPiscina * 2f - 0.3f), luz, collider: false);
        fondoLuz.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var viva = new GameObject("Agua_Viva");
        viva.transform.SetParent(g, false);
        viva.transform.localPosition = new Vector3(0f, NivelAgua + 0.005f, 0f);
        viva.AddComponent<MeshFilter>();
        var rv = viva.AddComponent<MeshRenderer>();
        rv.sharedMaterial = agua;
        rv.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var ap = viva.AddComponent<AguaPiscina>();
        ap.radio = RadioPiscina - 0.04f;
        var plana = plaza.Find("Agua");
        ap.aguaPlana = plana != null ? plana.GetComponent<Renderer>() : null;
        ap.causticas = fondoLuz.GetComponent<Renderer>();
        AudioClip[] Clips(string prefijo, int n)
        {
            var l = new System.Collections.Generic.List<AudioClip>();
            for (int i = 1; i <= n; i++)
            {
                var c = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Shared/Audio/Piscina/{prefijo}_{i}.wav");
                if (c != null) l.Add(c);
            }
            return l.ToArray();
        }
        ap.entrar = Clips("Piscina_Entrar", 3); ap.salir = Clips("Piscina_Salir", 2); ap.chapoteos = Clips("Piscina_Paso", 4);

        // ---------- escalera sumergida para salir (lado oeste)
        var esc = HP.Group("Escalera_Sumergida", g, Vector3.zero);
        for (int k = 0; k < 3; k++)
        {
            float alto = AltoCubierta - (k + 1) * 0.275f;
            float r = RadioPiscina - 0.25f - k * 0.45f;
            var pe = HP.Prim(PrimitiveType.Cube, $"Peldano_{k}", esc, new Vector3(-r, (alto + 0.1f) * 0.5f, 0f), new Vector3(0.46f, alto - 0.1f, 2.6f), mosaico);
            pe.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ---------- palmeras de coco y matas tropicales (las de primitivas se apagan)
        if (cubierta != null)
        {
            var viejas = cubierta.Find("Palmeras"); if (viejas != null) viejas.gameObject.SetActive(false);
        }
        var viejos = plaza.Find("Flotadores"); if (viejos != null) viejos.gameObject.SetActive(false);
        int palmas = Palmeras(g), matas = MatasTropicales(plaza, g);
        int juguetes = Juguetes(g);

        new GameObject("Huella_" + HuellaPiscina()).transform.SetParent(g, false);
        Debug.Log($"[Piscina] Arena, mosaico, cáusticas y agua con ondas; {palmas} palmeras, {matas} matas tropicales y {juguetes} juguetes que flotan.");
    }

    // ------------------------------------------------------------------ materiales
    static Material MatLit(string nombre)
    {
        string ruta = $"{CarpetaMatsPiscina}/{nombre}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nombre };
            AssetDatabase.CreateAsset(m, ruta);
        }
        return m;
    }

    static Material MatPiscina(string nombre, string tex, string normal, float repetir, float suave, Color color, bool dosCaras = false)
    {
        var m = MatLit(nombre);
        m.SetColor("_BaseColor", color);
        if (tex != null) { m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{CarpetaTexPiscina}/{tex}.png")); m.SetTextureScale("_BaseMap", Vector2.one * repetir); }
        if (normal != null)
        {
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{CarpetaTexPiscina}/{normal}.png"));
            m.SetFloat("_BumpScale", 0.8f); m.EnableKeyword("_NORMALMAP");
        }
        m.SetFloat("_Smoothness", suave);
        m.SetFloat("_Metallic", 0f);
        if (dosCaras) { m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; }
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Agua turquesa transparente, muy brillante, con ondulitas en el mapa de normales.</summary>
    static Material MatAguaPiscina()
    {
        var m = MatLit("Piscina_Agua_Brillo");
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        m.SetColor("_BaseColor", new Color(0.2f, 0.82f, 0.95f, 0.5f));
        m.SetTexture("_BaseMap", Texture2D.whiteTexture);
        m.SetTextureScale("_BaseMap", Vector2.one);
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{CarpetaTexPiscina}/T_Piscina_Ondas_Normal.png"));
        m.SetFloat("_BumpScale", 0.55f); m.EnableKeyword("_NORMALMAP");
        m.SetFloat("_Smoothness", 0.98f);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Cull", 0f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", new Color(0.02f, 0.12f, 0.16f));
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Red de luz aditiva para el fondo (como el sol atravesando el agua).</summary>
    static Material MatCausticas()
    {
        string ruta = $"{CarpetaMatsPiscina}/Piscina_Causticas.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (m == null) { m = new Material(sh) { name = "Piscina_Causticas" }; AssetDatabase.CreateAsset(m, ruta); }
        m.shader = sh;
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f); m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 2990;
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{CarpetaTexPiscina}/T_Piscina_Causticas.png"));
        m.SetTextureScale("_BaseMap", Vector2.one * 5f);
        m.SetColor("_BaseColor", new Color(0.55f, 0.85f, 0.9f, 1f));
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject ModeloPiscina(string nombre) => AssetDatabase.LoadAssetAtPath<GameObject>($"{CarpetaModelosPiscina}/{nombre}.fbx");

    /// <summary>Instancia un modelo y cambia cada material por el que diga 'material' según el nombre original.</summary>
    static GameObject InstanciarPorMaterial(GameObject modelo, Transform padre, System.Func<string, Material> material)
    {
        var go = Object.Instantiate(modelo, padre, false);
        go.name = modelo.name;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var lista = r.sharedMaterials;
            for (int i = 0; i < lista.Length; i++)
            {
                var m = material(lista[i] != null ? lista[i].name.Replace(" (Instance)", "") : "");
                if (m != null) lista[i] = m;
            }
            r.sharedMaterials = lista;
        }
        return go;
    }

    // ------------------------------------------------------------------ palmeras
    static int Palmeras(Transform g)
    {
        var m1 = ModeloPiscina("Palmera_Coco_1"); var m2 = ModeloPiscina("Palmera_Coco_2");
        if (m1 == null || m2 == null) return 0;
        var tronco = MatPiscina("Palmera_Tronco_Real", "T_Palmera_Tronco", null, 1f, 0.15f, Color.white);
        var hoja = MatPiscina("Palmera_Hoja_Real", "T_Palmera_Hoja", null, 1f, 0.55f, Color.white, dosCaras: true);
        var coco = HP.Candy("Palmera_Coco_Real", new Color(0.45f, 0.32f, 0.14f), 0.55f);
        var grupo = HP.Group("Palmeras_Coco", g, new Vector3(0f, AltoCubierta, 0f));
        // hacia dónde se inclina cada modelo (lado de la copa): se gira para que se incline hacia afuera
        float giro1 = GiroFrente(m1, go => CentroHorizontal(go, "Hojas")), giro2 = GiroFrente(m2, go => CentroHorizontal(go, "Hojas"));
        var azar = new System.Random(4);
        int n = 0;
        // donde estaban las palmeras viejas (lugar reservado) y unas cuantas más en el borde
        var lugares = new List<(float a, float r)>();
        foreach (var a in new[] { 28f, 62f, 118f, 205f, 245f, 330f }) lugares.Add((a, RadioCubierta - 3.4f));
        foreach (var a in new[] { 8f, 180f, 228f, 300f, 352f }) lugares.Add((a, RadioCubierta - 1.4f));
        foreach (var (a, r) in lugares)
        {
            var modelo = n % 2 == 0 ? m1 : m2;
            var go = InstanciarPorMaterial(modelo, grupo, nom => nom.StartsWith("Palmera_Hoja") ? hoja : nom.StartsWith("Palmera_Coco") ? coco : tronco);
            go.transform.localPosition = HP.Ring(a, r);
            // se inclina hacia afuera de la piscina (hacia la luz), como en las playas
            go.transform.localRotation = Quaternion.Euler(0f, (n % 2 == 0 ? giro1 : giro2) + 90f - a + (float)(azar.NextDouble() - 0.5) * 50f, 0f) * go.transform.localRotation;
            go.transform.localScale *= 0.9f + (float)azar.NextDouble() * 0.35f;
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1.5f, 0f); col.radius = 0.3f; col.height = 3f;
            n++;
        }
        return n;
    }

    // ------------------------------------------------------------------ matas tropicales
    static int MatasTropicales(Transform plaza, Transform g)
    {
        var banano = ModeloMariposario("Planta_Banano"); var monstera = ModeloMariposario("Planta_Monstera");
        var heliconia = ModeloMariposario("Planta_Heliconia"); var hibisco = ModeloMariposario("Flor_Hibisco");
        if (banano == null || monstera == null) return 0;
        var talloB = HP.Candy("Banano_Tallo", new Color(0.55f, 0.72f, 0.3f), 0.5f);
        var hojaB = HP.Candy("Banano_Hoja", new Color(0.2f, 0.62f, 0.12f), 0.85f);
        var racimo = HP.Candy("Banano_Racimo", new Color(0.72f, 0.82f, 0.2f), 0.6f);
        var bellota = HP.Candy("Banano_Bellota", new Color(0.55f, 0.1f, 0.28f), 0.8f);
        var hojaM = HP.Candy("Monstera_Hoja", new Color(0.06f, 0.4f, 0.12f), 0.9f);
        var tallo = HP.Candy("Flor_Tallo", new Color(0.26f, 0.58f, 0.15f), 0.6f);
        var hojaH = HP.Candy("Heliconia_Hoja", new Color(0.09f, 0.48f, 0.12f), 0.9f);
        var bractea = HP.Candy("Heliconia_Bractea", new Color(1f, 0.16f, 0.1f), 0.92f);
        var punta = HP.Candy("Heliconia_Punta", new Color(1f, 0.85f, 0.15f), 0.9f);
        var centro = HP.Candy("Flor_Centro", new Color(1f, 0.8f, 0.12f), 0.7f);
        var petalos = new[] { HP.Candy("Flor_Petalo_Magenta", new Color(1f, 0.2f, 0.55f), 0.9f), HP.Candy("Flor_Petalo_Coral", new Color(1f, 0.48f, 0.36f), 0.9f),
                              HP.Candy("Flor_Petalo_Amarillo", new Color(1f, 0.82f, 0.12f), 0.9f), HP.Candy("Flor_Petalo_Rojo", new Color(1f, 0.18f, 0.22f), 0.9f) };

        // lo que ya hay en la cubierta (camastros, sombrillas, bar, tobogán, arco, trampolín, palmeras): no taparlo
        var ocupado = new List<Bounds>();
        var cubierta = plaza.Find("Cubierta");
        if (cubierta != null)
            foreach (var r in cubierta.GetComponentsInChildren<Renderer>())
                if (r.enabled && r.gameObject.activeInHierarchy && r.bounds.size.x < 15f) ocupado.Add(r.bounds);
        foreach (var r in g.GetComponentsInChildren<Renderer>()) if (r.name != "Causticas" && r.bounds.size.x < 15f) ocupado.Add(r.bounds);
        bool Libre(Vector3 p, float radio)
        {
            foreach (var b in ocupado)
            {
                var bb = b; bb.Expand(new Vector3(radio * 2f, 100f, radio * 2f));
                if (bb.Contains(p)) return false;
            }
            return true;
        }

        var grupo = HP.Group("Matas_Tropicales", g, new Vector3(0f, AltoCubierta, 0f));
        var azar = new System.Random(77);
        float Az(float a, float b) => a + (float)azar.NextDouble() * (b - a);
        int n = 0;
        // los caminos llegan por el norte (≈53° y ≈127°) y el arco de entrada está en 90°: ahí no
        bool Paso(float a) => Mathf.Abs(Mathf.DeltaAngle(a, 90f)) < 20f || Mathf.Abs(Mathf.DeltaAngle(a, 53f)) < 9f || Mathf.Abs(Mathf.DeltaAngle(a, 127f)) < 9f;
        for (float a = 0f; a < 360f; a += 7.5f)
        {
            if (Paso(a)) continue;
            int tipo = (int)(Az(0f, 4f));
            float r = tipo == 0 ? Az(22.4f, 23.2f) : Az(21.6f, 23.3f);
            var local = HP.Ring(a + Az(-2f, 2f), r);
            var mundo = grupo.TransformPoint(local);
            if (!Libre(mundo, tipo == 0 ? 1.2f : 0.7f)) continue;
            GameObject go;
            if (tipo == 0)
            {
                go = Instanciar(banano, grupo, local, Az(0f, 360f), 1f, nom => nom.StartsWith("Hoja") ? hojaB : nom.StartsWith("Racimo") ? racimo : nom.StartsWith("Bellota") ? bellota : talloB);
                AjustarAltura(go, Az(3.0f, 3.8f));
            }
            else if (tipo == 1)
            {
                go = Instanciar(monstera, grupo, local, Az(0f, 360f), 1f, nom => nom.StartsWith("Hoja") ? hojaM : tallo);
                AjustarAltura(go, Az(1.2f, 1.6f));
            }
            else if (tipo == 2 && heliconia != null)
            {
                go = Instanciar(heliconia, grupo, local, Az(0f, 360f), 1f, nom => nom.StartsWith("Hoja") ? hojaH : nom.StartsWith("Bractea") ? bractea : nom.StartsWith("Punta") ? punta : tallo);
                AjustarAltura(go, Az(1.8f, 2.4f));
            }
            else if (hibisco != null)
            {
                var pet = petalos[azar.Next(petalos.Length)];
                go = Instanciar(hibisco, grupo, local, Az(0f, 360f), 1f, nom => nom.StartsWith("Petalo") ? pet : nom.StartsWith("Centro") ? centro : nom.StartsWith("Hoja") ? hojaM : tallo);
                AjustarAltura(go, Az(1.0f, 1.35f));
            }
            else continue;
            ocupado.Add(new Bounds(mundo, Vector3.one * 1.2f));
            n++;
        }
        return n;
    }

    // ------------------------------------------------------------------ juguetes que flotan
    static int Juguetes(Transform g)
    {
        var pato = ModeloPiscina("Pato_Goma"); var pelota = ModeloPiscina("Pelota_Playa"); var aro = ModeloPiscina("Flotador_Aro");
        if (pato == null || pelota == null || aro == null) return 0;
        Material Brillo(string nombre, Color c) => HP.Candy("Juguete_" + nombre, c, 0.96f);
        var mats = new Dictionary<string, Material>
        {
            { "Pato_Amarillo", Brillo("Pato_Amarillo", new Color(1f, 0.83f, 0.08f)) }, { "Pato_Naranja", Brillo("Pato_Naranja", new Color(1f, 0.42f, 0.04f)) },
            { "Pato_Ojo", Brillo("Pato_Ojo", new Color(0.02f, 0.02f, 0.03f)) }, { "Pato_Brillo", Brillo("Pato_Brillo", Color.white) },
            { "Pelota_Rojo", Brillo("Pelota_Rojo", new Color(0.95f, 0.1f, 0.14f)) }, { "Pelota_Blanco", Brillo("Pelota_Blanco", Color.white) },
            { "Pelota_Azul", Brillo("Pelota_Azul", new Color(0.08f, 0.38f, 0.95f)) }, { "Pelota_Amarillo", Brillo("Pelota_Amarillo", new Color(1f, 0.85f, 0.08f)) },
            { "Flotador_Rosa", Brillo("Flotador_Rosa", new Color(1f, 0.32f, 0.6f)) }, { "Flotador_Blanco", Brillo("Flotador_Blanco", Color.white) },
        };
        Material PorNombre(string n) { foreach (var kv in mats) if (n.StartsWith(kv.Key)) return kv.Value; return null; }

        var rebote = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>($"{CarpetaMatsPiscina}/Pelota_Rebote.asset");
        if (rebote == null)
        {
            rebote = new PhysicsMaterial("Pelota_Rebote") { bounciness = 0.65f, dynamicFriction = 0.3f, staticFriction = 0.3f, bounceCombine = PhysicsMaterialCombine.Maximum };
            AssetDatabase.CreateAsset(rebote, $"{CarpetaMatsPiscina}/Pelota_Rebote.asset");
        }

        var grupo = HP.Group("Juguetes", g, new Vector3(0f, NivelAgua, 0f));
        var lugares = new (string tipo, float a, float r)[]
        {
            ("pato", 30f, 4.5f), ("pato", 200f, 6.5f), ("pato", 300f, 3f),
            ("pelota", 120f, 5.5f), ("pelota", 250f, 7.5f), ("pelota", 340f, 7f),
            ("aro", 80f, 7f), ("aro", 160f, 3.5f), ("aro", 280f, 6.5f),
        };
        int n = 0;
        foreach (var (tipo, a, r) in lugares)
        {
            var modelo = tipo == "pato" ? pato : tipo == "pelota" ? pelota : aro;
            var go = InstanciarPorMaterial(modelo, grupo, PorNombre);
            go.name = $"{modelo.name}_{n + 1}";
            go.transform.localPosition = HP.Ring(a, r) + Vector3.up * 0.25f;
            go.transform.localRotation = Quaternion.Euler(0f, a * 3f, 0f) * go.transform.localRotation;
            float escala = tipo == "pato" ? 1.15f : tipo == "aro" ? 1.3f : 1f;
            go.transform.localScale *= escala;
            var rb = go.AddComponent<Rigidbody>();
            var fl = go.AddComponent<Flotante>();
            if (tipo == "pelota")
            {
                var sc = go.AddComponent<SphereCollider>(); sc.radius = 0.45f / Mathf.Max(1e-4f, go.transform.lossyScale.x); sc.sharedMaterial = rebote;
                rb.mass = 0.4f; fl.tamano = 0.45f; fl.flotacion = 3.2f; fl.enderezar = 0f; fl.empuje = 5.5f; fl.patada = 2.2f;
            }
            else
            {
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; mc.convex = true; }
                if (tipo == "pato") { rb.mass = 2.5f; fl.tamano = 0.45f; fl.flotacion = 2.4f; fl.enderezar = 4f; fl.empuje = 4.5f; }
                else { rb.mass = 1.2f; fl.tamano = 0.22f; fl.flotacion = 2.6f; fl.enderezar = 5f; fl.empuje = 5f; }
            }
            n++;
        }
        return n;
    }
}

[InitializeOnLoad]
static class PiscinaAlDarPlay
{
    static PiscinaAlDarPlay()
    {
        EditorApplication.playModeStateChanged += estado =>
        {
            if (estado != PlayModeStateChange.ExitingEditMode) return;
            var escena = EditorSceneManager.GetActiveScene();
            if (escena.IsValid() && escena.isLoaded && escena.name == "Hub") LookFrutiger.PiscinaSiFalta();
        };
    }
}

/// <summary>Texturas de la piscina: las de normales como normales, todas repetibles y con buen filtrado.</summary>
public class ImportarTexturasPiscina : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/_Project/Shared/Textures/Piscina/")) return;
        var ti = (TextureImporter)assetImporter;
        if (assetPath.Contains("Normal")) ti.textureType = TextureImporterType.NormalMap;
        ti.wrapMode = TextureWrapMode.Repeat;
        ti.anisoLevel = 8;
        ti.maxTextureSize = 1024;
    }
}

// Mariposario Frutiger / Æther: mejora el jardín botánico bajo cristal (Zona_Jardin/Jardin, al oeste del Hub).
// Inspirado en los invernaderos tipo Jewel Changi y en el estilo blanco-aqua futurista:
//   - Suelo cubierto de hojitas y florecitas (T_SueloMariposario) en lugar del verde liso.
//   - Camino de deck perla-lila (T_DeckMariposario, con relieve) alrededor del estanque y hasta la entrada,
//     con filo de luz aqua y piedras naturales en el borde.
//   - Vegetación densa en capas: árboles frondosos al fondo, arbustos grandes, arbustos, helechos y flores,
//     con follaje brillante (más vivo y con reflejos).
//   - Mobiliario modelado en Blender (ArteFuente/Mariposario/mariposario_blender.py, Shared/Models/Mariposario):
//     bancas orgánicas de cristal lima, jardineras blancas con aro de luz, faroles curvos con orbe de vidrio,
//     arcos de pérgola blancos sobre el camino y placas informativas con pantalla de vidrio.
//   - Paredes invisibles en el borde del domo (salvo la entrada) para no salirse atravesando el vidrio.
//   - Mariposas de vidrio grueso de colores (modelo Mariposa_Cristal) que vuelan solas (MariposaCristal).
//   - Colisiones que coinciden con lo que se ve, puente que rodea el árbol de cristal y cascada animada
//     (LookFrutiger.MariposarioAgua.cs).
// Se aplica solo al dar Play con el Hub abierto (si falta la versión actual) o desde el menú
// Glossy Horizons > Hub > Mariposario > Mejorar. Todo lo nuevo queda dentro de "Mariposario_Mejoras_vN".
using System;
using System.Collections.Generic;
using GlossyHorizons.Core.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HP = GlossyHorizons.Core.EditorTools.HubPlaygroundBuilder;
using Object = UnityEngine.Object;

public static partial class LookFrutiger
{
    const int VersionMariposario = 22;
    const string PrefijoMariposario = "Mariposario_Mejoras_v";
    const string CarpetaMatsMariposario = "Assets/_Project/Core/Materials/Juegos";
    const string CarpetaModelosMariposario = "Assets/_Project/Shared/Models/Mariposario";
    const float RadioMariposario = 22f;
    const float RadioCaminoMariposario = 7.75f, AnchoCaminoMariposario = 1.8f, AnchoEntradaMariposario = 2.4f;
    const float AlturaDeck = 0.075f;

    [MenuItem("Glossy Horizons/Hub/Mariposario/Mejorar")]
    static void MariposarioMenu()
    {
        var jardin = BuscarJardin();
        if (jardin == null) { EditorUtility.DisplayDialog("Mariposario", "No encontré Zona_Jardin/Jardin en la escena abierta.", "OK"); return; }
        Mariposario(jardin);
        EditorSceneManager.MarkSceneDirty(jardin.gameObject.scene);
        Debug.Log("[Mariposario] Mejorado. Guarda la escena (Ctrl+S) y vuelve a hornear la navegación de la isla.");
    }

    /// <summary>Al dar Play: aplica las mejoras si el jardín todavía no tiene la versión actual.</summary>
    internal static void MariposarioSiFalta()
    {
        var jardin = BuscarJardin();
        if (jardin == null) return;
        int pasto = QuitarPastoEnCupula(jardin.position);          // siempre: el pasto de la isla se puede volver a generar
        if (pasto > 0) Debug.Log($"[Mariposario] {pasto} pedazos de pasto flotante quitados de la cúpula.");
        // se reconstruye solo si cambió algo: la versión, o cualquier script, modelo o imagen del mariposario
        var hecho = jardin.Find(PrefijoMariposario + VersionMariposario);
        if (hecho != null && hecho.Find("Huella_" + HuellaMariposario()) != null) return;
        Mariposario(jardin);
        EditorSceneManager.MarkSceneDirty(jardin.gameObject.scene);
        Debug.Log("[Mariposario] Mejoras aplicadas (versión " + VersionMariposario + "). Guarda la escena para conservarlas.");
    }

    static Transform BuscarJardin()
    {
        var escena = EditorSceneManager.GetActiveScene();
        if (!escena.IsValid() || !escena.isLoaded) return null;
        foreach (var go in escena.GetRootGameObjects())
            if (go.name == "Zona_Jardin") return go.transform.Find("Jardin");
        return null;
    }

    static GameObject ModeloMariposario(string nombre)
    {
        var m = AssetDatabase.LoadAssetAtPath<GameObject>($"{CarpetaModelosMariposario}/{nombre}.fbx");
        if (m == null) Debug.LogError($"[Mariposario] Falta el modelo {nombre}.fbx en {CarpetaModelosMariposario}.");
        return m;
    }

    static void Mariposario(Transform g)
    {
        HP.LoadMaterials();
        for (int i = g.childCount - 1; i >= 0; i--)
            if (g.GetChild(i).name.StartsWith(PrefijoMariposario)) Object.DestroyImmediate(g.GetChild(i).gameObject);
        var raiz = new GameObject(PrefijoMariposario + VersionMariposario).transform;
        raiz.SetParent(g, false);
        new GameObject("Huella_" + HuellaMariposario()).transform.SetParent(raiz, false);   // para saber si hay que rehacerlo
        var azar = new System.Random(77);
        float Az(float a, float b) => a + (float)azar.NextDouble() * (b - a);

        // ---------- materiales ----------
        var deck = MaterialTexturaMariposario("Mariposario_Deck", "T_DeckMariposario.png", "T_DeckMariposario_N.png", 0.55f, Color.white);
        var suelo = MaterialTexturaMariposario("Mariposario_SueloHojas", "T_SueloMariposario.png", null, 0.18f, Color.white);
        var lima = Cristal("Mariposario_CristalLima", new Color(0.62f, 1f, 0.22f), 0.55f, 0.15f);
        var farolVidrio = Cristal("Mariposario_Farol", new Color(0.55f, 1f, 0.95f), 0.6f, 1.4f);
        var pantalla = Cristal("Mariposario_Pantalla", new Color(0.35f, 0.9f, 1f), 0.75f, 0.9f);
        var blanco = HP.Candy("Aether_Blanco", new Color(0.97f, 0.98f, 1f), 0.95f);
        var tierra = HP.Candy("Mariposario_Tierra", new Color(0.22f, 0.15f, 0.10f), 0.1f);
        var colores = new[]
        {
            new Color(0.12f, 0.40f, 1.00f), new Color(1.00f, 0.40f, 0.78f), new Color(0.55f, 1.00f, 0.20f),
            new Color(0.15f, 0.92f, 0.88f), new Color(0.60f, 0.35f, 1.00f), new Color(1.00f, 0.58f, 0.15f),
        };
        var nombres = new[] { "Azul", "Rosa", "Lima", "Aqua", "Violeta", "Naranja" };
        var cristales = new Material[colores.Length];
        for (int i = 0; i < colores.Length; i++) cristales[i] = Cristal("Mariposa_Cristal_" + nombres[i], colores[i], 0.72f, 0.3f);

        GameObject M(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"{CarpetaPlantas}/{n}.fbx");
        var rocaMat = AssetDatabase.LoadAssetAtPath<Material>($"{CarpetaMateriales}/M_RocaJardin.mat")
                      ?? MaterialConTextura("M_RocaJardin", "Universal Render Pipeline/Lit", "T_Roca.png", 0.25f, false);
        var florMat = AssetDatabase.LoadAssetAtPath<Material>($"{CarpetaMateriales}/M_FloresJardin.mat")
                      ?? MaterialConTextura("M_FloresJardin", "Glossy/FollajeNatural", "T_AtlasFlores.png", 0f, true);
        var mats = new Dictionary<string, Material>
        {
            { "hoja", FollajeBrillante(MaterialHojas()) },
            { "flor", FollajeBrillante(florMat) },
            { "madera", MaterialTallo(RutaMatMadera, new Color(0.3f, 0.19f, 0.11f)) },
            { "roca", rocaMat },
            { "verde", MaterialTallo(RutaMatTalloVerde, new Color(0.22f, 0.5f, 0.15f)) },
        };

        // ---------- suelo de hojitas ----------
        var piso = g.Find("Piso");
        if (piso != null) piso.GetComponent<Renderer>().enabled = false;       // su collider se queda
        Disco(raiz, "Suelo_Hojas", RadioMariposario - 0.05f, 0.053f, 2.6f, suelo);

        // ---------- camino de deck ----------
        var gCamino = HP.Group("Camino", raiz, Vector3.zero);
        var anillo = new List<Vector3>();
        for (int i = 0; i < 160; i++) anillo.Add(HP.Ring(i * 360f / 160f, RadioCaminoMariposario));
        Franja(gCamino, "Deck_Anillo", anillo, true, AnchoCaminoMariposario, 0f, AlturaDeck, deck);
        float x0 = RadioCaminoMariposario + AnchoCaminoMariposario * 0.5f - 0.35f, x1 = RadioMariposario + 0.8f;
        var recta = new List<Vector3> { new Vector3(x0, 0f, 0f), new Vector3(x1, 0f, 0f) };
        Franja(gCamino, "Deck_Entrada", recta, false, AnchoEntradaMariposario, 0f, AlturaDeck + 0.002f, deck);
        // filos de luz aqua
        Franja(gCamino, "Luz_Interior", anillo, true, 0.06f, -AnchoCaminoMariposario * 0.5f, AlturaDeck + 0.006f, HP.mAqua);
        var exterior = new List<Vector3>();
        for (float a = 10f; a <= 350f; a += 2.25f) exterior.Add(HP.Ring(a, RadioCaminoMariposario));
        Franja(gCamino, "Luz_Exterior", exterior, false, 0.06f, AnchoCaminoMariposario * 0.5f, AlturaDeck + 0.006f, HP.mAqua);
        var rectaLuz = new List<Vector3> { new Vector3(RadioCaminoMariposario + AnchoCaminoMariposario * 0.5f, 0f, 0f), new Vector3(x1, 0f, 0f) };
        foreach (var s in new[] { -1f, 1f })
            Franja(gCamino, "Luz_Entrada", rectaLuz, false, 0.06f, s * AnchoEntradaMariposario * 0.5f, AlturaDeck + 0.008f, HP.mAqua);
        foreach (var r in gCamino.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // ---------- piedras naturales en el borde del camino ----------
        var rocas = new[] { M("Roca_1"), M("Roca_2"), M("Roca_3") };
        var gRocas = HP.Group("Piedras_Borde", raiz, Vector3.zero);
        float rBorde = RadioCaminoMariposario + AnchoCaminoMariposario * 0.5f + 0.22f;
        for (float a = 0f; a < 360f; a += 360f / (2f * Mathf.PI * rBorde / 0.75f))
        {
            float d0 = Mathf.Abs(Mathf.DeltaAngle(a, 0f)), d180 = Mathf.Abs(Mathf.DeltaAngle(a, 180f));
            if (d0 < 12f || d180 < 9f) continue;                                       // entrada y puente
            bool cercaBanca = false;
            for (int k = 0; k < 4; k++) if (Mathf.Abs(Mathf.DeltaAngle(a, 45f + 90f * k)) < 9f) cercaBanca = true;
            if (cercaBanca) continue;
            Piedra(gRocas, rocas[azar.Next(3)], HP.Ring(a + Az(-1.5f, 1.5f), rBorde + Az(-0.06f, 0.08f)), Az(0.22f, 0.4f), Az(0f, 360f), mats);
        }
        foreach (var s in new[] { -1f, 1f })
            for (float x = RadioCaminoMariposario + AnchoCaminoMariposario * 0.5f + 0.5f; x < x1 - 0.8f; x += 0.75f)
            {
                if (Mathf.Abs(x - 12f) < 0.45f || Mathf.Abs(x - 16f) < 0.45f || Mathf.Abs(x - 20f) < 0.45f) continue;  // pies de los arcos
                Piedra(gRocas, rocas[azar.Next(3)], new Vector3(x + Az(-0.1f, 0.1f), 0f, s * (AnchoEntradaMariposario * 0.5f + 0.22f)), Az(0.22f, 0.4f), Az(0f, 360f), mats);
            }

        // ---------- colisiones invisibles, puente alrededor del árbol y cascada (LookFrutiger.MariposarioAgua.cs) ----------
        int despejados = DespejarMariposario(g);               // sin árboles ni matorrales grandes (ver MariposarioArroyos.cs)
        int metidos = MeterTodoEnCupula(g);                    // antes de las colisiones y de buscar el labio de la cascada
        QuitarPastoEnCupula(g.position);
        int colisiones = ArreglarColisiones(g, raiz);
        PuenteArbol(g, raiz, deck, blanco);
        bool cascada = CascadaRealista(g, raiz);
        AguaCristalina(g, raiz);
        int gotas = AguaEnElAire(g, raiz);
        Debug.Log($"[Mariposario] Portal de entrada {(PortalEntrada(g, raiz) ? "con letrero LED y emblema" : "no se pudo armar (faltan modelos)")}.");
        Debug.Log($"[Mariposario] {Nenufares(g, raiz)} nenúfares modelados (hojas con nervaduras y flores de loto).");
        Debug.Log($"[Mariposario] {gotas} gotas de agua flotando por el aire (en lugar de las bolitas quietas).");
        Debug.Log($"[Mariposario] {metidos} rocas y plantas metidas dentro de la cúpula; palmeras quitadas.");
        Debug.Log($"[Mariposario] {colisiones} colisiones invisibles corregidas; cascada {(cascada ? "renovada" : "no encontrada")}.");

        // ---------- mobiliario Æther ----------
        var ocupados = new List<(Vector2 p, float r)>();
        var gMuebles = HP.Group("Mobiliario", raiz, Vector3.zero);

        // bancas de cristal: se reemplaza lo que tenían por el modelo
        var mBanca = ModeloMariposario("Banca_Cristal");
        var bancas = g.Find("Bancas");
        float giroBanca = mBanca != null ? GiroFrente(mBanca, go => -AltoHorizontal(go, "Asiento")) : 0f;
        if (bancas != null && mBanca != null)
            foreach (Transform b in bancas)
            {
                for (int i = b.childCount - 1; i >= 0; i--) Object.DestroyImmediate(b.GetChild(i).gameObject);
                foreach (var c in b.GetComponents<Collider>()) Object.DestroyImmediate(c);
                var inst = Instanciar(mBanca, b, Vector3.zero, giroBanca, 1f, n => n.StartsWith("Base") ? HP.mChrome : lima);
                var col = b.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.47f, 0f); col.size = new Vector3(2.3f, 0.14f, 0.7f);
                ocupados.Add((Plano(b.localPosition), 1.6f));
            }

        // jardineras blancas con flores
        var mJard = ModeloMariposario("Jardinera_Aether");
        var flores = new[] { M("Flores_Rosa"), M("Flores_Amarillo"), M("Flores_Blanco"), M("Flores_Lila") };
        if (mJard != null)
            for (int k = 0; k < 4; k++)
            {
                var p = HP.Ring(22.5f + 90f * k, 9.75f);
                var j = HP.Group("Jardinera", gMuebles, p);
                Instanciar(mJard, j, Vector3.zero, 0f, 1.05f, n => n.StartsWith("Aro") ? HP.mAqua : n.StartsWith("Tierra") ? tierra : blanco);
                var col = j.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.28f, 0f); col.size = new Vector3(1.45f, 0.56f, 1.45f);
                for (int f = 0; f < 4; f++)
                {
                    float a = f * Mathf.PI * 0.5f + Az(0f, 1f), rr = f == 0 ? 0f : Az(0.25f, 0.42f);
                    var fp = j.TransformPoint(new Vector3(Mathf.Cos(a) * rr, 0.48f, Mathf.Sin(a) * rr));
                    var fl = Colocar(j, flores[azar.Next(flores.Length)], fp, 1f, Az(0f, 360f), mats, false);
                    AjustarAltura(fl, Az(0.45f, 0.65f));
                }
                ocupados.Add((Plano(p), 1.1f));
            }

        // faroles: el brazo cuelga el orbe sobre el camino
        var mFarol = ModeloMariposario("Farol_Aether");
        if (mFarol != null)
        {
            float giroFarol = GiroFrente(mFarol, go => CentroHorizontal(go, "Orbe"));
            void Farol(Vector3 p, Vector3 haciaCamino)
            {
                var f = HP.Group("Farol", gMuebles, p);
                f.localRotation = Quaternion.LookRotation(haciaCamino, Vector3.up);
                Instanciar(mFarol, f, Vector3.zero, giroFarol, 1f, n => n.StartsWith("Orbe") ? farolVidrio : n.StartsWith("Base") ? HP.mChrome : blanco);
                var col = f.gameObject.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, 1.2f, 0f); col.radius = 0.12f; col.height = 2.4f;
                ocupados.Add((Plano(p), 0.6f));
            }
            for (int k = 0; k < 4; k++) { var p = HP.Ring(67.5f + 90f * k, 9.35f); Farol(p, -p.normalized); }
            foreach (var s in new[] { -1f, 1f })
                foreach (var x in new[] { 10f, 14f, 18f, 21.6f })
                    Farol(new Vector3(x, 0f, s * 1.9f), new Vector3(0f, 0f, -s));
        }

        // arcos blancos sobre el camino
        var mArco = ModeloMariposario("Arco_Aether");
        if (mArco != null)
        {
            float giroArco = GiroFrente(mArco, go => { var b = Limites(go); return b.size.x >= b.size.z ? Vector3.forward : Vector3.right; });
            void Arco(Vector3 p, Vector3 adelante, float ancho)
            {
                var a = HP.Group("Arco", gMuebles, p);
                a.localRotation = Quaternion.LookRotation(adelante, Vector3.up);
                var inst = Instanciar(mArco, a, Vector3.zero, giroArco, 1f, n => n.StartsWith("Luz") ? HP.mAqua : blanco);
                inst.transform.localScale = new Vector3(ancho / 3f, 1f, ancho / 3f);
                foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (var x in new[] { 12f, 16f, 20f }) Arco(new Vector3(x, 0f, 0f), Vector3.right, AnchoEntradaMariposario + 0.6f);
            foreach (var ang in new[] { 90f, 270f, 112.5f, 247.5f })
            {
                var p = HP.Ring(ang, RadioCaminoMariposario);
                Arco(p, HP.Ring(ang + 90f, 1f), AnchoCaminoMariposario + 0.7f);
            }
        }

        // placas informativas grandes con las fichas de las mariposas (LookFrutiger.MariposarioPortal.cs)
        int placas = PlacasInformativas(gMuebles, ocupados, blanco);
        int zona = BebederosYCapullos(g, gMuebles, ocupados, azar);   // bebederos con fruta y vitrina de capullos (MariposarioTropico.cs)

        // ---------- arroyos de agua con piedritas (antes de plantar: las plantas los esquivan) ----------
        int arroyos = Arroyos(g, raiz, ocupados, blanco);
        int nLomas = Lomas(g, raiz, ocupados);                 // relieve: lomas suaves con macizos de flores
        Debug.Log($"[Mariposario] {despejados} árboles y matorrales quitados; {arroyos} arroyos con pozas.");

        // ---------- vegetación en capas ----------
        var obstaculos = ObstaculosJardin(g, raiz);
        var gPlantas = HP.Group("Vegetacion", raiz, Vector3.zero);
        bool LibreJardin(Vector2 p, float radio, float rMin, float rMax)
        {
            float r = p.magnitude;
            if (r < rMin || r > rMax) return false;
            if (p.x > 0f && Mathf.Abs(p.y) < AnchoEntradaMariposario * 0.5f + 0.9f) return false;      // entrada
            foreach (var (q, rq) in obstaculos) if ((q - p).magnitude < rq + radio * 0.6f) return false;
            foreach (var (q, rq) in ocupados) if ((q - p).magnitude < (rq + radio) * 0.75f) return false;
            return true;
        }
        Vector2 Punto(float rMin, float rMax)
        {
            float a = Az(0f, Mathf.PI * 2f), r = Mathf.Sqrt(Az(rMin * rMin, rMax * rMax));
            return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
        }
        float rMinPlantas = RadioCaminoMariposario + AnchoCaminoMariposario * 0.5f + 0.55f;
        int nPlantas = 0;

        // Un mariposario real es abierto y luminoso: flores de néctar bajas (donde se posan las mariposas), pocos
        // arbustos, nada de árboles, y agua. Así las mariposas y sus estelas se ven, en vez de perderse en el follaje.
        nPlantas += TropicosBorde(g, gPlantas, ocupados, azar);   // monsteras en los bordes del camino y bananos al fondo
        int nieblas = Nebulizadores(g, gMuebles, ocupados, azar);
        nPlantas += FloresEnCamas(g, gPlantas, flores, new[] { M("Helecho_1"), M("Helecho_2") }, mats, ocupados, azar);
        nPlantas += FloresNectar(g, gPlantas, ocupados, azar);  // hibiscos, tulipanes, racimos y margaritas: ahí se posan las mariposas
        (GameObject[] modelos, int intentos, float radio, float rMin, float rMax, Vector2 alto, int grupo)[] capas =
        {
            (new[] { M("Arbusto_Flores_1"), M("Arbusto_Flores_2"), M("Arbusto_Redondo_1") }, 35, 1.0f, 13f, 21f, new Vector2(0.8f, 1.2f), 1),
            (new[] { M("Helecho_1"), M("Helecho_2"), M("Planta_Interior_1") }, 60, 0.65f, rMinPlantas, 21f, new Vector2(0.55f, 0.95f), 1),
            (flores, 200, 0.5f, rMinPlantas - 0.15f, 21.2f, new Vector2(0.4f, 0.65f), 3),
        };
        foreach (var capa in capas)
            for (int i = 0; i < capa.intentos; i++)
            {
                var p = Punto(capa.rMin, capa.rMax);
                if (!LibreJardin(p, capa.radio, capa.rMin, capa.rMax)) continue;
                ocupados.Add((p, capa.radio));
                var modelo = capa.modelos[azar.Next(capa.modelos.Length)];
                if (modelo == null) continue;
                for (int k = 0; k < capa.grupo; k++)
                {
                    var q = p + (k == 0 ? Vector2.zero : new Vector2(Az(-0.45f, 0.45f), Az(-0.45f, 0.45f)));
                    var go = Colocar(gPlantas, modelo, g.TransformPoint(new Vector3(q.x, 0.05f + AlturaLomas(q), q.y)), 1f, Az(0f, 360f), mats, false);
                    AjustarAltura(go, Az(capa.alto.x, capa.alto.y));
                    nPlantas++;
                }
            }

        // pasto, heliconias, orbes colgantes y arcos en flor (LookFrutiger.MariposarioExuberante.cs)
        Exuberante(g, raiz, gPlantas, ocupados, azar);

        // follaje brillante también en las plantas que ya había dentro del domo
        var centro = g.position;
        var variantes = new Dictionary<Material, Material>();
        foreach (var r in Object.FindObjectsByType<MeshRenderer>())
        {
            var c = r.bounds.center;
            if (new Vector2(c.x - centro.x, c.z - centro.z).magnitude > RadioMariposario - 0.3f || c.y < centro.y - 1f || c.y > centro.y + 16f) continue;
            var lista = r.sharedMaterials;
            bool cambio = false;
            for (int i = 0; i < lista.Length; i++)
            {
                var m = lista[i];
                if (m == null || m.shader == null || m.shader.name != "Glossy/FollajeNatural" || m.name.EndsWith("_Mariposario")) continue;
                if (!variantes.TryGetValue(m, out var v)) variantes[m] = v = FollajeBrillante(m);
                lista[i] = v; cambio = true;
            }
            if (cambio) r.sharedMaterials = lista;
        }

        // ---------- paredes del domo (no salirse por el vidrio) ----------
        var gParedes = HP.Group("Paredes_Domo", raiz, Vector3.zero);
        const int Segmentos = 48;
        float largo = 2f * (RadioMariposario + 0.3f) * Mathf.Sin(Mathf.PI / Segmentos) * 1.08f;
        for (int i = 0; i < Segmentos; i++)
        {
            float a = (i + 0.5f) * 360f / Segmentos;
            if (Mathf.Abs(Mathf.DeltaAngle(0f, a)) < 15f) continue;                 // entrada
            var pared = new GameObject($"Pared_{i}").transform;
            pared.SetParent(gParedes, false);
            pared.localPosition = HP.Ring(a, RadioMariposario + 0.3f, 5f);
            pared.localRotation = Quaternion.LookRotation(HP.Ring(a, 1f), Vector3.up);
            pared.gameObject.AddComponent<BoxCollider>().size = new Vector3(largo, 10f, 0.6f);
        }

        // ---------- mariposas de vidrio ----------
        var viejas = g.Find("Mariposas");
        if (viejas != null) viejas.gameObject.SetActive(false);
        var mMariposa = ModeloMariposario("Mariposa_Cristal");
        int nMariposas = 0;
        if (mMariposa != null)
        {
            var gMariposas = HP.Group("Mariposas_Cristal", raiz, Vector3.zero);
            float giroMariposa = GiroFrente(mMariposa, go => CentroHorizontal(go, "Cabeza") - CentroHorizontal(go, "Cuerpo"));
            for (int i = 0; i < 26; i++, nMariposas++)
            {
                float a = Az(0f, 360f), rr = Az(3f, 16f);
                var vidrioI = cristales[i % cristales.Length];
                var mi = Mariposa(gMariposas, mMariposa, giroMariposa, $"Mariposa_{i}", HP.Ring(a, rr, Az(1.5f, 4.5f)), Az(0f, 360f),
                         Az(0.75f, 1.05f), _ => vidrioI, centro);
                var vi = mi.GetComponent<MariposaCristal>();
                vi.especie = "Cristal " + nombres[i % nombres.Length]; vi.color = colores[i % colores.Length];
                AgregarEstela(mi, EstiloEstela.Normal, colores[i % colores.Length]);
            }
        }

        nMariposas += MariposasEspeciales(raiz, centro, 4);       // Prisma, Mensajera y Cuarzo Rosa (prefabs para el minijuego)

        EscenografiaEstatica.MarcarDebajo(raiz);
        Debug.Log($"[Mariposario] Deck, suelo de hojas, {nPlantas} plantas, {bancas?.childCount ?? 0} bancas de cristal, " +
                  $"mobiliario Æther, {variantes.Count} follajes brillantes, paredes del domo y {nMariposas} mariposas.");
    }

    // ------------------------------------------------------------------ modelos
    /// <summary>Copia normal (sin enlace de prefab) de un modelo, con un material por pieza según su nombre.</summary>
    static GameObject Instanciar(GameObject modelo, Transform padre, Vector3 pos, float giro, float escala, Func<string, Material> material)
    {
        var go = Object.Instantiate(modelo, padre, false);
        go.name = modelo.name;
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, giro, 0f) * go.transform.localRotation;
        go.transform.localScale = go.transform.localScale * escala;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var m = material(r.name);
            var lista = r.sharedMaterials;
            for (int i = 0; i < lista.Length; i++) lista[i] = m;
            r.sharedMaterials = lista;
        }
        return go;
    }

    /// <summary>Cuánto hay que girar el modelo (en Y) para que la dirección que da "frente" quede hacia +Z.</summary>
    static float GiroFrente(GameObject modelo, Func<GameObject, Vector3> frente)
    {
        var tmp = Object.Instantiate(modelo);
        tmp.transform.position = Vector3.zero;
        var d = frente(tmp); d.y = 0f;
        Object.DestroyImmediate(tmp);
        return d.sqrMagnitude < 1e-6f ? 0f : Vector3.SignedAngle(d, Vector3.forward, Vector3.up);
    }

    static Vector3 CentroHorizontal(GameObject go, string pieza)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            if (r.name.StartsWith(pieza)) { var c = r.bounds.center - go.transform.position; c.y = 0f; return c; }
        return Vector3.zero;
    }

    /// <summary>Dirección horizontal (desde el centro de la pieza) del vértice más alto: el lado del respaldo.</summary>
    static Vector3 AltoHorizontal(GameObject go, string pieza)
    {
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
        {
            if (!mf.name.StartsWith(pieza) || mf.sharedMesh == null) continue;
            var vs = mf.sharedMesh.vertices;
            Vector3 alto = Vector3.zero; float y = float.MinValue;
            foreach (var v in vs) { var w = mf.transform.TransformPoint(v); if (w.y > y) { y = w.y; alto = w; } }
            var c = mf.GetComponent<Renderer>().bounds.center;
            var d = alto - c; d.y = 0f;
            return d;
        }
        return Vector3.zero;
    }

    static Bounds Limites(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static void AjustarAltura(GameObject go, float alto)
    {
        if (go == null) return;
        float h = Limites(go).size.y;
        if (h > 0.01f) go.transform.localScale *= alto / h;
    }

    static Vector2 Plano(Vector3 p) => new Vector2(p.x, p.z);

    static void Piedra(Transform padre, GameObject modelo, Vector3 posLocal, float alto, float giro, Dictionary<string, Material> mats)
    {
        if (modelo == null) return;
        var go = Colocar(padre, modelo, padre.TransformPoint(posLocal + Vector3.up * 0.04f), 1f, giro, mats, false);
        AjustarAltura(go, alto);
        foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    /// <summary>Lo que ya ocupa el piso del jardín (estanque, cascada, camas, plantas, palmeras...), como círculos en el plano.</summary>
    static List<(Vector2 p, float r)> ObstaculosJardin(Transform g, Transform excluir)
    {
        var lista = new List<(Vector2, float)>();
        var shell = g.Find("Invernadero");
        foreach (var r in Object.FindObjectsByType<Renderer>())
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || r.transform.IsChildOf(excluir)) continue;
            if (shell != null && r.transform.IsChildOf(shell)) continue;
            var b = r.bounds;
            var local = g.InverseTransformPoint(b.center);
            float radio = Mathf.Max(b.extents.x, b.extents.z);
            if (radio > 10f || b.size.y < 0.3f) continue;                                // el piso, o cosas planas
            if (b.min.y > g.position.y + 2.5f) continue;                                 // orbes y burbujas flotando
            if (new Vector2(local.x, local.z).magnitude > RadioMariposario + 2f) continue;   // fuera del domo
            lista.Add((new Vector2(local.x, local.z), radio));
        }
        return lista;
    }

    // ------------------------------------------------------------------ mariposa
    static Transform Mariposa(Transform padre, GameObject modelo, float giroModelo, string nombre, Vector3 pos, float giro, float escala, Func<string, Material> material, Vector3 centro)
    {
        var m = HP.Group(nombre, padre, pos);
        m.localRotation = Quaternion.Euler(0f, giro, 0f);
        m.localScale = Vector3.one * escala;
        var inst = Instanciar(modelo, m, Vector3.zero, giroModelo, 1f, material);
        inst.name = "Modelo";
        var izq = HP.Group("Bisagra_I", m, Vector3.zero);
        var der = HP.Group("Bisagra_D", m, Vector3.zero);
        foreach (var r in inst.GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (!r.name.StartsWith("Ala")) continue;
            bool izquierda = m.InverseTransformPoint(r.bounds.center).x < 0f;
            r.transform.SetParent(izquierda ? izq : der, true);
        }
        var vuelo = m.gameObject.AddComponent<MariposaCristal>();
        vuelo.bisagraIzquierda = izq;
        vuelo.bisagraDerecha = der;
        vuelo.centro = centro;
        vuelo.radio = 16f;
        vuelo.altura = new Vector2(1.2f, 5.5f);
        return m;
    }

    // ------------------------------------------------------------------ materiales
    // Vidrio de color (copia del vidrio de la cúpula: transparente y muy liso), con un poco de brillo propio
    static Material Cristal(string nombre, Color color, float alfa, float emision)
    {
        string ruta = $"{CarpetaMatsMariposario}/{nombre}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(HP.mGlass) { name = nombre };
            AssetDatabase.CreateAsset(m, ruta);
        }
        var c = color; c.a = alfa;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.97f);
        if (m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetColor("_EmissionColor", color * emision);
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material MaterialTexturaMariposario(string nombre, string textura, string normal, float suavidad, Color tinte)
    {
        string carpeta = "Assets/_Project/Shared/Textures/";
        var m = MaterialNuevo($"{CarpetaMatsMariposario}/{nombre}.mat", "Universal Render Pipeline/Lit");
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(carpeta + textura));
        m.SetColor("_BaseColor", tinte);
        m.SetFloat("_Smoothness", suavidad);
        m.SetFloat("_Metallic", 0f);
        if (normal != null)
        {
            var imp = AssetImporter.GetAtPath(carpeta + normal) as TextureImporter;
            if (imp != null && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(carpeta + normal));
            m.SetFloat("_BumpScale", 0.8f);
            m.EnableKeyword("_NORMALMAP");
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material FollajeBrillante(Material original)
    {
        if (original == null || original.name.EndsWith("_Mariposario")) return original;
        string ruta = $"{CarpetaMatsMariposario}/{original.name}_Mariposario.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(original) { name = original.name + "_Mariposario" };
            AssetDatabase.CreateAsset(m, ruta);
        }
        else m.CopyPropertiesFromMaterial(original);
        if (m.HasProperty("_Color")) m.SetColor("_Color", original.GetColor("_Color") * new Color(1.05f, 1.18f, 0.95f, 1f));
        if (m.HasProperty("_Brillo")) m.SetFloat("_Brillo", 0.85f);
        if (m.HasProperty("_Translucidez")) m.SetFloat("_Translucidez", 1.2f);
        if (m.HasProperty("_ColorTranslucido")) m.SetColor("_ColorTranslucido", new Color(0.55f, 1f, 0.55f, 1f));
        EditorUtility.SetDirty(m);
        return m;
    }

    // ------------------------------------------------------------------ mallas
    /// <summary>Disco plano con UV en metros (la textura se repite cada "metrosUV").</summary>
    static void Disco(Transform padre, string nombre, float radio, float y, float metrosUV, Material mat)
    {
        const int N = 96, Anillos = 8;
        var v = new List<Vector3> { new Vector3(0f, y, 0f) }; var uv = new List<Vector2> { Vector2.zero }; var t = new List<int>();
        for (int k = 1; k <= Anillos; k++)
            for (int i = 0; i < N; i++)
            {
                var p = HP.Ring(i * 360f / N, radio * k / Anillos, y);
                v.Add(p); uv.Add(new Vector2(p.x, p.z) / metrosUV);
            }
        for (int i = 0; i < N; i++) t.AddRange(new[] { 0, 1 + (i + 1) % N, 1 + i });
        for (int k = 1; k < Anillos; k++)
        {
            int a = 1 + (k - 1) * N, b = 1 + k * N;
            for (int i = 0; i < N; i++)
            {
                int j = (i + 1) % N;
                t.AddRange(new[] { a + i, a + j, b + i, b + i, a + j, b + j });
            }
        }
        CrearMalla(padre, nombre, v, uv, t, mat);
    }

    /// <summary>Franja plana que sigue una línea (camino o filo de luz). "desplazar" la corre hacia un lado del centro.
    /// UV: U a lo largo (cada 3.2 m), V a lo ancho (cada 1.6 m): las tablas del deck siguen el camino.</summary>
    static void Franja(Transform padre, string nombre, List<Vector3> linea, bool cerrada, float ancho, float desplazar, float y, Material mat)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        int n = linea.Count, tramos = cerrada ? n : n - 1;
        float recorrido = 0f;
        for (int i = 0; i <= tramos; i++)
        {
            var p = linea[i % n];
            var ant = linea[cerrada ? (i - 1 + n) % n : Mathf.Max(i - 1, 0)];
            var sig = linea[cerrada ? (i + 1) % n : Mathf.Min(i + 1, n - 1)];
            var dir = (sig - ant); dir.y = 0f; dir.Normalize();
            var lado = Vector3.Cross(Vector3.up, dir);        // en el anillo apunta hacia afuera
            var c = p + lado * desplazar;
            if (i > 0) recorrido += Vector3.Distance(linea[(i - 1) % n], p);
            v.Add(new Vector3(c.x, c.y + y, c.z) + lado * (ancho * 0.5f)); v.Add(new Vector3(c.x, c.y + y, c.z) - lado * (ancho * 0.5f));
            uv.Add(new Vector2(recorrido / 3.2f, 0f)); uv.Add(new Vector2(recorrido / 3.2f, ancho / 1.6f));
            if (i < tramos) { int b = i * 2; t.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 }); }
        }
        CrearMalla(padre, nombre, v, uv, t, mat);
    }

    static void CrearMalla(Transform padre, string nombre, List<Vector3> v, List<Vector2> uv, List<int> t, Material mat)
    {
        var malla = new Mesh { name = nombre, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        malla.SetVertices(v); malla.SetUVs(0, uv); malla.SetTriangles(t, 0);
        malla.RecalculateNormals();
        // que mire hacia arriba, sin importar el sentido en que se armaron los triángulos
        if (malla.normals.Length > 0 && malla.normals[0].y < 0f) { t.Reverse(); malla.SetTriangles(t, 0); malla.RecalculateNormals(); }
        malla.RecalculateTangents(); malla.RecalculateBounds();
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.AddComponent<MeshFilter>().sharedMesh = malla;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
    }
}

[InitializeOnLoad]
static class MariposarioAlDarPlay
{
    static MariposarioAlDarPlay()
    {
        EditorApplication.playModeStateChanged += estado =>
        {
            if (estado != PlayModeStateChange.ExitingEditMode) return;
            var escena = EditorSceneManager.GetActiveScene();
            if (escena.IsValid() && escena.isLoaded && escena.name == "Hub") LookFrutiger.MariposarioSiFalta();
        };
    }
}

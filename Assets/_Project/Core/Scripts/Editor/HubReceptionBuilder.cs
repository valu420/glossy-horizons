using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static GlossyHorizons.Core.EditorTools.HubPlaygroundBuilder;

namespace GlossyHorizons.Core.EditorTools
{
    /// <summary>
    /// Recepción del lobby en estilo Frutiger Aero (blanco perla, aqua, lima, cromo y vidrio):
    ///   - mostrador curvo en media luna con tapa aqua brillante, línea de luz al frente y filete lima arriba;
    ///   - pared de fondo redondeada con franjas y puntos de luz, y una pantalla con un orbe y anillos luminosos;
    ///   - orbes de vidrio sobre pedestales de cromo en las puntas del mostrador;
    ///   - terminal de atención con cúpula de vidrio y botones de luz;
    ///   - una mascota-burbuja de gel detrás del mostrador (decorativa);
    ///   - el recepcionista HelperBot (prefab de HelperBotBuilder), flotando detrás del mostrador.
    /// No trae piso propio (se apoya en el del lobby).
    /// Todo son primitivas generadas por código, como el resto del Hub.
    ///
    /// Queda guardada como prefab (Core/Prefabs/Recepcion_Lobby.prefab) y es parte de la escena Hub:
    ///   - al construirla se guarda el prefab con su posición y la escena queda con una instancia de él;
    ///   - al dar Play con el Hub abierto se reconstruye sola, en el mismo lugar (o en el del prefab si la escena
    ///     no la tiene), apoyada en el piso.
    /// Las macetas del lobby que queden dentro de la recepción se ocultan (no se borran).
    /// Menús (con el Hub abierto):
    ///   Glossy Horizons > Hub > Recepción > Crear o reconstruir        (la rehace en el mismo lugar, apoyada en el piso)
    ///   Glossy Horizons > Hub > Recepción > Mover a la vista de escena  (donde mira la vista Scene, de frente a la cámara)
    /// </summary>
    [InitializeOnLoad]
    public static class HubReceptionBuilder
    {
        const string RootName = "Recepcion_Lobby";
        const string RutaPrefab = "Assets/_Project/Core/Prefabs/Recepcion_Lobby.prefab";
        static readonly Vector3 PosicionPorDefecto = new Vector3(0f, 0f, -13f);   // lado sur del lobby, mirando al centro

        static Material mPerla, mTapa, mLima, mLuzAqua, mLuzLima, mLuzBlanca, mPantalla, mAzulProfundo, mBurbuja, mOjo, mRubor;

        // ================================================================== siempre en el Hub al dar Play
        static HubReceptionBuilder()
        {
            EditorApplication.playModeStateChanged += estado =>
            {
                if (estado != PlayModeStateChange.ExitingEditMode) return;
                var escena = EditorSceneManager.GetActiveScene();
                if (!escena.IsValid() || !escena.isLoaded || escena.name != "Hub") return;
                // se reconstruye siempre (mismo lugar, apoyada en el piso) para que el Play use el código y los
                // materiales actuales; si nunca se ha creado, aparece en su lugar por defecto
                try { Reconstruir(escena, false); }
                catch (System.Exception e) { Debug.LogError("[Recepción] No se pudo reconstruir al dar Play: " + e); }
            };
        }

        [MenuItem("Glossy Horizons/Hub/Recepción/Crear o reconstruir")]
        static void MenuCrear()
        {
            if (!EscenaHub(out var escena)) return;
            Reconstruir(escena, true);
        }

        static void Reconstruir(UnityEngine.SceneManagement.Scene escena, bool seleccionar)
        {
            var vieja = escena.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab);
            Vector3 pos; Quaternion rot;
            if (vieja != null) { pos = vieja.transform.position; rot = vieja.transform.rotation; }
            else if (prefab != null) { pos = prefab.transform.position; rot = prefab.transform.rotation; }
            else { pos = PosicionPorDefecto; rot = Quaternion.identity; }
            Construir(escena, pos, rot, seleccionar);
        }

        [MenuItem("Glossy Horizons/Hub/Recepción/Mover a la vista de escena")]
        static void MenuMover()
        {
            if (!EscenaHub(out var escena)) return;
            var vista = SceneView.lastActiveSceneView;
            if (vista == null) { Debug.LogWarning("[Recepción] Abre la ventana Scene y mira hacia donde la quieres."); return; }
            var pos = vista.pivot;
            // el mostrador queda de frente a la cámara
            var haciaCamara = vista.camera.transform.position - pos; haciaCamara.y = 0f;
            var rot = haciaCamara.sqrMagnitude > 0.01f ? Quaternion.LookRotation(haciaCamara.normalized) : Quaternion.identity;
            Construir(escena, pos, rot, true);
        }

        static bool EscenaHub(out UnityEngine.SceneManagement.Scene escena)
        {
            escena = EditorSceneManager.GetActiveScene();
            if (escena.name == "Hub") return true;
            Debug.LogWarning("[Recepción] Abre la escena Hub primero.");
            return false;
        }

        /// <summary>
        /// Oculta (no borra) las macetas del lobby y sus plantas que quedan dentro de la recepción,
        /// para que no atraviesen el mostrador ni la levanten del piso.
        /// </summary>
        static void OcultarMacetas(GameObject recepcion)
        {
            var zona = new Bounds(recepcion.transform.position, Vector3.zero);
            foreach (var c in recepcion.GetComponentsInChildren<Collider>()) zona.Encapsulate(c.bounds);
            zona.Expand(new Vector3(0.8f, 0f, 0.8f));
            int n = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t.gameObject.scene != recepcion.scene || !t.gameObject.activeInHierarchy || t.IsChildOf(recepcion.transform)) continue;
                bool maceta = t.name.StartsWith("Maceta") && !t.name.StartsWith("Macetas");
                bool plantaDeMaceta = t.parent != null && t.parent.name == "Macetas_Lobby";
                if (!maceta && !plantaDeMaceta) continue;
                var r = t.GetComponentInChildren<Renderer>();
                var b = r != null ? r.bounds : new Bounds(t.position, Vector3.one * 0.5f);
                if (!zona.Contains(new Vector3(b.center.x, zona.center.y, b.center.z))) continue;
                Undo.RecordObject(t.gameObject, "Recepción: ocultar maceta");
                t.gameObject.SetActive(false);
                n++;
            }
            if (n > 0) Debug.Log($"[Recepción] Oculté {n} maceta(s)/planta(s) que quedaban dentro de la recepción.");
        }

        /// <summary>
        /// Altura del piso del lobby bajo la recepción (el mismo que pisa el jugador).
        /// Tira rayos hacia abajo en una cuadrícula sobre la huella, desde poco más arriba de los pies del jugador,
        /// y se queda con el punto MÁS BAJO que no esté muy por debajo de esos pies: así una maceta, un borde o
        /// una planta no la levantan, y el terreno de la isla bajo el lobby no la hunde.
        /// </summary>
        static float AlturaPiso(UnityEngine.SceneManagement.Scene escena, Vector3 pos, Quaternion rot)
        {
            float referencia = HubIslandBuilder.TryTop(escena, out float top) ? top : 0f;
            var jugador = Object.FindAnyObjectByType<ControladorJugador>();
            if (jugador != null && jugador.gameObject.scene == escena) referencia = jugador.transform.position.y;
            Physics.SyncTransforms();

            float piso = float.PositiveInfinity;
            for (int ix = -3; ix <= 3; ix++)
                for (int iz = -2; iz <= 2; iz++)
                {
                    var p = pos + rot * new Vector3(ix * 1.0f, 0f, iz * 1.0f - 0.4f);
                    foreach (var h in Physics.RaycastAll(new Vector3(p.x, referencia + 1.5f, p.z), Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        var raiz = h.collider.transform.root;
                        if (raiz.name == RootName || raiz.GetComponentInChildren<ControladorJugador>() != null
                            || h.collider.GetComponentInParent<HabitanteGel>() != null || h.normal.y < 0.8f) continue;
                        if (h.point.y < referencia - 0.6f) continue;           // terreno debajo del piso del lobby
                        if (h.point.y < piso) piso = h.point.y;
                    }
                }
            return float.IsPositiveInfinity(piso) ? referencia : piso;
        }

        // ================================================================== construcción
        static void Construir(UnityEngine.SceneManagement.Scene escena, Vector3 pos, Quaternion rot, bool seleccionar)
        {
            foreach (var old in escena.GetRootGameObjects().Where(g => g.name == RootName).ToList())
                Undo.DestroyObjectImmediate(old);

            CargarMateriales();
            var root = new GameObject(RootName);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, escena);
            root.transform.SetPositionAndRotation(pos, rot);

            Pared(root.transform);
            Pantalla(root.transform);
            Mostrador(root.transform);
            Orbes(root.transform);
            Terminal(root.transform);
            Mascota(root.transform);
            Recepcionista(root.transform);
            Luces(root.transform);

            // primero se ocultan las macetas que estorban y luego se apoya en el piso
            Physics.SyncTransforms();
            OcultarMacetas(root);
            pos.y = AlturaPiso(escena, pos, rot);
            root.transform.position = pos;

            // rendimiento: la recepción no se mueve (el HelperBot sí, y queda fuera)
            EscenografiaEstatica.MarcarDebajo(root.transform);

            // se guarda como prefab (con su posición) y la escena queda con una instancia de él
            AssetDatabase.SaveAssets();
            PrefabUtility.SaveAsPrefabAssetAndConnect(root, RutaPrefab, InteractionMode.AutomatedAction, out bool ok);
            if (!ok) Debug.LogWarning("[Recepción] No pude guardar el prefab " + RutaPrefab + " (la recepción igual quedó en la escena).");

            Undo.RegisterCreatedObjectUndo(root, "Recepción del lobby");
            if (seleccionar) Selection.activeGameObject = root;
            EditorSceneManager.MarkSceneDirty(escena);
            if (seleccionar) Debug.Log($"[Recepción] Recepción en {pos}, guardada en {RutaPrefab}. Guarda el Hub (Ctrl+S).");
        }

        static void CargarMateriales()
        {
            LoadMaterials();                                                    // cromo, vidrio, etc. del lobby
            mPerla        = Candy("Recepcion_Perla",        new Color(0.96f, 0.98f, 1.00f), 0.92f);
            mTapa         = Candy("Recepcion_TapaAqua",     new Color(0.08f, 0.62f, 0.95f), 0.95f);
            mLima         = Candy("Recepcion_Lima",         new Color(0.58f, 0.88f, 0.20f), 0.9f);
            mAzulProfundo = Candy("Recepcion_AzulProfundo", new Color(0.03f, 0.12f, 0.30f), 0.95f);
            mOjo          = Candy("Recepcion_Ojo",          new Color(0.04f, 0.05f, 0.10f), 0.95f);
            mRubor        = Candy("Recepcion_Rubor",        new Color(1.00f, 0.62f, 0.75f), 0.7f);
            mLuzAqua      = Luz("Recepcion_LuzAqua",   new Color(0.25f, 0.90f, 1.00f), 2.2f);
            mLuzLima      = Luz("Recepcion_LuzLima",   new Color(0.62f, 1.00f, 0.30f), 1.6f);
            mLuzBlanca    = Luz("Recepcion_LuzBlanca", new Color(0.85f, 0.97f, 1.00f), 1.4f);
            mPantalla     = Luz("Recepcion_Pantalla",  new Color(0.10f, 0.45f, 0.85f), 0.9f);
            mBurbuja      = Candy("Recepcion_Burbuja",      new Color(0.55f, 0.90f, 1.00f), 0.97f);
        }

        /// <summary>Material que brilla (emisión), en la carpeta de materiales de juegos del Hub.</summary>
        static Material Luz(string nombre, Color c, float intensidad)
        {
            var m = Candy(nombre, c, 0.95f);
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * intensidad);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ pared de fondo
        static void Pared(Transform root)
        {
            var g = Group("Pared", root, new Vector3(0f, 0f, -2.3f));
            const float ancho = 7f, alto = 3.4f, grueso = 0.35f;
            Prim(PrimitiveType.Cube, "Panel", g, new Vector3(0f, alto / 2f, 0f), new Vector3(ancho, alto, grueso), mPerla);
            for (int s = -1; s <= 1; s += 2)   // bordes redondeados
                Prim(PrimitiveType.Cylinder, "Borde", g, new Vector3(s * ancho / 2f, alto / 2f, 0f), new Vector3(grueso, alto / 2f, grueso), mPerla);
            Prim(PrimitiveType.Cylinder, "Remate", g, new Vector3(0f, alto, 0f), new Vector3(grueso, ancho / 2f, grueso), mPerla, new Vector3(0f, 0f, 90f), collider: false);
            Prim(PrimitiveType.Cylinder, "Remate_Luz", g, new Vector3(0f, alto + 0.12f, 0.02f), new Vector3(0.07f, ancho / 2f, 0.07f), mLuzAqua, new Vector3(0f, 0f, 90f), collider: false);

            // franjas y fila de puntos de luz (como las bandas de la recepción de referencia, en lima y aqua)
            float frente = grueso / 2f + 0.012f;
            Prim(PrimitiveType.Cube, "Franja_Lima", g, new Vector3(0f, 3.0f, frente), new Vector3(ancho, 0.09f, 0.02f), mLima, collider: false);
            Prim(PrimitiveType.Cube, "Franja_Aqua", g, new Vector3(0f, 2.86f, frente), new Vector3(ancho, 0.04f, 0.02f), mLuzAqua, collider: false);
            Prim(PrimitiveType.Cube, "Zocalo_Lima", g, new Vector3(0f, 0.18f, frente), new Vector3(ancho, 0.06f, 0.02f), mLima, collider: false);
            for (int i = 0; i < 9; i++)
            {
                if (i >= 3 && i <= 5) continue;                                 // detrás de la pantalla no
                float x = -3.2f + i * 0.8f;
                Prim(PrimitiveType.Sphere, "Punto_Luz", g, new Vector3(x, 3.2f, frente), Vector3.one * 0.13f, i % 2 == 0 ? mLuzAqua : mLuzLima, collider: false);
            }
        }

        // ------------------------------------------------------------------ pantalla con orbe
        static void Pantalla(Transform root)
        {
            var g = Group("Pantalla", root, new Vector3(0f, 1.95f, -2.08f));
            Prim(PrimitiveType.Cube, "Marco", g, Vector3.zero, new Vector3(3.1f, 1.85f, 0.08f), mChrome, collider: false);
            Prim(PrimitiveType.Cube, "Vidrio", g, new Vector3(0f, 0f, 0.035f), new Vector3(2.9f, 1.65f, 0.03f), mAzulProfundo, collider: false);
            Prim(PrimitiveType.Cube, "Brillo", g, new Vector3(0f, 0f, 0.05f), new Vector3(2.9f, 1.65f, 0.005f), mPantalla, collider: false);

            // anillos concéntricos y orbe al centro
            float z = 0.06f;
            var anillos = new (float r, Material m)[] { (1.42f, mLuzAqua), (1.24f, mAzulProfundo), (1.0f, mLuzBlanca), (0.86f, mAzulProfundo) };
            foreach (var (r, m) in anillos)
            {
                Prim(PrimitiveType.Cylinder, "Anillo", g, new Vector3(0f, 0f, z), new Vector3(r, 0.004f, r), m, new Vector3(90f, 0f, 0f), collider: false);
                z += 0.006f;
            }
            Prim(PrimitiveType.Sphere, "Orbe", g, new Vector3(0f, 0f, z + 0.12f), Vector3.one * 0.62f, mGlass, collider: false);
            Prim(PrimitiveType.Sphere, "Orbe_Nucleo", g, new Vector3(0f, 0f, z + 0.12f), Vector3.one * 0.38f, mLuzAqua, collider: false);
            Prim(PrimitiveType.Sphere, "Orbe_Reflejo", g, new Vector3(-0.1f, 0.12f, z + 0.38f), new Vector3(0.14f, 0.08f, 0.03f), mLuzBlanca, collider: false);
            // barras de luz a los lados
            for (int s = -1; s <= 1; s += 2)
            {
                Prim(PrimitiveType.Cube, "Barra", g, new Vector3(s * 1.05f, 0f, 0.06f), new Vector3(0.12f, 1.1f, 0.01f), mLuzAqua, collider: false);
                Prim(PrimitiveType.Cube, "Barra2", g, new Vector3(s * 1.25f, 0f, 0.06f), new Vector3(0.06f, 0.8f, 0.01f), mLuzLima, collider: false);
            }
        }

        // ------------------------------------------------------------------ mostrador curvo
        const float RadioMostrador = 2.4f;
        static readonly Vector3 CentroMostrador = new Vector3(0f, 0f, -0.45f);
        const float AnguloInicio = -15f, AnguloFin = 195f;

        static Vector3 EnArco(float anguloDeg, float radio, float y) => CentroMostrador + Ring(anguloDeg, radio, y);

        static void Mostrador(Transform root)
        {
            var g = Group("Mostrador", root, Vector3.zero);
            const int N = 16;
            float paso = (AnguloFin - AnguloInicio) / N;
            float cuerda = 2f * RadioMostrador * Mathf.Sin(paso * 0.5f * Mathf.Deg2Rad);
            for (int i = 0; i < N; i++)
            {
                float a = AnguloInicio + paso * (i + 0.5f);
                var giro = new Vector3(0f, 90f - a, 0f);                      // su eje Z local apunta hacia afuera del arco
                var seg = Group($"Tramo_{i:00}", g, Vector3.zero);
                Prim(PrimitiveType.Cube, "Cuerpo", seg, EnArco(a, RadioMostrador, 0.47f), new Vector3(cuerda * 1.04f, 0.86f, 0.45f), mPerla, giro);
                Prim(PrimitiveType.Cube, "Zocalo", seg, EnArco(a, RadioMostrador - 0.03f, 0.05f), new Vector3(cuerda * 1.04f, 0.1f, 0.42f), mBurbuja, giro, collider: false);
                Prim(PrimitiveType.Cube, "Tapa", seg, EnArco(a, RadioMostrador + 0.05f, 0.95f), new Vector3(cuerda * 1.1f, 0.1f, 0.62f), mTapa, giro, collider: false);
                Prim(PrimitiveType.Cube, "Filete_Lima", seg, EnArco(a, RadioMostrador + 0.05f, 1.004f), new Vector3(cuerda * 1.1f, 0.01f, 0.07f), mLima, giro, collider: false);
                Prim(PrimitiveType.Cube, "Linea_Luz", seg, EnArco(a, RadioMostrador + 0.235f, 0.6f), new Vector3(cuerda * 1.05f, 0.05f, 0.02f), mLuzAqua, giro, collider: false);
                Prim(PrimitiveType.Cube, "Linea_Luz2", seg, EnArco(a, RadioMostrador + 0.235f, 0.42f), new Vector3(cuerda * 1.05f, 0.02f, 0.02f), mLuzLima, giro, collider: false);
            }
            // remates redondos en las puntas
            foreach (var a in new[] { AnguloInicio, AnguloFin })
            {
                Prim(PrimitiveType.Cylinder, "Punta", g, EnArco(a, RadioMostrador, 0.475f), new Vector3(0.46f, 0.475f, 0.46f), mPerla);
                Prim(PrimitiveType.Cylinder, "Punta_Tapa", g, EnArco(a, RadioMostrador + 0.03f, 0.95f), new Vector3(0.62f, 0.05f, 0.62f), mTapa, collider: false);
            }
            // charola con tres orbitas de vidrio sobre la tapa (como la bandeja de la referencia)
            var charola = Group("Charola", g, EnArco(70f, RadioMostrador + 0.05f, 1.0f));
            Prim(PrimitiveType.Cylinder, "Base", charola, Vector3.zero, new Vector3(0.5f, 0.012f, 0.32f), mChrome, collider: false);
            for (int i = -1; i <= 1; i++)
            {
                Prim(PrimitiveType.Sphere, "Orbita", charola, new Vector3(i * 0.13f, 0.06f, 0f), Vector3.one * 0.1f, mGlass, collider: false);
                Prim(PrimitiveType.Sphere, "Orbita_Luz", charola, new Vector3(i * 0.13f, 0.06f, 0f), Vector3.one * 0.055f, i == 0 ? mLuzLima : mLuzAqua, collider: false);
            }
        }

        // ------------------------------------------------------------------ orbes en las puntas
        static void Orbes(Transform root)
        {
            var g = Group("Orbes", root, Vector3.zero);
            foreach (var a in new[] { AnguloInicio + 4f, AnguloFin - 4f })
            {
                var o = Group("Orbe_Pedestal", g, EnArco(a, RadioMostrador + 0.05f, 1.0f));
                Prim(PrimitiveType.Cylinder, "Pie", o, new Vector3(0f, 0.03f, 0f), new Vector3(0.36f, 0.03f, 0.36f), mChrome, collider: false);
                Prim(PrimitiveType.Cylinder, "Columna", o, new Vector3(0f, 0.16f, 0f), new Vector3(0.12f, 0.12f, 0.12f), mChrome, collider: false);
                Prim(PrimitiveType.Sphere, "Vidrio", o, new Vector3(0f, 0.5f, 0f), Vector3.one * 0.52f, mGlass, collider: false);
                Prim(PrimitiveType.Sphere, "Nucleo", o, new Vector3(0f, 0.5f, 0f), Vector3.one * 0.3f, mLuzAqua, collider: false);
                Prim(PrimitiveType.Cylinder, "Ecuador", o, new Vector3(0f, 0.5f, 0f), new Vector3(0.53f, 0.012f, 0.53f), mLima, collider: false);
                Prim(PrimitiveType.Sphere, "Reflejo", o, new Vector3(-0.08f, 0.64f, 0.18f), new Vector3(0.1f, 0.06f, 0.03f), mLuzBlanca, collider: false);
            }
        }

        // ------------------------------------------------------------------ terminal de atención
        static void Terminal(Transform root)
        {
            var g = Group("Terminal", root, new Vector3(0.95f, 0f, -1.15f));
            Prim(PrimitiveType.Cube, "Cuerpo", g, new Vector3(0f, 0.5f, 0f), new Vector3(0.95f, 1.0f, 0.6f), mPerla);
            for (int s = -1; s <= 1; s += 2)
                Prim(PrimitiveType.Cylinder, "Lado", g, new Vector3(s * 0.475f, 0.5f, 0f), new Vector3(0.6f, 0.5f, 0.6f), mPerla, collider: false);
            Prim(PrimitiveType.Sphere, "Cupula", g, new Vector3(0f, 1.0f, 0f), new Vector3(1.0f, 0.38f, 0.62f), mGlass, collider: false);
            Prim(PrimitiveType.Sphere, "Cupula_Luz", g, new Vector3(0f, 0.98f, 0f), new Vector3(0.7f, 0.18f, 0.4f), mLuzAqua, collider: false);
            Prim(PrimitiveType.Cube, "Franja", g, new Vector3(0f, 0.72f, 0.305f), new Vector3(0.9f, 0.06f, 0.01f), mLuzAqua, collider: false);
            var colores = new[] { mLuzLima, mLuzAqua, mLuzBlanca };
            for (int i = 0; i < 3; i++)
                Prim(PrimitiveType.Sphere, "Boton", g, new Vector3(-0.2f + i * 0.2f, 0.85f, 0.31f), new Vector3(0.09f, 0.09f, 0.04f), colores[i], collider: false);
        }

        // ------------------------------------------------------------------ recepcionista: HelperBot
        static void Recepcionista(Transform root)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HelperBotBuilder.RutaPrefab);
            if (prefab == null) prefab = HelperBotBuilder.CrearPrefab();
            else HelperBotBuilder.ActualizarMateriales();   // aplica cambios de material sin reimportar el modelo
            if (prefab == null) { Debug.LogWarning("[Recepción] Sin HelperBot (falta su prefab)."); return; }
            var bot = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.gameObject.scene);
            bot.name = "HelperBot_Recepcionista";
            bot.transform.SetParent(root, false);
            // pegado al mostrador por dentro (el frente del arco está a ~1.7 m del centro de la recepción)
            bot.transform.localPosition = new Vector3(0f, 0f, 0.95f);
            bot.transform.localRotation = Quaternion.identity;
            bot.transform.localScale = Vector3.one;

            // de la altura del jugador (~1.6 m, de las manos a la punta de la antena), medido con sus propios límites
            var rs = bot.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            Bounds Limites() { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
            var b0 = Limites();
            if (b0.size.y > 0.01f) bot.transform.localScale = Vector3.one * (AlturaBot / b0.size.y);
            // flotando: lo más bajo (las manos) queda a esta altura sobre el piso
            var b1 = Limites();
            bot.transform.position += Vector3.up * (root.position.y + AlturaFlotando - b1.min.y);
        }

        const float AlturaBot = 1.6f;        // como el jugador
        const float AlturaFlotando = 1.1f;   // sus manos flotan por encima del mostrador (tapa a 1.0 m): se ve todo el cuerpo

        // ------------------------------------------------------------------ mascota-burbuja
        static void Mascota(Transform root)
        {
            var g = Group("Mascota_Burbuja", root, new Vector3(2.05f, 0f, -1.55f));
            g.localRotation = Quaternion.Euler(0f, -20f, 0f);
            Prim(PrimitiveType.Sphere, "Cuerpo", g, new Vector3(0f, 0.62f, 0f), new Vector3(1.05f, 1.2f, 1.0f), mBurbuja);
            Prim(PrimitiveType.Sphere, "Brillo", g, new Vector3(-0.2f, 1.0f, 0.36f), new Vector3(0.22f, 0.12f, 0.06f), mLuzBlanca, collider: false);
            for (int s = -1; s <= 1; s += 2)
            {
                Prim(PrimitiveType.Sphere, "Ojo", g, new Vector3(s * 0.15f, 0.72f, 0.47f), new Vector3(0.09f, 0.14f, 0.05f), mOjo, collider: false);
                Prim(PrimitiveType.Sphere, "Rubor", g, new Vector3(s * 0.3f, 0.58f, 0.43f), new Vector3(0.12f, 0.06f, 0.03f), mRubor, collider: false);
                Prim(PrimitiveType.Sphere, "Mano", g, new Vector3(s * 0.55f, 0.55f, 0.12f), new Vector3(0.22f, 0.3f, 0.2f), mBurbuja, collider: false);
            }
            Prim(PrimitiveType.Sphere, "Antena", g, new Vector3(0f, 1.32f, 0f), Vector3.one * 0.12f, mLuzLima, collider: false);
        }

        // ------------------------------------------------------------------ luces
        static void Luces(Transform root)
        {
            var go = new GameObject("Luz_Recepcion");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0f, 2.7f, -0.6f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.55f, 0.92f, 1f);
            l.range = 7f;
            l.intensity = 1.6f;
            l.shadows = LightShadows.None;
        }
    }
}

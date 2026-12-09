using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GlossyHorizons.Core.EditorTools
{
    /// <summary>
    /// Arma el prefab de la CamaraBot (camarita con la cara del HelperBot) a partir del modelo de Blender:
    ///   Models/CamaraBot/CamaraBot.fbx  (Camara > Cuerpo, Tapa, Pantalla, Boton_1..4)
    ///   Models/CamaraBot/CamaraBot_Color.png, _Normal.png, _Mascara.png (metálico R, suavidad A)
    /// El modelo se genera con ArteFuente/CamaraBot/camarabot_blender.py (el .blend editable queda al lado).
    /// Crea los materiales URP y guarda Core/Prefabs/CamaraBot.prefab con el script CamaraBot.
    /// Menú: Glossy Horizons > CamaraBot > Crear prefab   (y "Poner en la escena" para dejarla frente a la vista).
    /// </summary>
    public static class CamaraBotBuilder
    {
        const string Carpeta = "Assets/_Project/Core/Models/CamaraBot";
        const string RutaModelo = Carpeta + "/CamaraBot.fbx";
        public const string RutaPrefab = "Assets/_Project/Core/Prefabs/CamaraBot.prefab";
        const float AspectoPantalla = 1.333f;   // ancho/alto de la pantalla (lo calculó el script de Blender)
        /// <summary>Súbela al cambiar el modelo o el prefab: el prefab se rearma solo al abrir Unity (ActualizarCamaraBot).</summary>
        public const int VersionModelo = 2;

        [MenuItem("Glossy Horizons/CamaraBot/Crear prefab")]
        static void Menu()
        {
            var p = CrearPrefab();
            if (p != null) { Selection.activeObject = p; EditorGUIUtility.PingObject(p); }
        }

        [MenuItem("Glossy Horizons/CamaraBot/Poner en la escena")]
        static void PonerEnEscena()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab) ?? CrearPrefab();
            if (prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var vista = SceneView.lastActiveSceneView;
            if (vista != null)
            {
                var pos = vista.pivot; pos.y = Physics.Raycast(pos + Vector3.up * 50f, Vector3.down, out var hit, 200f) ? hit.point.y : pos.y;
                go.transform.position = pos;
            }
            Undo.RegisterCreatedObjectUndo(go, "Poner CamaraBot");
            Selection.activeObject = go;
        }

        public static GameObject CrearPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(RutaModelo) == null)
            { Debug.LogError("[CamaraBot] Falta " + RutaModelo); return null; }

            ConfigurarTextura(Carpeta + "/CamaraBot_Color.png", TextureImporterType.Default, true);
            ConfigurarTextura(Carpeta + "/CamaraBot_Normal.png", TextureImporterType.NormalMap, false);
            ConfigurarTextura(Carpeta + "/CamaraBot_Mascara.png", TextureImporterType.Default, false);

            var mats = new System.Collections.Generic.Dictionary<string, Material>
            {
                ["Camara_Cuerpo"] = MaterialCuerpo(),
                ["Camara_Tapa"] = Liso("M_CamaraBot_Tapa", new Color(0.93f, 0.95f, 0.96f), 0f, 0.85f),
                ["Camara_Bisel"] = Liso("M_CamaraBot_Bisel", new Color(0.03f, 0.035f, 0.045f), 0f, 0.92f),
                ["Camara_Tornillo"] = Liso("M_CamaraBot_Tornillo", new Color(0.62f, 0.66f, 0.7f), 1f, 0.7f),
                ["Camara_Boton"] = Boton(),
                ["Camara_Pantalla"] = MaterialPantalla(),
            };

            var imp = (ModelImporter)AssetImporter.GetAtPath(RutaModelo);
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            foreach (var kv in mats)
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            imp.importAnimation = false;
            imp.importCameras = false;
            imp.importLights = false;
            imp.SaveAndReimport();

            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(RutaModelo);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
            try
            {
                go.name = "CamaraBot";
                Transform Buscar(string n) => go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == n);

                // Pivote "Camara" en el centro del cuerpo (el FBX lo trae todo colgando de la raíz: ver camarabot_blender.py).
                // Para reacomodar los hijos hay que desarmar la instancia del modelo.
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                var cuerpoMalla = Buscar("Cuerpo");
                var pivote = new GameObject("Camara").transform;
                pivote.SetParent(go.transform, false);
                pivote.localPosition = cuerpoMalla != null ? cuerpoMalla.localPosition : new Vector3(0f, 0.377f, 0f);
                foreach (var n in new[] { "Cuerpo", "Tapa", "Pantalla", "Boton_1", "Boton_2", "Boton_3", "Boton_4" })
                {
                    var t = Buscar(n);
                    if (t != null) t.SetParent(pivote, true);
                }

                // por si el importador no aplicó el remapeo: asignar por nombre
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var m = r.sharedMaterials;
                    for (int i = 0; i < m.Length; i++)
                    {
                        string n = m[i] != null ? m[i].name : "";
                        var clave = mats.Keys.FirstOrDefault(k => n.Contains(k.Replace("Camara_", "")));
                        if (clave != null) m[i] = mats[clave];
                    }
                    r.sharedMaterials = m;
                }

                var bot = go.AddComponent<CamaraBot>();
                bot.versionModelo = VersionModelo;
                bot.cuerpo = pivote;
                var pantalla = Buscar("Pantalla");
                bot.pantalla = pantalla != null ? pantalla.GetComponent<Renderer>() : null;
                bot.botones = Enumerable.Range(1, 4).Select(i => Buscar("Boton_" + i)).Where(b => b != null).ToArray();
                bot.aspectoPantalla = AspectoPantalla;
                if (bot.pantalla != null) bot.pantalla.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                // colisión sencilla a la altura a la que flota
                var col = go.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.377f + bot.alturaVuelo, 0f);
                col.size = new Vector3(1.0f, 0.76f, 0.45f);

                if (!AssetDatabase.IsValidFolder("Assets/_Project/Core/Prefabs")) AssetDatabase.CreateFolder("Assets/_Project/Core", "Prefabs");
                var prefab = PrefabUtility.SaveAsPrefabAsset(go, RutaPrefab, out bool ok);
                if (!ok) { Debug.LogError("[CamaraBot] No se pudo guardar " + RutaPrefab); return null; }
                Debug.Log("[CamaraBot] Prefab creado: " + RutaPrefab);
                return prefab;
            }
            finally { Object.DestroyImmediate(go); }
        }

        static void ConfigurarTextura(string ruta, TextureImporterType tipo, bool srgb)
        {
            var ti = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (ti == null) { Debug.LogWarning("[CamaraBot] Falta " + ruta); return; }
            if (ti.textureType == tipo && ti.sRGBTexture == srgb && ti.maxTextureSize == 2048) return;
            ti.textureType = tipo;
            ti.sRGBTexture = srgb;
            ti.maxTextureSize = 2048;
            ti.mipmapEnabled = true;
            ti.SaveAndReimport();
        }

        static Material Mat(string nombre, string shader = "Universal Render Pipeline/Lit")
        {
            string ruta = $"{Carpeta}/{nombre}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null)
            {
                m = new Material(Shader.Find(shader) ?? Shader.Find("Standard")) { name = nombre };
                AssetDatabase.CreateAsset(m, ruta);
            }
            return m;
        }

        static Material MaterialCuerpo()
        {
            var m = Mat("M_CamaraBot_Cuerpo");
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Carpeta + "/CamaraBot_Color.png"));
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Carpeta + "/CamaraBot_Normal.png"));
            m.SetFloat("_BumpScale", 0.8f);
            m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Carpeta + "/CamaraBot_Mascara.png"));
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetFloat("_Metallic", 1f);
            m.SetFloat("_Smoothness", 1f);
            m.SetFloat("_EnvironmentReflections", 1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Liso(string nombre, Color color, float metal, float suavidad)
        {
            var m = Mat(nombre);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Smoothness", suavidad);
            m.SetFloat("_EnvironmentReflections", 1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Botones lima tipo caramelo: brillantes y con un poco de luz propia.</summary>
        static Material Boton()
        {
            var m = Liso("M_CamaraBot_Boton", new Color(0.86f, 0.95f, 0.22f), 0f, 0.9f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(0.86f, 0.95f, 0.22f) * 0.25f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Pantalla: Unlit, siempre encendida. La cara la dibuja CamaraBot en tiempo real.</summary>
        static Material MaterialPantalla()
        {
            var m = Mat("M_CamaraBot_Pantalla", "Universal Render Pipeline/Unlit");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit != null && m.shader != unlit) m.shader = unlit;
            m.SetTexture("_BaseMap", Texture2D.whiteTexture);
            m.SetColor("_BaseColor", new Color(0.45f, 0.97f, 1f));
            EditorUtility.SetDirty(m);
            return m;
        }
    }

    /// <summary>Si el prefab de la CamaraBot falta o es de una versión anterior del modelo, lo vuelve a armar solo.</summary>
    [InitializeOnLoad]
    static class ActualizarCamaraBot
    {
        static ActualizarCamaraBot() { EditorApplication.update += Revisar; }

        static void Revisar()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            EditorApplication.update -= Revisar;
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(CamaraBotBuilder.RutaPrefab);
            var bot = p != null ? p.GetComponent<CamaraBot>() : null;
            if (bot != null && bot.versionModelo >= CamaraBotBuilder.VersionModelo) return;
            Debug.Log("[CamaraBot] El prefab es de un modelo anterior: lo vuelvo a crear.");
            try { CamaraBotBuilder.CrearPrefab(); }
            catch (System.Exception e) { Debug.LogError("[CamaraBot] No se pudo rearmar el prefab: " + e); }
        }
    }
}

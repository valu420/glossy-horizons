using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GlossyHorizons.Core.EditorTools
{
    /// <summary>
    /// Arma el prefab del HelperBot (recepcionista robot) a partir del modelo preparado en Blender:
    ///   Models/HelperBot/HelperBot.fbx  (3 piezas: Cuerpo, Mano_R, Mano_L; la pantalla es el 2.º material del Cuerpo)
    ///   Models/HelperBot/HelperBot_Color.png, _Normal.png, _Mascara.png (metálico R, suavidad A)
    /// El modelo fuente editable está en ArteFuente/HelperBot/HelperBot.blend (fuera de Assets).
    /// Crea los materiales URP, configura las texturas y guarda Core/Prefabs/HelperBot.prefab con el script HelperBot.
    /// Menú: Glossy Horizons > HelperBot > Crear prefab. La recepción lo usa sola (HubReceptionBuilder).
    /// </summary>
    public static class HelperBotBuilder
    {
        const string Carpeta = "Assets/_Project/Core/Models/HelperBot";
        const string RutaModelo = Carpeta + "/HelperBot.fbx";
        public const string RutaPrefab = "Assets/_Project/Core/Prefabs/HelperBot.prefab";
        const float AspectoPantalla = 1.203f;   // ancho/alto de la pantalla (lo calculó el script de Blender)

        [MenuItem("Glossy Horizons/HelperBot/Crear prefab")]
        static void Menu()
        {
            var p = CrearPrefab();
            if (p != null) { Selection.activeObject = p; EditorGUIUtility.PingObject(p); }
        }

        public static GameObject CrearPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(RutaModelo) == null)
            { Debug.LogError("[HelperBot] Falta " + RutaModelo); return null; }

            ConfigurarTextura(Carpeta + "/HelperBot_Color.png", TextureImporterType.Default, true);
            ConfigurarTextura(Carpeta + "/HelperBot_Normal.png", TextureImporterType.NormalMap, false);
            ConfigurarTextura(Carpeta + "/HelperBot_Mascara.png", TextureImporterType.Default, false);

            var matCuerpo = MaterialCuerpo();
            var matPantalla = MaterialPantalla();

            // los materiales del FBX se reemplazan por los nuestros (por nombre)
            var imp = (ModelImporter)AssetImporter.GetAtPath(RutaModelo);
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "HelperBot_Cuerpo"), matCuerpo);
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "HelperBot_Pantalla"), matPantalla);
            imp.importAnimation = false;
            imp.SaveAndReimport();

            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(RutaModelo);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
            try
            {
                go.name = "HelperBot";
                Transform Buscar(string n) => go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == n);
                var cuerpo = Buscar("Cuerpo");
                var bot = go.AddComponent<HelperBot>();
                bot.cuerpo = cuerpo;
                bot.manoDerecha = Buscar("Mano_R");
                bot.manoIzquierda = Buscar("Mano_L");
                bot.aspectoPantalla = AspectoPantalla;
                if (cuerpo != null)
                {
                    var r = cuerpo.GetComponent<Renderer>();
                    bot.pantalla = r;
                    // por si el importador no aplicó el remapeo: asignar por nombre
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        bool esPantalla = mats[i] != null && mats[i].name.Contains("Pantalla");
                        if (esPantalla) bot.indiceMaterialPantalla = i;
                        mats[i] = esPantalla ? matPantalla : matCuerpo;
                    }
                    r.sharedMaterials = mats;
                }
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                    if (r.transform != cuerpo) r.sharedMaterial = matCuerpo;
                // colisión sencilla para que el jugador no lo atraviese
                var col = go.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, 0.55f, 0f); col.radius = 0.38f; col.height = 1.0f;

                if (!AssetDatabase.IsValidFolder("Assets/_Project/Core/Prefabs")) AssetDatabase.CreateFolder("Assets/_Project/Core", "Prefabs");
                var prefab = PrefabUtility.SaveAsPrefabAsset(go, RutaPrefab, out bool ok);
                if (!ok) { Debug.LogError("[HelperBot] No se pudo guardar " + RutaPrefab); return null; }
                Debug.Log("[HelperBot] Prefab creado: " + RutaPrefab);
                return prefab;
            }
            finally { Object.DestroyImmediate(go); }
        }

        static void ConfigurarTextura(string ruta, TextureImporterType tipo, bool srgb)
        {
            var ti = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (ti == null) { Debug.LogWarning("[HelperBot] Falta " + ruta); return; }
            if (ti.textureType == tipo && ti.sRGBTexture == srgb && ti.maxTextureSize == 1024) return;
            ti.textureType = tipo;
            ti.sRGBTexture = srgb;
            ti.maxTextureSize = 1024;
            ti.mipmapEnabled = true;
            ti.SaveAndReimport();
        }

        static Material Mat(string nombre)
        {
            string ruta = $"{Carpeta}/{nombre}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")) { name = nombre };
                AssetDatabase.CreateAsset(m, ruta);
            }
            return m;
        }

        static Material MaterialCuerpo()
        {
            var m = Mat("M_HelperBot_Cuerpo");
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Carpeta + "/HelperBot_Color.png"));
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Carpeta + "/HelperBot_Normal.png"));
            m.SetFloat("_BumpScale", 0.6f);
            m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Carpeta + "/HelperBot_Mascara.png"));
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetFloat("_Metallic", 1f);
            m.SetFloat("_Smoothness", 1f);          // con mapa: suavidad = alfa de la máscara x este valor
            m.SetFloat("_EnvironmentReflections", 1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Actualiza los materiales (sin reimportar el modelo). La usa la recepción al reconstruirse.</summary>
        public static void ActualizarMateriales() { MaterialCuerpo(); MaterialPantalla(); }

        /// <summary>
        /// Pantalla de la cara: Unlit (no le afecta la luz ni la sombra del mostrador), siempre encendida.
        /// La textura de la cara (fondo cian brillante y ojos blancos) la pone HelperBot en tiempo real.
        /// </summary>
        static Material MaterialPantalla()
        {
            var m = Mat("M_HelperBot_Pantalla");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit != null && m.shader != unlit) m.shader = unlit;
            m.SetTexture("_BaseMap", Texture2D.whiteTexture);
            m.SetColor("_BaseColor", new Color(0.45f, 0.97f, 1f));   // en el editor (sin cara) se ve cian liso
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}

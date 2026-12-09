using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GlossyHorizons.Core.EditorTools
{
    /// <summary>
    /// Épica E12 · Aeropedia: arma el prefab del aparato a partir del modelo de Blender
    ///   Models/Aeropedia/Aeropedia.fbx  (Aeropedia > TapaIzquierda, TapaDerecha, Vidrio, Pantalla)
    /// generado con ArteFuente/Aeropedia/aeropedia_blender.py. Crea los materiales URP (carcasa aqua translúcida,
    /// plástico perla, botones lima, palancas aqua claro, vidrio y pantalla) y guarda Core/Prefabs/Aeropedia.prefab
    /// con AeropediaDispositivo. Menú: Glossy Horizons > Aeropedia > Crear prefab.
    /// </summary>
    public static class AeropediaBuilder
    {
        const string Carpeta = "Assets/_Project/Core/Models/Aeropedia";
        const string RutaModelo = Carpeta + "/Aeropedia.fbx";
        public const string RutaPrefab = "Assets/_Project/Core/Prefabs/Aeropedia.prefab";
        const float AspectoPantalla = 1.233f;   // ancho/alto de la pantalla (lo imprime el script de Blender)
        /// <summary>Súbela al cambiar el modelo o el prefab: se rearma solo al abrir Unity.</summary>
        public const int VersionModelo = 6;

        [MenuItem("Glossy Horizons/Aeropedia/Crear prefab")]
        static void Menu()
        {
            var p = CrearPrefab();
            if (p != null) { Selection.activeObject = p; EditorGUIUtility.PingObject(p); }
        }

        public static GameObject CrearPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(RutaModelo) == null)
            { Debug.LogError("[Aeropedia] Falta " + RutaModelo); return null; }

            var mats = new Dictionary<string, Material>
            {
                // plástico de caramelo opaco y muy brillante (transparente se veían las caras de adentro, los botones
                // por debajo y los brazos del personaje a través de la carcasa)
                // modelo hecho por script (ArteFuente/Aeropedia/aeropedia_procedural.py): colores lisos con barniz brillante
                ["Aeropedia_Carcasa"] = Barniz("M_Aeropedia_Carcasa", new Color(0.30f, 0.72f, 0.92f), 0.82f),
                ["Aeropedia_Perla"] = Barniz("M_Aeropedia_Perla", new Color(0.94f, 0.97f, 0.99f), 0.8f),
                ["Aeropedia_Lima"] = Brillante("M_Aeropedia_Lima", new Color(0.62f, 0.92f, 0.22f), 0.3f),
                ["Aeropedia_AquaClaro"] = Barniz("M_Aeropedia_AquaClaro", new Color(0.62f, 0.91f, 0.98f), 0.85f),
                ["Aeropedia_Vidrio"] = Transparente("M_Aeropedia_Vidrio", new Color(0.78f, 0.96f, 1f, 0.28f), 0.98f, false),
                ["Aeropedia_Pantalla"] = Pantalla(),
            };

            var imp = (ModelImporter)AssetImporter.GetAtPath(RutaModelo);
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            foreach (var kv in mats)
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            imp.importAnimation = false; imp.importCameras = false; imp.importLights = false;
            imp.SaveAndReimport();

            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(RutaModelo);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
            try
            {
                go.name = "Aeropedia";
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                Transform Buscar(string n) => go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == n);

                // por si el importador no aplicó el remapeo: asignar por nombre
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var m = r.sharedMaterials;
                    for (int i = 0; i < m.Length; i++)
                    {
                        string n = m[i] != null ? m[i].name : "";
                        var clave = mats.Keys.FirstOrDefault(k => n.StartsWith(k));
                        if (clave != null) m[i] = mats[clave];
                    }
                    r.sharedMaterials = m;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }

                var disp = go.AddComponent<AeropediaDispositivo>();
                disp.versionModelo = VersionModelo;
                disp.tapaIzquierda = Buscar("TapaIzquierda");
                disp.tapaDerecha = Buscar("TapaDerecha");
                disp.vidrio = Buscar("Vidrio");
                var pantalla = Buscar("Pantalla");
                disp.pantalla = pantalla != null ? pantalla.GetComponent<Renderer>() : null;
                disp.aspectoPantalla = AspectoPantalla;
                if (disp.tapaIzquierda == null || disp.tapaDerecha == null || disp.vidrio == null || disp.pantalla == null)
                    Debug.LogWarning("[Aeropedia] El modelo no trae todas las piezas (TapaIzquierda, TapaDerecha, Vidrio, Pantalla).");
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

                if (!AssetDatabase.IsValidFolder("Assets/_Project/Core/Prefabs")) AssetDatabase.CreateFolder("Assets/_Project/Core", "Prefabs");
                var prefab = PrefabUtility.SaveAsPrefabAsset(go, RutaPrefab, out bool ok);
                if (!ok) { Debug.LogError("[Aeropedia] No se pudo guardar " + RutaPrefab); return null; }
                Debug.Log("[Aeropedia] Prefab creado: " + RutaPrefab);
                return prefab;
            }
            finally { Object.DestroyImmediate(go); }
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

        static Material Liso(string nombre, Color color, float metal, float suavidad)
        {
            var m = Mat(nombre);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Smoothness", suavidad);
            m.SetFloat("_EnvironmentReflections", 1f);
            m.SetFloat("_SpecularHighlights", 1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Plástico opaco brillante (si el material era transparente, vuelve a opaco).</summary>
        static Material Caramelo(string nombre, Color color, float suavidad)
        {
            var m = Liso(nombre, color, 0f, suavidad);
            m.SetFloat("_Surface", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.Zero);
            m.SetFloat("_ZWrite", 1f);
            m.SetOverrideTag("RenderType", "Opaque");
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = -1;
            m.SetShaderPassEnabled("DepthOnly", true);
            m.SetShaderPassEnabled("ShadowCaster", true);
            m.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Plástico de caramelo con capa de barniz (Complex Lit, clear coat): reflejo nítido y fresco.</summary>
        static Material Barniz(string nombre, Color color, float suavidad)
        {
            var complejo = Shader.Find("Universal Render Pipeline/Complex Lit");
            var m0 = Mat(nombre);
            if (complejo != null && m0.shader != complejo) m0.shader = complejo;
            var m = Caramelo(nombre, color, suavidad);
            m.SetTexture("_BaseMap", null);
            m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP");
            if (complejo != null)
            {
                m.SetFloat("_ClearCoat", 1f); m.EnableKeyword("_CLEARCOAT");
                m.SetFloat("_ClearCoatMask", 1f);
                m.SetFloat("_ClearCoatSmoothness", 0.97f);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Botones de caramelo: brillantes y con un poco de luz propia (como los de la CamaraBot).</summary>
        static Material Brillante(string nombre, Color color, float luz)
        {
            var m = Liso(nombre, color, 0f, 0.92f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * luz);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// Plástico o vidrio translúcido (URP Lit transparente). zWrite: la carcasa escribe profundidad para que sus
        /// caras de adentro no se ordenen mal; el vidrio no, así se ve lo que hay detrás.
        /// </summary>
        static Material Transparente(string nombre, Color color, float suavidad, bool zWrite)
        {
            var m = Liso(nombre, color, 0f, suavidad);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", zWrite ? 1f : 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetShaderPassEnabled("DepthOnly", zWrite);
            m.SetShaderPassEnabled("ShadowCaster", zWrite);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Pantalla: Unlit, la cara la dibuja AeropediaDispositivo en tiempo real.</summary>
        static Material Pantalla()
        {
            var m = Mat("M_Aeropedia_Pantalla", "Universal Render Pipeline/Unlit");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit != null && m.shader != unlit) m.shader = unlit;
            m.SetTexture("_BaseMap", Texture2D.whiteTexture);
            m.SetColor("_BaseColor", new Color(0.45f, 0.97f, 1f));
            EditorUtility.SetDirty(m);
            return m;
        }
    }

    /// <summary>Si el prefab de la Aeropedia falta o es de una versión anterior del modelo, lo vuelve a armar solo.</summary>
    [InitializeOnLoad]
    static class ActualizarAeropedia
    {
        static ActualizarAeropedia() { EditorApplication.update += Revisar; }

        static void Revisar()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            EditorApplication.update -= Revisar;
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(AeropediaBuilder.RutaPrefab);
            var d = p != null ? p.GetComponent<AeropediaDispositivo>() : null;
            if (d != null && d.versionModelo >= AeropediaBuilder.VersionModelo) return;
            Debug.Log("[Aeropedia] Falta el prefab del aparato (o es de un modelo anterior): lo creo.");
            try { AeropediaBuilder.CrearPrefab(); }
            catch (System.Exception e) { Debug.LogError("[Aeropedia] No se pudo crear el prefab: " + e); }
        }
    }
}

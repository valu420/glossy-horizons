// Letreros animados en las entradas de la piscina, el mirador y el parque, iguales al del mariposario:
//   - el mismo modelo (Letrero_Mariposario.fbx): marco blanco, pantalla LED por los dos lados con el texto que corre
//     (shader Glossy/LetreroLED + T_Texto<Zona>, de ArteFuente/Letreros/letreros_texto.py) y emblema redondo;
//   - cada zona con su color de pantalla. En la piscina y el parque reemplaza al rectángulo liso del arco; en el
//     mirador va sobre la viga, en lugar del orbe.
//   - quita los árboles pegados a los arcos (los tapaban).
// Se aplica solo al dar Play con el Hub abierto (si falta la versión actual) o desde el menú
// Glossy Horizons > Hub > Letreros > Mejorar.
using System;
using System.Collections.Generic;
using GlossyHorizons.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HP = GlossyHorizons.Core.EditorTools.HubPlaygroundBuilder;
using Object = UnityEngine.Object;

public static partial class LookFrutiger
{
    const int VersionLetreros = 1;
    const string PrefijoLetreros = "Letreros_Mejoras_v";
    const string CarpetaMatsLetreros = "Assets/_Project/Shared/Materials/Letreros";
    const string CarpetaTexLetreros = "Assets/_Project/Shared/Textures/Letreros";

    [MenuItem("Glossy Horizons/Hub/Letreros/Mejorar")]
    static void LetrerosMenu()
    {
        var escena = EditorSceneManager.GetActiveScene();
        Letreros(escena);
        EditorSceneManager.MarkSceneDirty(escena);
        Debug.Log("[Letreros] Listo. Guarda la escena (Ctrl+S).");
    }

    internal static void LetrerosSiFalta()
    {
        var escena = EditorSceneManager.GetActiveScene();
        if (!escena.IsValid() || !escena.isLoaded) return;
        foreach (var go in escena.GetRootGameObjects())
            if (go.name == PrefijoLetreros + VersionLetreros && go.transform.Find("Huella_" + HuellaLetreros()) != null) return;
        Letreros(escena);
        EditorSceneManager.MarkSceneDirty(escena);
        Debug.Log("[Letreros] Mejoras aplicadas (versión " + VersionLetreros + "). Guarda la escena para conservarlas.");
    }

    static string HuellaLetreros()
    {
        long ultimo = 0;
        foreach (var (carpeta, patron) in new[] { ("Assets/_Project/Shared/Scripts/Editor", "LookFrutiger.Letreros*.cs"), (CarpetaTexLetreros, "*.png") })
        {
            if (!System.IO.Directory.Exists(carpeta)) continue;
            foreach (var a in System.IO.Directory.GetFiles(carpeta, patron))
                ultimo = Math.Max(ultimo, System.IO.File.GetLastWriteTimeUtc(a).Ticks);
        }
        return VersionLetreros + "_" + (ultimo / TimeSpan.TicksPerSecond).ToString("x");
    }

    class DatosLetrero
    {
        public string zona, raiz;           // raíz de la escena donde está el arco
        public bool mirador;                // arco del mirador: más chico, mira hacia ±X
        public Color fondo, aurora, cara;
    }

    static void Letreros(UnityEngine.SceneManagement.Scene escena)
    {
        HP.LoadMaterials();
        Carpeta(CarpetaMatsLetreros);
        foreach (var go in escena.GetRootGameObjects())
            if (go.name.StartsWith(PrefijoLetreros)) Object.DestroyImmediate(go);
        var marca = new GameObject(PrefijoLetreros + VersionLetreros);
        EditorSceneManager.MoveGameObjectToScene(marca, escena);

        var modelo = ModeloMariposario("Letrero_Mariposario");
        if (modelo == null) { Debug.LogError("[Letreros] Falta Letrero_Mariposario.fbx."); return; }
        var raices = new Dictionary<string, Transform>();
        foreach (var go in escena.GetRootGameObjects()) raices[go.name] = go.transform;

        var datos = new[]
        {
            new DatosLetrero { zona = "Piscina", raiz = "Zona_Piscina", fondo = new Color(0.02f, 0.2f, 0.5f), aurora = new Color(0.15f, 0.95f, 1f), cara = new Color(0.45f, 0.9f, 1f) },
            new DatosLetrero { zona = "Mirador", raiz = "Zona_Mirador", mirador = true, fondo = new Color(0.01f, 0.12f, 0.36f), aurora = new Color(0.25f, 0.75f, 1f), cara = new Color(0.35f, 0.75f, 1f) },
            new DatosLetrero { zona = "Parque", raiz = "Zona_Juegos", fondo = new Color(0.02f, 0.26f, 0.2f), aurora = new Color(0.55f, 1f, 0.45f), cara = new Color(0.6f, 1f, 0.75f) },
        };
        var arboles = raices.TryGetValue("Arboles_Isla", out var ab) ? ab : null;
        int hechos = 0, arbolesQuitados = 0;
        foreach (var d in datos)
        {
            if (!raices.TryGetValue(d.raiz, out var zona)) { Debug.LogWarning($"[Letreros] No encontré {d.raiz}."); continue; }
            var arco = Buscar(zona, t => t.name == "Arco_Entrada");
            if (arco == null) { Debug.LogWarning($"[Letreros] No encontré el arco de {d.zona}."); continue; }
            ArmarLetrero(arco.transform, modelo, d);
            if (arboles != null) arbolesQuitados += QuitarArbolesCerca(arboles, arco.transform, d.mirador ? 3.5f : 5f);
            hechos++;
        }
        new GameObject("Huella_" + HuellaLetreros()).transform.SetParent(marca.transform, false);
        Debug.Log($"[Letreros] {hechos} letreros animados; árboles pegados a los arcos quitados: {arbolesQuitados}.");
    }

    static GameObject Buscar(Transform raiz, Func<Transform, bool> cumple)
    {
        foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) if (cumple(t)) return t.gameObject;
        return null;
    }

    static Material MaterialLetreroZona(DatosLetrero d)
    {
        string rutaTex = $"{CarpetaTexLetreros}/T_Texto{d.zona}.png";
        var imp = AssetImporter.GetAtPath(rutaTex) as TextureImporter;
        if (imp != null && (imp.maxTextureSize < 4096 || !imp.alphaIsTransparency || imp.wrapModeU != TextureWrapMode.Repeat || imp.mipmapEnabled == false))
        {
            imp.maxTextureSize = 4096; imp.alphaIsTransparency = true; imp.wrapModeU = TextureWrapMode.Repeat; imp.wrapModeV = TextureWrapMode.Clamp;
            imp.mipmapEnabled = true;
            imp.SaveAndReimport();
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(rutaTex);
        var m = MaterialNuevo($"{CarpetaMatsLetreros}/Letrero_LED_{d.zona}.mat", "Glossy/LetreroLED");
        if (m == null) return HP.mAqua;
        m.SetTexture("_Texto", tex);
        float aspectoTira = tex != null ? tex.width / (float)tex.height : 15f;
        m.SetFloat("_Repetir", (6.3f / 1.45f) / aspectoTira);      // pantalla de 6.3 x 1.45 m
        m.SetColor("_ColorFondo", d.fondo);
        m.SetColor("_ColorAurora", d.aurora);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void ArmarLetrero(Transform arco, GameObject modelo, DatosLetrero d)
    {
        var viejo = arco.Find("Letrero_LED");
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
        // lo que había: el rectángulo liso (piscina y parque) o el orbe (mirador)
        foreach (Transform t in arco)
            if (t.name == "Letrero" || (d.mirador && t.name == "Orbe")) t.gameObject.SetActive(false);

        var blanco = HP.Candy("Aether_Blanco", new Color(0.97f, 0.98f, 1f), 0.95f);
        var cara = Cristal($"Letrero_Emblema_{d.zona}", d.cara, 0.45f, 0.6f);
        var led = MaterialLetreroZona(d);
        float esc = d.mirador ? 0.62f : 1f;

        float giro = GiroFrente(modelo, go =>
        {
            var a = PiezaExacta(go, "Pantalla"); var b = PiezaExacta(go, "Pantalla_Atras");
            return a != null && b != null ? a.bounds.center - b.bounds.center : Vector3.zero;
        });
        // piscina y parque: sobre la viga, donde estaba el rectángulo (mira a ±Z); mirador: sobre su viga (mira a ±X)
        var lt = HP.Group("Letrero_LED", arco, d.mirador ? new Vector3(0f, 3.91f + 0.95f * esc + 0.06f, 0f) : new Vector3(0f, 7.3f, 0f));
        lt.localRotation = d.mirador ? Quaternion.LookRotation(Vector3.right, Vector3.up) : Quaternion.identity;
        var inst = Instanciar(modelo, lt, Vector3.zero, giro, esc, n =>
            n.StartsWith("Pantalla") ? led : n.StartsWith("Emblema_Cara") ? cara : n.StartsWith("Luz") ? HP.mAqua : blanco);
        foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        // centrado sobre el arco (el emblema sobresale por un lado)
        var rs = inst.GetComponentsInChildren<Renderer>();
        var b0 = rs[0].bounds; foreach (var r in rs) b0.Encapsulate(r.bounds);
        var c = lt.InverseTransformPoint(b0.center);
        inst.transform.localPosition -= new Vector3(c.x, c.y, 0f);
    }

    /// <summary>Apaga los árboles cuyo tronco queda a menos de 'margen' metros del arco (de columna a columna).</summary>
    static int QuitarArbolesCerca(Transform arboles, Transform arco, float margen)
    {
        // extremos del arco: sus columnas o pilares
        var cols = new List<Vector3>();
        foreach (Transform t in arco) if (t.name.StartsWith("Columna") || t.name.StartsWith("Pilar")) cols.Add(t.position);
        if (cols.Count < 2) cols = new List<Vector3> { arco.position - arco.right * 6f, arco.position + arco.right * 6f };
        Vector2 a = new Vector2(cols[0].x, cols[0].z), b = new Vector2(cols[cols.Count - 1].x, cols[cols.Count - 1].z);
        int n = 0;
        foreach (Transform t in arboles)
        {
            if (!t.gameObject.activeSelf) continue;
            var p = new Vector2(t.position.x, t.position.z);
            var ab = b - a; float u = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
            if ((a + ab * u - p).magnitude < margen) { t.gameObject.SetActive(false); n++; }
        }
        return n;
    }
}

[InitializeOnLoad]
static class LetrerosAlDarPlay
{
    static LetrerosAlDarPlay()
    {
        // al abrir Unity, al recompilar y al abrir el Hub (sin esperar al Play) ...
        EditorApplication.delayCall += () => Aplicar(false);
        EditorSceneManager.sceneOpened += (escena, modo) => EditorApplication.delayCall += () => Aplicar(false);
        // ... y antes de dar Play
        EditorApplication.playModeStateChanged += estado => { if (estado == PlayModeStateChange.ExitingEditMode) Aplicar(true); };
    }

    static void Aplicar(bool alDarPlay)
    {
        if (!alDarPlay && (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)) return;
        var escena = EditorSceneManager.GetActiveScene();
        if (!escena.IsValid() || !escena.isLoaded || escena.name != "Hub") return;
        try { LookFrutiger.LetrerosSiFalta(); }
        catch (Exception e) { Debug.LogError("[Letreros] No se pudieron armar: " + e); }
    }
}

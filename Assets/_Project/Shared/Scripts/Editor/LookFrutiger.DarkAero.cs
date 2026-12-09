// Dark Aero: la pantalla de la pared "Aeropedia · Dark Aero" (Pantalla_DarkAero, PantallaGaleria) queda igual que los kioscos
// del Hub y además:
//   - muestra todas las imágenes de Zones/DarkAero/Textures/Pantalla (las 6 láminas y las imágenes de ejemplo);
//   - sus registros van a la sección Dark Aero de la Aeropedia (no al Hub);
//   - el aviso "E  Ver" sale delante del borde de abajo de la pantalla (arriba lo tapaba el letrero) y se ve desde más lejos.
// Se aplica solo al abrir Zone_DarkAero o al dar Play con ella abierta, o desde Glossy Horizons > Dark Aero > Pantalla Aeropedia.
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class LookFrutiger
{
    const string CarpetaPantallaDarkAero = "Assets/_Project/Zones/DarkAero/Textures/Pantalla";

    [MenuItem("Glossy Horizons/Dark Aero/Pantalla Aeropedia")]
    static void PantallaDarkAeroMenu()
    {
        var escena = EditorSceneManager.GetActiveScene();
        if (PantallaDarkAero(escena, true)) { EditorSceneManager.MarkSceneDirty(escena); Debug.Log("[Dark Aero] Pantalla lista. Guarda la escena (Ctrl+S)."); }
    }

    internal const string RutaZonaDarkAero = "Assets/_Project/Zones/DarkAero/Scenes/Zone_DarkAero.unity";

    internal static string MarcaPantallaDarkAero
    {
        get
        {
            long ultimo = 0;
            foreach (var a in System.IO.Directory.GetFiles("Assets/_Project/Shared/Scripts/Editor", "LookFrutiger.DarkAero*.cs"))
                ultimo = Math.Max(ultimo, System.IO.File.GetLastWriteTimeUtc(a).Ticks);
            foreach (var a in System.IO.Directory.GetFiles(CarpetaPantallaDarkAero, "*.png"))
                ultimo = Math.Max(ultimo, System.IO.File.GetLastWriteTimeUtc(a).Ticks);
            return "Huella_DA_" + (ultimo / TimeSpan.TicksPerSecond).ToString("x");
        }
    }

    internal static bool PantallaDarkAeroSiFalta(UnityEngine.SceneManagement.Scene escena) => PantallaDarkAero(escena, false);

    /// <summary>Devuelve true si cambió algo.</summary>
    static bool PantallaDarkAero(UnityEngine.SceneManagement.Scene escena, bool forzar)
    {
        var t = BuscarEnEscena(escena, "Pantalla_DarkAero");
        var galeria = t != null ? t.GetComponent<PantallaGaleria>() : null;
        if (galeria == null) { if (forzar) Debug.LogWarning("[Dark Aero] No está Pantalla_DarkAero (PantallaGaleria) en la escena."); return false; }

        var rutas = AssetDatabase.FindAssets("t:Texture2D", new[] { CarpetaPantallaDarkAero })
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(r => r).ToArray();
        foreach (var ruta in rutas)
        {
            var imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (imp != null && (imp.wrapMode != TextureWrapMode.Clamp || imp.maxTextureSize != 2048 || imp.npotScale != TextureImporterNPOTScale.None))
            {
                imp.textureType = TextureImporterType.Default; imp.wrapMode = TextureWrapMode.Clamp;
                imp.maxTextureSize = 2048; imp.mipmapEnabled = true; imp.anisoLevel = 4;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.SaveAndReimport();
            }
        }
        var imagenes = rutas.Select(AssetDatabase.LoadAssetAtPath<Texture2D>).Where(x => x != null).ToArray();

        var verde = new Color(0.3f, 1f, 0.55f);
        var verdeOscuro = new Color(0.02f, 0.22f, 0.1f);
        bool igual = galeria.zona == "DarkAero" && galeria.avisoDelante && galeria.distanciaAviso >= 6f
                     && galeria.tinte == verde && galeria.contorno == verdeOscuro && galeria.mostrarFicha
                     && galeria.imagenes != null && galeria.imagenes.SequenceEqual(imagenes);
        if (igual && !forzar && t.Find(MarcaPantallaDarkAero) != null) return false;

        if (imagenes.Length > 0) galeria.imagenes = imagenes;
        galeria.zona = "DarkAero";
        galeria.avisoDelante = true;
        galeria.distanciaAviso = 6f;
        galeria.tinte = verde;               // el mismo visor del Hub, en verde
        galeria.contorno = verdeOscuro;
        galeria.mostrarFicha = true;         // igual que en Frutiger Evil: la pantalla y al lado el texto de la imagen
        EditorUtility.SetDirty(galeria);
        // huella: la escena guardada queda marcada como al día
        for (int i = t.childCount - 1; i >= 0; i--) if (t.GetChild(i).name.StartsWith("Huella_DA_")) UnityEngine.Object.DestroyImmediate(t.GetChild(i).gameObject);
        var huella = new GameObject(MarcaPantallaDarkAero);
        huella.transform.SetParent(t, false); huella.SetActive(false);
        return true;
    }
}

[InitializeOnLoad]
static class PantallaDarkAeroAlAbrir
{
    // al abrir Unity, al recompilar y al abrir cualquier escena (Zone_DarkAero se arregla aunque no esté abierta)
    static PantallaDarkAeroAlAbrir()
    {
        EditorApplication.delayCall += Aplicar;
        EditorSceneManager.sceneOpened += (escena, modo) => EditorApplication.delayCall += Aplicar;
    }

    static void Aplicar() =>
        LookFrutiger.AjustarZona(LookFrutiger.RutaZonaDarkAero, LookFrutiger.MarcaPantallaDarkAero, LookFrutiger.PantallaDarkAeroSiFalta, "[Dark Aero]");
}

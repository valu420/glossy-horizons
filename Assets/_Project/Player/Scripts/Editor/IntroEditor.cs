// Editor de la intro (HU del lobby):
//   - Menú Glossy Horizons > Intro > Mostrar intro al dar Play (encendido por defecto, para probarla).
//   - Los cuadros del logo (Core/Resources/Intro/Logo/logo_XXXX.png, salen de ArteFuente/Intro/logo_glossy_horizons.py)
//     se importan como sprites sin mipmaps, a 1024 de ancho como máximo y comprimidos.
using UnityEditor;
using UnityEngine;

public static class IntroEditor
{
    const string Menu = "Glossy Horizons/Intro/Mostrar intro al dar Play";

    [MenuItem(Menu)]
    static void Alternar()
    {
        bool v = !EditorPrefs.GetBool(IntroJuego.ClaveEditor, true);
        EditorPrefs.SetBool(IntroJuego.ClaveEditor, v);
        Debug.Log(v ? "[Intro] Se verá al dar Play en el Hub." : "[Intro] Desactivada: el Hub empieza directo.");
    }

    [MenuItem(Menu, true)]
    static bool Marcar() { Menu.ToString(); UnityEditor.Menu.SetChecked(Menu, EditorPrefs.GetBool(IntroJuego.ClaveEditor, true)); return true; }

    [MenuItem("Glossy Horizons/Intro/Olvidar que ya se vio (juego compilado)")]
    static void Olvidar() { PlayerPrefs.DeleteKey(IntroJuego.ClaveHecha); PlayerPrefs.Save(); Debug.Log("[Intro] Listo: en el juego compilado se volverá a ver."); }
}

public class ImportarLogoIntro : AssetPostprocessor
{
    const string Carpeta = "Assets/_Project/Core/Resources/Intro/Logo/";

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Carpeta)) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.maxTextureSize = 1024;
        ti.textureCompression = TextureImporterCompression.Compressed;
        ti.wrapMode = TextureWrapMode.Clamp;
    }
}

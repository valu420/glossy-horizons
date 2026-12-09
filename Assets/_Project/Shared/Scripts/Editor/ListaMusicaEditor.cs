// Mantiene al día la lista del reproductor de música (Shared/Audio/Resources/ListaMusica.asset):
//   - cada vez que agregas, borras o renombras canciones en Shared/Audio/Musica, la lista se rehace sola;
//   - "Artista - Título.mp3" -> artista y título; si no hay guion, el nombre del archivo es el título;
//   - orden: por nombre de archivo (puedes numerarlos: "01 Artista - Título.mp3"; el número se quita del título);
//   - la música se importa en streaming (no ocupa memoria mientras no suena) y comprimida.
// Menú: Glossy Horizons > Música > Actualizar lista de canciones.
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public class ListaMusicaEditor : AssetPostprocessor
{
    const string Carpeta = "Assets/_Project/Shared/Audio/Musica";
    const string RutaLista = "Assets/_Project/Shared/Audio/Resources/ListaMusica.asset";
    const string CarpetaFuentes = "Assets/_Project/Player/UI/Fuentes";

    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith(Carpeta)) return;
        var imp = (AudioImporter)assetImporter;
        var s = imp.defaultSampleSettings;
        s.loadType = AudioClipLoadType.Streaming;
        s.compressionFormat = AudioCompressionFormat.Vorbis;
        s.quality = 0.7f;
        imp.defaultSampleSettings = s;
        imp.loadInBackground = true;
    }

    static void OnPostprocessAllAssets(string[] importados, string[] borrados, string[] movidos, string[] desde)
    {
        if (importados.Concat(borrados).Concat(movidos).Concat(desde).Any(p => p.StartsWith(Carpeta)))
            EditorApplication.delayCall += Actualizar;
    }

    [InitializeOnLoadMethod]
    static void AlCargar() => EditorApplication.delayCall += () => { if (AssetDatabase.LoadAssetAtPath<ListaMusica>(RutaLista) == null) Actualizar(); };

    [MenuItem("Glossy Horizons/Música/Actualizar lista de canciones")]
    public static void Actualizar()
    {
        var lista = AssetDatabase.LoadAssetAtPath<ListaMusica>(RutaLista);
        if (lista == null)
        {
            lista = ScriptableObject.CreateInstance<ListaMusica>();
            AssetDatabase.CreateAsset(lista, RutaLista);
        }
        lista.canciones.Clear();
        if (AssetDatabase.IsValidFolder(Carpeta))
            foreach (var ruta in AssetDatabase.FindAssets("t:AudioClip", new[] { Carpeta }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p))
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ruta);
                if (clip == null) continue;
                string nombre = System.IO.Path.GetFileNameWithoutExtension(ruta);
                nombre = Regex.Replace(nombre, @"^\s*\d+\s*[-_.)]?\s*", "");     // quita "01 ", "02 - ", etc.
                string artista = "", titulo = nombre;
                int g = nombre.IndexOf(" - ");
                if (g > 0) { artista = nombre.Substring(0, g).Trim(); titulo = nombre.Substring(g + 3).Trim(); }
                lista.canciones.Add(new ListaMusica.Cancion { titulo = titulo.Replace('_', ' '), artista = artista.Replace('_', ' '), clip = clip });
            }
        if (lista.fuente == null && AssetDatabase.IsValidFolder(CarpetaFuentes))
        {
            var f = AssetDatabase.FindAssets("t:Font", new[] { CarpetaFuentes }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Font>).FirstOrDefault();
            if (f != null) lista.fuente = f;
        }
        EditorUtility.SetDirty(lista);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Música] Lista actualizada: {lista.canciones.Count} canción(es) en {Carpeta}.");
    }
}

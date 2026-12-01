// Pone SonidosGel en el prefab del jugador (Player_Gel) y le asigna los sonidos de Player/Audio/PersonajeGel.
// Menú: Glossy Horizons > Sonidos > Configurar sonidos del personaje.
// También se hace solo al abrir el proyecto si el prefab no lo tiene o su configuración es de una versión anterior.
// Los habitantes (variante de Player_Gel) heredan el componente y suenan en 3D.
// Saludo: Hello, Hi y Hi2 (Hello2 no se usa). Los demás emotes usan todos los de su carpeta (1, 2, 3...), al azar.
using System.Linq;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class SonidosGelSetup
{
    const string RutaPrefab = "Assets/_Project/Player/Prefabs/Player_Gel.prefab";
    const string Raiz = "Assets/_Project/Player/Audio/PersonajeGel";
    const int Version = 5;   // súbelo cuando cambie la configuración: se vuelve a aplicar sola al abrir Unity

    static SonidosGelSetup()
    {
        EditorApplication.delayCall += () =>
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab);
            var s = p != null ? p.GetComponent<SonidosGel>() : null;
            if (p != null && (s == null || s.versionConfig < Version)) Configurar();
        };
    }

    [MenuItem("Glossy Horizons/Sonidos/Configurar sonidos del personaje")]
    public static void Configurar()
    {
        var raiz = PrefabUtility.LoadPrefabContents(RutaPrefab);
        try
        {
            var s = raiz.GetComponent<SonidosGel>() ?? raiz.AddComponent<SonidosGel>();
            s.pasos = Carpeta("Acciones/Caminar");
            s.correr = Clip("Acciones/Correr/Correr");
            s.correrPasto = Clip("Acciones/Correr/Correrpasto");
            s.salto = Clip("Acciones/Salto/Salto");
            s.aterrizar = Clip("Acciones/Salto/Aterrizar");
            s.roncar = Clip("Acciones/Roncar/Roncar");

            s.saludar = new[] { Clip("Emote/Saludo/Hello"), Clip("Emote/Saludo/Hi"), Clip("Emote/Saludo/Hi2") }.Where(c => c != null).ToArray();
            s.bailar = Carpeta("Emote/Bailar");          // todavía no hay: queda vacío (sin sonido)
            s.aplaudir = Carpeta("Emote/Aplaudir");
            s.pensar = Carpeta("Emote/Pensar");
            s.amor = Carpeta("Emote/Amor");
            s.mareado = Carpeta("Emote/Mareo");
            s.enojado = Carpeta("Emote/Ira");
            s.sorpresa = Carpeta("Emote/Sorpresa");
            s.gelatina = Carpeta("Emote/Gelatina");

            // volúmenes (v5: salto un poco más bajo)
            s.volumenPasos = 0.7f; s.volumenCorrer = 0.65f; s.volumenSalto = 0.4f;
            s.volumenRonquido = 0.4f; s.volumenEmotes = 0.7f; s.volumenSaludo = 0.35f;
            s.volumenHabitantes = 0.75f; s.distanciaMinima = 1.5f; s.distanciaMaxima = 14f;
            s.versionConfig = Version;

            PrefabUtility.SaveAsPrefabAsset(raiz, RutaPrefab);
            Debug.Log($"[Sonidos] Player_Gel listo: {s.pasos.Length} pasos, saludo {s.saludar.Length}, aplaudir {s.aplaudir.Length}, " +
                      $"pensar {s.pensar.Length}, amor {s.amor.Length}, mareo {s.mareado.Length}, ira {s.enojado.Length}, " +
                      $"sorpresa {s.sorpresa.Length}, gelatina {s.gelatina.Length}, bailar {s.bailar.Length}.");
        }
        finally { PrefabUtility.UnloadPrefabContents(raiz); }
    }

    static AudioClip Clip(string rutaSinExtension)
    {
        foreach (var ext in new[] { ".wav", ".mp3", ".ogg" })
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Raiz}/{rutaSinExtension}{ext}");
            if (c != null) return c;
        }
        Debug.LogWarning("[Sonidos] No encontré " + rutaSinExtension);
        return null;
    }

    /// <summary>Todos los sonidos de una carpeta, ordenados por nombre (1, 2, 3...).</summary>
    static AudioClip[] Carpeta(string sub)
    {
        string ruta = $"{Raiz}/{sub}";
        if (!AssetDatabase.IsValidFolder(ruta)) return new AudioClip[0];
        return AssetDatabase.FindAssets("t:AudioClip", new[] { ruta })
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p)
            .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Where(c => c != null).ToArray();
    }
}

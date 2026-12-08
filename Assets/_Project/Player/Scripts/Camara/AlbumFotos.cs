// HU-46 (épica E11 · Cámara fotográfica): dónde quedan guardadas las fotos del jugador.
// Por ahora es una carpeta en el almacenamiento local del juego:
//   Application.persistentDataPath/Fotos/GlossyFoto_aaaa-MM-dd_HH-mm-ss-fff.jpg
//   (JPG de buena calidad: ~300-500 KB por foto, unas 5-8 veces menos que PNG)
//   (en Windows: %USERPROFILE%/AppData/LocalLow/<Compañía>/<Producto>/Fotos)
// Más adelante la Aeropedia (otra épica) leerá las fotos desde aquí con Fotos() y el evento FotoGuardada.
// En el editor: menú Glossy Horizons > Cámara > Abrir carpeta de fotos.
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

public static class AlbumFotos
{
    public const string Prefijo = "GlossyFoto_";

    /// <summary>Carpeta donde se guardan las fotos (se crea si no existe).</summary>
    public static string Carpeta
    {
        get
        {
            string c = Path.GetFullPath(Path.Combine(Application.persistentDataPath, "Fotos"));
            if (!Directory.Exists(c)) Directory.CreateDirectory(c);
            return c;
        }
    }

    /// <summary>Se avisa (en el hilo principal) cuando una foto ya quedó escrita en el disco. Recibe la ruta del archivo.</summary>
    public static event Action<string> FotoGuardada;

    /// <summary>Por qué falló el último guardado, en palabras para el jugador (null si no falló).</summary>
    public static string UltimoError { get; private set; }

    /// <summary>Calidad del JPG (1-100). 92 casi no se distingue del original.</summary>
    public static int CalidadJpg = 92;

    const int DiscoLleno = 112, DiscoLlenoHandle = 39;   // ERROR_DISK_FULL / ERROR_HANDLE_DISK_FULL de Windows

    /// <summary>
    /// Guarda la foto como JPG. La codificación es inmediata; la escritura en disco va en segundo plano
    /// para que el juego no se trabe. "listo" recibe la ruta, o null si no se pudo guardar.
    /// </summary>
    public static void Guardar(Texture2D foto, Action<string> listo = null)
    {
        byte[] jpg = foto.EncodeToJPG(Mathf.Clamp(CalidadJpg, 1, 100));
        string ruta = Path.Combine(Carpeta, Prefijo + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff") + ".jpg");
        var contexto = System.Threading.SynchronizationContext.Current;
        Task.Run(() =>
        {
            try { File.WriteAllBytes(ruta, jpg); }
            catch
            {
                // si no se pudo escribir completa, no dejar un archivo vacío o a medias
                try { if (File.Exists(ruta)) File.Delete(ruta); } catch { }
                throw;
            }
        }).ContinueWith(t =>
        {
            void Avisar()
            {
                if (t.IsFaulted)
                {
                    var error = t.Exception?.GetBaseException();
                    int codigo = error != null ? error.HResult & 0xFFFF : 0;
                    UltimoError = codigo == DiscoLleno || codigo == DiscoLlenoHandle
                        ? "Disco lleno: libera espacio"
                        : error is UnauthorizedAccessException ? "Sin permiso para guardar"
                        : "No se pudo guardar";
                    Debug.LogError("[Cámara] No se pudo guardar la foto en " + ruta + ": " + error?.Message + " (" + UltimoError + ")");
                    listo?.Invoke(null);
                    return;
                }
                UltimoError = null;
                Debug.Log("[Cámara] Foto guardada: " + ruta);
                listo?.Invoke(ruta);
                FotoGuardada?.Invoke(ruta);
            }
            if (contexto != null) contexto.Post(_ => Avisar(), null); else Avisar();
        });
    }

    /// <summary>Rutas de todas las fotos guardadas, de la más nueva a la más vieja.</summary>
    public static List<string> Fotos()
    {
        // también las PNG de antes de cambiar a JPG
        var lista = new List<string>(Directory.GetFiles(Carpeta, Prefijo + "*.jpg"));
        lista.AddRange(Directory.GetFiles(Carpeta, Prefijo + "*.png"));
        lista.Sort((a, b) => string.CompareOrdinal(b, a));    // el nombre lleva la fecha: orden alfabético = orden de fecha
        return lista;
    }
}

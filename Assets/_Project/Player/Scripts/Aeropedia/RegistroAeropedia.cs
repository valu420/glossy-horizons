// Épica E12 · Aeropedia interactiva: los datos de la Aeropedia (sin interfaz).
//   - Zonas: el Hub, el Mariposario (dentro del Hub) y las tres zonas. Cada una es un "álbum" con
//     Registros (lo que se descubre en los puntos de información y los momentos fotografiados) y Mis fotos.
//   - HU-50/51/55: Registrar(...) guarda un registro nuevo (título, descripción e imagen) una sola vez y
//     avisa con NuevoRegistro (la ventana muestra "Registro nuevo guardado en la Aeropedia").
//   - HU-54: cada foto que guarda la cámara (AlbumFotos.FotoGuardada) queda anotada en la zona donde se tomó.
//   - HU-56/57/58: borrar fotos, copiarlas a Imágenes/Glossy Horizons y ponerles una nota.
// Todo se guarda en Application.persistentDataPath/Aeropedia:
//   aeropedia.json        registros, zonas visitadas y datos de cada foto (zona, nota)
//   Registros/<id>.jpg    la imagen de cada registro (copia propia: no depende de la escena)
// Las fotos siguen en la carpeta de AlbumFotos (Fotos/GlossyFoto_*.jpg).
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RegistroAeropedia
{
    // ------------------------------------------------------------------ zonas
    public class Zona
    {
        public string id, nombre, escena;
        public Color color;
        public Zona(string id, string nombre, string escena, Color color) { this.id = id; this.nombre = nombre; this.escena = escena; this.color = color; }
    }

    public static readonly Zona[] Zonas =
    {
        new Zona("Hub", "Glossy Hub", "Hub", new Color(0.30f, 0.72f, 1f)),
        new Zona("Mariposario", "Mariposario", "Hub", new Color(0.55f, 0.88f, 0.25f)),
        new Zona("Aqua", "Zona Aqua", "Zone_Aqua", new Color(0.25f, 0.85f, 0.9f)),
        new Zona("DarkAero", "Dark Aero", "Zone_DarkAero", new Color(0.45f, 0.4f, 0.75f)),
        new Zona("Evil", "Frutiger Evil", "Zone_Evil", new Color(0.95f, 0.35f, 0.4f)),
    };

    public static Zona BuscarZona(string id)
    {
        foreach (var z in Zonas) if (z.id == id) return z;
        return Zonas[0];
    }

    // ------------------------------------------------------------------ datos guardados
    [Serializable] public class Registro
    {
        public string id, zona, titulo, descripcion, imagen, tipo;   // tipo: "info" (punto de información) o "momento" (foto de un evento)
        public long fecha;                                         // DateTime.Ticks
        public bool visto;                                         // ya se abrió en la ventana (si no, sale "Nuevo")
        public string portada;                                     // HU-53: foto del jugador elegida como portada (archivo en Fotos/)
    }

    [Serializable] public class DatosFoto
    {
        public string archivo, zona, nota, evento;
        public long fecha;
    }

    [Serializable] class Datos
    {
        public List<Registro> registros = new List<Registro>();
        public List<DatosFoto> fotos = new List<DatosFoto>();
        public List<string> zonasVisitadas = new List<string>();
    }

    static Datos datos;

    /// <summary>Un registro nuevo quedó guardado (la ventana muestra el aviso).</summary>
    public static event Action<Registro> NuevoRegistro;
    /// <summary>Algo cambió (registro, foto, nota, borrado): la ventana se vuelve a dibujar si está abierta.</summary>
    public static event Action Cambio;

    public static string Carpeta
    {
        get
        {
            string c = Path.Combine(Application.persistentDataPath, "Aeropedia");
            if (!Directory.Exists(c)) Directory.CreateDirectory(c);
            return c;
        }
    }
    static string CarpetaRegistros
    {
        get { string c = Path.Combine(Carpeta, "Registros"); if (!Directory.Exists(c)) Directory.CreateDirectory(c); return c; }
    }
    static string RutaDatos => Path.Combine(Carpeta, "aeropedia.json");

    static Datos D
    {
        get
        {
            if (datos != null) return datos;
            try { datos = File.Exists(RutaDatos) ? JsonUtility.FromJson<Datos>(File.ReadAllText(RutaDatos)) : null; }
            catch (Exception e) { Debug.LogWarning("[Aeropedia] No se pudo leer " + RutaDatos + ": " + e.Message); }
            if (datos == null) datos = new Datos();
            return datos;
        }
    }

    static void Guardar()
    {
        try
        {
            string tmp = RutaDatos + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(D, true));
            if (File.Exists(RutaDatos)) File.Delete(RutaDatos);
            File.Move(tmp, RutaDatos);
        }
        catch (Exception e) { Debug.LogError("[Aeropedia] No se pudo guardar: " + e.Message); }
        Cambio?.Invoke();
    }

    // ------------------------------------------------------------------ entradas del equipo (HU-55, CA3)
    static List<EntradaAeropedia> entradas;

    /// <summary>Todas las entradas definidas por el equipo (Core/Resources/Aeropedia), por zona y orden.</summary>
    public static List<EntradaAeropedia> Entradas
    {
        get
        {
            if (entradas != null) return entradas;
            entradas = new List<EntradaAeropedia>(Resources.LoadAll<EntradaAeropedia>("Aeropedia"));
            entradas.RemoveAll(e => e == null || string.IsNullOrEmpty(e.id));
            entradas.Sort((a, b) => a.orden != b.orden ? a.orden.CompareTo(b.orden) : string.CompareOrdinal(a.id, b.id));
            return entradas;
        }
    }

    public static EntradaAeropedia Entrada(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (var e in Entradas) if (e.id == id) return e;
        return null;
    }

    public static List<EntradaAeropedia> EntradasDe(string zona) => Entradas.FindAll(e => e.zona == zona);

    /// <summary>HU-55: entradas descubiertas y totales de una zona (las del equipo más las que se registraron sin estar en la lista).</summary>
    public static (int descubiertas, int total) Progreso(string zona)
    {
        var lista = EntradasDe(zona);
        int total = lista.Count, hechas = 0;
        foreach (var r in D.registros)
        {
            if (r.zona != zona) continue;
            hechas++;
            if (Entrada(r.id) == null) total++;
        }
        return (hechas, Mathf.Max(total, hechas));
    }

    public static Registro BuscarRegistro(string id) => D.registros.Find(r => r.id == id);

    // ------------------------------------------------------------------ arranque
    /// <summary>EditorPrefs: en el editor, cada Play empieza con la Aeropedia vacía (menú Glossy Horizons > Aeropedia).</summary>
    public const string ClaveReiniciar = "GlossyHorizons.Aeropedia.ReiniciarAlJugar";

#if UNITY_EDITOR
    /// <summary>Para probar: deja la Aeropedia como nueva (registros, zonas, fotos con sus notas y, con eso, las recompensas).</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ReiniciarParaProbar()
    {
        datos = null;
        if (!UnityEditor.EditorPrefs.GetBool(ClaveReiniciar, true)) return;
        try
        {
            var d = D;
            d.registros.Clear();
            d.zonasVisitadas.Clear();
            d.fotos.Clear();
            string carpeta = Path.Combine(Carpeta, "Registros");
            if (Directory.Exists(carpeta)) foreach (var f in Directory.GetFiles(carpeta)) File.Delete(f);
            // las fotos de la Glossy Cam (las copiadas a Imágenes › Glossy Horizons no se tocan)
            foreach (var f in Directory.GetFiles(AlbumFotos.Carpeta, AlbumFotos.Prefijo + "*")) File.Delete(f);
            File.WriteAllText(RutaDatos, JsonUtility.ToJson(d, true));
            Debug.Log("[Aeropedia] Registros, fotos y recompensas reiniciados para probar (desactívalo en Glossy Horizons > Aeropedia > Reiniciar registros al dar Play).");
        }
        catch (Exception e) { Debug.LogWarning("[Aeropedia] No se pudo reiniciar: " + e.Message); }
        datos = null;
    }
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar()
    {
        datos = null;                                  // por si el dominio no se recargó al dar Play
        entradas = null;
        limitesMariposario = null; mariposarioBuscado = false; EventoEnCuadro = null;
        AlbumFotos.FotoGuardada -= AnotarFoto;
        AlbumFotos.FotoGuardada += AnotarFoto;
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
        Visitar(ZonaDeEscena(SceneManager.GetActiveScene().name));
    }

    static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (modo != LoadSceneMode.Single) return;
        limitesMariposario = null; mariposarioBuscado = false;
        Visitar(ZonaDeEscena(escena.name));
    }

    // ------------------------------------------------------------------ zona actual
    static string ZonaDeEscena(string escena)
    {
        foreach (var z in Zonas) if (z.escena == escena && z.id != "Mariposario") return z.id;
        return "Hub";
    }

    static Bounds? limitesMariposario;
    static bool mariposarioBuscado;

    /// <summary>La zona donde está el jugador ahora (el Mariposario cuenta aparte aunque esté dentro del Hub).</summary>
    public static string ZonaActual
    {
        get
        {
            string zona = ZonaDeEscena(SceneManager.GetActiveScene().name);
            if (zona != "Hub") return zona;
            if (limitesMariposario == null && !mariposarioBuscado)
            {
                mariposarioBuscado = true;
                // el piso del mariposario marca su área (LookFrutiger.Mariposario)
                var raiz = GameObject.Find("Suelo_Pasto_Mariposario") ?? GameObject.Find("Pasto_Mariposario");
                if (raiz != null)
                {
                    var rs = raiz.GetComponentsInChildren<Renderer>();
                    if (rs.Length > 0)
                    {
                        var b = rs[0].bounds;
                        foreach (var r in rs) b.Encapsulate(r.bounds);
                        limitesMariposario = b;
                    }
                }
            }
            var jugador = UnityEngine.Object.FindAnyObjectByType<ControladorJugador>();
            if (limitesMariposario != null && jugador != null)
            {
                var p = jugador.transform.position; var b = limitesMariposario.Value;
                if (p.x > b.min.x && p.x < b.max.x && p.z > b.min.z && p.z < b.max.z && p.y < b.max.y + 8f) { Visitar("Mariposario"); return "Mariposario"; }
            }
            return "Hub";
        }
    }

    public static void Visitar(string zona)
    {
        if (string.IsNullOrEmpty(zona) || D.zonasVisitadas.Contains(zona)) return;
        D.zonasVisitadas.Add(zona);
        Guardar();
    }

    /// <summary>Una zona se muestra con su nombre si ya se visitó o si tiene algo guardado; si no, sale "???".</summary>
    public static bool ZonaDescubierta(string zona) =>
        D.zonasVisitadas.Contains(zona) || D.registros.Exists(r => r.zona == zona) || D.fotos.Exists(f => f.zona == zona);

    // ------------------------------------------------------------------ registros (HU-50, HU-51, HU-53, HU-55)
    public static bool Tiene(string id) => D.registros.Exists(r => r.id == id);

    public static List<Registro> Registros(string zona)
    {
        var l = D.registros.FindAll(r => zona == null || r.zona == zona);
        l.Sort((a, b) => b.fecha.CompareTo(a.fecha));
        return l;
    }

    public static int RegistrosNuevos => D.registros.FindAll(r => !r.visto).Count;

    public static void MarcarVisto(string id)
    {
        var r = D.registros.Find(x => x.id == id);
        if (r == null || r.visto) return;
        r.visto = true;
        Guardar();
    }

    /// <summary>
    /// Guarda un registro nuevo. Si ya estaba, no hace nada y devuelve false (no se repite el aviso).
    /// La imagen se copia a un JPG propio (sirve una textura o la RenderTexture de un estudio).
    /// </summary>
    public static bool Registrar(string id, string zona, string titulo, string descripcion, Texture imagen, string tipo = "info", bool fondoCielo = false)
    {
        if (string.IsNullOrEmpty(id) || Tiene(id)) return false;
        if (IntroJuego.HerramientasBloqueadas) return false;   // sin cámara ni Aeropedia (antes de la bienvenida) no se guarda nada
        var r = new Registro
        {
            id = id, zona = string.IsNullOrEmpty(zona) ? ZonaActual : zona, titulo = titulo, descripcion = descripcion,
            tipo = tipo, fecha = DateTime.Now.Ticks,
        };
        if (imagen != null)
        {
            string archivo = Limpio(id) + ".jpg";
            if (GuardarCopia(imagen, Path.Combine(CarpetaRegistros, archivo), 960, fondoCielo)) r.imagen = archivo;
        }
        D.registros.Add(r);
        Visitar(r.zona);
        Guardar();
        Debug.Log("[Aeropedia] Registro nuevo: " + titulo + " (" + r.zona + ")");
        NuevoRegistro?.Invoke(r);
        return true;
    }

    /// <summary>Imagen del registro: la foto de portada del jugador (HU-53) o, si no hay, la que se guardó al registrarlo.</summary>
    public static string RutaImagen(Registro r)
    {
        if (r == null) return null;
        if (!string.IsNullOrEmpty(r.portada))
        {
            string foto = Path.Combine(AlbumFotos.Carpeta, r.portada);
            if (File.Exists(foto)) return foto;
        }
        return string.IsNullOrEmpty(r.imagen) ? null : Path.Combine(CarpetaRegistros, r.imagen);
    }

    /// <summary>HU-53, CA3: usa una foto del jugador como portada del registro de su momento.</summary>
    public static void FijarPortada(string idRegistro, string rutaFoto)
    {
        var r = BuscarRegistro(idRegistro);
        if (r == null) return;
        r.portada = string.IsNullOrEmpty(rutaFoto) ? null : Path.GetFileName(rutaFoto);
        Guardar();
    }

    /// <summary>Fotos del jugador que cuentan para un momento (HU-53).</summary>
    public static List<string> FotosDelEvento(string idRegistro)
    {
        var l = new List<string>();
        foreach (var ruta in AlbumFotos.Fotos()) if (Foto(ruta).evento == idRegistro) l.Add(ruta);
        return l;
    }

    static string Limpio(string s)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        return s.Replace(' ', '_');
    }

    /// <summary>
    /// Copia cualquier textura (aunque no sea legible) a un JPG de hasta "anchoMax" píxeles de ancho.
    /// fondoCielo: lo transparente (p. ej. la mariposa del estudio) queda sobre un cielo aqua en degradado.
    /// </summary>
    public static bool GuardarCopia(Texture fuente, string ruta, int anchoMax, bool fondoCielo = false)
    {
        RenderTexture rt = null; Texture2D t = null; var antes = RenderTexture.active;
        try
        {
            int w = fuente.width, h = fuente.height;
            if (w > anchoMax) { h = Mathf.Max(1, h * anchoMax / w); w = anchoMax; }
            rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(fuente, rt);
            RenderTexture.active = rt;
            t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            if (fondoCielo)
            {
                var px = t.GetPixels32();
                Color32 arriba = new Color32(84, 170, 240, 255), abajo = new Color32(214, 246, 255, 255);
                for (int y = 0; y < h; y++)
                {
                    var cielo = Color32.Lerp(abajo, arriba, (float)y / h);
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x; var p = px[i]; float a = p.a / 255f;
                        px[i] = new Color32((byte)(p.r * a + cielo.r * (1 - a)), (byte)(p.g * a + cielo.g * (1 - a)), (byte)(p.b * a + cielo.b * (1 - a)), 255);
                    }
                }
                t.SetPixels32(px);
            }
            t.Apply();
            File.WriteAllBytes(ruta, t.EncodeToJPG(90));
            return true;
        }
        catch (Exception e) { Debug.LogWarning("[Aeropedia] No se pudo copiar la imagen: " + e.Message); return false; }
        finally
        {
            RenderTexture.active = antes;
            if (rt != null) RenderTexture.ReleaseTemporary(rt);
            if (t != null) UnityEngine.Object.Destroy(t);
        }
    }

    // ------------------------------------------------------------------ fotos (HU-54, HU-56, HU-57, HU-58)
    /// <summary>Evento del momento que se está fotografiando (lo pone HU-52 al acercarse a un evento; null si no hay).</summary>
    public static string EventoEnCuadro { get; set; }

    static void AnotarFoto(string ruta) => AnotarFoto(ruta, null);

    /// <summary>Anota la foto en la zona actual; "evento" es el id del registro del momento que salió en ella (HU-53).</summary>
    public static void AnotarFoto(string ruta, string evento)
    {
        if (string.IsNullOrEmpty(ruta)) return;
        string archivo = Path.GetFileName(ruta);
        var f = D.fotos.Find(x => x.archivo == archivo);
        if (f != null)
        {
            if (evento == null || f.evento == evento) return;
            f.evento = evento;
        }
        else D.fotos.Add(new DatosFoto { archivo = archivo, zona = ZonaActual, fecha = DateTime.Now.Ticks, evento = evento ?? EventoEnCuadro });
        Guardar();
    }

    /// <summary>Datos de una foto (las de antes de la Aeropedia quedan en el Hub con la fecha de su nombre).</summary>
    public static DatosFoto Foto(string ruta)
    {
        string archivo = Path.GetFileName(ruta);
        var f = D.fotos.Find(x => x.archivo == archivo);
        if (f != null) return f;
        return new DatosFoto { archivo = archivo, zona = "Hub", fecha = FechaDelNombre(archivo).Ticks };
    }

    public static DateTime FechaDelNombre(string archivo)
    {
        // GlossyFoto_aaaa-MM-dd_HH-mm-ss-fff.jpg
        string s = Path.GetFileNameWithoutExtension(archivo).Replace(AlbumFotos.Prefijo, "");
        return DateTime.TryParseExact(s, "yyyy-MM-dd_HH-mm-ss-fff", System.Globalization.CultureInfo.InvariantCulture,
                                      System.Globalization.DateTimeStyles.None, out var d) ? d : File.GetCreationTime(Path.Combine(AlbumFotos.Carpeta, archivo));
    }

    /// <summary>Rutas de las fotos de una zona (null = todas), de la más nueva a la más vieja.</summary>
    public static List<string> Fotos(string zona)
    {
        var todas = AlbumFotos.Fotos();
        if (zona == null) return todas;
        return todas.FindAll(r => Foto(r).zona == zona);
    }

    public static void PonerNota(IEnumerable<string> rutas, string nota)
    {
        nota = string.IsNullOrWhiteSpace(nota) ? null : nota.Trim();
        foreach (var ruta in rutas)
        {
            string archivo = Path.GetFileName(ruta);
            var f = D.fotos.Find(x => x.archivo == archivo);
            if (f == null) { f = Foto(ruta); D.fotos.Add(f); }
            f.nota = nota;
        }
        Guardar();
    }

    /// <summary>Borra las fotos del disco y sus datos. Devuelve cuántas se borraron.</summary>
    public static int BorrarFotos(IEnumerable<string> rutas)
    {
        int n = 0;
        foreach (var ruta in rutas)
        {
            try { if (File.Exists(ruta)) File.Delete(ruta); n++; }
            catch (Exception e) { Debug.LogWarning("[Aeropedia] No se pudo borrar " + ruta + ": " + e.Message); continue; }
            string archivo = Path.GetFileName(ruta);
            D.fotos.RemoveAll(x => x.archivo == archivo);
            // HU-56, CA4: si era la portada de un registro, el registro vuelve a su imagen
            foreach (var r in D.registros) if (r.portada == archivo) r.portada = null;
        }
        Guardar();
        return n;
    }

    /// <summary>Carpeta del dispositivo donde se copian las fotos: Imágenes/Glossy Horizons.</summary>
    public static string CarpetaExportar
    {
        get
        {
            string imagenes = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            if (string.IsNullOrEmpty(imagenes)) imagenes = Application.persistentDataPath;
            return Path.Combine(imagenes, "Glossy Horizons");
        }
    }

    /// <summary>Nombre del archivo exportado: GlossyHorizons_<zona>_<fecha>.jpg (HU-57, CA2).</summary>
    public static string NombreExportado(string ruta)
    {
        var d = Foto(ruta);
        return "GlossyHorizons_" + Limpio(BuscarZona(d.zona).nombre) + "_" + new DateTime(d.fecha).ToString("yyyy-MM-dd_HH-mm-ss") + ".jpg";
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void DescargarArchivoAeropedia(string nombre, byte[] datos, int largo);
#endif

    /// <summary>
    /// HU-57: copia las fotos (JPG con su marco, tal como se tomaron) a Imágenes/Glossy Horizons con un nombre con la zona y la
    /// fecha. No reemplaza archivos que ya estén. Cada copia se escribe primero como .tmp: si algo falla no quedan archivos a medias.
    /// En WebGL las descarga. Devuelve cuántas quedaron guardadas (incluye las que ya estaban); el error, en "error".
    /// </summary>
    public static int ExportarFotos(IEnumerable<string> rutas, out string error)
    {
        error = null; int n = 0;
#if UNITY_WEBGL && !UNITY_EDITOR
        foreach (var ruta in rutas)
        {
            try { var b = File.ReadAllBytes(ruta); DescargarArchivoAeropedia(NombreExportado(ruta), b, b.Length); n++; }
            catch (Exception) { error = "No se pudo descargar la foto"; }
        }
        return n;
#else
        string tmp = null;
        try
        {
            string destino = CarpetaExportar;
            Directory.CreateDirectory(destino);
            foreach (var ruta in rutas)
            {
                if (!File.Exists(ruta)) continue;
                string final = Path.Combine(destino, NombreExportado(ruta));
                if (!File.Exists(final))
                {
                    tmp = final + ".tmp";
                    File.Copy(ruta, tmp, true);
                    File.Move(tmp, final);
                    tmp = null;
                }
                n++;
            }
        }
        catch (UnauthorizedAccessException) { error = "Sin permiso para guardar en Imágenes"; }
        catch (IOException e) { error = (e.HResult & 0xFFFF) == 112 || (e.HResult & 0xFFFF) == 39 ? "Disco lleno: libera espacio y vuelve a intentarlo" : "No se pudo guardar: " + e.Message; }
        catch (Exception e) { error = "No se pudo guardar: " + e.Message; }
        finally { if (tmp != null) try { if (File.Exists(tmp)) File.Delete(tmp); } catch { } }
        return n;
#endif
    }

    /// <summary>Abre la carpeta de las fotos guardadas en el explorador (HU-57, CA3).</summary>
    public static void AbrirCarpetaExportar()
    {
        try { Directory.CreateDirectory(CarpetaExportar); Application.OpenURL(new Uri(CarpetaExportar).AbsoluteUri); }
        catch (Exception e) { Debug.LogWarning("[Aeropedia] No se pudo abrir la carpeta: " + e.Message); }
    }

    // ------------------------------------------------------------------ progreso (HU-55)
    public static int TotalRegistros => D.registros.Count;
    public static int TotalFotos => AlbumFotos.Fotos().Count;
}

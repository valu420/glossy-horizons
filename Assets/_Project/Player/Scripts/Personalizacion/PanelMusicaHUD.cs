// Ventana de Música del HUD (estilo Frutiger Aero, como Emotes y Personalización), inspirada en iTunes de los 2000.
// Va en el Canvas del HUD; la arma CrearHUDJugador. La abre el orbe de música (arriba a la izquierda) o la tecla M.
//   - pantalla tipo LCD: canción (se desplaza si es larga), artista, tiempo y barra para saltar en la canción
//   - botones: anterior, reproducir/pausa, siguiente, detener; volumen; aleatorio; repetir (todas / una / no)
//   - lista de canciones: clic en una fila para reproducirla; la que suena queda resaltada
// El audio lo maneja ReproductorMusica (sigue sonando entre escenas).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PanelMusicaHUD : MonoBehaviour
{
    public GameObject panel;                     // la ventana (empieza oculta)
    public Key tecla = Key.M;
    [HideInInspector] public int versionUI;      // versión de la ventana (la pone CrearHUDJugador)

    [Header("Pantalla")]
    public Text titulo;
    public Text artista;
    public RectTransform marcoTitulo;            // recorta el título que se desplaza
    public Text transcurrido;
    public Text restante;
    public Text ruta;                            // barra de direcciones: canción actual
    public BarraAero barraProgreso;

    [Header("Controles")]
    public Button anterior;
    public Button playPausa;
    public Image iconoPlay;                      // cambia entre Play y Pausa
    public Sprite spritePlay, spritePausa;
    public Button siguiente;
    public Button detener;
    public BarraAero barraVolumen;
    public Button aleatorio;
    public Image iconoAleatorio;                 // encendido = opaco; apagado = translúcido
    public Button repetir;
    public Image iconoRepetir;
    public Sprite spriteRepetir, spriteRepetirUna;
    public GameObject encendidoAleatorio, encendidoRepetir;   // activos = el orbe queda brillando

    [Header("Lista")]
    public RectTransform contenedorFilas;
    public Button plantillaFila;                 // hijos: Fondo (Image), Num, Titulo, Artista, Tiempo (Text)
    public Text cuenta;                          // barra de herramientas: "N canciones"
    public Text estado;                          // pie: "N canciones, mm:ss en total"
    public Sprite filaSeleccionada;              // degradado azul de la fila que suena (como iTunes)
    public float altoFila = 30f;
    [Tooltip("Buscador (como el de iTunes): filtra la lista por canción o artista")]
    public InputField buscar;
    public Button limpiarBusqueda;               // la "x" del buscador

    public bool Abierto => panel != null && panel.activeSelf;

    ReproductorMusica rep;
    readonly List<(int cancion, Image fondo, Text num, Text tit, Text art, Text tiempo)> filas = new List<(int, Image, Text, Text, Text, Text)>();
    float desplazamiento;
    string tituloAnterior;

    static readonly Color Azul = new Color(0.05f, 0.2f, 0.4f);
    static readonly Color Gris = new Color(0.18f, 0.29f, 0.40f);   // #2E4A66, legible sobre blanco

    void Start()
    {
        if (panel != null) panel.SetActive(false);
        if (plantillaFila != null) plantillaFila.gameObject.SetActive(false);
        anterior?.onClick.AddListener(() => rep?.Anterior());
        playPausa?.onClick.AddListener(() => rep?.PlayPausa());
        siguiente?.onClick.AddListener(() => rep?.Siguiente());
        detener?.onClick.AddListener(() => rep?.Detener());
        aleatorio?.onClick.AddListener(() => rep?.AlternarAleatorio());
        repetir?.onClick.AddListener(() => rep?.AlternarRepetir());
        if (barraProgreso != null) barraProgreso.alSoltar = v => rep?.IrA(v);
        if (barraVolumen != null) barraVolumen.alCambiar = v => { if (rep != null) rep.Volumen = v; };
        if (buscar != null) buscar.onValueChanged.AddListener(_ => { ConstruirFilas(); Refrescar(); ActualizarLimpiar(); });
        limpiarBusqueda?.onClick.AddListener(() => { if (buscar != null) buscar.text = ""; });
        ActualizarLimpiar();
        Conectar();
    }

    void OnDestroy() { if (rep != null) rep.Cambio -= Refrescar; }

    void Conectar()
    {
        if (rep != null || ReproductorMusica.Instancia == null) return;
        rep = ReproductorMusica.Instancia;
        rep.Cambio += Refrescar;
        if (barraVolumen != null) barraVolumen.Fijar(rep.Volumen);
        ConstruirFilas();
        Refrescar();
    }

    void Update()
    {
        Conectar();
        var teclado = Keyboard.current;
        if (teclado != null)
        {
            if (teclado[tecla].wasPressedThisFrame) Alternar();
            else if (Abierto && teclado.escapeKey.wasPressedThisFrame) Cerrar();
        }
        if (!Abierto || rep == null) return;

        // tiempo y barra
        float largo = rep.Duracion, t = rep.Tiempo;
        if (barraProgreso != null)
        {
            if (barraProgreso.arrastrando) t = barraProgreso.valor * largo;
            else barraProgreso.Fijar(largo > 0f ? t / largo : 0f);
        }
        if (transcurrido != null) transcurrido.text = ReproductorMusica.FormatoTiempo(t);
        if (restante != null) restante.text = "-" + ReproductorMusica.FormatoTiempo(Mathf.Max(0f, largo - t));

        // título que se desplaza si no cabe (como la pantalla de iTunes)
        if (titulo != null && marcoTitulo != null)
        {
            if (titulo.text != tituloAnterior) { tituloAnterior = titulo.text; desplazamiento = 0f; }
            float ancho = titulo.preferredWidth, visible = marcoTitulo.rect.width;
            if (ancho > visible)
            {
                desplazamiento += Time.unscaledDeltaTime;
                const float vel = 40f, pausa = 1.5f;
                float ciclo = (ancho + visible) / vel + pausa;
                float tt = Mathf.Repeat(desplazamiento, ciclo) - pausa;
                float x = tt <= 0f ? 0f : -tt * vel;
                if (x < -ancho) x += ancho + visible;              // vuelve a entrar por la derecha
                titulo.alignment = TextAnchor.MiddleLeft;
                titulo.rectTransform.anchoredPosition = new Vector2(x, 0f);
            }
            else { titulo.alignment = TextAnchor.MiddleCenter; titulo.rectTransform.anchoredPosition = Vector2.zero; }
        }
    }

    // ================================================================== ventana
    public void Alternar() { if (Abierto) Cerrar(); else Abrir(); }

    public void Abrir()
    {
        if (panel == null || ModoCamaraHUD.EnUso || AeropediaHUD.EnUso) return;   // en modo cámara (HU-45) no se abren otras ventanas
        var colores = FindAnyObjectByType<PanelColoresHUD>();
        if (colores != null && colores.Abierto) colores.Cerrar();   // una ventana a la vez
        var emotes = FindAnyObjectByType<PanelEmotesHUD>();
        if (emotes != null && emotes.Abierto) emotes.Cerrar();
        panel.SetActive(true);
        Refrescar();
    }

    public void Cerrar() { if (panel != null) panel.SetActive(false); }

    // ================================================================== contenido
    void ConstruirFilas()
    {
        if (contenedorFilas == null || plantillaFila == null || rep == null) return;
        foreach (Transform t in contenedorFilas)
            if (t != plantillaFila.transform) Destroy(t.gameObject);
        filas.Clear();
        string filtro = buscar != null ? buscar.text.Trim().ToLowerInvariant() : "";
        int fila = 0;
        for (int i = 0; i < rep.Canciones; i++)
        {
            int idx = i;
            var c = rep.Cancion(i);
            if (filtro.Length > 0 && !(c.titulo ?? "").ToLowerInvariant().Contains(filtro) && !(c.artista ?? "").ToLowerInvariant().Contains(filtro))
                continue;
            var b = Instantiate(plantillaFila, contenedorFilas);
            b.gameObject.SetActive(true);
            b.name = $"Fila_{i + 1}";
            var rt = (RectTransform)b.transform;
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -fila * altoFila); rt.sizeDelta = new Vector2(0f, altoFila);
            fila++;
            var fondo = b.transform.Find("Fondo")?.GetComponent<Image>();
            var num = b.transform.Find("Num")?.GetComponent<Text>();
            var tit = b.transform.Find("Titulo")?.GetComponent<Text>();
            var art = b.transform.Find("Artista")?.GetComponent<Text>();
            var tie = b.transform.Find("Tiempo")?.GetComponent<Text>();
            if (tit != null) tit.text = c.titulo;
            if (art != null) art.text = c.artista;
            if (tie != null) tie.text = c.clip != null ? ReproductorMusica.FormatoTiempo(c.clip.length) : "--:--";
            b.onClick.AddListener(() => rep.Reproducir(idx));
            filas.Add((idx, fondo, num, tit, art, tie));
        }
        contenedorFilas.sizeDelta = new Vector2(contenedorFilas.sizeDelta.x, Mathf.Max(1, fila) * altoFila);
        if (cuenta != null) cuenta.text = rep.Canciones == 1 ? "1 canción" : $"{rep.Canciones} canciones";
        float total = 0f;
        for (int i = 0; i < rep.Canciones; i++) { var c = rep.Cancion(i); if (c.clip != null) total += c.clip.length; }
        int min = Mathf.FloorToInt(total / 60f);
        if (estado != null)
            estado.text = rep.Canciones == 0 ? "Agrega canciones en Shared/Audio/Musica"
                        : (rep.Canciones == 1 ? "1 canción" : $"{rep.Canciones} canciones") +
                          (min >= 60 ? $", {min / 60}:{min % 60:00}:{Mathf.FloorToInt(total) % 60:00} en total" : $", {ReproductorMusica.FormatoTiempo(total)} en total");
    }

    void Refrescar()
    {
        if (rep == null) return;
        var c = rep.Actual;
        if (rep.Canciones == 0)
        {
            Poner(titulo, "Glossy Horizons Radio");
            Poner(artista, "Agrega canciones en Shared/Audio/Musica");
        }
        else
        {
            Poner(titulo, c != null ? c.titulo : "Glossy Horizons Radio");
            Poner(artista, rep.Detenido ? "Detenido" : rep.Pausado ? $"{c?.artista}  ·  En pausa" : c?.artista);
        }
        Poner(ruta, c != null && !rep.Detenido ? c.titulo : "Biblioteca");
        if (iconoPlay != null) iconoPlay.sprite = rep.Sonando ? spritePausa : spritePlay;
        if (iconoAleatorio != null) iconoAleatorio.color = new Color(1f, 1f, 1f, rep.Aleatorio ? 1f : 0.35f);
        if (encendidoAleatorio != null) encendidoAleatorio.SetActive(rep.Aleatorio);
        if (encendidoRepetir != null) encendidoRepetir.SetActive(rep.Repetir != ReproductorMusica.ModoRepetir.No);
        if (iconoRepetir != null)
        {
            iconoRepetir.sprite = rep.Repetir == ReproductorMusica.ModoRepetir.Una ? spriteRepetirUna : spriteRepetir;
            iconoRepetir.color = new Color(1f, 1f, 1f, rep.Repetir == ReproductorMusica.ModoRepetir.No ? 0.35f : 1f);
        }

        var clara = new Color(1f, 1f, 1f, 0.95f);
        var aqua = new Color(0.90f, 0.95f, 1f, 1f);          // #E6F2FF: franjas como iTunes, en celeste
        var sel = new Color(0.25f, 0.58f, 0.95f, 1f);
        for (int i = 0; i < filas.Count; i++)
        {
            var f = filas[i];
            bool actual = f.cancion == rep.Indice && !rep.Detenido;
            if (f.fondo != null)
            {
                f.fondo.sprite = actual ? filaSeleccionada : null;
                f.fondo.type = actual && filaSeleccionada != null ? Image.Type.Sliced : Image.Type.Simple;
                f.fondo.color = actual ? (filaSeleccionada != null ? Color.white : sel) : (i % 2 == 0 ? clara : aqua);
            }
            if (f.num != null) { f.num.text = actual ? (rep.Pausado ? "II" : "►") : (f.cancion + 1).ToString(); f.num.color = actual ? Color.white : Gris; }
            if (f.tit != null) { f.tit.color = actual ? Color.white : Azul; f.tit.fontStyle = actual ? FontStyle.Bold : FontStyle.Normal; }
            if (f.art != null) { f.art.color = actual ? Color.white : Gris; f.art.fontStyle = actual ? FontStyle.Bold : FontStyle.Normal; }
            if (f.tiempo != null) f.tiempo.color = actual ? Color.white : Gris;
        }
    }

    static void Poner(Text t, string s) { if (t != null) t.text = s ?? ""; }

    void ActualizarLimpiar()
    {
        if (limpiarBusqueda != null) limpiarBusqueda.gameObject.SetActive(buscar != null && buscar.text.Length > 0);
    }
}

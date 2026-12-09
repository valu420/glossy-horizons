// Parte de CrearHUDJugador: el reproductor de música del HUD.
//   - Orbe de música arriba a la izquierda (la misma burbuja de los orbes del HUD + la nota musical azul).
//   - Ventana "Música" con la forma de iTunes de los 2000 y los colores de Frutiger Aero:
//       marco plateado-aqua brillante con rayas finas (como Aqua) y título centrado en una barra de vidrio;
//       arriba: botones redondos plateados (anterior, reproducir/pausa, siguiente, detener) con el volumen debajo,
//               pantalla LCD de vidrio menta (canción, artista, tiempo y barra para saltar) y el buscador;
//       al medio: columna "Fuente" (Biblioteca) y tabla de canciones con franjas (#, Canción, Tiempo, Artista);
//       abajo:  botones redondos de aleatorio y repetir, y "N canciones, mm:ss en total".
// Íconos y piezas: Player/UI/Sprites/Musica (generados con ArteFuente/UI/iconos_musica_blender.py).
// La lógica está en PanelMusicaHUD (ventana) y ReproductorMusica (audio).
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

public static partial class CrearHUDJugador
{
    /// <summary>Súbelo cada vez que cambie la ventana de Música: el HUD se rearma solo al abrir Unity.</summary>
    public const int VersionUIMusica = 7;

    static void CrearVentanaMusica(Transform hud, Font fuente, Material aurora, Sprite spVentana, Sprite spReflejo, Sprite spCerrarVista,
                                   Sprite spCampo, Sprite spCliente, Sprite spHerramientas, Sprite spDetalles, Sprite spBoton,
                                   Sprite spBotonAzul, Sprite spBurbuja, Sprite spBrillo, Sprite spColor)
    {
        Sprite M(string n, float borde = 0f) => CargarSprite("Musica/T_Musica_" + n + ".png", Vector4.one * borde, borde == 0f);
        var spNota = CargarSprite("T_BotonMusicaNota.png", Vector4.zero, true);
        var icoAnterior = M("Anterior"); var icoPlay = M("Play"); var icoPausa = M("Pausa"); var icoSiguiente = M("Siguiente");
        var icoDetener = M("Detener"); var icoAleatorio = M("Aleatorio"); var icoRepetir = M("Repetir"); var icoRepetirUna = M("RepetirUna");
        var icoVolBajo = M("VolumenBajo"); var icoVolAlto = M("VolumenAlto"); var icoBiblioteca = M("Biblioteca");
        var spMarco = M("Ventana", 28f); var spRayas = CargarSprite("Musica/T_Musica_Rayas.png", Vector4.zero, false);
        var spBrilloTitulo = CargarSprite("Musica/T_Musica_BrilloTitulo.png", new Vector4(2f, 0f, 2f, 0f), false);
        var spLCD = M("LCD", 24f); var spCabecera = M("Cabecera", 8f); var spFilaSel = M("FilaSel", 6f);
        var spPanelBlanco = M("Panel", 12f); var spCarril = M("Carril", 9f); var spRelleno = M("Relleno", 9f);

        var control = hud.gameObject.AddComponent<PanelMusicaHUD>();
        control.versionUI = VersionUIMusica;
        control.spritePlay = icoPlay; control.spritePausa = icoPausa;
        control.spriteRepetir = icoRepetir; control.spriteRepetirUna = icoRepetirUna;
        control.filaSeleccionada = spFilaSel;
        var azulOscuro = new Color(0.05f, 0.18f, 0.36f);
        var grisTexto = new Color(0.18f, 0.29f, 0.40f);       // #2E4A66: legible sobre blanco (contraste ~8:1)
        var textoCabecera = new Color(0.16f, 0.26f, 0.38f);
        var plata = new Color(0.95f, 0.98f, 1f);             // tinte de los botones redondos

        // ---------- Orbe de música (arriba a la izquierda) ----------
        var orbe = Orbe("BotonMusica", hud, spBurbuja, spNota, spBrillo, Vector2.zero);
        var rtO = (RectTransform)orbe.transform;
        rtO.anchorMin = rtO.anchorMax = new Vector2(0f, 1f);
        rtO.anchoredPosition = new Vector2(95f, -95f);
        var nota = orbe.transform.Find("Personaje") as RectTransform;
        if (nota != null) nota.sizeDelta = Vector2.one * TamArte * 0.4f;   // la nota dentro de la burbuja, con aire alrededor
        UnityEventTools.AddPersistentListener(orbe.onClick, control.Alternar);

        // ---------- Ventana: el mismo marco de vidrio azul que Emotes y Personalización ----------
        const float W = 1000f, H = 760f;
        var ventana = Img("VentanaMusica", hud, spVentana, new Color(1f, 1f, 1f, aurora != null ? 0f : 1f));
        Rebanado(ventana);
        Colocar(ventana.rectTransform, new Vector2(0f, 0.5f), new Vector2(60f + W / 2f, 0f), new Vector2(W, H));
        control.panel = ventana.gameObject;
        orbe.GetComponent<BotonOrbeVista>().ventana = ventana.gameObject;
        MarcoAero(ventana.transform, aurora, spVentana, spReflejo);
        var titulo = Txt("Titulo", ventana.transform, "Música", fuente, 26, Color.white, TextAnchor.MiddleLeft);
        Colocar(titulo.rectTransform, new Vector2(0f, 1f), new Vector2(20f + 230f, -26f), new Vector2(460f, 40f));
        Resplandor(titulo, new Color(0f, 0.12f, 0.2f, 0.55f));
        var cerrar = Img("BotonCerrar", ventana.transform, spCerrarVista, Color.white);
        Rebanado(cerrar);
        var rtC = cerrar.rectTransform;
        rtC.anchorMin = rtC.anchorMax = new Vector2(1f, 1f); rtC.pivot = new Vector2(1f, 1f);
        rtC.anchoredPosition = new Vector2(-12f, -2f); rtC.sizeDelta = new Vector2(52f, 24f);
        var botonCerrar = cerrar.gameObject.AddComponent<Button>();
        Tinte(botonCerrar, new Color(1f, 0.92f, 0.9f), new Color(0.8f, 0.75f, 0.75f));
        UnityEventTools.AddPersistentListener(botonCerrar.onClick, control.Cerrar);

        // barra de direcciones: "Usuario > Música > <canción que suena>"
        var campo = Img("BarraDirecciones", ventana.transform, spCampo, Color.white);
        Rebanado(campo); campo.raycastTarget = false;
        Franja(campo.rectTransform, 14f, -52f, 32f);
        var ruta = new GameObject("Ruta", typeof(RectTransform));
        ruta.transform.SetParent(campo.transform, false);
        Estirar((RectTransform)ruta.transform, 0f);
        ((RectTransform)ruta.transform).offsetMin = new Vector2(12f, 0f);
        var hl = ruta.AddComponent<HorizontalLayoutGroup>();
        hl.childAlignment = TextAnchor.MiddleLeft; hl.spacing = 8f;
        hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = true;
        foreach (var parte in new[] { "Usuario", "›", "Música", "›" })
            Txt(parte.Length == 1 ? "Flecha" : parte, ruta.transform, parte, fuente, 19, new Color(0.15f, 0.18f, 0.22f), TextAnchor.MiddleLeft);
        control.ruta = Txt("Cancion", ruta.transform, "Biblioteca", fuente, 19, new Color(0.05f, 0.25f, 0.55f), TextAnchor.MiddleLeft);

        // área de trabajo blanca y barra de herramientas oscura (igual que Emotes)
        var cliente = Img("AreaMusica", ventana.transform, spCliente, Color.white);
        Rebanado(cliente); cliente.raycastTarget = false;
        var rtCl = cliente.rectTransform;
        rtCl.anchorMin = Vector2.zero; rtCl.anchorMax = Vector2.one;
        rtCl.offsetMin = new Vector2(10f, 10f); rtCl.offsetMax = new Vector2(-10f, -94f);
        var herr = Img("BarraHerramientas", cliente.transform, spHerramientas, Color.white);
        Rebanado(herr); herr.raycastTarget = false;
        Franja(herr.rectTransform, 0f, 0f, 42f);
        var etiqueta = Txt("Etiqueta", herr.transform, "Reproductor", fuente, 21, Color.white, TextAnchor.MiddleLeft);
        Estirar(etiqueta.rectTransform, 0f); etiqueta.rectTransform.offsetMin = new Vector2(18f, 0f);
        Sombra(etiqueta);
        var teclas = Txt("Teclas", herr.transform, "M · abrir    Esc · cerrar", fuente, 17, new Color(0.85f, 0.93f, 1f), TextAnchor.MiddleRight);
        Estirar(teclas.rectTransform, 0f); teclas.rectTransform.offsetMax = new Vector2(-18f, 0f);

        // ---------- Consola tipo iTunes: placa plateada-aqua con rayas finas ----------
        const float AltoConsola = 150f;
        var consola = Img("Consola", cliente.transform, spMarco, Color.white);
        Corte(consola); consola.raycastTarget = false;
        Franja(consola.rectTransform, 10f, -50f, AltoConsola);
        consola.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        var rayas = Img("Rayas", consola.transform, spRayas, new Color(1f, 1f, 1f, 0.3f));
        rayas.type = Image.Type.Tiled; rayas.pixelsPerUnitMultiplier = 1f; rayas.raycastTarget = false;
        Estirar(rayas.rectTransform, 0f);
        var arriba = new Vector2(0f, 1f);
        control.anterior = OrbeIcono("Anterior", consola.transform, spColor, spBrillo, icoAnterior, arriba, new Vector2(58f, -60f), 74f, 0.44f, plata);
        control.playPausa = OrbeIcono("PlayPausa", consola.transform, spColor, spBrillo, icoPlay, arriba, new Vector2(144f, -60f), 92f, 0.46f, plata);
        control.iconoPlay = control.playPausa.transform.Find("Icono").GetComponent<Image>();
        control.siguiente = OrbeIcono("Siguiente", consola.transform, spColor, spBrillo, icoSiguiente, arriba, new Vector2(230f, -60f), 74f, 0.44f, plata);
        control.detener = OrbeIcono("Detener", consola.transform, spColor, spBrillo, icoDetener, arriba, new Vector2(300f, -60f), 56f, 0.42f, plata);
        var vb = Img("VolumenBajo", consola.transform, icoVolBajo, Color.white); vb.raycastTarget = false;
        Colocar(vb.rectTransform, arriba, new Vector2(40f, -122f), new Vector2(26f, 26f));
        control.barraVolumen = Barra("Volumen", consola.transform, spCarril, spRelleno, spColor, arriba, new Vector2(170f, -122f), new Vector2(220f, 14f));
        var va = Img("VolumenAlto", consola.transform, icoVolAlto, Color.white); va.raycastTarget = false;
        Colocar(va.rectTransform, arriba, new Vector2(300f, -122f), new Vector2(30f, 30f));

        // pantalla LCD de vidrio menta (centro): lo que suena, siempre bien visible
        var lcd = Img("Pantalla", consola.transform, spLCD, Color.white);
        Corte(lcd); lcd.raycastTarget = false;
        // fondo: la misma aurora animada de las ventanas, recortada con las esquinas redondas de la pantalla
        lcd.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        if (aurora != null)
        {
            var auroraLcd = Img("AuroraLCD", lcd.transform, null, Color.white);
            auroraLcd.material = aurora; auroraLcd.raycastTarget = false;
            Estirar(auroraLcd.rectTransform, 2f);
            auroraLcd.gameObject.AddComponent<FondoVivo>();
            var vidrioLcd = Img("VidrioLCD", lcd.transform, spLCD, new Color(1f, 1f, 1f, 0.22f));   // brillo de vidrio encima
            Corte(vidrioLcd); vidrioLcd.raycastTarget = false;
            Estirar(vidrioLcd.rectTransform, 0f);
        }
        Colocar(lcd.rectTransform, arriba, new Vector2(560f, -74f), new Vector2(400f, 124f));
        var marco = new GameObject("MarcoTitulo", typeof(RectTransform)).GetComponent<RectTransform>();
        marco.SetParent(lcd.transform, false);
        Colocar(marco, new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(360f, 36f));
        marco.gameObject.AddComponent<RectMask2D>();
        control.marcoTitulo = marco;
        control.titulo = Txt("Titulo", marco, "Glossy Horizons Radio", fuente, 27, azulOscuro, TextAnchor.MiddleCenter);
        Estirar(control.titulo.rectTransform, 0f);
        control.titulo.horizontalOverflow = HorizontalWrapMode.Overflow;
        control.artista = Txt("Artista", lcd.transform, "", fuente, 20, grisTexto, TextAnchor.MiddleCenter);
        Colocar(control.artista.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(360f, 26f));
        control.artista.fontStyle = FontStyle.Normal;
        control.transcurrido = Txt("Transcurrido", lcd.transform, "0:00", fuente, 19, azulOscuro, TextAnchor.MiddleLeft);
        Colocar(control.transcurrido.rectTransform, new Vector2(0f, 0f), new Vector2(48f, 24f), new Vector2(60f, 24f));
        control.barraProgreso = Barra("Progreso", lcd.transform, spCarril, spRelleno, spColor, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(240f, 14f));
        control.restante = Txt("Restante", lcd.transform, "-0:00", fuente, 19, azulOscuro, TextAnchor.MiddleRight);
        Colocar(control.restante.rectTransform, new Vector2(1f, 0f), new Vector2(-46f, 24f), new Vector2(66f, 24f));
        // borde blanco en el texto: se lee sobre la aurora animada de la pantalla
        foreach (var t in new[] { control.titulo, control.artista, control.transcurrido, control.restante })
        {
            foreach (var d in new[] { new Vector2(1.6f, 1.6f), new Vector2(-1.6f, -1.6f) })
            {
                var borde = t.gameObject.AddComponent<Outline>();
                borde.effectColor = new Color(1f, 1f, 1f, 0.95f); borde.effectDistance = d;
            }
        }

        // buscador (derecha) con su "x" para borrar
        const float XBuscar = 862f;
        var campoBuscar = Img("Buscar", consola.transform, spCampo, Color.white);
        Rebanado(campoBuscar);
        Colocar(campoBuscar.rectTransform, arriba, new Vector2(XBuscar, -62f), new Vector2(180f, 42f));
        var textoBuscar = Txt("Texto", campoBuscar.transform, "", fuente, 20, azulOscuro, TextAnchor.MiddleLeft);
        Estirar(textoBuscar.rectTransform, 0f); textoBuscar.rectTransform.offsetMin = new Vector2(14f, 0f); textoBuscar.rectTransform.offsetMax = new Vector2(-44f, 0f);
        textoBuscar.supportRichText = false; textoBuscar.fontStyle = FontStyle.Normal;
        var guia = Txt("Placeholder", campoBuscar.transform, "Buscar...", fuente, 19, new Color(0.42f, 0.5f, 0.6f), TextAnchor.MiddleLeft);
        Estirar(guia.rectTransform, 0f); guia.rectTransform.offsetMin = new Vector2(14f, 0f);
        guia.fontStyle = FontStyle.Italic;
        var input = campoBuscar.gameObject.AddComponent<InputField>();
        input.textComponent = textoBuscar; input.placeholder = guia; input.targetGraphic = campoBuscar;
        input.lineType = InputField.LineType.SingleLine;
        control.buscar = input;
        var bordeBuscar = campoBuscar.gameObject.AddComponent<Outline>();          // borde azul: se ve como campo para escribir
        bordeBuscar.effectColor = new Color(0.3f, 0.55f, 0.85f, 0.9f); bordeBuscar.effectDistance = new Vector2(1.5f, 1.5f);
        var x = Img("Limpiar", campoBuscar.transform, spColor, new Color(0.35f, 0.62f, 1f));      // orbe azul: la "x" blanca resalta
        Colocar(x.rectTransform, new Vector2(1f, 0.5f), new Vector2(-22f, 0f), new Vector2(32f, 32f));
        var xt = Txt("X", x.transform, "×", fuente, 28, Color.white, TextAnchor.MiddleCenter); Estirar(xt.rectTransform, 0f);
        var sx = xt.gameObject.AddComponent<Shadow>(); sx.effectColor = new Color(0f, 0.15f, 0.4f, 0.8f); sx.effectDistance = new Vector2(0f, -1f);
        var bx = x.gameObject.AddComponent<Button>(); Tinte(bx, new Color(0.85f, 0.93f, 1f), new Color(0.7f, 0.8f, 0.9f));
        control.limpiarBusqueda = bx;
        var etiquetaBuscar = Txt("EtiquetaBuscar", consola.transform, "Buscar", fuente, 17, grisTexto, TextAnchor.MiddleCenter);
        Colocar(etiquetaBuscar.rectTransform, arriba, new Vector2(XBuscar, -106f), new Vector2(180f, 22f));
        etiquetaBuscar.fontStyle = FontStyle.Normal;

        // ---------- Columna "Fuente" y tabla de canciones ----------
        const float AltoPie = 64f;
        float arribaLista = -50f - AltoConsola - 10f;
        var fuentePanel = Img("Fuente", cliente.transform, spPanelBlanco, Color.white);
        Corte(fuentePanel); fuentePanel.raycastTarget = false;
        var rtFu = fuentePanel.rectTransform;
        rtFu.anchorMin = new Vector2(0f, 0f); rtFu.anchorMax = new Vector2(0f, 1f); rtFu.pivot = new Vector2(0f, 1f);
        rtFu.offsetMin = new Vector2(10f, AltoPie + 8f); rtFu.offsetMax = new Vector2(10f + 210f, arribaLista);
        var cabFuente = Img("Cabecera", fuentePanel.transform, spCabecera, Color.white);
        Corte(cabFuente); cabFuente.raycastTarget = false;
        Franja(cabFuente.rectTransform, 0f, 0f, 36f);
        var tFuente = Txt("Texto", cabFuente.transform, "Fuente", fuente, 19, textoCabecera, TextAnchor.MiddleCenter);
        Estirar(tFuente.rectTransform, 0f);
        var bib = Img("Biblioteca", fuentePanel.transform, spFilaSel, Color.white);
        Corte(bib); bib.raycastTarget = false;
        Franja(bib.rectTransform, 3f, -38f, 40f);
        var icoBib = Img("Icono", bib.transform, icoBiblioteca, Color.white); icoBib.raycastTarget = false;
        Colocar(icoBib.rectTransform, new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(26f, 26f));
        var tBib = Txt("Texto", bib.transform, "Biblioteca", fuente, 20, Color.white, TextAnchor.MiddleLeft);
        ColocarIzq(tBib.rectTransform, 44f, 150f); Sombra(tBib);

        var tabla = Img("Tabla", cliente.transform, spPanelBlanco, Color.white);
        Corte(tabla); tabla.raycastTarget = false;
        var rtT = tabla.rectTransform;
        rtT.anchorMin = Vector2.zero; rtT.anchorMax = Vector2.one;
        rtT.offsetMin = new Vector2(10f + 210f + 10f, AltoPie + 8f); rtT.offsetMax = new Vector2(-10f, arribaLista);
        var cab = Img("Cabecera", tabla.transform, spCabecera, Color.white);
        Corte(cab); cab.raycastTarget = false;
        Franja(cab.rectTransform, 0f, 0f, 36f);
        float[] xCol = { 0f, 56f, 440f, 530f };
        float[] wCol = { 52f, 380f, 84f, 170f };
        string[] nCol = { "#", "Canción", "Tiempo", "Artista" };
        TextAnchor[] aCol = { TextAnchor.MiddleCenter, TextAnchor.MiddleLeft, TextAnchor.MiddleRight, TextAnchor.MiddleLeft };
        for (int i = 0; i < nCol.Length; i++)
        {
            var t = Txt("Col_" + nCol[i], cab.transform, nCol[i], fuente, 19, textoCabecera, aCol[i]);
            ColocarIzq(t.rectTransform, xCol[i] + (aCol[i] == TextAnchor.MiddleLeft ? 8f : 0f), wCol[i]);
            if (i > 0)
            {
                var sep = Img("Separador", cab.transform, null, new Color(0.55f, 0.65f, 0.75f, 0.7f)); sep.raycastTarget = false;
                var rs = sep.rectTransform; rs.anchorMin = new Vector2(0f, 0.2f); rs.anchorMax = new Vector2(0f, 0.8f);
                rs.pivot = new Vector2(0.5f, 0.5f); rs.anchoredPosition = new Vector2(xCol[i] - 3f, 0f); rs.sizeDelta = new Vector2(1f, 0f);
            }
        }
        // barra de desplazamiento vertical (derecha de la tabla)
        var barra = Img("BarraDesplazamiento", tabla.transform, spCarril, Color.white);
        Corte(barra);
        var rtB = barra.rectTransform;
        rtB.anchorMin = new Vector2(1f, 0f); rtB.anchorMax = new Vector2(1f, 1f); rtB.pivot = new Vector2(1f, 0.5f);
        rtB.offsetMin = new Vector2(-22f, 6f); rtB.offsetMax = new Vector2(-4f, -40f);
        var zona = new GameObject("Zona", typeof(RectTransform)).GetComponent<RectTransform>();
        zona.SetParent(barra.transform, false); Estirar(zona, 2f);
        var asa = Img("Asa", zona, spRelleno, Color.white);
        Corte(asa);
        asa.rectTransform.offsetMin = asa.rectTransform.offsetMax = Vector2.zero;
        var sb = barra.gameObject.AddComponent<Scrollbar>();
        sb.direction = Scrollbar.Direction.BottomToTop; sb.handleRect = asa.rectTransform; sb.targetGraphic = asa;
        var cbs = sb.colors;
        cbs.normalColor = Color.white; cbs.highlightedColor = new Color(0.85f, 0.95f, 1f); cbs.pressedColor = new Color(0.7f, 0.85f, 0.95f);
        cbs.selectedColor = Color.white; cbs.colorMultiplier = 1.2f; cbs.fadeDuration = 0.08f;
        sb.colors = cbs;

        var vista = Img("Vista", tabla.transform, null, new Color(1f, 1f, 1f, 0.001f));   // recibe la rueda del mouse
        var rtV = vista.rectTransform;
        rtV.anchorMin = Vector2.zero; rtV.anchorMax = Vector2.one;
        rtV.offsetMin = new Vector2(2f, 4f); rtV.offsetMax = new Vector2(-26f, -38f);
        vista.gameObject.AddComponent<RectMask2D>();
        var contenido = new GameObject("Contenido", typeof(RectTransform)).GetComponent<RectTransform>();
        contenido.SetParent(vista.transform, false);
        contenido.anchorMin = new Vector2(0f, 1f); contenido.anchorMax = new Vector2(1f, 1f); contenido.pivot = new Vector2(0.5f, 1f);
        contenido.anchoredPosition = Vector2.zero; contenido.sizeDelta = new Vector2(0f, 42f);
        var scroll = vista.gameObject.AddComponent<ScrollRect>();
        scroll.content = contenido; scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 40f;
        scroll.verticalScrollbar = sb; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        control.contenedorFilas = contenido;
        control.altoFila = 42f;

        // plantilla de fila (la copia PanelMusicaHUD por cada canción)
        var fila = Img("PlantillaFila", contenido, null, new Color(1f, 1f, 1f, 0f));
        var fondoFila = Img("Fondo", fila.transform, null, Color.white);
        Estirar(fondoFila.rectTransform, 0f); fondoFila.raycastTarget = false;
        var resalte = Img("Resalte", fila.transform, null, Color.white);
        Estirar(resalte.rectTransform, 0f); resalte.raycastTarget = false;
        var num = Txt("Num", fila.transform, "1", fuente, 18, grisTexto, aCol[0]); ColocarIzq(num.rectTransform, xCol[0], wCol[0]);
        var tit = Txt("Titulo", fila.transform, "Canción", fuente, 20, azulOscuro, aCol[1]); ColocarIzq(tit.rectTransform, xCol[1] + 8f, wCol[1] - 8f);
        var tie = Txt("Tiempo", fila.transform, "0:00", fuente, 18, grisTexto, aCol[2]); ColocarIzq(tie.rectTransform, xCol[2], wCol[2]);
        var art = Txt("Artista", fila.transform, "Artista", fuente, 18, grisTexto, aCol[3]); ColocarIzq(art.rectTransform, xCol[3] + 8f, wCol[3]);
        foreach (var t in new[] { tit, art }) { t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; }
        foreach (var t in new[] { num, tie, art }) t.fontStyle = FontStyle.Normal;
        var botonFila = fila.gameObject.AddComponent<Button>();
        botonFila.targetGraphic = resalte;
        var cb = botonFila.colors;
        cb.normalColor = new Color(1f, 1f, 1f, 0f); cb.highlightedColor = new Color(0.55f, 0.82f, 1f, 0.55f);
        cb.pressedColor = new Color(0.4f, 0.7f, 1f, 0.5f); cb.selectedColor = new Color(1f, 1f, 1f, 0f); cb.fadeDuration = 0.08f;
        botonFila.colors = cb;
        control.plantillaFila = botonFila;

        // ---------- Pie (como Emotes): aleatorio, repetir y estado ----------
        var pie = Img("PanelDetalles", cliente.transform, spDetalles, Color.white);
        Rebanado(pie); pie.raycastTarget = false;
        var rtP = pie.rectTransform;
        rtP.anchorMin = new Vector2(0f, 0f); rtP.anchorMax = new Vector2(1f, 0f); rtP.pivot = new Vector2(0.5f, 0f);
        rtP.anchoredPosition = Vector2.zero; rtP.sizeDelta = new Vector2(0f, AltoPie);
        var izq = new Vector2(0f, 0.5f);
        control.aleatorio = OrbeIcono("Aleatorio", pie.transform, spColor, spBrillo, icoAleatorio, izq, new Vector2(40f, 0f), 50f, 0.52f, plata);
        control.iconoAleatorio = control.aleatorio.transform.Find("Icono").GetComponent<Image>();
        control.repetir = OrbeIcono("Repetir", pie.transform, spColor, spBrillo, icoRepetir, izq, new Vector2(100f, 0f), 50f, 0.52f, plata);
        control.iconoRepetir = control.repetir.transform.Find("Icono").GetComponent<Image>();
        // encendidos: mientras el modo está activo el orbe queda con su brillo azul (no solo más opaco)
        control.encendidoAleatorio = Encendido(control.aleatorio);
        control.encendidoRepetir = Encendido(control.repetir);
        control.estado = Txt("Estado", pie.transform, "0 canciones", fuente, 19, grisTexto, TextAnchor.MiddleCenter);
        Estirar(control.estado.rectTransform, 0f);
        control.estado.rectTransform.offsetMin = new Vector2(150f, 0f); control.estado.rectTransform.offsetMax = new Vector2(-150f, 0f);
        control.cuenta = null;

        ventana.gameObject.SetActive(false);    // empieza cerrada
    }

    // Botón redondo: el orbe plateado del HUD con un ícono encima (anima como los orbes del HUD)
    static Button OrbeIcono(string nombre, Transform padre, Sprite spBase, Sprite spBrillo, Sprite icono, Vector2 ancla, Vector2 pos,
                            float tam, float escalaIcono, Color tinte)
    {
        var raiz = Img(nombre, padre, null, new Color(1f, 1f, 1f, 0f));
        Colocar(raiz.rectTransform, ancla, pos, new Vector2(tam, tam));
        var b = raiz.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        var brillo = Img("Brillo", raiz.transform, spBrillo, new Color(1f, 1f, 1f, 0f));
        Colocar(brillo.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * tam * 1.35f); brillo.raycastTarget = false;
        var bola = Img("Base", raiz.transform, spBase, tinte);
        Estirar(bola.rectTransform, 0f); bola.raycastTarget = false;
        var ico = Img("Icono", raiz.transform, icono, Color.white);
        Colocar(ico.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * tam * escalaIcono); ico.raycastTarget = false;
        var vista = raiz.gameObject.AddComponent<BotonOrbeVista>();
        vista.brillo = brillo;
        vista.personaje = ico.rectTransform;
        vista.escalaPersonaje = 1.12f;
        return b;
    }

    // Objeto vacío que, activo, mantiene encendido el brillo del orbe (BotonOrbeVista.ventana)
    static GameObject Encendido(Button orbe)
    {
        var go = new GameObject("Encendido");
        go.transform.SetParent(orbe.transform, false);
        go.SetActive(false);
        orbe.GetComponent<BotonOrbeVista>().ventana = go;
        return go;
    }

    // Barra estilo Spotify: zona de clic alta (fácil de agarrar) con un carril fino adentro, relleno azul que avanza
    // y perilla blanca que aparece al pasar el mouse (la anima BarraAero). "tam.y" es el alto del carril.
    static BarraAero Barra(string nombre, Transform padre, Sprite spCarril, Sprite spRelleno, Sprite spPerilla,
                           Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        var zona = Img(nombre, padre, null, new Color(1f, 1f, 1f, 0.001f));          // recibe los clics
        Colocar(zona.rectTransform, ancla, pos, new Vector2(tam.x, 26f));
        var carril = Img("Carril", zona.transform, spCarril, Color.white);
        Corte(carril); carril.raycastTarget = false;
        var rtCa = carril.rectTransform;
        rtCa.anchorMin = new Vector2(0f, 0.5f); rtCa.anchorMax = new Vector2(1f, 0.5f); rtCa.pivot = new Vector2(0.5f, 0.5f);
        rtCa.anchoredPosition = Vector2.zero; rtCa.sizeDelta = new Vector2(0f, 6f);
        var relleno = Img("Relleno", carril.transform, spRelleno, Color.white);
        Corte(relleno); relleno.raycastTarget = false;
        var rtR = relleno.rectTransform;
        rtR.anchorMin = Vector2.zero; rtR.anchorMax = new Vector2(0f, 1f); rtR.offsetMin = rtR.offsetMax = Vector2.zero;
        var perilla = Img("Perilla", zona.transform, spPerilla, Color.white);
        perilla.raycastTarget = false;
        perilla.rectTransform.sizeDelta = new Vector2(20f, 20f);
        var sombra = perilla.gameObject.AddComponent<Shadow>();
        sombra.effectColor = new Color(0f, 0.15f, 0.35f, 0.45f); sombra.effectDistance = new Vector2(0f, -1.5f);
        perilla.rectTransform.localScale = Vector3.zero;
        var b = zona.gameObject.AddComponent<BarraAero>();
        b.relleno = rtR; b.perilla = perilla.rectTransform; b.carril = rtCa; b.imagenRelleno = relleno;
        b.altoNormal = Mathf.Max(5f, tam.y * 0.5f); b.altoEncima = Mathf.Max(8f, tam.y * 0.8f);
        b.Fijar(0f);
        return b;
    }

    // Sprites de la carpeta Musica: dibujados a tamaño normal (no al doble como los de Vista)
    static void Corte(Image img)
    {
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1f;
    }

    // a lo alto del padre, desde la izquierda
    static void ColocarIzq(RectTransform rt, float x, float ancho)
    {
        rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(x, 0f); rt.sizeDelta = new Vector2(ancho, 0f);
    }
}

/// <summary>
/// Si el HUD guardado es de una versión anterior de la ventana de Música, lo vuelve a armar solo.
/// Espera a que Unity termine de compilar e importar y a no estar en Play (si no, el rearmado se perdía).
/// </summary>
[InitializeOnLoad]
static class ActualizarHUDMusica
{
    static ActualizarHUDMusica() { EditorApplication.update += Revisar; }

    static void Revisar()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        EditorApplication.update -= Revisar;                       // una sola vez por recarga
        var hud = AssetDatabase.LoadAssetAtPath<GameObject>(CrearHUDJugador.RutaPrefab);
        if (hud == null) return;
        var m = hud.GetComponent<PanelMusicaHUD>();
        if (m != null && m.versionUI >= CrearHUDJugador.VersionUIMusica && m.barraVolumen != null && m.barraProgreso != null) return;
        Debug.Log("[Música] El HUD tiene una ventana de Música anterior: lo vuelvo a crear.");
        try { CrearHUDJugador.Crear(); }
        catch (System.Exception e) { Debug.LogError("[Música] No se pudo rearmar el HUD: " + e); }
    }
}

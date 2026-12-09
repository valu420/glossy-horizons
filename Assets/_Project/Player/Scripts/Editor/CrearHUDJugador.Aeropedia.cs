// Épica E12 · Aeropedia interactiva: arma el orbe "Aeropedia" del HUD, la ventana y el aviso de registro nuevo.
// Parte de CrearHUDJugador (menú Glossy Horizons > Crear HUD del jugador). La lógica está en AeropediaHUD.
// La ventana tiene la misma proporción que la pantalla del aparato (1.23): sale de la pantalla al abrir.
// Usa las mismas piezas que Personalización / Emotes / Música (vidrio Aero, aurora, barra de direcciones, botones
// Vista, paneles blancos de Música) y los visores de fotos de los 2000 como guía:
//
//   VentanaAeropedia (1180 x 960, vidrio Aero)
//   ├ Título "Aeropedia" · cerrar
//   ├ BarraDirecciones  Aeropedia › Glossy Hub › Registros            [Buscar...]
//   └ Area
//     ├ BarraHerramientas  ☑ Seleccionar  ▦ Seleccionar todo  ▶ Presentación        🖼 ━━●━━ 🖼   (tamaño, WPG)
//     ├ Zonas        (iPhoto) cada zona con Registros y Mis fotos; las no descubiertas salen "???" con candado
//     ├ Centro       (Picasa) miniaturas agrupadas por fecha, con barra de desplazamiento
//     ├ Informacion  (WPG) vista previa, título, zona y fecha, descripción y nota
//     └ Pie          estado  /  bandeja de Picasa: montoncito de fotos elegidas + Agregar nota · Guardar en el dispositivo · Borrar
//   ├ Visor        en grande, con ‹ › y presentación
//   └ Dialogo      ventana de confirmación de vidrio (borrar, guardar, nota)
//   ToastAeropedia (arriba, fuera de la ventana): "Registro nuevo guardado en la Aeropedia"
using GlossyHorizons.Core.EditorTools;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

public static partial class CrearHUDJugador
{
    /// <summary>Súbelo cada vez que cambie la ventana de la Aeropedia: el HUD se rearma solo al abrir Unity.</summary>
    public const int VersionUIAeropedia = 8;

    static void CrearAeropedia(Transform hud, Font fuente, Material aurora, Sprite spVentana, Sprite spReflejo, Sprite spCerrarVista,
                               Sprite spCampo, Sprite spCliente, Sprite spHerramientas, Sprite spDetalles, Sprite spBoton, Sprite spBotonAzul,
                               Sprite spBurbuja, Sprite spPersonaje, Sprite spBrillo, Sprite spColor, Vector2 posOrbe)
    {
        Sprite A(string n) => CargarSprite("Aeropedia/T_Aero_" + n + ".png", Vector4.zero, true);
        Sprite M(string n, float borde = 0f) => CargarSprite("Musica/T_Musica_" + n + ".png", Vector4.one * borde, borde == 0f);
        Sprite C(string n, float borde = 0f) => CargarSprite("Camara/T_Cam_" + n + ".png", Vector4.one * borde, borde == 0f);
        var icoBorrar = A("IcoBorrar"); var icoGuardar = A("IcoGuardar"); var icoNota = A("IcoNota");
        var icoSel = A("IcoSeleccionar"); var icoTodo = A("IcoTodo"); var icoFotos = A("IcoFotos"); var icoReg = A("IcoRegistros");
        var icoCandado = A("IcoCandado"); var icoCheck = A("IcoCheck"); var icoPres = A("IcoPresentacion");
        var icoIzq = A("IcoIzq"); var icoDer = A("IcoDer");
        var icoAmpliar = A("IcoAmpliar"); var icoPortada = A("IcoPortada"); var trofeo = A("Trofeo");
        var spPanelBlanco = M("Panel", 12f); var spCabecera = M("Cabecera", 8f); var spFilaSel = M("FilaSel", 6f);
        var spCarril = M("Carril", 9f); var spRelleno = M("Relleno", 9f);
        var spPlay = M("Play"); var spPausa = M("Pausa");
        var spMarcoFoto = C("FotoMarco", 32f); var spMascara = C("FotoMascara", 20f); var spSombraFoto = C("FotoSombra", 40f);
        var spPanelVidrio = C("Panel", 64f);

        var azulOscuro = new Color(0.05f, 0.18f, 0.36f);
        var grisTexto = new Color(0.18f, 0.29f, 0.40f);
        var textoCabecera = new Color(0.16f, 0.26f, 0.38f);
        var azulIcono = new Color(0.12f, 0.27f, 0.45f);
        var plata = new Color(0.95f, 0.98f, 1f);

        var control = hud.gameObject.AddComponent<AeropediaHUD>();
        control.versionUI = VersionUIAeropedia;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AeropediaBuilder.RutaPrefab);
        if (prefab == null) prefab = AeropediaBuilder.CrearPrefab();
        control.prefabAeropedia = prefab;
        control.filaSeleccionada = spFilaSel;
        control.icoCandado = icoCandado;
        control.icoTodas = icoTodo; control.icoRecompensas = trofeo;
        control.siluetaImagen = A("SiluetaImagen"); control.siluetaMariposa = A("SiluetaMariposa");
        control.siluetaMomento = A("SiluetaMomento"); control.siluetaTrofeo = A("SiluetaTrofeo"); control.trofeo = trofeo;
        control.marcadorMomento = A("MarcadorMomento"); control.marcadorListo = A("MarcadorListo");
        control.spritePlay = spPlay; control.spritePausa = spPausa;
        control.sonidoArchivoRegistro = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Player/Audio/Aeropedia/ArchivoRegistro.mp3");
        control.sonidoMomentoCaptado = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Player/Audio/Aeropedia/MomentoCaptado.mp3");
        control.sonidoAntesDeHablar = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Player/Audio/Aeropedia/AntesDeHablar.mp3");

        // ---------- Orbe del HUD + insignia de registros sin ver ----------
        var orbe = Orbe("BotonAeropedia", hud, spBurbuja, spPersonaje, spBrillo, posOrbe);
        UnityEventTools.AddPersistentListener(orbe.onClick, control.Alternar);
        control.avisoNoSePuede = AvisoFlotante(orbe.transform, "¡Ahora no puedes abrir la Aeropedia!", fuente);
        var insignia = Img("Insignia", orbe.transform, spColor, new Color(0.62f, 0.95f, 0.2f));
        Colocar(insignia.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(40f, 40f), new Vector2(38f, 38f)); insignia.raycastTarget = false;
        var tIns = Txt("Texto", insignia.transform, "1", fuente, 22, Color.white, TextAnchor.MiddleCenter);
        Estirar(tIns.rectTransform, 0f); Sombra(tIns);
        control.insignia = insignia.gameObject; control.textoInsignia = tIns;
        insignia.gameObject.SetActive(false);

        // ---------- Raíz a pantalla completa ----------
        var raiz = new GameObject("Aeropedia", typeof(RectTransform));
        raiz.transform.SetParent(hud, false);
        Estirar((RectTransform)raiz.transform, 0f);
        control.interfaz = raiz;
        control.grupo = raiz.AddComponent<CanvasGroup>();

        // ---------- Ventana ----------
        const float W = 1180f, H = 960f;
        var ventana = Img("VentanaAeropedia", raiz.transform, spVentana, new Color(1f, 1f, 1f, aurora != null ? 0f : 1f));
        Rebanado(ventana);
        Colocar(ventana.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(W, H));
        control.ventana = ventana.rectTransform;
        orbe.GetComponent<BotonOrbeVista>().ventana = raiz;
        MarcoAero(ventana.transform, aurora, spVentana, spReflejo);
        var titulo = Txt("Titulo", ventana.transform, "Aeropedia", fuente, 26, Color.white, TextAnchor.MiddleLeft);
        Colocar(titulo.rectTransform, new Vector2(0f, 1f), new Vector2(20f + 230f, -26f), new Vector2(460f, 40f));
        Resplandor(titulo, new Color(0f, 0.12f, 0.2f, 0.55f));
        control.botonCerrar = BotonCerrarVista(ventana.transform, spCerrarVista);

        // barra de direcciones + buscador (como el Explorador de Vista)
        var campo = Img("BarraDirecciones", ventana.transform, spCampo, Color.white);
        Rebanado(campo); campo.raycastTarget = false;
        Franja(campo.rectTransform, 14f, -52f, 32f);
        campo.rectTransform.offsetMax = new Vector2(-14f - 262f, campo.rectTransform.offsetMax.y);
        control.textoRuta = Txt("Ruta", campo.transform, "Aeropedia  ›  Glossy Hub  ›  Registros", fuente, 21, new Color(0.15f, 0.18f, 0.22f), TextAnchor.MiddleLeft);
        Estirar(control.textoRuta.rectTransform, 0f); control.textoRuta.rectTransform.offsetMin = new Vector2(14f, 0f);
        control.buscar = CampoTexto("Buscar", ventana.transform, spCampo, fuente, "Buscar en la Aeropedia...", azulOscuro, false);
        var rb = (RectTransform)control.buscar.transform;
        rb.anchorMin = rb.anchorMax = new Vector2(1f, 1f); rb.pivot = new Vector2(1f, 1f);
        rb.anchoredPosition = new Vector2(-14f, -52f); rb.sizeDelta = new Vector2(250f, 32f);

        // área de trabajo
        var cliente = Img("Area", ventana.transform, spCliente, Color.white);
        Rebanado(cliente); cliente.raycastTarget = false;
        Caja(cliente.rectTransform, 10f, 10f, 10f, 94f);

        // ---------- Barra de herramientas ----------
        var herr = Img("BarraHerramientas", cliente.transform, spHerramientas, Color.white);
        Rebanado(herr); herr.raycastTarget = false;
        Franja(herr.rectTransform, 0f, 0f, 46f);
        control.botonSeleccionar = BotonHerramienta("Seleccionar", herr.transform, spBoton, icoSel, "Seleccionar", fuente, 12f, 172f);
        control.encendidoSeleccionar = new GameObject("Encendido", typeof(RectTransform));
        control.encendidoSeleccionar.transform.SetParent(control.botonSeleccionar.transform, false);
        control.encendidoSeleccionar.transform.SetAsFirstSibling();
        var luzSel = control.encendidoSeleccionar.AddComponent<Image>(); luzSel.sprite = spBotonAzul; Rebanado(luzSel);
        luzSel.color = new Color(0.55f, 0.85f, 1f, 0.8f); luzSel.raycastTarget = false;
        Estirar((RectTransform)control.encendidoSeleccionar.transform, 0f);
        control.encendidoSeleccionar.SetActive(false);
        control.botonTodo = BotonHerramienta("SeleccionarTodo", herr.transform, spBoton, icoTodo, "Seleccionar todo", fuente, 192f, 226f);
        control.botonPresentacion = BotonHerramienta("Presentacion", herr.transform, spBoton, icoPres, "Presentación", fuente, 426f, 184f);
        foreach (var b in new[] { control.botonSeleccionar, control.botonTodo }) b.gameObject.AddComponent<CanvasGroup>();
        // tamaño de las miniaturas (deslizador de Windows Photo Gallery)
        var chico = Img("TamanoChico", herr.transform, icoFotos, Color.white); chico.raycastTarget = false;
        Colocar(chico.rectTransform, new Vector2(1f, 0.5f), new Vector2(-232f, 0f), new Vector2(22f, 22f));
        control.barraTamano = Barra("Tamano", herr.transform, spCarril, spRelleno, spColor, new Vector2(1f, 0.5f), new Vector2(-136f, 0f), new Vector2(160f, 12f));
        var grande = Img("TamanoGrande", herr.transform, icoFotos, Color.white); grande.raycastTarget = false;
        Colocar(grande.rectTransform, new Vector2(1f, 0.5f), new Vector2(-34f, 0f), new Vector2(34f, 34f));

        const float AltoPie = 86f, ArribaCuerpo = -54f, Lado = 236f, AnchoInfo = 272f;

        // ---------- Zonas (iPhoto) ----------
        var zonas = Img("Zonas", cliente.transform, spPanelBlanco, Color.white);
        Corte(zonas); zonas.raycastTarget = false;
        CajaLateral(zonas.rectTransform, true, 10f, Lado, AltoPie + 8f, -ArribaCuerpo);
        var cabZ = Img("Cabecera", zonas.transform, spCabecera, Color.white); Corte(cabZ); cabZ.raycastTarget = false;
        Franja(cabZ.rectTransform, 0f, 0f, 36f);
        var tCabZ = Txt("Texto", cabZ.transform, "Secciones", fuente, 21, textoCabecera, TextAnchor.MiddleCenter); Estirar(tCabZ.rectTransform, 0f);
        var contZ = new GameObject("Contenido", typeof(RectTransform)).GetComponent<RectTransform>();
        contZ.SetParent(zonas.transform, false);
        contZ.anchorMin = new Vector2(0f, 1f); contZ.anchorMax = new Vector2(1f, 1f); contZ.pivot = new Vector2(0.5f, 1f);
        contZ.anchoredPosition = new Vector2(0f, -38f); contZ.sizeDelta = new Vector2(0f, 400f);
        control.contenedorZonas = contZ;
        control.plantillaZona = PlantillaZona(contZ, fuente, spColor, icoCandado, azulOscuro);
        control.plantillaAlbum = PlantillaAlbum(contZ, fuente, icoReg, icoFotos, azulIcono);
        var prog = Txt("Progreso", zonas.transform, "0 registros  ·  0 fotos", fuente, 18, grisTexto, TextAnchor.MiddleCenter);
        prog.fontStyle = FontStyle.Normal;
        Colocar(prog.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(Lado - 12f, 30f));
        control.textoProgreso = prog;

        // ---------- Información (Windows Photo Gallery) ----------
        var info = Img("Informacion", cliente.transform, spPanelBlanco, Color.white);
        Corte(info); info.raycastTarget = false;
        CajaLateral(info.rectTransform, false, 10f, AnchoInfo, AltoPie + 8f, -ArribaCuerpo);
        var cabI = Img("Cabecera", info.transform, spCabecera, Color.white); Corte(cabI); cabI.raycastTarget = false;
        Franja(cabI.rectTransform, 0f, 0f, 36f);
        var tCabI = Txt("Texto", cabI.transform, "Información", fuente, 21, textoCabecera, TextAnchor.MiddleCenter); Estirar(tCabI.rectTransform, 0f);
        var marcoPrevia = Img("MarcoPrevia", info.transform, spMarcoFoto, Color.white); RebanadoCam(marcoPrevia); marcoPrevia.raycastTarget = false;
        Colocar(marcoPrevia.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -46f - 84f), new Vector2(AnchoInfo - 24f, 168f));
        var ventanaPrevia = Img("Ventana", marcoPrevia.transform, spMascara, Color.white); RebanadoCam(ventanaPrevia); ventanaPrevia.raycastTarget = false;
        Estirar(ventanaPrevia.rectTransform, 7f);
        ventanaPrevia.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        control.previa = Crudo("Foto", ventanaPrevia.transform);
        // HU-53: una foto de un momento puede ser la portada de su entrada
        control.botonPortada = BotonVista("BotonPortada", marcoPrevia.transform, spBotonAzul, "Usar como portada", fuente, new Color(0.05f, 0.18f, 0.35f), new Vector2(0.5f, 0f), new Vector2(0f, 28f));
        var rPort = (RectTransform)control.botonPortada.transform; rPort.sizeDelta = new Vector2(214f, 36f);
        var tPort = rPort.Find("Texto") as RectTransform; if (tPort != null) tPort.offsetMin = new Vector2(30f, 0f);
        var icoPort = Img("Icono", rPort, icoPortada, azulIcono); icoPort.raycastTarget = false;
        Colocar(icoPort.rectTransform, new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(22f, 22f));
        control.botonPortada.gameObject.SetActive(false);
        float xI = 16f, wI = AnchoInfo - 32f;
        control.detTitulo = Txt("Titulo", info.transform, "", fuente, 22, azulOscuro, TextAnchor.UpperLeft);
        Arriba(control.detTitulo.rectTransform, xI, -228f, wI, 54f);
        control.detTitulo.horizontalOverflow = HorizontalWrapMode.Wrap; control.detTitulo.verticalOverflow = VerticalWrapMode.Truncate;
        // dos líneas como máximo: si no cabe, la letra se achica (antes se montaba sobre la fecha)
        control.detTitulo.resizeTextForBestFit = true; control.detTitulo.resizeTextMinSize = 16; control.detTitulo.resizeTextMaxSize = 22;
        control.detTitulo.lineSpacing = 0.95f;
        control.detDatos = Txt("Datos", info.transform, "", fuente, 19, grisTexto, TextAnchor.UpperLeft);
        Arriba(control.detDatos.rectTransform, xI, -284f, wI, 24f); control.detDatos.fontStyle = FontStyle.Normal;
        var sep = Img("Separador", info.transform, null, new Color(0.55f, 0.7f, 0.85f, 0.5f)); sep.raycastTarget = false;
        Arriba(sep.rectTransform, xI, -312f, wI, 1f);
        // descripción: si es larga se baja con la rueda (o arrastrando la barrita)
        control.scrollDetalle = TextoDesplazable("TextoDesplazable", info.transform, fuente, 19, new Color(0.12f, 0.18f, 0.25f), TextAnchor.UpperLeft, spCarril, spRelleno, out var detTexto);
        var rDet = (RectTransform)control.scrollDetalle.transform;
        rDet.anchorMin = Vector2.zero; rDet.anchorMax = Vector2.one; rDet.offsetMin = new Vector2(xI, 60f); rDet.offsetMax = new Vector2(-10f, -322f);
        control.detTexto = detTexto; detTexto.lineSpacing = 1.05f;
        // nota (como el "Título / Etiquetas" del panel de información de Photo Gallery): papelito amarillo claro
        var nota = Img("Nota", info.transform, spCampo, new Color(1f, 0.97f, 0.78f)); Rebanado(nota); nota.raycastTarget = false;
        nota.rectTransform.anchorMin = new Vector2(0f, 0f); nota.rectTransform.anchorMax = new Vector2(1f, 0f); nota.rectTransform.pivot = new Vector2(0.5f, 0f);
        nota.rectTransform.anchoredPosition = new Vector2(0f, 64f); nota.rectTransform.sizeDelta = new Vector2(-24f, 104f);
        var icoNotaInfo = Img("Icono", nota.transform, icoNota, new Color(0.75f, 0.55f, 0.1f)); icoNotaInfo.raycastTarget = false;
        Colocar(icoNotaInfo.rectTransform, new Vector2(0f, 1f), new Vector2(20f, -18f), new Vector2(22f, 22f));
        var etiquetaNota = Txt("Etiqueta", nota.transform, "Nota", fuente, 18, new Color(0.55f, 0.4f, 0.05f), TextAnchor.MiddleLeft);
        Colocar(etiquetaNota.rectTransform, new Vector2(0f, 1f), new Vector2(36f + 60f, -18f), new Vector2(120f, 24f));
        control.detNota = Txt("Texto", nota.transform, "", fuente, 18, new Color(0.3f, 0.24f, 0.08f), TextAnchor.UpperLeft);
        Caja(control.detNota.rectTransform, 12f, 8f, 12f, 32f);
        control.detNota.fontStyle = FontStyle.Italic; control.detNota.horizontalOverflow = HorizontalWrapMode.Wrap; control.detNota.verticalOverflow = VerticalWrapMode.Truncate;
        control.detNotaGrupo = nota.gameObject;
        control.botonNotaDetalle = BotonVista("BotonNota", info.transform, spBoton, "Agregar nota", fuente, new Color(0.1f, 0.12f, 0.15f), new Vector2(0.5f, 0f), new Vector2(0f, 32f));
        ((RectTransform)control.botonNotaDetalle.transform).sizeDelta = new Vector2(AnchoInfo - 40f, 40f);

        // ---------- Centro: miniaturas agrupadas por fecha (Picasa) ----------
        var centro = Img("Centro", cliente.transform, spPanelBlanco, Color.white);
        Corte(centro); centro.raycastTarget = false;
        Caja(centro.rectTransform, 10f + Lado + 10f, AltoPie + 8f, 10f + AnchoInfo + 10f, -ArribaCuerpo);
        var cabC = Img("Cabecera", centro.transform, spCabecera, Color.white); Corte(cabC); cabC.raycastTarget = false;
        Franja(cabC.rectTransform, 0f, 0f, 36f);
        control.textoCentro = Txt("Album", cabC.transform, "Registros", fuente, 21, textoCabecera, TextAnchor.MiddleLeft);
        Estirar(control.textoCentro.rectTransform, 0f); control.textoCentro.rectTransform.offsetMin = new Vector2(16f, 0f);
        control.textoCuenta = Txt("Cuenta", cabC.transform, "0", fuente, 19, grisTexto, TextAnchor.MiddleRight);
        Estirar(control.textoCuenta.rectTransform, 0f); control.textoCuenta.rectTransform.offsetMax = new Vector2(-16f, 0f);
        control.textoCuenta.fontStyle = FontStyle.Normal;

        var barra = Img("BarraDesplazamiento", centro.transform, spCarril, Color.white); Corte(barra);
        var rtB = barra.rectTransform;
        rtB.anchorMin = new Vector2(1f, 0f); rtB.anchorMax = new Vector2(1f, 1f); rtB.pivot = new Vector2(1f, 0.5f);
        rtB.offsetMin = new Vector2(-22f, 6f); rtB.offsetMax = new Vector2(-4f, -40f);
        var zonaB = new GameObject("Zona", typeof(RectTransform)).GetComponent<RectTransform>();
        zonaB.SetParent(barra.transform, false); Estirar(zonaB, 2f);
        var asa = Img("Asa", zonaB, spRelleno, Color.white); Corte(asa);
        asa.rectTransform.offsetMin = asa.rectTransform.offsetMax = Vector2.zero;
        var sb = barra.gameObject.AddComponent<Scrollbar>();
        sb.direction = Scrollbar.Direction.BottomToTop; sb.handleRect = asa.rectTransform; sb.targetGraphic = asa;

        var vista = Img("Vista", centro.transform, null, new Color(1f, 1f, 1f, 0.001f));
        Caja(vista.rectTransform, 2f, 4f, 26f, 38f);
        vista.gameObject.AddComponent<RectMask2D>();
        var contenido = new GameObject("Contenido", typeof(RectTransform)).GetComponent<RectTransform>();
        contenido.SetParent(vista.transform, false);
        contenido.anchorMin = new Vector2(0f, 1f); contenido.anchorMax = new Vector2(1f, 1f); contenido.pivot = new Vector2(0.5f, 1f);
        contenido.anchoredPosition = Vector2.zero; contenido.sizeDelta = new Vector2(0f, 100f);
        var scroll = vista.gameObject.AddComponent<ScrollRect>();
        scroll.content = contenido; scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 45f;
        scroll.verticalScrollbar = sb; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        control.scroll = scroll; control.contenido = contenido;
        control.textoVacio = Txt("Vacio", vista.transform, "", fuente, 21, grisTexto, TextAnchor.MiddleCenter);
        Caja(control.textoVacio.rectTransform, 40f, 40f, 40f, 40f); control.textoVacio.fontStyle = FontStyle.Normal;
        control.plantillaFecha = PlantillaFecha(contenido, fuente, azulOscuro, grisTexto);
        control.plantillaCelda = PlantillaCelda(contenido, fuente, spMarcoFoto, spMascara, spSombraFoto, spColor, icoCheck, icoNota, spBotonAzul, azulOscuro);

        // ---------- Pie: barra de Windows Photo Gallery ----------
        // estado a la izquierda; al centro ‹  ( ▶ grande )  ›  ·  ampliar  ·  eliminar
        var pie = Img("Pie", cliente.transform, spDetalles, Color.white);
        Rebanado(pie); pie.raycastTarget = false;
        var rtP = pie.rectTransform;
        rtP.anchorMin = new Vector2(0f, 0f); rtP.anchorMax = new Vector2(1f, 0f); rtP.pivot = new Vector2(0.5f, 0f);
        rtP.anchoredPosition = Vector2.zero; rtP.sizeDelta = new Vector2(0f, AltoPie);
        control.textoEstado = Txt("Estado", pie.transform, "", fuente, 19, grisTexto, TextAnchor.MiddleLeft);
        Colocar(control.textoEstado.rectTransform, new Vector2(0f, 0.5f), new Vector2(22f + 170f, 0f), new Vector2(340f, 40f));
        control.textoEstado.fontStyle = FontStyle.Normal;
        control.textoEstado.resizeTextForBestFit = true; control.textoEstado.resizeTextMinSize = 13; control.textoEstado.resizeTextMaxSize = 19;
        var azulBoton = new Color(0.15f, 0.35f, 0.6f);
        control.botonAnterior = OrbeIcono("Anterior", pie.transform, spColor, spBrillo, icoIzq, new Vector2(0.5f, 0.5f), new Vector2(-96f, 0f), 56f, 0.46f, plata);
        control.botonCentral = OrbeIcono("Central", pie.transform, spColor, spBrillo, icoPres, new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), 84f, 0.5f, new Color(0.55f, 0.85f, 1f));
        control.iconoCentral = control.botonCentral.transform.Find("Icono").GetComponent<Image>();
        control.botonSiguiente = OrbeIcono("Siguiente", pie.transform, spColor, spBrillo, icoDer, new Vector2(0.5f, 0.5f), new Vector2(96f, 0f), 56f, 0.46f, plata);
        control.botonAmpliar = OrbeIcono("Ampliar", pie.transform, spColor, spBrillo, icoAmpliar, new Vector2(0.5f, 0.5f), new Vector2(186f, 0f), 46f, 0.52f, plata);
        control.botonEliminar = OrbeIcono("Eliminar", pie.transform, spColor, spBrillo, icoBorrar, new Vector2(0.5f, 0.5f), new Vector2(250f, 0f), 46f, 0.52f, plata);
        foreach (var b in new[] { control.botonAnterior, control.botonSiguiente, control.botonAmpliar })
            b.transform.Find("Icono").GetComponent<Image>().color = azulBoton;
        control.botonEliminar.transform.Find("Icono").GetComponent<Image>().color = new Color(0.8f, 0.2f, 0.22f);
        control.botonEliminar.gameObject.AddComponent<CanvasGroup>();
        var sepPie = Img("Separador", pie.transform, null, new Color(0.4f, 0.6f, 0.8f, 0.5f)); sepPie.raycastTarget = false;
        Colocar(sepPie.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(143f, 0f), new Vector2(1.5f, 40f));

        // ---------- Bandeja de Picasa: tira de vidrio que sube sobre la barra cuando hay fotos elegidas ----------
        var bandeja = Img("Bandeja", cliente.transform, spDetalles, Color.white);
        Rebanado(bandeja); bandeja.raycastTarget = true;
        var rtBan = bandeja.rectTransform;
        rtBan.anchorMin = new Vector2(0f, 0f); rtBan.anchorMax = new Vector2(1f, 0f); rtBan.pivot = new Vector2(0.5f, 0f);
        rtBan.sizeDelta = new Vector2(-20f, 78f); rtBan.anchoredPosition = new Vector2(0f, AltoPie + 6f);
        var sombraBan = bandeja.gameObject.AddComponent<Shadow>(); sombraBan.effectColor = new Color(0f, 0.12f, 0.3f, 0.35f); sombraBan.effectDistance = new Vector2(0f, -4f);
        control.bandeja = rtBan;
        control.grupoBandeja = bandeja.gameObject.AddComponent<CanvasGroup>(); control.grupoBandeja.alpha = 0f; control.grupoBandeja.blocksRaycasts = false;
        var minis = new GameObject("Minis", typeof(RectTransform)).GetComponent<RectTransform>();
        minis.SetParent(bandeja.transform, false);
        minis.anchorMin = minis.anchorMax = new Vector2(0f, 0.5f); minis.pivot = new Vector2(0f, 0.5f);
        minis.anchoredPosition = new Vector2(20f, 0f); minis.sizeDelta = new Vector2(260f, 60f);
        control.contenedorMinis = minis;
        var mini = Crudo("PlantillaMini", minis);
        mini.rectTransform.anchorMin = mini.rectTransform.anchorMax = new Vector2(0f, 0.5f); mini.rectTransform.pivot = new Vector2(0f, 0.5f);
        mini.rectTransform.sizeDelta = new Vector2(78f, 54f);
        var bordeMini = mini.gameObject.AddComponent<Outline>(); bordeMini.effectColor = Color.white; bordeMini.effectDistance = new Vector2(3f, -3f);
        var sombraMini = mini.gameObject.AddComponent<Shadow>(); sombraMini.effectColor = new Color(0f, 0.15f, 0.3f, 0.45f); sombraMini.effectDistance = new Vector2(3f, -5f);
        control.plantillaMini = mini;
        control.textoMas = Txt("Mas", bandeja.transform, "+3", fuente, 19, grisTexto, TextAnchor.MiddleLeft);
        Colocar(control.textoMas.rectTransform, new Vector2(0f, 0.5f), new Vector2(315f, 0f), new Vector2(50f, 30f));
        control.textoSeleccion = Txt("Seleccion", bandeja.transform, "1 foto seleccionada", fuente, 22, azulOscuro, TextAnchor.MiddleLeft);
        Colocar(control.textoSeleccion.rectTransform, new Vector2(0f, 0.5f), new Vector2(345f + 80f, 12f), new Vector2(170f, 30f));
        control.textoSeleccion.resizeTextForBestFit = true; control.textoSeleccion.resizeTextMinSize = 14; control.textoSeleccion.resizeTextMaxSize = 22;
        control.botonQuitar = BotonTexto("QuitarSeleccion", bandeja.transform, "Quitar selección", fuente, new Color(0.15f, 0.45f, 0.85f));
        Colocar((RectTransform)control.botonQuitar.transform, new Vector2(0f, 0.5f), new Vector2(345f + 70f, -16f), new Vector2(150f, 26f));
        control.botonNota = BotonBandeja("AgregarNota", bandeja.transform, spBoton, icoNota, "Agregar nota", fuente, new Color(0.1f, 0.12f, 0.15f), -540f, 170f, azulIcono);
        control.botonGuardar = BotonBandeja("GuardarDispositivo", bandeja.transform, spBotonAzul, icoGuardar, "Guardar en el PC", fuente, new Color(0.05f, 0.18f, 0.35f), -330f, 210f, azulIcono);
        control.botonBorrar = BotonBandeja("Borrar", bandeja.transform, spBoton, icoBorrar, "Borrar", fuente, new Color(0.72f, 0.1f, 0.12f), -100f, 140f, new Color(0.8f, 0.2f, 0.22f));

        // aviso corto dentro de la ventana (sobre el pie)
        var aviso = Txt("Aviso", ventana.transform, "", fuente, 24, Color.white, TextAnchor.MiddleCenter);
        Colocar(aviso.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 130f), new Vector2(760f, 44f));
        var contornoAviso = aviso.gameObject.AddComponent<Outline>(); contornoAviso.effectColor = AzulMarino; contornoAviso.effectDistance = new Vector2(2f, -2f);
        var avisoComp = aviso.gameObject.AddComponent<BotonProximamente>();
        avisoComp.aviso = aviso; avisoComp.mostrarAlHacerClic = false; avisoComp.duracion = 2.2f;
        control.avisoVentana = avisoComp; control.textoAvisoVentana = aviso;

        // pista de teclas debajo de la ventana
        var pista = Txt("Pista", ventana.transform, "I · abrir / cerrar     Flechas · moverse     Enter · ampliar     Ctrl + clic · varias     Supr · borrar     Esc · cerrar", fuente, 22, Color.white, TextAnchor.MiddleCenter);
        Colocar(pista.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -26f), new Vector2(1100f, 34f));
        Sombra(pista);

        CrearVisorAeropedia(control, ventana.transform, fuente, spCerrarVista, spColor, spBrillo, icoIzq, icoDer, spPlay, plata);
        CrearDialogoAeropedia(control, ventana.transform, fuente, aurora, spVentana, spReflejo, spCampo, spCliente, spBoton, spBotonAzul, azulOscuro, grisTexto);

        raiz.SetActive(false);

        // ---------- Aviso de registro nuevo (fuera de la ventana, arriba al centro) ----------
        var toast = Img("ToastAeropedia", hud, spPanelVidrio, Color.white); RebanadoCam(toast); toast.raycastTarget = true;
        control.botonToast = toast.gameObject.AddComponent<Button>(); control.botonToast.transition = Selectable.Transition.None;   // clic: abre la entrada
        Colocar(toast.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(700f, 108f));   // abajo: no tapa la barra de la cámara
        control.toast = toast.rectTransform;
        control.grupoToast = toast.gameObject.AddComponent<CanvasGroup>(); control.grupoToast.alpha = 0f; control.grupoToast.blocksRaycasts = false;
        var icoToast = Img("Icono", toast.transform, spPersonaje, Color.white); icoToast.raycastTarget = false;
        Colocar(icoToast.rectTransform, new Vector2(0f, 0.5f), new Vector2(58f, 0f), Vector2.one * (84f / 0.626f));
        var marcoT = Img("Marco", toast.transform, spMarcoFoto, Color.white); RebanadoCam(marcoT); marcoT.raycastTarget = false;
        Colocar(marcoT.rectTransform, new Vector2(1f, 0.5f), new Vector2(-82f, 0f), new Vector2(128f, 84f));
        var ventT = Img("Ventana", marcoT.transform, spMascara, Color.white); RebanadoCam(ventT); ventT.raycastTarget = false;
        Estirar(ventT.rectTransform, 6f); ventT.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        control.toastImagen = Crudo("Imagen", ventT.transform);
        control.toastTitulo = Txt("Titulo", toast.transform, "Registro nuevo guardado en la Aeropedia", fuente, 23, Color.white, TextAnchor.MiddleLeft);
        Colocar(control.toastTitulo.rectTransform, new Vector2(0f, 0.5f), new Vector2(112f + 210f, 18f), new Vector2(420f, 34f));
        Resplandor(control.toastTitulo, new Color(0.02f, 0.2f, 0.4f, 0.6f));
        control.toastTitulo.resizeTextForBestFit = true; control.toastTitulo.resizeTextMinSize = 16; control.toastTitulo.resizeTextMaxSize = 25;
        control.toastTexto = Txt("Texto", toast.transform, "", fuente, 21, new Color(0.88f, 0.97f, 1f), TextAnchor.MiddleLeft);
        Colocar(control.toastTexto.rectTransform, new Vector2(0f, 0.5f), new Vector2(112f + 210f, -18f), new Vector2(420f, 30f));
        Sombra(control.toastTexto);
        control.toastTexto.resizeTextForBestFit = true; control.toastTexto.resizeTextMinSize = 14; control.toastTexto.resizeTextMaxSize = 21;

        // ---------- "¡Buen momento para tomar una foto!" (HU-52): píldora arriba al centro ----------
        var pistaM = Img("PistaMomento", hud, spPanelVidrio, Color.white); RebanadoCam(pistaM); pistaM.raycastTarget = false;
        Colocar(pistaM.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(600f, 86f));
        control.pistaMomento = pistaM.gameObject.AddComponent<CanvasGroup>(); control.pistaMomento.alpha = 0f;
        control.pistaMomento.blocksRaycasts = false; control.pistaMomento.interactable = false;
        var icoM = Img("Icono", pistaM.transform, control.marcadorMomento, Color.white); icoM.raycastTarget = false;
        Colocar(icoM.rectTransform, new Vector2(0f, 0.5f), new Vector2(50f, 2f), new Vector2(70f, 70f));
        var tM = Txt("Titulo", pistaM.transform, "¡Buen momento para tomar una foto!", fuente, 24, Color.white, TextAnchor.MiddleLeft);
        Colocar(tM.rectTransform, new Vector2(0f, 0.5f), new Vector2(96f + 240f, 14f), new Vector2(480f, 34f));
        tM.resizeTextForBestFit = true; tM.resizeTextMinSize = 16; tM.resizeTextMaxSize = 26;
        Resplandor(tM, new Color(0.02f, 0.2f, 0.4f, 0.6f));
        var tM2 = Txt("Tecla", pistaM.transform, "F · sacar la cámara", fuente, 21, new Color(0.88f, 0.97f, 1f), TextAnchor.MiddleLeft);
        Colocar(tM2.rectTransform, new Vector2(0f, 0.5f), new Vector2(96f + 240f, -18f), new Vector2(480f, 28f));
        Sombra(tM2);
    }

    // ---------- Visor en grande con presentación ----------
    static void CrearVisorAeropedia(AeropediaHUD control, Transform ventana, Font fuente, Sprite spCerrarVista, Sprite spColor, Sprite spBrillo,
                                    Sprite icoIzq, Sprite icoDer, Sprite spPlay, Color plata)
    {
        var visor = Img("Visor", ventana, null, new Color(0.01f, 0.05f, 0.1f, 0.9f));
        Caja(visor.rectTransform, 10f, 10f, 10f, 94f);
        control.visor = visor.gameObject;
        var area = new GameObject("Area", typeof(RectTransform)).GetComponent<RectTransform>();
        area.SetParent(visor.transform, false);
        Caja(area, 110f, 150f, 110f, 30f);
        control.areaVisor = area;
        control.visorFoto = Crudo("Foto", area);
        Colocar(control.visorFoto.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 500f));
        var borde = control.visorFoto.gameObject.AddComponent<Outline>(); borde.effectColor = new Color(1f, 1f, 1f, 0.85f); borde.effectDistance = new Vector2(4f, -4f);
        control.visorTitulo = Txt("Titulo", visor.transform, "", fuente, 26, Color.white, TextAnchor.MiddleCenter);
        Colocar(control.visorTitulo.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 112f), new Vector2(900f, 38f));
        Resplandor(control.visorTitulo, new Color(0.02f, 0.2f, 0.4f, 0.6f));
        control.scrollVisor = TextoDesplazable("TextoDesplazable", visor.transform, fuente, 20, new Color(0.88f, 0.96f, 1f), TextAnchor.UpperCenter, null, null, out var visorTexto);
        Colocar((RectTransform)control.scrollVisor.transform, new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(900f, 84f));
        control.visorTexto = visorTexto;
        control.visorContador = Txt("Contador", visor.transform, "1 / 1", fuente, 21, new Color(0.8f, 0.92f, 1f), TextAnchor.MiddleLeft);
        Colocar(control.visorContador.rectTransform, new Vector2(0f, 1f), new Vector2(110f + 80f, -30f), new Vector2(160f, 30f));
        control.visorAnterior = OrbeIcono("Anterior", visor.transform, spColor, spBrillo, icoIzq, new Vector2(0f, 0.5f), new Vector2(56f, 40f), 74f, 0.46f, plata);
        control.visorSiguiente = OrbeIcono("Siguiente", visor.transform, spColor, spBrillo, icoDer, new Vector2(1f, 0.5f), new Vector2(-56f, 40f), 74f, 0.46f, plata);
        foreach (var b in new[] { control.visorAnterior, control.visorSiguiente })
            b.transform.Find("Icono").GetComponent<Image>().color = new Color(0.15f, 0.35f, 0.6f);
        control.visorPresentacion = OrbeIcono("Presentacion", visor.transform, spColor, spBrillo, spPlay, new Vector2(0f, 1f), new Vector2(46f, -32f), 52f, 0.5f, plata);
        control.iconoPresentacion = control.visorPresentacion.transform.Find("Icono").GetComponent<Image>();
        var cerrar = Img("Cerrar", visor.transform, spCerrarVista, Color.white); Rebanado(cerrar);
        var rc = cerrar.rectTransform; rc.anchorMin = rc.anchorMax = new Vector2(1f, 1f); rc.pivot = new Vector2(1f, 1f);
        rc.anchoredPosition = new Vector2(-16f, -14f); rc.sizeDelta = new Vector2(52f, 24f);
        control.visorCerrar = cerrar.gameObject.AddComponent<Button>();
        Tinte(control.visorCerrar, new Color(1f, 0.92f, 0.9f), new Color(0.8f, 0.75f, 0.75f));
        visor.gameObject.SetActive(false);
    }

    // ---------- Ventana de confirmación (vidrio Aero, como los cuadros de diálogo de Vista) ----------
    static void CrearDialogoAeropedia(AeropediaHUD control, Transform ventana, Font fuente, Material aurora, Sprite spVentana, Sprite spReflejo,
                                      Sprite spCampo, Sprite spCliente, Sprite spBoton, Sprite spBotonAzul, Color azulOscuro, Color grisTexto)
    {
        var fondo = Img("Dialogo", ventana, null, new Color(0f, 0.05f, 0.12f, 0.38f));
        Estirar(fondo.rectTransform, 0f);
        control.dialogo = fondo.gameObject;
        var caja = Img("Caja", fondo.transform, spVentana, new Color(1f, 1f, 1f, aurora != null ? 0f : 1f));
        Rebanado(caja);
        Colocar(caja.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(600f, 250f));
        control.cajaDialogo = caja.rectTransform;
        MarcoAero(caja.transform, aurora, spVentana, spReflejo);
        control.dlgTitulo = Txt("Titulo", caja.transform, "", fuente, 23, Color.white, TextAnchor.MiddleLeft);
        Colocar(control.dlgTitulo.rectTransform, new Vector2(0f, 1f), new Vector2(22f + 270f, -26f), new Vector2(540f, 36f));
        Resplandor(control.dlgTitulo, new Color(0f, 0.12f, 0.2f, 0.55f));
        var cliente = Img("Area", caja.transform, spCliente, Color.white); Rebanado(cliente); cliente.raycastTarget = false;
        Caja(cliente.rectTransform, 10f, 10f, 10f, 52f);
        control.dlgMensaje = Txt("Mensaje", cliente.transform, "", fuente, 20, new Color(0.12f, 0.18f, 0.25f), TextAnchor.UpperLeft);
        Arriba(control.dlgMensaje.rectTransform, 22f, -18f, 536f, 60f);
        control.dlgMensaje.fontStyle = FontStyle.Normal; control.dlgMensaje.horizontalOverflow = HorizontalWrapMode.Wrap;
        control.dlgCampo = CampoTexto("Campo", cliente.transform, spCampo, fuente, "Escribe tu nota...", azulOscuro, true);
        var rcampo = (RectTransform)control.dlgCampo.transform;
        rcampo.anchorMin = new Vector2(0f, 1f); rcampo.anchorMax = new Vector2(1f, 1f); rcampo.pivot = new Vector2(0.5f, 1f);
        rcampo.anchoredPosition = new Vector2(0f, -78f); rcampo.sizeDelta = new Vector2(-44f, 128f);
        control.dlgContador = Txt("Contador", cliente.transform, "0 / 140", fuente, 17, grisTexto, TextAnchor.MiddleLeft);
        Colocar(control.dlgContador.rectTransform, new Vector2(0f, 0f), new Vector2(22f + 70f, 34f), new Vector2(140f, 24f));
        control.dlgContador.fontStyle = FontStyle.Normal;
        control.dlgAceptar = BotonVista("Aceptar", cliente.transform, spBotonAzul, "Aceptar", fuente, new Color(0.05f, 0.18f, 0.35f), new Vector2(1f, 0f), new Vector2(-250f, 34f));
        ((RectTransform)control.dlgAceptar.transform).sizeDelta = new Vector2(170f, 40f);
        control.dlgTextoAceptar = control.dlgAceptar.transform.Find("Texto").GetComponent<Text>();
        control.dlgCancelar = BotonVista("Cancelar", cliente.transform, spBoton, "Cancelar", fuente, new Color(0.1f, 0.12f, 0.15f), new Vector2(1f, 0f), new Vector2(-88f, 34f));
        fondo.gameObject.SetActive(false);
    }

    // ================================================================== piezas
    static Button BotonCerrarVista(Transform ventana, Sprite spCerrarVista)
    {
        var cerrar = Img("BotonCerrar", ventana, spCerrarVista, Color.white);
        Rebanado(cerrar);
        var rt = cerrar.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-12f, -2f); rt.sizeDelta = new Vector2(52f, 24f);
        var b = cerrar.gameObject.AddComponent<Button>();
        Tinte(b, new Color(1f, 0.92f, 0.9f), new Color(0.8f, 0.75f, 0.75f));
        return b;
    }

    // Botón de la barra de herramientas oscura: ícono blanco + texto; al pasar el mouse aparece el botón de vidrio
    static Button BotonHerramienta(string nombre, Transform barra, Sprite spFondo, Sprite icono, string texto, Font fuente, float x, float ancho)
    {
        var fondo = Img(nombre, barra, spFondo, Color.white);
        Rebanado(fondo);
        fondo.rectTransform.anchorMin = fondo.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        fondo.rectTransform.pivot = new Vector2(0f, 0.5f);
        fondo.rectTransform.anchoredPosition = new Vector2(x, 0f); fondo.rectTransform.sizeDelta = new Vector2(ancho, 36f);
        var b = fondo.gameObject.AddComponent<Button>();
        var c = b.colors;
        c.normalColor = new Color(1f, 1f, 1f, 0f); c.highlightedColor = new Color(1f, 1f, 1f, 0.55f); c.pressedColor = new Color(0.8f, 0.9f, 1f, 0.8f);
        c.selectedColor = new Color(1f, 1f, 1f, 0f); c.disabledColor = new Color(1f, 1f, 1f, 0f); c.fadeDuration = 0.08f;
        b.colors = c;
        var ico = Img("Icono", fondo.transform, icono, Color.white); ico.raycastTarget = false;
        Colocar(ico.rectTransform, new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(26f, 26f));
        var t = Txt("Texto", fondo.transform, texto, fuente, 20, Color.white, TextAnchor.MiddleLeft);
        Estirar(t.rectTransform, 0f); t.rectTransform.offsetMin = new Vector2(42f, 0f);
        Sombra(t);
        return b;
    }

    // Botón de la bandeja: botón Vista con ícono a la izquierda (anclado a la derecha del pie)
    static Button BotonBandeja(string nombre, Transform padre, Sprite sp, Sprite icono, string texto, Font fuente, Color colorTexto, float x, float ancho, Color colorIcono)
    {
        var b = BotonVista(nombre, padre, sp, texto, fuente, colorTexto, new Vector2(1f, 0.5f), new Vector2(x, 0f));
        var rt = (RectTransform)b.transform;
        rt.sizeDelta = new Vector2(ancho, 44f);
        var t = rt.Find("Texto") as RectTransform;
        if (t != null) t.offsetMin = new Vector2(38f, 0f);
        var ico = Img("Icono", rt, icono, colorIcono); ico.raycastTarget = false;
        Colocar(ico.rectTransform, new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(24f, 24f));
        return b;
    }

    // Texto que se comporta como enlace (azul, se aclara al pasar el mouse)
    static Button BotonTexto(string nombre, Transform padre, string texto, Font fuente, Color color)
    {
        var t = Txt(nombre, padre, texto, fuente, 18, color, TextAnchor.MiddleLeft);
        t.raycastTarget = true; t.fontStyle = FontStyle.Normal;
        var b = t.gameObject.AddComponent<Button>();
        b.targetGraphic = t;
        var c = b.colors; c.normalColor = Color.white; c.highlightedColor = new Color(0.6f, 0.85f, 1f); c.pressedColor = new Color(0.5f, 0.6f, 0.8f);
        c.selectedColor = Color.white; c.fadeDuration = 0.08f; b.colors = c;
        return b;
    }

    static InputField CampoTexto(string nombre, Transform padre, Sprite spCampo, Font fuente, string guia, Color color, bool varias)
    {
        var campo = Img(nombre, padre, spCampo, Color.white);
        Rebanado(campo);
        var texto = Txt("Texto", campo.transform, "", fuente, 20, color, varias ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft);
        Caja(texto.rectTransform, 12f, varias ? 8f : 0f, 12f, varias ? 8f : 0f);
        texto.supportRichText = false; texto.fontStyle = FontStyle.Normal;
        if (varias) texto.horizontalOverflow = HorizontalWrapMode.Wrap;
        var g = Txt("Placeholder", campo.transform, guia, fuente, 19, new Color(0.42f, 0.5f, 0.6f), varias ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft);
        Caja(g.rectTransform, 12f, varias ? 8f : 0f, 12f, varias ? 8f : 0f);
        g.fontStyle = FontStyle.Italic;
        var input = campo.gameObject.AddComponent<InputField>();
        input.textComponent = texto; input.placeholder = g; input.targetGraphic = campo;
        input.lineType = varias ? InputField.LineType.MultiLineNewline : InputField.LineType.SingleLine;
        var borde = campo.gameObject.AddComponent<Outline>();
        borde.effectColor = new Color(0.3f, 0.55f, 0.85f, 0.9f); borde.effectDistance = new Vector2(1.5f, 1.5f);
        return input;
    }

    // texto largo dentro de un ScrollRect (rueda del mouse / arrastrar), con una barrita delgada si hay sprites
    static ScrollRect TextoDesplazable(string nombre, Transform padre, Font fuente, int tam, Color color, TextAnchor alineacion,
                                       Sprite spCarril, Sprite spRelleno, out Text texto)
    {
        var vista = Img(nombre, padre, null, new Color(1f, 1f, 1f, 0.001f));
        vista.gameObject.AddComponent<RectMask2D>();
        texto = Txt("Texto", vista.transform, "", fuente, tam, color, alineacion);
        var rt = texto.rectTransform;
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = Vector2.zero; rt.sizeDelta = new Vector2(spCarril != null ? -14f : 0f, 100f);
        texto.fontStyle = FontStyle.Normal; texto.horizontalOverflow = HorizontalWrapMode.Wrap; texto.verticalOverflow = VerticalWrapMode.Overflow;
        texto.raycastTarget = false;
        var ajuste = texto.gameObject.AddComponent<ContentSizeFitter>();
        ajuste.verticalFit = ContentSizeFitter.FitMode.PreferredSize; ajuste.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        var sr = vista.gameObject.AddComponent<ScrollRect>();
        sr.content = rt; sr.horizontal = false; sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 30f; sr.inertia = true;
        if (spCarril != null && spRelleno != null)
        {
            var barra = Img("Barra", vista.transform, spCarril, Color.white); Corte(barra);
            var rb = barra.rectTransform;
            rb.anchorMin = new Vector2(1f, 0f); rb.anchorMax = new Vector2(1f, 1f); rb.pivot = new Vector2(1f, 0.5f);
            rb.offsetMin = new Vector2(-9f, 2f); rb.offsetMax = new Vector2(0f, -2f);
            var zona = new GameObject("Zona", typeof(RectTransform)).GetComponent<RectTransform>();
            zona.SetParent(barra.transform, false); Estirar(zona, 1f);
            var asa = Img("Asa", zona, spRelleno, Color.white); Corte(asa);
            asa.rectTransform.offsetMin = asa.rectTransform.offsetMax = Vector2.zero;
            var sb = barra.gameObject.AddComponent<Scrollbar>();
            sb.direction = Scrollbar.Direction.BottomToTop; sb.handleRect = asa.rectTransform; sb.targetGraphic = asa;
            sr.verticalScrollbar = sb; sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }
        return sr;
    }

    static RawImage Crudo(string nombre, Transform padre)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(RawImage));
        go.transform.SetParent(padre, false);
        Estirar((RectTransform)go.transform, 0f);
        var r = go.GetComponent<RawImage>(); r.raycastTarget = false; r.color = new Color(0.86f, 0.93f, 0.98f);
        return r;
    }

    // fila de zona: orbe de color (o candado), nombre e insignia de registros nuevos
    static RectTransform PlantillaZona(RectTransform padre, Font fuente, Sprite spColor, Sprite icoCandado, Color azulOscuro)
    {
        var fila = Img("PlantillaZona", padre, null, new Color(1f, 1f, 1f, 1f));
        FilaArriba(fila.rectTransform, 36f);
        var b = fila.gameObject.AddComponent<Button>();
        var c = b.colors; c.normalColor = new Color(1f, 1f, 1f, 0f); c.highlightedColor = new Color(0.55f, 0.82f, 1f, 0.35f);
        c.pressedColor = new Color(0.4f, 0.7f, 1f, 0.45f); c.selectedColor = new Color(1f, 1f, 1f, 0f); c.fadeDuration = 0.08f; b.colors = c;
        var orbe = Img("Orbe", fila.transform, spColor, Color.white); orbe.raycastTarget = false;
        Colocar(orbe.rectTransform, new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(24f, 24f));
        var candado = Img("Candado", fila.transform, icoCandado, new Color(0.45f, 0.5f, 0.56f)); candado.raycastTarget = false;
        Colocar(candado.rectTransform, new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(18f, 18f));
        var nombre = Txt("Nombre", fila.transform, "Zona", fuente, 21, azulOscuro, TextAnchor.MiddleLeft);
        Estirar(nombre.rectTransform, 0f); nombre.rectTransform.offsetMin = new Vector2(42f, 0f); nombre.rectTransform.offsetMax = new Vector2(-40f, 0f);
        var nuevos = Img("Nuevos", fila.transform, spColor, new Color(0.62f, 0.95f, 0.2f)); nuevos.raycastTarget = false;
        Colocar(nuevos.rectTransform, new Vector2(1f, 0.5f), new Vector2(-22f, 0f), new Vector2(28f, 28f));
        var tn = Txt("Texto", nuevos.transform, "1", fuente, 17, Color.white, TextAnchor.MiddleCenter); Estirar(tn.rectTransform, 0f); Sombra(tn);
        return fila.rectTransform;
    }

    // fila de álbum (Registros / Mis fotos) con su ícono y cuántos hay
    static RectTransform PlantillaAlbum(RectTransform padre, Font fuente, Sprite icoReg, Sprite icoFotos, Color azulIcono)
    {
        var fila = Img("PlantillaAlbum", padre, null, new Color(1f, 1f, 1f, 0f));
        Corte(fila);
        FilaArriba(fila.rectTransform, 32f);
        var b = fila.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        var luz = Img("Luz", fila.transform, null, new Color(0.55f, 0.82f, 1f, 0f)); luz.raycastTarget = false; Estirar(luz.rectTransform, 0f);
        foreach (var (n, sp) in new[] { ("IcoRegistros", icoReg), ("IcoFotos", icoFotos) })
        {
            var ico = Img(n, fila.transform, sp, azulIcono); ico.raycastTarget = false;
            Colocar(ico.rectTransform, new Vector2(0f, 0.5f), new Vector2(46f, 0f), new Vector2(20f, 20f));
        }
        var nombre = Txt("Nombre", fila.transform, "Registros", fuente, 20, azulIcono, TextAnchor.MiddleLeft);
        Estirar(nombre.rectTransform, 0f); nombre.rectTransform.offsetMin = new Vector2(64f, 0f); nombre.rectTransform.offsetMax = new Vector2(-44f, 0f);
        nombre.fontStyle = FontStyle.Normal;
        var cuenta = Txt("Cuenta", fila.transform, "0", fuente, 18, new Color(0.35f, 0.45f, 0.56f), TextAnchor.MiddleRight);
        Estirar(cuenta.rectTransform, 0f); cuenta.rectTransform.offsetMax = new Vector2(-14f, 0f);
        cuenta.fontStyle = FontStyle.Normal;
        b.targetGraphic = luz;
        b.transition = Selectable.Transition.ColorTint;
        var c = b.colors; c.normalColor = new Color(1f, 1f, 1f, 0f); c.highlightedColor = new Color(1f, 1f, 1f, 0.45f / 1f);
        c.pressedColor = new Color(1f, 1f, 1f, 0.6f); c.selectedColor = new Color(1f, 1f, 1f, 0f); c.fadeDuration = 0.08f; b.colors = c;
        luz.color = new Color(0.55f, 0.82f, 1f, 1f);
        return fila.rectTransform;
    }

    // encabezado de fecha de un grupo de fotos (Picasa): "Martes 9 de diciembre de 2026 · 4 fotos"
    static RectTransform PlantillaFecha(RectTransform padre, Font fuente, Color azulOscuro, Color grisTexto)
    {
        var enc = new GameObject("PlantillaFecha", typeof(RectTransform)).GetComponent<RectTransform>();
        enc.SetParent(padre, false);
        enc.anchorMin = new Vector2(0f, 1f); enc.anchorMax = new Vector2(1f, 1f); enc.pivot = new Vector2(0.5f, 1f);
        enc.sizeDelta = new Vector2(0f, 38f);
        var f = Txt("Fecha", enc, "Fecha", fuente, 22, azulOscuro, TextAnchor.MiddleLeft);
        Estirar(f.rectTransform, 0f); f.rectTransform.offsetMin = new Vector2(18f, 0f);
        var n = Txt("Cuenta", enc, "0 fotos", fuente, 18, grisTexto, TextAnchor.MiddleRight);
        Estirar(n.rectTransform, 0f); n.rectTransform.offsetMax = new Vector2(-18f, 0f); n.fontStyle = FontStyle.Normal;
        var linea = Img("Linea", enc, null, new Color(0.45f, 0.7f, 0.95f, 0.55f)); linea.raycastTarget = false;
        var rl = linea.rectTransform; rl.anchorMin = new Vector2(0f, 0f); rl.anchorMax = new Vector2(1f, 0f); rl.pivot = new Vector2(0.5f, 0f);
        rl.anchoredPosition = Vector2.zero; rl.sizeDelta = new Vector2(-36f, 2f);
        return enc;
    }

    // miniatura: halo, sombra, marco perla con la foto, casilla, "Nuevo", nota y título
    static CeldaAeropedia PlantillaCelda(RectTransform padre, Font fuente, Sprite spMarco, Sprite spMascara, Sprite spSombra, Sprite spColor,
                                         Sprite icoCheck, Sprite icoNota, Sprite spBotonAzul, Color azulOscuro)
    {
        var raiz = Img("PlantillaCelda", padre, null, new Color(1f, 1f, 1f, 0.001f));   // recibe el mouse
        var rr = raiz.rectTransform;
        rr.anchorMin = rr.anchorMax = new Vector2(0f, 1f); rr.pivot = new Vector2(0.5f, 0.5f); rr.sizeDelta = new Vector2(200f, 132f);
        var celda = raiz.gameObject.AddComponent<CeldaAeropedia>();

        var resalte = Img("Resalte", raiz.transform, spMarco, new Color(0.35f, 0.72f, 1f, 0f)); RebanadoCam(resalte); resalte.raycastTarget = false;
        Estirar(resalte.rectTransform, -7f);
        celda.resalte = resalte;
        var marco = Img("Marco", raiz.transform, spMarco, Color.white); RebanadoCam(marco); marco.raycastTarget = false;
        Estirar(marco.rectTransform, 0f);
        var sombra = Img("Sombra", raiz.transform, spSombra, new Color(1f, 1f, 1f, 0.7f)); RebanadoCam(sombra); sombra.raycastTarget = false;
        sombra.transform.SetSiblingIndex(marco.transform.GetSiblingIndex());
        Estirar(sombra.rectTransform, -12f); sombra.rectTransform.offsetMin += new Vector2(3f, -6f); sombra.rectTransform.offsetMax += new Vector2(3f, -6f);
        var ventana = Img("Ventana", marco.transform, spMascara, Color.white); RebanadoCam(ventana); ventana.raycastTarget = false;
        Estirar(ventana.rectTransform, 7f);
        ventana.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        celda.ventanaFoto = ventana.rectTransform;
        celda.foto = Crudo("Foto", ventana.transform);

        var casilla = Img("Casilla", raiz.transform, spColor, Color.white); casilla.raycastTarget = false;
        Colocar(casilla.rectTransform, new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(32f, 32f));
        celda.casilla = casilla;
        var palomita = Img("Palomita", casilla.transform, icoCheck, Color.white); palomita.raycastTarget = false;
        Colocar(palomita.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f));
        celda.palomita = palomita;
        casilla.gameObject.SetActive(false);

        var nuevo = Img("Nuevo", raiz.transform, spBotonAzul, new Color(0.72f, 1f, 0.4f)); Rebanado(nuevo); nuevo.raycastTarget = false;
        Colocar(nuevo.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -16f), new Vector2(68f, 26f));
        var tNuevo = Txt("Texto", nuevo.transform, "Nuevo", fuente, 17, new Color(0.1f, 0.3f, 0.05f), TextAnchor.MiddleCenter); Estirar(tNuevo.rectTransform, 0f);
        celda.nuevo = nuevo.gameObject;

        var iNota = Img("Nota", marco.transform, icoNota, Color.white); iNota.raycastTarget = false;
        Colocar(iNota.rectTransform, new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(26f, 26f));
        celda.iconoNota = iNota.gameObject;

        var t = Txt("Titulo", raiz.transform, "", fuente, 18, azulOscuro, TextAnchor.MiddleCenter);
        t.rectTransform.anchorMin = new Vector2(0f, 0f); t.rectTransform.anchorMax = new Vector2(1f, 0f); t.rectTransform.pivot = new Vector2(0.5f, 0f);
        t.rectTransform.anchoredPosition = Vector2.zero; t.rectTransform.sizeDelta = new Vector2(0f, 28f);
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
        t.resizeTextForBestFit = true; t.resizeTextMinSize = 12; t.resizeTextMaxSize = 18;
        celda.titulo = t;
        return celda;
    }

    // ---------- utilidades de colocación ----------
    static void Caja(RectTransform rt, float izq, float abajo, float der, float arriba)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(izq, abajo); rt.offsetMax = new Vector2(-der, -arriba);
    }

    // columna a la izquierda (o a la derecha) de alto completo
    static void CajaLateral(RectTransform rt, bool izquierda, float margen, float ancho, float abajo, float arriba)
    {
        float x = izquierda ? 0f : 1f;
        rt.anchorMin = new Vector2(x, 0f); rt.anchorMax = new Vector2(x, 1f); rt.pivot = new Vector2(x, 0.5f);
        rt.offsetMin = new Vector2(izquierda ? margen : -margen - ancho, abajo);
        rt.offsetMax = new Vector2(izquierda ? margen + ancho : -margen, -arriba);
    }

    // caja anclada arriba a la izquierda: x, y (borde de arriba), ancho y alto
    static void Arriba(RectTransform rt, float x, float y, float ancho, float alto)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(ancho, alto);
    }

    // fila a lo ancho del padre, pegada arriba (la posición Y la pone AeropediaHUD)
    static void FilaArriba(RectTransform rt, float alto)
    {
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(6f, -alto); rt.offsetMax = new Vector2(-6f, 0f);
        rt.sizeDelta = new Vector2(-12f, alto);
    }
}

/// <summary>Si el HUD guardado no tiene la Aeropedia actual, lo vuelve a armar solo al abrir Unity.</summary>
[InitializeOnLoad]
static class ActualizarHUDAeropedia
{
    static ActualizarHUDAeropedia() { EditorApplication.update += Revisar; }

    static void Revisar()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        EditorApplication.update -= Revisar;
        var hud = AssetDatabase.LoadAssetAtPath<GameObject>(CrearHUDJugador.RutaPrefab);
        if (hud == null) return;
        var a = hud.GetComponent<AeropediaHUD>();
        if (a != null && a.versionUI >= CrearHUDJugador.VersionUIAeropedia && a.interfaz != null && a.prefabAeropedia != null) return;
        Debug.Log("[Aeropedia] El HUD no tiene la ventana de la Aeropedia actual: lo vuelvo a crear.");
        try { CrearHUDJugador.Crear(); }
        catch (System.Exception e) { Debug.LogError("[Aeropedia] No se pudo rearmar el HUD: " + e); }
    }
}

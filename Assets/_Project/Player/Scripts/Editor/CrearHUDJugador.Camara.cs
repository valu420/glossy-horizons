// HU-45 (épica E11 · Cámara fotográfica): arma el orbe "Cámara" del HUD y la interfaz del modo cámara.
// Parte de CrearHUDJugador (menú Glossy Horizons > Crear HUD del jugador).
// Estética: cámara digital de los 2000 + Frutiger Aero. Los sprites los genera ArteFuente/UI/camara_ui_sprites.py
// (Player/UI/Sprites/Camara). La lógica está en ModoCamaraHUD (Player/Scripts/Camara).
//
//   ModoCamara (pantalla completa, CanvasGroup)
//   ├ Cortina          negro del obturador al entrar
//   ├ Visor            esquinas, cuadrícula de tercios y retícula de enfoque
//   ├ BarraSuperior    [● MODO CÁMARA  pila  x1.0]      "Glossy Cam"      (X salir)
//   │                  debajo de "Glossy Cam": barra de zoom W ━━●── T (HU-47)
//   ├ PanelBotones     panel de vidrio a la derecha: Tomar foto (orbe lima) · Acercar · Alejar · Marcos
//   ├ BarraInferior    fecha naranja (abajo a la izquierda) y ayuda de controles (abajo al centro)
//   ├ Marco            HU-48: marco elegido encima de la vista (a pantalla completa, debajo de todo)
//   ├ PanelMarcos      HU-48: panel de vidrio abajo con las miniaturas de los marcos
//   ├ PreviaFotos      HU-46: montón de fotos recién tomadas (tarjetas con marco perla) + "¡Foto guardada!"
//   ├ AvisoCentro      mensajes cortos
//   └ Destello         HU-46: blanco del flash al tomar una foto
using GlossyHorizons.Core.EditorTools;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

public static partial class CrearHUDJugador
{
    /// <summary>Súbelo cada vez que cambie la interfaz de cámara: el HUD se rearma solo al abrir Unity.</summary>
    public const int VersionUICamara = 7;   // 2: HU-46 destello y tarjeta · 3: marco perla, montón de fotos y sonido · 4: HU-47 zoom · 5: HU-48 marcos · 6: botones lima

    static readonly Color NaranjaFecha = new Color(1f, 0.58f, 0.12f);

    static void CrearModoCamara(Transform hud, Font fuente, Sprite spBurbuja, Sprite spPersonaje, Sprite spBrillo, Vector2 posOrbe)
    {
        Sprite C(string n, float borde = 0f) => CargarSprite("Camara/T_Cam_" + n + ".png", Vector4.one * borde, borde == 0f);
        var spOrbeLima = C("OrbeLima"); var spOrbeAqua = C("OrbeAqua");
        var icoFoto = C("IcoDisparo"); var icoMas = C("IcoZoomMas"); var icoMenos = C("IcoZoomMenos");
        var icoMarcos = C("IcoMarcos"); var icoSalir = C("IcoSalir");
        var spPanel = C("Panel", 64f); var spPildora = C("Pildora", 28f);
        var spEsquina = C("Esquina"); var spReticula = C("Reticula"); var spBateria = C("Bateria"); var spPunto = C("Punto");

        var control = hud.gameObject.AddComponent<ModoCamaraHUD>();
        control.versionUI = VersionUICamara;
        control.sonidoAntesDeHablar = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Player/Audio/Aeropedia/AntesDeHablar.mp3");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CamaraBotBuilder.RutaPrefab);
        if (prefab == null) prefab = CamaraBotBuilder.CrearPrefab();
        control.prefabCamaraMano = prefab;

        // ---------- Orbe del HUD ----------
        var orbe = Orbe("BotonCamara", hud, spBurbuja, spPersonaje, spBrillo, posOrbe);
        UnityEventTools.AddPersistentListener(orbe.onClick, control.Alternar);
        control.avisoNoSePuede = AvisoFlotante(orbe.transform, "¡Aquí no puedes usar la cámara!", fuente);

        // ---------- Interfaz ----------
        var raiz = new GameObject("ModoCamara", typeof(RectTransform));
        raiz.transform.SetParent(hud, false);
        Estirar((RectTransform)raiz.transform, 0f);
        control.interfaz = raiz;
        control.grupo = raiz.AddComponent<CanvasGroup>();

        var cortina = Img("Cortina", raiz.transform, null, new Color(0f, 0f, 0f, 0f));
        Estirar(cortina.rectTransform, 0f); cortina.raycastTarget = false;
        control.cortina = cortina;

        // Visor: cuadrícula de tercios, esquinas y retícula
        var visor = new GameObject("Visor", typeof(RectTransform));
        visor.transform.SetParent(raiz.transform, false);
        Estirar((RectTransform)visor.transform, 0f);
        control.visor = (RectTransform)visor.transform;
        for (int i = 1; i <= 2; i++)
        {
            var v = Img("TercioV" + i, visor.transform, null, new Color(1f, 1f, 1f, 0.16f)); v.raycastTarget = false;
            var rv = v.rectTransform; rv.anchorMin = new Vector2(i / 3f, 0f); rv.anchorMax = new Vector2(i / 3f, 1f);
            rv.sizeDelta = new Vector2(2f, -160f); rv.anchoredPosition = Vector2.zero;
            var h = Img("TercioH" + i, visor.transform, null, new Color(1f, 1f, 1f, 0.16f)); h.raycastTarget = false;
            var rh = h.rectTransform; rh.anchorMin = new Vector2(0f, i / 3f); rh.anchorMax = new Vector2(1f, i / 3f);
            rh.sizeDelta = new Vector2(-160f, 2f); rh.anchoredPosition = Vector2.zero;
        }
        const float Margen = 60f, TamEsq = 120f;
        Vector2[] anclas = { new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(1f, 0f) };
        foreach (var an in anclas)
        {
            var e = Img("Esquina", visor.transform, spEsquina, new Color(1f, 1f, 1f, 0.9f)); e.raycastTarget = false;
            var re = e.rectTransform;
            re.anchorMin = re.anchorMax = an; re.pivot = new Vector2(0.5f, 0.5f);
            float sx = an.x < 0.5f ? 1f : -1f, sy = an.y > 0.5f ? 1f : -1f;
            re.anchoredPosition = new Vector2(sx * (Margen + TamEsq / 2f), -sy * (Margen + TamEsq / 2f));
            re.sizeDelta = Vector2.one * TamEsq;
            re.localScale = new Vector3(sx, sy, 1f);        // la "L" mira hacia su esquina
        }
        var ret = Img("Reticula", visor.transform, spReticula, new Color(1f, 1f, 1f, 0.85f)); ret.raycastTarget = false;
        Colocar(ret.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(190f, 190f));

        // ---------- Barra superior ----------
        var sup = new GameObject("BarraSuperior", typeof(RectTransform));
        sup.transform.SetParent(raiz.transform, false);
        var rs = (RectTransform)sup.transform;
        rs.anchorMin = new Vector2(0f, 1f); rs.anchorMax = new Vector2(1f, 1f); rs.pivot = new Vector2(0.5f, 1f);
        rs.sizeDelta = new Vector2(0f, 150f); rs.anchoredPosition = Vector2.zero;
        control.barraSuperior = rs;

        var pild = Img("Estado", sup.transform, spPildora, Color.white); RebanadoCam(pild); pild.raycastTarget = false;
        pild.rectTransform.anchorMin = pild.rectTransform.anchorMax = new Vector2(0f, 1f);
        pild.rectTransform.pivot = new Vector2(0f, 0.5f);
        pild.rectTransform.anchoredPosition = new Vector2(Margen + 30f, -Margen - 30f);
        pild.rectTransform.sizeDelta = new Vector2(470f, 60f);
        var rec = Img("PuntoRec", pild.transform, spPunto, new Color(1f, 0.25f, 0.3f)); rec.raycastTarget = false;
        Colocar(rec.rectTransform, new Vector2(0f, 0.5f), new Vector2(34f, 0f), new Vector2(22f, 22f));
        control.puntoRec = rec;
        var modo = Txt("Modo", pild.transform, "MODO CÁMARA", fuente, 24, Color.white, TextAnchor.MiddleLeft);
        Colocar(modo.rectTransform, new Vector2(0f, 0.5f), new Vector2(56f + 110f, 0f), new Vector2(220f, 40f)); Sombra(modo);
        var pila = Img("Pila", pild.transform, spBateria, Color.white); pila.raycastTarget = false;
        Colocar(pila.rectTransform, new Vector2(0f, 0.5f), new Vector2(330f, 0f), new Vector2(64f, 32f));
        var zoom = Txt("Zoom", pild.transform, "x1.0", fuente, 24, new Color(0.85f, 1f, 0.45f), TextAnchor.MiddleLeft);
        Colocar(zoom.rectTransform, new Vector2(0f, 0.5f), new Vector2(375f + 40f, 0f), new Vector2(80f, 40f)); Sombra(zoom);
        control.textoZoom = zoom;

        var marca = Txt("Marca", sup.transform, "Glossy Cam", fuente, 34, Color.white, TextAnchor.MiddleCenter);
        Colocar(marca.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -Margen - 30f), new Vector2(420f, 50f));
        marca.fontStyle = FontStyle.BoldAndItalic;
        Resplandor(marca, new Color(0.02f, 0.2f, 0.4f, 0.6f));

        // HU-47: barra de zoom "W ━━●── T" (aparece mientras se hace zoom; la anima ZoomCamara)
        var zoomCam = hud.gameObject.AddComponent<ZoomCamara>();
        var barraZoom = Img("BarraZoom", sup.transform, spPildora, Color.white); RebanadoCam(barraZoom); barraZoom.raycastTarget = false;
        Colocar(barraZoom.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -Margen - 92f), new Vector2(440f, 46f));
        var grupoZoom = barraZoom.gameObject.AddComponent<CanvasGroup>(); grupoZoom.blocksRaycasts = false; grupoZoom.alpha = 0f;
        var gran = Txt("W", barraZoom.transform, "W", fuente, 24, Color.white, TextAnchor.MiddleCenter);
        Colocar(gran.rectTransform, new Vector2(0f, 0.5f), new Vector2(34f, 0f), new Vector2(40f, 40f)); Sombra(gran);
        var tele = Txt("T", barraZoom.transform, "T", fuente, 24, Color.white, TextAnchor.MiddleCenter);
        Colocar(tele.rectTransform, new Vector2(1f, 0.5f), new Vector2(-34f, 0f), new Vector2(40f, 40f)); Sombra(tele);
        var riel = Img("Riel", barraZoom.transform, null, new Color(1f, 1f, 1f, 0.35f)); riel.raycastTarget = false;
        Colocar(riel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320f, 6f));
        var relleno = Img("Relleno", riel.transform, null, new Color(0.72f, 1f, 0.25f)); relleno.raycastTarget = false;
        var rr = relleno.rectTransform; rr.anchorMin = rr.anchorMax = new Vector2(0f, 0.5f); rr.pivot = new Vector2(0f, 0.5f);
        rr.anchoredPosition = Vector2.zero; rr.sizeDelta = new Vector2(0f, 6f);
        var perilla = Img("Perilla", riel.transform, spPunto, Color.white); perilla.raycastTarget = false;
        var rpe = perilla.rectTransform; rpe.anchorMin = rpe.anchorMax = new Vector2(0f, 0.5f); rpe.pivot = new Vector2(0.5f, 0.5f);
        rpe.anchoredPosition = Vector2.zero; rpe.sizeDelta = new Vector2(22f, 22f);
        zoomCam.barra = grupoZoom;
        zoomCam.riel = riel.rectTransform;
        zoomCam.relleno = rr;
        zoomCam.perilla = rpe;
        zoomCam.sonidoMotor = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Player/Audio/Camara/MotorZoom.wav");

        var salir = BotonCamara("BotonSalir", sup.transform, spOrbeAqua, icoSalir, spBrillo, 84f, 0.42f, null, fuente);
        var rSal = (RectTransform)salir.transform;
        rSal.anchorMin = rSal.anchorMax = new Vector2(1f, 1f);
        rSal.anchoredPosition = new Vector2(-Margen - 50f, -Margen - 30f);
        control.botonSalir = salir;

        // ---------- Panel de botones (derecha), como los botones lima de la CamaraBot ----------
        const float AnchoP = 230f, AltoP = 720f;
        var panel = Img("PanelBotones", raiz.transform, spPanel, Color.white); RebanadoCam(panel);
        var rp = panel.rectTransform;
        rp.anchorMin = rp.anchorMax = new Vector2(1f, 0.5f); rp.pivot = new Vector2(0.5f, 0.5f);
        rp.anchoredPosition = new Vector2(-Margen - 40f - AnchoP / 2f, 0f); rp.sizeDelta = new Vector2(AnchoP, AltoP);
        control.panelBotones = rp;
        control.botonFoto = BotonEnPanel("BotonFoto", panel.transform, spOrbeLima, icoFoto, spBrillo, 156f, "Tomar foto", 250f, fuente);
        control.botonAcercar = BotonEnPanel("BotonAcercar", panel.transform, spOrbeLima, icoMas, spBrillo, 108f, "Acercar", 70f, fuente);
        control.botonAlejar = BotonEnPanel("BotonAlejar", panel.transform, spOrbeLima, icoMenos, spBrillo, 108f, "Alejar", -90f, fuente);
        control.botonMarcos = BotonEnPanel("BotonMarcos", panel.transform, spOrbeLima, icoMarcos, spBrillo, 108f, "Marcos", -250f, fuente);

        // ---------- Barra inferior: fecha naranja y ayuda ----------
        var inf = new GameObject("BarraInferior", typeof(RectTransform));
        inf.transform.SetParent(raiz.transform, false);
        var ri = (RectTransform)inf.transform;
        ri.anchorMin = new Vector2(0f, 0f); ri.anchorMax = new Vector2(1f, 0f); ri.pivot = new Vector2(0.5f, 0f);
        ri.sizeDelta = new Vector2(0f, 150f); ri.anchoredPosition = Vector2.zero;
        control.barraInferior = ri;

        var fecha = Txt("Fecha", inf.transform, "08  12  2026   12:00", fuente, 36, NaranjaFecha, TextAnchor.MiddleLeft);
        fecha.fontStyle = FontStyle.Bold;
        fecha.rectTransform.anchorMin = fecha.rectTransform.anchorMax = new Vector2(0f, 0f);
        fecha.rectTransform.pivot = new Vector2(0f, 0.5f);
        fecha.rectTransform.anchoredPosition = new Vector2(Margen + 40f, Margen + 34f);
        fecha.rectTransform.sizeDelta = new Vector2(520f, 50f);
        var brilloFecha = fecha.gameObject.AddComponent<Outline>();
        brilloFecha.effectColor = new Color(0.55f, 0.18f, 0f, 0.55f); brilloFecha.effectDistance = new Vector2(1.5f, -1.5f);
        control.textoFecha = fecha;

        var ayudaFondo = Img("Ayuda", inf.transform, spPildora, Color.white); RebanadoCam(ayudaFondo); ayudaFondo.raycastTarget = false;
        Colocar(ayudaFondo.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, Margen + 4f), new Vector2(1060f, 52f));
        var ayuda = Txt("Texto", ayudaFondo.transform, "", fuente, 20, Color.white, TextAnchor.MiddleCenter);
        Estirar(ayuda.rectTransform, 0f); Sombra(ayuda);
        control.textoAyuda = ayuda;

        // ---------- Aviso en el centro ----------
        var aviso = Txt("AvisoCentro", raiz.transform, "", fuente, 30, Color.white, TextAnchor.MiddleCenter);
        Colocar(aviso.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(900f, 50f));
        var contorno = aviso.gameObject.AddComponent<Outline>();
        contorno.effectColor = AzulMarino; contorno.effectDistance = new Vector2(2f, -2f);
        var avisoComp = aviso.gameObject.AddComponent<BotonProximamente>();
        avisoComp.aviso = aviso; avisoComp.mostrarAlHacerClic = false; avisoComp.duracion = 1.8f;
        control.avisoCentro = avisoComp;
        control.textoAvisoCentro = aviso;

        // ---------- HU-46: montón de fotos recién tomadas (lo anima DisparoCamara) ----------
        // Tarjeta = sombra + marco perla + ventana redondeada (máscara) con la foto. El marco y la ventana
        // comparten el mismo rectángulo: la ventana va GrosorMarcoFoto hacia adentro y su radio coincide con
        // el radio interior del marco (ver ArteFuente/UI/camara_ui_sprites.py), así la foto queda justa.
        const float GrosorMarcoFoto = 10f;
        var disparo = hud.gameObject.AddComponent<DisparoCamara>();
        var previa = new GameObject("PreviaFotos", typeof(RectTransform));
        previa.transform.SetParent(raiz.transform, false);
        Estirar((RectTransform)previa.transform, 0f);
        previa.transform.SetSiblingIndex(aviso.transform.GetSiblingIndex());   // debajo del aviso del centro

        var tarjeta = new GameObject("PlantillaTarjeta", typeof(RectTransform), typeof(CanvasGroup));
        tarjeta.transform.SetParent(previa.transform, false);
        Colocar((RectTransform)tarjeta.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 495f));
        tarjeta.GetComponent<CanvasGroup>().blocksRaycasts = false;
        var sombra = Img("Sombra", tarjeta.transform, C("FotoSombra", 40f), Color.white); RebanadoCam(sombra); sombra.raycastTarget = false;
        Estirar(sombra.rectTransform, -24f);
        sombra.rectTransform.offsetMin += new Vector2(5f, -9f); sombra.rectTransform.offsetMax += new Vector2(5f, -9f);
        var marcoFoto = Img("Marco", tarjeta.transform, C("FotoMarco", 32f), Color.white); RebanadoCam(marcoFoto); marcoFoto.raycastTarget = false;
        Estirar(marcoFoto.rectTransform, 0f);
        var ventana = Img("Ventana", tarjeta.transform, C("FotoMascara", 20f), Color.white); RebanadoCam(ventana); ventana.raycastTarget = false;
        Estirar(ventana.rectTransform, GrosorMarcoFoto);
        ventana.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        var fotoGo = new GameObject("Foto", typeof(RectTransform), typeof(RawImage));
        fotoGo.transform.SetParent(ventana.transform, false);
        Estirar((RectTransform)fotoGo.transform, 0f);
        fotoGo.GetComponent<RawImage>().raycastTarget = false;
        tarjeta.SetActive(false);

        var etiqueta = Img("Etiqueta", previa.transform, spPildora, Color.white); RebanadoCam(etiqueta); etiqueta.raycastTarget = false;
        Colocar(etiqueta.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(330f, 50f));
        var check = Img("Punto", etiqueta.transform, spPunto, new Color(0.62f, 1f, 0.2f)); check.raycastTarget = false;
        Colocar(check.rectTransform, new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(20f, 20f));
        var textoGuardada = Txt("Texto", etiqueta.transform, "¡Foto guardada!", fuente, 24, Color.white, TextAnchor.MiddleCenter);
        Colocar(textoGuardada.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(14f, 0f), new Vector2(280f, 40f)); Sombra(textoGuardada);
        textoGuardada.resizeTextForBestFit = true; textoGuardada.resizeTextMinSize = 16; textoGuardada.resizeTextMaxSize = 24;

        disparo.contenedor = (RectTransform)previa.transform;
        disparo.plantillaTarjeta = (RectTransform)tarjeta.transform;
        disparo.etiqueta = etiqueta.rectTransform;
        disparo.texto = textoGuardada;
        disparo.sonidoDisparo = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Player/Audio/Camara/Obturador.wav");

        CrearPanelMarcos(hud, raiz.transform, fuente, spPanel, spPildora, C("FotoMarco", 32f), C("FotoMascara", 20f), aviso.transform);

        var destello = Img("Destello", raiz.transform, null, new Color(1f, 1f, 1f, 0f));
        Estirar(destello.rectTransform, 0f); destello.raycastTarget = false;
        disparo.destello = destello;

        orbe.GetComponent<BotonOrbeVista>().ventana = raiz;
        raiz.SetActive(false);   // empieza oculta
    }

    // ---------- HU-48: marcos fotográficos ----------
    const string CarpetaMarcos = "Assets/_Project/Player/UI/Marcos/";
    static readonly string[,] Marcos =
    {
        { "Sin marco", "" },
        { "Vidrio Aero", "T_Marco_Vidrio" },
        { "Burbujas", "T_Marco_Burbujas" },
        { "Aurora", "T_Marco_Aurora" },
        { "Primavera", "T_Marco_Primavera" },
        { "Vector Y2K", "T_Marco_Vector" },
        { "Dark Aero", "T_Marco_DarkAero" },
        { "Frutiger Evil", "T_Marco_Evil" },
    };

    static Texture2D CargarMarco(string archivo)
    {
        string ruta = CarpetaMarcos + archivo + ".png";
        var imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (imp == null) { AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceSynchronousImport); imp = AssetImporter.GetAtPath(ruta) as TextureImporter; }
        if (imp == null) { Debug.LogWarning("[Cámara] Falta el marco " + ruta + " (python ArteFuente/UI/marcos_camara.py)"); return null; }
        if (imp.textureType != TextureImporterType.Default || imp.mipmapEnabled || !imp.alphaIsTransparency
            || imp.maxTextureSize != 2048 || imp.npotScale != TextureImporterNPOTScale.None || imp.wrapMode != TextureWrapMode.Clamp)
        {
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    static void CrearPanelMarcos(Transform hud, Transform raiz, Font fuente, Sprite spPanel, Sprite spPildora, Sprite spMarcoFoto,
                                 Sprite spMascara, Transform aviso)
    {
        var control = hud.gameObject.AddComponent<MarcosCamara>();
        int n = Marcos.GetLength(0);
        control.marcos = new Texture2D[n];
        control.nombres = new string[n];
        for (int i = 0; i < n; i++)
        {
            control.nombres[i] = Marcos[i, 0];
            control.marcos[i] = string.IsNullOrEmpty(Marcos[i, 1]) ? null : CargarMarco(Marcos[i, 1]);
        }
        var muestra = CargarMarco("T_Marco_Muestra");

        // marco encima de la vista, debajo de toda la interfaz
        var sup = new GameObject("Marco", typeof(RectTransform), typeof(RawImage));
        sup.transform.SetParent(raiz, false);
        sup.transform.SetSiblingIndex(0);
        Estirar((RectTransform)sup.transform, 0f);
        control.superposicion = sup.GetComponent<RawImage>();
        control.superposicion.raycastTarget = false;
        control.superposicion.color = new Color(1f, 1f, 1f, 0f);

        // panel de vidrio abajo
        const float Tarjeta = 150f, AltoMini = 84f;
        float anchoPanel = n * (Tarjeta + 10f) + 70f;
        var panel = Img("PanelMarcos", raiz, spPanel, Color.white); RebanadoCam(panel);
        var rp = panel.rectTransform;
        rp.anchorMin = rp.anchorMax = new Vector2(0.5f, 0f); rp.pivot = new Vector2(0.5f, 0f);
        rp.anchoredPosition = new Vector2(-110f, 168f); rp.sizeDelta = new Vector2(anchoPanel, 250f);   // corrido a la izquierda: no tapa el panel de botones
        panel.transform.SetSiblingIndex(aviso.GetSiblingIndex());
        control.panel = rp;
        control.grupoPanel = panel.gameObject.AddComponent<CanvasGroup>();

        var titulo = Txt("Titulo", panel.transform, "Marco:  Sin marco", fuente, 26, Color.white, TextAnchor.MiddleLeft);
        titulo.rectTransform.anchorMin = titulo.rectTransform.anchorMax = new Vector2(0f, 1f);
        titulo.rectTransform.pivot = new Vector2(0f, 1f);
        titulo.rectTransform.anchoredPosition = new Vector2(38f, -16f); titulo.rectTransform.sizeDelta = new Vector2(520f, 40f);
        Resplandor(titulo, new Color(0.02f, 0.2f, 0.4f, 0.6f));
        control.textoNombre = titulo;
        var ayudaFondo = Img("Ayuda", panel.transform, spPildora, Color.white); RebanadoCam(ayudaFondo); ayudaFondo.raycastTarget = false;
        ayudaFondo.rectTransform.anchorMin = ayudaFondo.rectTransform.anchorMax = new Vector2(1f, 1f);
        ayudaFondo.rectTransform.pivot = new Vector2(1f, 1f);
        ayudaFondo.rectTransform.anchoredPosition = new Vector2(-30f, -16f); ayudaFondo.rectTransform.sizeDelta = new Vector2(440f, 40f);
        var ayuda = Txt("Texto", ayudaFondo.transform, "Clic o flechas  elegir      R  cerrar", fuente, 18, Color.white, TextAnchor.MiddleCenter);
        Estirar(ayuda.rectTransform, 0f); Sombra(ayuda);
        control.textoAyuda = ayuda;

        control.opciones = new Button[n];
        control.anillos = new RectTransform[n];
        for (int i = 0; i < n; i++)
        {
            float x = -anchoPanel / 2f + 35f + (Tarjeta + 10f) * (i + 0.5f);
            var raizT = Img("Marco_" + i, panel.transform, null, new Color(1f, 1f, 1f, 0f));
            Colocar(raizT.rectTransform, new Vector2(0.5f, 0f), new Vector2(x, 112f), new Vector2(Tarjeta, AltoMini + 46f));
            var b = raizT.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            control.opciones[i] = b;

            var anillo = Img("Anillo", raizT.transform, spMarcoFoto, new Color(0.72f, 1f, 0.25f, 0f)); RebanadoCam(anillo); anillo.raycastTarget = false;
            Colocar(anillo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -AltoMini / 2f + 4f), new Vector2(Tarjeta + 14f, AltoMini + 14f));
            control.anillos[i] = anillo.rectTransform;
            var marcoMini = Img("Mini", raizT.transform, spMarcoFoto, Color.white); RebanadoCam(marcoMini); marcoMini.raycastTarget = false;
            Colocar(marcoMini.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -AltoMini / 2f + 4f), new Vector2(Tarjeta, AltoMini));
            var ventana = Img("Ventana", marcoMini.transform, spMascara, Color.white); RebanadoCam(ventana); ventana.raycastTarget = false;
            Estirar(ventana.rectTransform, 5f);
            ventana.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var fondo = new GameObject("Muestra", typeof(RectTransform), typeof(RawImage));
            fondo.transform.SetParent(ventana.transform, false);
            Estirar((RectTransform)fondo.transform, 0f);
            fondo.GetComponent<RawImage>().texture = muestra; fondo.GetComponent<RawImage>().raycastTarget = false;
            if (control.marcos[i] != null)
            {
                var vista = new GameObject("Vista", typeof(RectTransform), typeof(RawImage));
                vista.transform.SetParent(ventana.transform, false);
                Estirar((RectTransform)vista.transform, 0f);
                vista.GetComponent<RawImage>().texture = control.marcos[i]; vista.GetComponent<RawImage>().raycastTarget = false;
            }
            else
            {
                // "sin marco": una rayita diagonal sobre la muestra
                var raya = Img("Raya", ventana.transform, null, new Color(1f, 0.35f, 0.4f, 0.9f)); raya.raycastTarget = false;
                Colocar(raya.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130f, 6f));
                raya.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 30f);
            }
            var nombre = Txt("Nombre", raizT.transform, Marcos[i, 0], fuente, 19, Color.white, TextAnchor.MiddleCenter);
            Colocar(nombre.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(Tarjeta + 10f, 30f));
            Sombra(nombre);
            nombre.resizeTextForBestFit = true; nombre.resizeTextMinSize = 13; nombre.resizeTextMaxSize = 19;
        }
        panel.gameObject.SetActive(false);
    }

    // Botón redondo de vidrio: zona de clic + brillo + Contenido (burbuja + ícono, se "hunde" al pulsarlo)
    static Button BotonCamara(string nombre, Transform padre, Sprite spOrbe, Sprite spIcono, Sprite spBrillo, float tam,
                              float tamIcono, string etiqueta, Font fuente)
    {
        var raiz = Img(nombre, padre, null, new Color(1f, 1f, 1f, 0f));
        Colocar(raiz.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(tam, tam));
        var b = raiz.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        var brillo = Img("Brillo", raiz.transform, spBrillo, new Color(1f, 1f, 1f, 0f)); brillo.raycastTarget = false;
        Colocar(brillo.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * tam * 1.45f);
        var contenido = new GameObject("Contenido", typeof(RectTransform));
        contenido.transform.SetParent(raiz.transform, false);
        Estirar((RectTransform)contenido.transform, 0f);
        var burbuja = Img("Burbuja", contenido.transform, spOrbe, Color.white); burbuja.raycastTarget = false;
        Colocar(burbuja.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * tam);
        var icono = Img("Icono", contenido.transform, spIcono, Color.white); icono.raycastTarget = false;
        Colocar(icono.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * tam * tamIcono);
        var vista = raiz.gameObject.AddComponent<BotonOrbeVista>();
        vista.brillo = brillo; vista.personaje = icono.rectTransform; vista.escalaPersonaje = 1.12f;
        if (!string.IsNullOrEmpty(etiqueta))
        {
            var t = Txt("Etiqueta", raiz.transform, etiqueta, fuente, 22, Color.white, TextAnchor.MiddleCenter);
            Colocar(t.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -20f), new Vector2(200f, 32f));
            Resplandor(t, new Color(0.02f, 0.2f, 0.4f, 0.6f));
        }
        return b;
    }

    static Button BotonEnPanel(string nombre, Transform panel, Sprite spOrbe, Sprite spIcono, Sprite spBrillo, float tam,
                               string etiqueta, float y, Font fuente)
    {
        var b = BotonCamara(nombre, panel, spOrbe, spIcono, spBrillo, tam, 0.5f, etiqueta, fuente);
        ((RectTransform)b.transform).anchoredPosition = new Vector2(0f, y);
        return b;
    }

    // Los sprites de la cámara están a tamaño real (no al doble como los de Vista)
    static void RebanadoCam(Image img)
    {
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1f;
    }
}

/// <summary>
/// Si el HUD guardado no tiene el modo cámara (o es de una versión anterior), lo vuelve a armar solo al abrir Unity.
/// </summary>
[InitializeOnLoad]
static class ActualizarHUDCamara
{
    static ActualizarHUDCamara() { EditorApplication.update += Revisar; }

    static void Revisar()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        EditorApplication.update -= Revisar;
        var hud = AssetDatabase.LoadAssetAtPath<GameObject>(CrearHUDJugador.RutaPrefab);
        if (hud == null) return;
        var c = hud.GetComponent<ModoCamaraHUD>();
        if (c != null && c.versionUI >= CrearHUDJugador.VersionUICamara && c.interfaz != null) return;
        Debug.Log("[Cámara] El HUD no tiene la interfaz del modo cámara actual: lo vuelvo a crear.");
        try { CrearHUDJugador.Crear(); }
        catch (System.Exception e) { Debug.LogError("[Cámara] No se pudo rearmar el HUD: " + e); }
    }
}

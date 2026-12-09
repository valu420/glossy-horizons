// Épica E12 · Aeropedia interactiva: la ventana de la Aeropedia (va en el Canvas del HUD, la arma CrearHUDJugador.Aeropedia).
//
// Abrir (orbe "Aeropedia" del HUD, tecla I o botón Select del mando), HU-49:
//   1. la vista se acerca por detrás del hombro del personaje (CamaraJugador.ModoAeropedia)
//   2. el personaje saca la Aeropedia cerrada y la levanta (AeropediaEnManos, misma pose que la cámara)
//   3. las agarraderas se separan, la pantalla se enciende, el HelperBot "carga" (puntitos) y sonríe
//   4. la vista entra a la pantalla y la ventana sale de ella (misma proporción que la pantalla del aparato); el juego se pausa
// Cerrar (botón rojo, I, Esc o B): la ventana vuelve a la pantalla, el bot guiña, la Aeropedia se cierra y se guarda.
//
// La ventana combina la interfaz del juego (vidrio Aero de Personalización / Emotes / Música) con los visores de fotos de los 2000:
//   - iPhoto:                secciones a la izquierda: cada zona con "Registros" y "Mis fotos", más "Mis fotos" (todas) y
//                            "Recompensas" (HU-49 CA2, HU-54)
//   - Picasa:                miniaturas agrupadas por fecha y la bandeja con las fotos elegidas y sus botones Agregar nota,
//                            Guardar en el dispositivo y Borrar (HU-56, HU-57, HU-58)
//   - Windows Photo Gallery: panel de información (con la nota), deslizador del tamaño de las miniaturas, barra de abajo con
//                            el botón redondo grande (presentación), anterior, siguiente, ampliar y eliminar, y ventanas de
//                            confirmación de vidrio (HU-49 CA3)
// Además: entradas "???" con pista y progreso por zona (HU-55), portada de los momentos (HU-53), visor en grande con
// presentación, buscador (también por notas), teclado y mando (HU-49 CA5), aviso "¡Registro nuevo guardado en la Aeropedia!"
// con sonido que abre la entrada (HU-50), aviso "¡Buen momento para tomar una foto!" (HU-52) e insignia sobre el orbe.
// Los datos los guarda RegistroAeropedia; las entradas las define el equipo (EntradaAeropedia).
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using UnityEngine.UI;

public class AeropediaHUD : MonoBehaviour
{
    /// <summary>Súbela al cambiar la interfaz: el HUD se rearma solo al abrir Unity (ver CrearHUDJugador.Aeropedia).</summary>
    public int versionUI;

    [Header("Ventana (la arma CrearHUDJugador)")]
    public GameObject interfaz;
    public CanvasGroup grupo;
    public RectTransform ventana;
    public GameObject prefabAeropedia;            // Core/Prefabs/Aeropedia.prefab
    public Text textoRuta, textoCentro, textoCuenta, textoEstado, textoVacio;
    public InputField buscar;
    public Button botonCerrar, botonSeleccionar, botonTodo, botonPresentacion;
    public GameObject encendidoSeleccionar;
    public BarraAero barraTamano;

    [Header("Secciones (columna de la izquierda)")]
    public RectTransform contenedorZonas;
    public RectTransform plantillaZona, plantillaAlbum;
    public Sprite filaSeleccionada;
    public Sprite icoCandado, icoTodas, icoRecompensas;
    public Text textoProgreso;

    [Header("Cuadrícula")]
    public ScrollRect scroll;
    public RectTransform contenido;
    public CeldaAeropedia plantillaCelda;
    public RectTransform plantillaFecha;
    public Sprite siluetaImagen, siluetaMariposa, siluetaMomento, siluetaTrofeo, trofeo;

    [Header("Información (derecha)")]
    public RawImage previa;
    public Text detTitulo, detDatos, detTexto, detNota;
    public ScrollRect scrollDetalle;              // el texto largo se puede bajar
    public GameObject detNotaGrupo;
    public Button botonNotaDetalle, botonPortada;

    [Header("Barra de abajo (Windows Photo Gallery)")]
    public Button botonAnterior, botonCentral, botonSiguiente, botonAmpliar, botonEliminar;
    public Image iconoCentral;

    [Header("Bandeja (Picasa)")]
    public CanvasGroup grupoBandeja;
    public RectTransform bandeja;
    public RectTransform contenedorMinis;
    public RawImage plantillaMini;
    public Text textoSeleccion, textoMas;
    public Button botonNota, botonGuardar, botonBorrar, botonQuitar;

    [Header("Visor en grande")]
    public GameObject visor;
    public RectTransform areaVisor;
    public RawImage visorFoto;
    public Text visorTitulo, visorDatos, visorTexto, visorContador;
    public ScrollRect scrollVisor;
    public Button visorAnterior, visorSiguiente, visorCerrar, visorPresentacion;
    public Image iconoPresentacion;
    public Sprite spritePlay, spritePausa;

    [Header("Diálogo de confirmación")]
    public GameObject dialogo;
    public RectTransform cajaDialogo;
    public Text dlgTitulo, dlgMensaje, dlgContador, dlgTextoAceptar, dlgTextoCancelar;
    public InputField dlgCampo;
    public Button dlgAceptar, dlgCancelar;

    [Header("Avisos")]
    public BotonProximamente avisoVentana;
    public Text textoAvisoVentana;
    public RectTransform toast;
    public CanvasGroup grupoToast;
    public Button botonToast;
    public Text toastTitulo, toastTexto;
    public RawImage toastImagen;
    public BotonProximamente avisoNoSePuede;
    public GameObject insignia;
    public Text textoInsignia;
    public CanvasGroup pistaMomento;               // "¡Buen momento para tomar una foto!" (HU-52)
    public Sprite marcadorMomento, marcadorListo;  // íconos flotantes de los momentos
    [Tooltip("Player/Audio/Aeropedia/ArchivoRegistro: suena con el aviso de registro nuevo")]
    public AudioClip sonidoArchivoRegistro;
    [Tooltip("Player/Audio/Aeropedia/MomentoCaptado: suena al fotografiar un momento")]
    public AudioClip sonidoMomentoCaptado;
    [Tooltip("Player/Audio/Aeropedia/AntesDeHablar: el HelperBot al encenderse en la Aeropedia (se espera a que termine)")]
    public AudioClip sonidoAntesDeHablar;

    [Header("Teclas")]
    public Key tecla = Key.I;

    /// <summary>true mientras la Aeropedia está en pantalla (las otras ventanas y los kioscos no se abren).</summary>
    public static bool EnUso { get; private set; }
    static AeropediaHUD instancia;

    /// <summary>DisparoCamara: la foto captó un momento (HU-53).</summary>
    public static void SonarMomento()
    {
        if (instancia == null || instancia.fuenteAudio == null) return;
        var clip = instancia.sonidoMomentoCaptado != null ? instancia.sonidoMomentoCaptado : instancia.sonidoRegistro;
        if (clip != null) instancia.fuenteAudio.PlayOneShot(clip, 0.8f);
    }
    public bool Abierta => estado != Estado.Inactiva;

    enum Estado { Inactiva, Entrando, Mostrando, Abierta, Ocultando, Guardando }
    Estado estado = Estado.Inactiva;
    float tEstado, tLista = -1f;
    bool aparatoAbierto, guardada;
    float escalaTiempo = 1f;

    const int MaxNota = 140;
    const string Todas = "*";                      // sección general "Mis fotos" (todas las zonas)
    const string SeccionRecompensas = "!";

    // ---- escena
    ControladorJugador jugador;
    CamaraJugador camaraJugador;
    AnimacionGel animJugador;
    AeropediaEnManos enManos;
    readonly List<GameObject> ocultados = new List<GameObject>();
    Vector2 posVentana;
    Canvas lienzo;

    // ---- contenido
    enum Tipo { Foto, Registro, Pendiente, Recompensa }
    class Elemento
    {
        public Tipo tipo;
        public string ruta;                          // foto
        public RegistroAeropedia.Registro registro;
        public EntradaAeropedia entrada;
        public RecompensasAeropedia.Recompensa recompensa;
        public bool bloqueado;                       // "???" (pendiente o recompensa sin lograr)
        public DateTime fecha;
        public string grupo;                         // encabezado del grupo
        public string titulo, texto, nota, zona;
        public string archivo;                       // imagen en el disco
        public Texture fija;                         // imagen del equipo o silueta (no se carga ni se libera)
        public bool silueta;
        public bool EsFoto => tipo == Tipo.Foto;
    }

    string zona = "Hub";
    bool verFotos;
    bool modoSeleccion;
    readonly List<Elemento> elementos = new List<Elemento>();
    readonly List<CeldaAeropedia> celdas = new List<CeldaAeropedia>();
    readonly List<RectTransform> encabezados = new List<RectTransform>();
    readonly List<(RectTransform rt, int primero, int cuantos)> grupos = new List<(RectTransform, int, int)>();
    readonly HashSet<string> seleccion = new HashSet<string>();
    int ancla = -1, enDetalle = -1, enfoque = -1;
    readonly List<GameObject> filasZonas = new List<GameObject>();
    readonly List<RawImage> minis = new List<RawImage>();
    bool sucio;
    float anchoDibujado = -1f;
    string abrirEnRegistro;                          // al abrir desde el aviso: la entrada a mostrar

    // ---- miniaturas (se cargan en segundo plano y se guardan chicas en el disco: no traban el juego)
    const int AnchoMini = 360;
    readonly Dictionary<string, Texture2D> miniaturas = new Dictionary<string, Texture2D>();
    readonly Queue<string> porCargar = new Queue<string>();
    readonly HashSet<string> enCola = new HashSet<string>();
    int cargando;

    // ---- visor
    int indiceVisor = -1;
    Texture2D texVisor;
    bool presentacion;
    float relojPresentacion;
    int pedidoVisor;

    // ---- diálogo
    Action alAceptar, alCancelar;

    // ---- avisos
    readonly Queue<RegistroAeropedia.Registro> avisos = new Queue<RegistroAeropedia.Registro>();
    float tToast = 99f, duracionToast = 3.6f;
    Texture2D texToast;
    Vector2 posToast;
    string registroToast;
    AudioSource fuenteAudio;
    AudioClip sonidoRegistro;

    // ---- mando / teclado
    InputAction alternar, atras, aceptar, marcar, presentar, seccionAnt, seccionSig, mover;
    float repetirMover;
    static System.Globalization.CultureInfo es;

    // ================================================================== ciclo de vida
    void Awake()
    {
        alternar = new InputAction("AeropediaAlternar", binding: "<Keyboard>/" + tecla.ToString().ToLower());
        alternar.AddBinding("<Gamepad>/select");
        atras = new InputAction("AeropediaAtras", binding: "<Gamepad>/buttonEast");
        aceptar = new InputAction("AeropediaAceptar", binding: "<Gamepad>/buttonSouth");
        marcar = new InputAction("AeropediaMarcar", binding: "<Gamepad>/buttonWest");
        presentar = new InputAction("AeropediaPresentar", binding: "<Gamepad>/buttonNorth");
        seccionAnt = new InputAction("AeropediaSeccionAnt", binding: "<Gamepad>/leftShoulder");
        seccionSig = new InputAction("AeropediaSeccionSig", binding: "<Gamepad>/rightShoulder");
        mover = new InputAction("AeropediaMover", InputActionType.Value);
        mover.AddBinding("<Gamepad>/dpad");
        mover.AddBinding("<Gamepad>/leftStick");
        try { es = new System.Globalization.CultureInfo("es-ES"); } catch { es = System.Globalization.CultureInfo.InvariantCulture; }
        lienzo = GetComponent<Canvas>();
        instancia = this;
    }

    IEnumerable<InputAction> Acciones() { yield return alternar; yield return atras; yield return aceptar; yield return marcar; yield return presentar; yield return seccionAnt; yield return seccionSig; yield return mover; }

    void OnEnable()
    {
        foreach (var a in Acciones()) a.Enable();
        RegistroAeropedia.NuevoRegistro += AlRegistrar;
        RegistroAeropedia.Cambio += AlCambiar;
    }

    void OnDisable()
    {
        foreach (var a in Acciones()) a.Disable();
        RegistroAeropedia.NuevoRegistro -= AlRegistrar;
        RegistroAeropedia.Cambio -= AlCambiar;
    }

    void OnDestroy()
    {
        if (Abierta) { EnUso = false; Time.timeScale = escalaTiempo; }
        LiberarMiniaturas();
        if (texToast != null) Destroy(texToast);
        if (sonidoRegistro != null) Destroy(sonidoRegistro);
        if (instancia == this) instancia = null;
    }

    void Start()
    {
        AmpliarInformacion(48f);
        if (ventana != null) posVentana = ventana.anchoredPosition;
#if UNITY_WEBGL && !UNITY_EDITOR
        // en el navegador las fotos se descargan
        var tGuardar = botonGuardar != null ? botonGuardar.GetComponentInChildren<Text>(true) : null;
        if (tGuardar != null) tGuardar.text = "Descargar";
#endif
        if (toast != null) posToast = toast.anchoredPosition;
        if (interfaz != null) interfaz.SetActive(false);
        if (visor != null) visor.SetActive(false);
        if (dialogo != null) dialogo.SetActive(false);
        if (grupoToast != null) { grupoToast.alpha = 0f; grupoToast.blocksRaycasts = false; }
        if (pistaMomento != null) pistaMomento.alpha = 0f;
        foreach (var p in new Component[] { plantillaZona, plantillaAlbum, plantillaCelda, plantillaFecha, plantillaMini })
            if (p != null) p.gameObject.SetActive(false);

        Conectar(botonCerrar, Cerrar);
        Conectar(botonSeleccionar, AlternarModoSeleccion);
        Conectar(botonTodo, SeleccionarTodo);
        Conectar(botonPresentacion, IniciarPresentacion);
        Conectar(botonCentral, IniciarPresentacion);
        Conectar(botonAnterior, () => MoverEnfoque(-1, 0));
        Conectar(botonSiguiente, () => MoverEnfoque(1, 0));
        Conectar(botonAmpliar, () => AbrirVisor(enfoque >= 0 ? enfoque : enDetalle >= 0 ? enDetalle : 0));
        Conectar(botonEliminar, PedirBorrar);
        Conectar(botonNota, PedirNota);
        Conectar(botonNotaDetalle, PedirNota);
        Conectar(botonPortada, UsarComoPortada);
        Conectar(botonGuardar, PedirGuardar);
        Conectar(botonBorrar, PedirBorrar);
        Conectar(botonQuitar, QuitarSeleccion);
        Conectar(visorAnterior, () => MoverVisor(-1));
        Conectar(visorSiguiente, () => MoverVisor(1));
        Conectar(visorCerrar, CerrarVisor);
        Conectar(visorPresentacion, () => { presentacion = !presentacion; relojPresentacion = 0f; PintarPresentacion(); });
        Conectar(dlgAceptar, AceptarDialogo);
        Conectar(dlgCancelar, CancelarDialogo);
        Conectar(botonToast, AbrirDesdeAviso);
        if (buscar != null) buscar.onValueChanged.AddListener(_ => { if (Abierta) Recargar(); });
        if (dlgCampo != null)
        {
            dlgCampo.characterLimit = MaxNota;
            dlgCampo.onValueChanged.AddListener(t => { if (dlgContador != null) dlgContador.text = t.Length + " / " + MaxNota; });
        }
        if (barraTamano != null) { barraTamano.Fijar(0.35f); barraTamano.alCambiar = _ => Recolocar(); }

        fuenteAudio = gameObject.AddComponent<AudioSource>();
        fuenteAudio.playOnAwake = false; fuenteAudio.spatialBlend = 0f; fuenteAudio.ignoreListenerPause = true;
        sonidoRegistro = CrearCampanita();

        MomentoFoto.Preparar(marcadorMomento, marcadorListo);
        ActualizarInsignia();
    }

    static void Conectar(Button b, UnityEngine.Events.UnityAction accion) { if (b != null) b.onClick.AddListener(accion); }

    // ================================================================== abrir / cerrar (HU-49)
    public void Alternar()
    {
        if (estado == Estado.Inactiva) Abrir();
        else if (estado == Estado.Abierta || estado == Estado.Mostrando || estado == Estado.Entrando) Cerrar();
    }

    public void Abrir()
    {
        if (estado != Estado.Inactiva || interfaz == null) return;
        if (IntroJuego.HerramientasBloqueadas) { IntroJuego.AvisarBloqueo(); return; }   // el HelperBot la entrega en la bienvenida
        jugador = FindAnyObjectByType<ControladorJugador>();
        if (jugador == null) return;
        animJugador = jugador.GetComponent<AnimacionGel>();
        camaraJugador = jugador.GetComponent<CamaraJugador>();
        if (lienzo != null && !lienzo.enabled) return;                       // un kiosco u otra pantalla está en uso
        var colores = FindAnyObjectByType<PanelColoresHUD>(); if (colores != null && colores.Abierto) colores.Cerrar();
        var emotes = FindAnyObjectByType<PanelEmotesHUD>(); if (emotes != null && emotes.Abierto) emotes.Cerrar();
        var musica = FindAnyObjectByType<PanelMusicaHUD>(); if (musica != null && musica.Abierto) musica.Cerrar();
        if (ModoCamaraHUD.EnUso || !jugador.enabled || !jugador.EnSuelo || (animJugador != null && animJugador.EnCharco))
        {
            if (avisoNoSePuede != null) avisoNoSePuede.Mostrar();
            return;
        }

        EnUso = true;
        jugador.enabled = false;                                   // el personaje se queda quieto leyendo
        enManos = jugador.GetComponent<AeropediaEnManos>();
        if (enManos == null) enManos = jugador.gameObject.AddComponent<AeropediaEnManos>();
        if (enManos.prefab == null) enManos.prefab = prefabAeropedia;
        enManos.Sostener(true);
        if (enManos.Dispositivo != null) enManos.Dispositivo.duracionCarga = 1.3f;   // que se alcance a ver "cargando"
        if (camaraJugador != null) camaraJugador.ModoAeropedia(true, enManos.Dispositivo);

        ocultados.Clear();
        foreach (Transform hijo in transform)
            if (hijo.gameObject != interfaz && hijo != toast && hijo.gameObject.activeSelf) { ocultados.Add(hijo.gameObject); hijo.gameObject.SetActive(false); }

        // se abre en la zona donde está el jugador (o en la entrada del aviso)
        zona = RegistroAeropedia.ZonaActual;
        verFotos = RegistroAeropedia.Progreso(zona).descubiertas == 0 && RegistroAeropedia.Fotos(zona).Count > 0;
        if (abrirEnRegistro != null)
        {
            var r = RegistroAeropedia.BuscarRegistro(abrirEnRegistro);
            if (r != null) { zona = r.zona; verFotos = false; } else abrirEnRegistro = null;
        }
        seleccion.Clear(); modoSeleccion = false; ancla = -1; enDetalle = -1; enfoque = -1;
        if (buscar != null) buscar.SetTextWithoutNotify("");
        estado = Estado.Entrando; tEstado = 0f; tLista = -1f; aparatoAbierto = false; entrandoPantalla = false;
    }

    public void Cerrar()
    {
        if (estado == Estado.Inactiva || estado == Estado.Ocultando || estado == Estado.Guardando) return;
        CerrarDialogo(); CerrarVisor();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        if (estado == Estado.Abierta) Time.timeScale = escalaTiempo;   // el juego sigue
        if (estado == Estado.Entrando) { Guardar(); return; }
        estado = Estado.Ocultando; tEstado = 0f;
        if (grupo != null) { grupo.interactable = false; grupo.blocksRaycasts = false; }
    }

    void Guardar()
    {
        estado = Estado.Guardando; tEstado = 0f; guardada = false;
        if (interfaz != null) interfaz.SetActive(false);
        if (enManos != null && enManos.Dispositivo != null) enManos.Dispositivo.Cerrar();
    }

    void Terminar()
    {
        estado = Estado.Inactiva;
        EnUso = false;
        foreach (var go in ocultados) if (go != null) go.SetActive(true);
        ocultados.Clear();
        if (jugador != null) jugador.enabled = true;
        LiberarMiniaturas();
        ActualizarInsignia();
        abrirEnRegistro = null;
    }

    // ================================================================== bucle
    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        tEstado += dt;
        bool escribiendo = EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null
                           && EventSystem.current.currentSelectedGameObject.GetComponent<InputField>() != null;

        if (alternar.WasPressedThisFrame() && !escribiendo)
        {
            // con el aviso en pantalla, I abre la Aeropedia directo en esa entrada (HU-50, CA4)
            if (estado == Estado.Inactiva && grupoToast != null && grupoToast.alpha > 0.3f && registroToast != null) AbrirDesdeAviso();
            else Alternar();
        }

        switch (estado)
        {
            case Estado.Entrando: Entrando(); break;
            case Estado.Mostrando:
                AnimarVentana(Mathf.Clamp01(tEstado / 0.4f), true);
                if (tEstado >= 0.4f)
                {
                    estado = Estado.Abierta; AnimarVentana(1f, true);
                    escalaTiempo = Time.timeScale > 0f ? Time.timeScale : 1f;
                    Time.timeScale = 0f;                               // HU-49, CA1: el juego queda en pausa
                }
                break;
            case Estado.Abierta: Teclas(escribiendo, dt); break;
            case Estado.Ocultando:
                AnimarVentana(1f - Mathf.Clamp01(tEstado / 0.25f), false);
                if (tEstado >= 0.25f) Guardar();
                break;
            case Estado.Guardando:
                if (tEstado >= 0.55f && !guardada)
                {
                    guardada = true;
                    if (enManos != null) enManos.Sostener(false);
                    if (camaraJugador != null) camaraJugador.ModoAeropedia(false, null);
                }
                if (guardada && (camaraJugador == null || camaraJugador.PesoAeropedia < 0.35f)) Terminar();
                break;
        }

        if (estado == Estado.Abierta || estado == Estado.Mostrando)
        {
            CargarMiniaturas();
            if (sucio) { sucio = false; Recargar(); }
            if (contenido != null && Mathf.Abs(contenido.rect.width - anchoDibujado) > 1f) Recolocar();
            if (presentacion && visor != null && visor.activeSelf)
            {
                relojPresentacion += dt;
                if (relojPresentacion >= 3.5f) { relojPresentacion = 0f; MoverVisor(1); }
            }
            AnimarBandeja(dt);
        }
        Avisos(dt);
        PistaMomento(dt);
    }

    bool entrandoPantalla;
    float finSonidoBot;

    /// <summary>
    /// HU-49: 1) la vista llega a los ojos del personaje mientras saca la Aeropedia; 2) se despliega, se enciende, el HelperBot
    /// carga y sonríe (todo a la vista); 3) tras un momento sonriendo, la vista entra a la pantalla y sale la ventana.
    /// </summary>
    void Entrando()
    {
        var disp = enManos != null ? enManos.Dispositivo : null;
        float vista = camaraJugador != null ? camaraJugador.PesoAeropedia : 1f;
        // se abre cuando la vista ya casi llegó: así se ve desplegarse
        if (!aparatoAbierto && disp != null && (vista >= 0.42f || tEstado > 1.6f))
        {
            disp.Abrir(); aparatoAbierto = true;
            // el HelperBot "carraspea" antes de hablar: se entra a la pantalla cuando termina
            finSonidoBot = tEstado;
            if (sonidoAntesDeHablar != null && fuenteAudio != null)
            {
                fuenteAudio.PlayOneShot(sonidoAntesDeHablar, 0.85f);
                finSonidoBot = tEstado + sonidoAntesDeHablar.length;
            }
        }
        bool lista = disp == null ? tEstado > 2f : disp.Lista;
        if (lista && tLista < 0f) { tLista = tEstado; if (disp != null) disp.Expresar(ExpresionBot.Feliz, 3f); }
        if (tLista >= 0f && tEstado - tLista >= 0.8f && tEstado >= finSonidoBot && !entrandoPantalla)
        {
            entrandoPantalla = true;
            if (camaraJugador != null)
            {
                var rtL = interfaz.transform as RectTransform;
                if (ventana != null && rtL != null && rtL.rect.width > 1f)
                    camaraJugador.anchoVentanaAero = ventana.rect.width * ventana.localScale.x / rtL.rect.width;
                camaraJugador.EntrarPantallaAero = true;
            }
        }
        if (entrandoPantalla && vista >= 0.999f)
        {
            entrandoPantalla = false;
            interfaz.SetActive(true);
            if (grupo != null) { grupo.alpha = 0f; grupo.interactable = true; grupo.blocksRaycasts = true; }
            Recargar();
            if (abrirEnRegistro != null)
            {
                int i = elementos.FindIndex(e => e.registro != null && e.registro.id == abrirEnRegistro);
                abrirEnRegistro = null;
                if (i >= 0) AlHacerClic(i);
            }
            estado = Estado.Mostrando; tEstado = 0f;
            AnimarVentana(0f, true);
        }
        else if (tEstado > 9f) Guardar();                           // algo falló: no dejar al jugador atascado
    }

    /// <summary>
    /// El panel de Información (derecha) se ensancha: la descripción quedaba pegada al borde. La ventana crece lo mismo,
    /// así las miniaturas del centro no pierden espacio.
    /// </summary>
    void AmpliarInformacion(float extra)
    {
        if (ventana == null || detTitulo == null) return;
        var info = detTitulo.transform.parent as RectTransform;
        if (info == null || info.parent == null) return;
        ventana.sizeDelta += new Vector2(extra, 0f);
        info.offsetMin -= new Vector2(extra, 0f);
        var centro = info.parent.Find("Centro") as RectTransform;
        if (centro != null) centro.offsetMax -= new Vector2(extra, 0f);
        foreach (var t in new Component[] { detTitulo, detDatos, info.Find("Separador"), botonNotaDetalle })
            if (t != null && t.transform is RectTransform rt) rt.sizeDelta += new Vector2(extra, 0f);
        // la descripción: un poco más de aire contra la barrita de desplazamiento
        if (scrollDetalle != null && scrollDetalle.content != null)
            scrollDetalle.content.sizeDelta += new Vector2(-6f, 0f);
    }

    /// <summary>La ventana sale de la pantalla del aparato (o vuelve a ella): misma proporción, crece hasta su tamaño.</summary>
    void AnimarVentana(float k, bool abriendo)
    {
        if (ventana == null) return;
        float e = abriendo ? 1f - Mathf.Pow(1f - k, 3f) : k * k;
        Vector2 desde = posVentana; float escalaDesde = 0.6f;
        var disp = enManos != null ? enManos.Dispositivo : null;
        var cam = Camera.main;
        var rtLienzo = interfaz.transform as RectTransform;
        if (disp != null && cam != null && rtLienzo != null)
        {
            Vector3 c = disp.CentroPantalla, arriba = disp.ArribaPantalla * (disp.AltoPantallaMundo * 0.5f);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rtLienzo, cam.WorldToScreenPoint(c + arriba), null, out Vector2 a)
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(rtLienzo, cam.WorldToScreenPoint(c - arriba), null, out Vector2 b))
            {
                desde = (a + b) * 0.5f;
                escalaDesde = Mathf.Clamp(Mathf.Abs(a.y - b.y) / Mathf.Max(1f, ventana.rect.height), 0.05f, 1.2f);
            }
        }
        ventana.anchoredPosition = Vector2.LerpUnclamped(desde, posVentana, e);
        ventana.localScale = Vector3.one * Mathf.LerpUnclamped(escalaDesde, 1f, e);
        if (grupo != null) grupo.alpha = Mathf.Clamp01(k * 1.8f);
    }

    // ================================================================== teclado y mando (HU-49, CA5)
    void Teclas(bool escribiendo, float dt)
    {
        var k = Keyboard.current;
        bool esc = (k != null && k.escapeKey.wasPressedThisFrame) || atras.WasPressedThisFrame();
        bool retroceso = k != null && k.backspaceKey.wasPressedThisFrame && !escribiendo;
        if (esc || retroceso)
        {
            if (dialogo != null && dialogo.activeSelf) CancelarDialogo();
            else if (visor != null && visor.activeSelf) CerrarVisor();
            else if (seleccion.Count > 0) QuitarSeleccion();
            else if (esc) Cerrar();
            return;
        }
        bool enter = (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) || aceptar.WasPressedThisFrame();
        if (dialogo != null && dialogo.activeSelf)
        {
            if (enter && (dlgCampo == null || !dlgCampo.gameObject.activeSelf || (k != null && k.ctrlKey.isPressed) || aceptar.WasPressedThisFrame()))
                AceptarDialogo();
            return;
        }
        if (escribiendo) return;

        // dirección: flechas o cruceta / palanca del mando (con repetición al mantener)
        Vector2 dir = Vector2.zero;
        if (k != null)
        {
            if (k.leftArrowKey.wasPressedThisFrame) dir.x = -1; else if (k.rightArrowKey.wasPressedThisFrame) dir.x = 1;
            else if (k.upArrowKey.wasPressedThisFrame) dir.y = 1; else if (k.downArrowKey.wasPressedThisFrame) dir.y = -1;
        }
        var m = mover.ReadValue<Vector2>();
        if (m.magnitude > 0.5f)
        {
            bool primera = repetirMover < 0f;
            repetirMover -= dt;
            if (primera || repetirMover <= 0f)
            {
                if (Mathf.Abs(m.x) > Mathf.Abs(m.y)) dir.x = Mathf.Sign(m.x); else dir.y = Mathf.Sign(m.y);
                repetirMover = primera ? 0.38f : 0.13f;
            }
        }
        else repetirMover = -1f;

        if (visor != null && visor.activeSelf)
        {
            if (dir.x != 0) MoverVisor((int)dir.x);
            if (presentar.WasPressedThisFrame()) { presentacion = !presentacion; relojPresentacion = 0f; PintarPresentacion(); }
            return;
        }
        if (dir != Vector2.zero) MoverEnfoque((int)dir.x, (int)dir.y);
        if (seccionAnt.WasPressedThisFrame()) CambiarSeccion(-1);
        if (seccionSig.WasPressedThisFrame()) CambiarSeccion(1);
        if (presentar.WasPressedThisFrame()) IniciarPresentacion();
        if (marcar.WasPressedThisFrame() || (k != null && k.spaceKey.wasPressedThisFrame)) AlternarMarca(enfoque);
        if (k != null && k.ctrlKey.isPressed && k.aKey.wasPressedThisFrame) SeleccionarTodo();
        else if (k != null && k.deleteKey.wasPressedThisFrame && verFotos) PedirBorrar();
        else if (enter && (enfoque >= 0 || enDetalle >= 0)) AbrirVisor(enfoque >= 0 ? enfoque : enDetalle);
    }

    void MoverEnfoque(int dx, int dy)
    {
        if (celdas.Count == 0) return;
        if (enfoque < 0 || enfoque >= celdas.Count) { Enfocar(enDetalle >= 0 ? enDetalle : 0); MostrarDetallesDe(enfoque); return; }
        int nuevo = enfoque;
        if (dx != 0) nuevo = Mathf.Clamp(enfoque + dx, 0, celdas.Count - 1);
        else
        {
            // la celda de la fila de arriba / abajo que esté más cerca en x
            var p = ((RectTransform)celdas[enfoque].transform).anchoredPosition;
            float mejor = float.MaxValue;
            for (int i = 0; i < celdas.Count; i++)
            {
                var q = ((RectTransform)celdas[i].transform).anchoredPosition;
                float dyFila = (q.y - p.y) * dy;
                if (dyFila <= 1f) continue;
                float puntaje = dyFila * 4f + Mathf.Abs(q.x - p.x);
                if (puntaje < mejor) { mejor = puntaje; nuevo = i; }
            }
        }
        Enfocar(nuevo);
        MostrarDetallesDe(nuevo);
    }

    void Enfocar(int i)
    {
        if (enfoque >= 0 && enfoque < celdas.Count) celdas[enfoque].Enfocar(false);
        enfoque = i;
        if (i < 0 || i >= celdas.Count) return;
        celdas[i].Enfocar(true);
        // que se vea: mover la cuadrícula si la celda quedó fuera
        if (scroll == null || contenido == null) return;
        var rc = (RectTransform)celdas[i].transform;
        float alto = ((RectTransform)scroll.transform).rect.height;
        float yArriba = -rc.anchoredPosition.y - rc.rect.height * 0.5f - 50f, yAbajo = -rc.anchoredPosition.y + rc.rect.height * 0.5f + 12f;
        float pos = contenido.anchoredPosition.y;
        if (yArriba < pos) pos = yArriba; else if (yAbajo > pos + alto) pos = yAbajo - alto;
        contenido.anchoredPosition = new Vector2(contenido.anchoredPosition.x, Mathf.Clamp(pos, 0f, Mathf.Max(0f, contenido.rect.height - alto)));
    }

    void MostrarDetallesDe(int i)
    {
        if (i < 0 || i >= elementos.Count) return;
        enDetalle = i;
        MarcarVistoSiHaceFalta(i);
        MostrarDetalles();
    }

    // secciones en orden: zonas (Registros, Mis fotos), Mis fotos (todas), Recompensas
    List<(string zona, bool fotos)> Secciones()
    {
        var l = new List<(string, bool)>();
        foreach (var z in RegistroAeropedia.Zonas)
            if (RegistroAeropedia.ZonaDescubierta(z.id)) { l.Add((z.id, false)); l.Add((z.id, true)); }
        l.Add((Todas, true));
        l.Add((SeccionRecompensas, false));
        return l;
    }

    void CambiarSeccion(int paso)
    {
        var l = Secciones();
        int i = l.FindIndex(s => s.zona == zona && s.fotos == verFotos);
        i = ((i < 0 ? 0 : i + paso) % l.Count + l.Count) % l.Count;
        ElegirAlbum(l[i].zona, l[i].fotos);
    }

    // ================================================================== contenido
    void AlCambiar() { if (Abierta) sucio = true; ActualizarInsignia(); }

    bool EnRecompensas => zona == SeccionRecompensas;

    /// <summary>Vuelve a leer la sección elegida, con el filtro del buscador.</summary>
    void Recargar()
    {
        elementos.Clear();
        string filtro = buscar != null ? buscar.text.Trim().ToLowerInvariant() : "";
        bool buscando = filtro.Length > 0;
        if (EnRecompensas)
        {
            foreach (var paso in new[] { true, false })
                foreach (var rc in RecompensasAeropedia.Todas)
                {
                    bool lograda = rc.lograda();
                    if (lograda != paso) continue;
                    var el = new Elemento
                    {
                        tipo = Tipo.Recompensa, recompensa = rc, bloqueado = !lograda, fecha = DateTime.Now,
                        grupo = lograda ? "Logradas" : "Por lograr",
                        titulo = lograda ? rc.titulo : "???", texto = lograda ? rc.descripcion : "Pista: " + rc.pista,
                        fija = Textura(lograda ? trofeo : siluetaTrofeo), silueta = true, zona = "Recompensas",
                    };
                    if (Coincide(el, filtro)) elementos.Add(el);
                }
        }
        else if (verFotos)
        {
            foreach (var ruta in RegistroAeropedia.Fotos(zona == Todas ? null : zona))
            {
                var d = RegistroAeropedia.Foto(ruta);
                var fecha = new DateTime(d.fecha);
                var registroEvento = string.IsNullOrEmpty(d.evento) ? null : RegistroAeropedia.BuscarRegistro(d.evento);
                var el = new Elemento
                {
                    tipo = Tipo.Foto, ruta = ruta, fecha = fecha, archivo = ruta, nota = d.nota, zona = d.zona,
                    grupo = Mayuscula(fecha.ToString("dddd d 'de' MMMM 'de' yyyy", es)),
                    titulo = "Foto del " + fecha.ToString("d MMM yyyy, HH:mm", es),
                    texto = registroEvento != null ? "Momento: " + registroEvento.titulo : null,
                };
                if (Coincide(el, filtro)) elementos.Add(el);
            }
        }
        else
        {
            // registros (los más nuevos primero) y, después, lo que falta por descubrir como "???" con su pista (HU-55)
            foreach (var r in RegistroAeropedia.Registros(zona))
            {
                var e = RegistroAeropedia.Entrada(r.id);
                var el = new Elemento
                {
                    tipo = Tipo.Registro, registro = r, entrada = e, fecha = new DateTime(r.fecha), zona = r.zona,
                    grupo = "Descubiertas", titulo = r.titulo, texto = r.descripcion,
                };
                PonerImagen(el);
                if (Coincide(el, filtro)) elementos.Add(el);
            }
            if (!buscando)
                foreach (var e in RegistroAeropedia.EntradasDe(zona))
                {
                    if (RegistroAeropedia.Tiene(e.id)) continue;
                    elementos.Add(new Elemento
                    {
                        tipo = Tipo.Pendiente, entrada = e, bloqueado = true, fecha = DateTime.Now, zona = e.zona,
                        grupo = "Por descubrir", titulo = "???",
                        texto = string.IsNullOrEmpty(e.pista) ? "Sigue explorando para descubrir esta entrada." : "Pista: " + e.pista,
                        fija = Textura(e.tipo == "mariposa" ? siluetaMariposa : e.tipo == "momento" ? siluetaMomento : siluetaImagen), silueta = true,
                    });
                }
        }
        seleccion.RemoveWhere(r => !File.Exists(r));
        if (enDetalle >= elementos.Count) enDetalle = -1;
        if (enfoque >= elementos.Count) enfoque = -1;
        DibujarZonas();
        DibujarCuadricula();
        ActualizarTextos();
        ActualizarBandeja();
        MostrarDetalles();
    }

    void PonerImagen(Elemento el)
    {
        var r = el.registro;
        if (r != null && !string.IsNullOrEmpty(r.portada)) { el.archivo = RegistroAeropedia.RutaImagen(r); return; }
        if (el.entrada != null && el.entrada.imagen != null) { el.fija = el.entrada.imagen; return; }
        el.archivo = RegistroAeropedia.RutaImagen(r);
    }

    static Texture Textura(Sprite s) => s != null ? s.texture : null;

    /// <summary>Cada oración en su propio párrafo: después de un punto final queda una línea en blanco.</summary>
    static string Parrafos(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        s = System.Text.RegularExpressions.Regex.Replace(s, @"([\.!?»""])[ \t]+(?=[¡¿«""A-ZÁÉÍÓÚÑ])", "$1\n\n");
        return System.Text.RegularExpressions.Regex.Replace(s, @"\n{3,}", "\n\n");
    }
    static string Mayuscula(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

    static bool Coincide(Elemento e, string filtro)
    {
        if (string.IsNullOrEmpty(filtro)) return true;
        return (e.titulo != null && e.titulo.ToLowerInvariant().Contains(filtro))
            || (e.texto != null && e.texto.ToLowerInvariant().Contains(filtro))
            || (e.nota != null && e.nota.ToLowerInvariant().Contains(filtro));
    }

    void ElegirAlbum(string idZona, bool fotos)
    {
        if (idZona != Todas && idZona != SeccionRecompensas && !RegistroAeropedia.ZonaDescubierta(idZona))
        { MostrarAviso("Todavía no descubres esta zona"); return; }
        zona = idZona; verFotos = fotos;
        seleccion.Clear(); ancla = -1; enDetalle = -1; enfoque = -1; modoSeleccion = false;
        if (scroll != null) scroll.verticalNormalizedPosition = 1f;
        Recargar();
    }

    // ---- columna de secciones (iPhoto)
    void DibujarZonas()
    {
        foreach (var f in filasZonas) if (f != null) Destroy(f);
        filasZonas.Clear();
        if (contenedorZonas == null || plantillaZona == null || plantillaAlbum == null) return;
        float y = -6f;
        foreach (var z in RegistroAeropedia.Zonas)
        {
            bool descubierta = RegistroAeropedia.ZonaDescubierta(z.id);
            var (hechas, total) = RegistroAeropedia.Progreso(z.id);
            var fz = Instanciar(plantillaZona, contenedorZonas, ref y);
            var orbe = fz.Find("Orbe") ? fz.Find("Orbe").GetComponent<Image>() : null;
            if (orbe != null) { orbe.color = z.color; orbe.gameObject.SetActive(descubierta); }
            var candado = fz.Find("Candado");
            if (candado != null) candado.gameObject.SetActive(!descubierta);
            Texto(fz, "Nombre", descubierta ? z.nombre : "???");
            Texto(fz, "Progreso", total > 0 ? hechas + "/" + total : "");
            int nuevos = descubierta ? RegistroAeropedia.Registros(z.id).FindAll(r => !r.visto).Count : 0;
            var marca = fz.Find("Nuevos");
            if (marca != null) marca.gameObject.SetActive(nuevos > 0);
            var bz = fz.GetComponent<Button>();
            string id = z.id;
            if (bz != null) bz.onClick.AddListener(() => ElegirAlbum(id, false));
            if (!descubierta) continue;
            Album(id, false, "Registros", null, total > 0 ? hechas + "/" + total : hechas.ToString(), ref y);
            Album(id, true, "Mis fotos", null, RegistroAeropedia.Fotos(id).Count.ToString(), ref y);
            y -= 4f;
        }
        // separador y secciones generales
        y -= 6f;
        Album(Todas, true, "Mis fotos (todas)", icoTodas, RegistroAeropedia.TotalFotos.ToString(), ref y, 22f);
        Album(SeccionRecompensas, false, "Recompensas", icoRecompensas, RecompensasAeropedia.Logradas + "/" + RecompensasAeropedia.Todas.Count, ref y, 22f);
        contenedorZonas.sizeDelta = new Vector2(contenedorZonas.sizeDelta.x, -y + 6f);
        if (textoProgreso != null)
            textoProgreso.text = RegistroAeropedia.TotalRegistros + " registros  ·  " + RegistroAeropedia.TotalFotos + " fotos";
    }

    void Album(string idZona, bool fotos, string nombre, Sprite icono, string cuenta, ref float y, float sangria = 46f)
    {
        var fa = Instanciar(plantillaAlbum, contenedorZonas, ref y);
        bool elegido = zona == idZona && verFotos == fotos;
        var fondo = fa.GetComponent<Image>();
        if (fondo != null) { fondo.sprite = elegido ? filaSeleccionada : null; fondo.color = elegido ? Color.white : new Color(1f, 1f, 1f, 0f); }
        var color = elegido ? Color.white : new Color(0.12f, 0.27f, 0.45f);
        var ico = fa.Find(fotos ? "IcoFotos" : "IcoRegistros");
        var otro = fa.Find(fotos ? "IcoRegistros" : "IcoFotos");
        if (otro != null) otro.gameObject.SetActive(false);
        if (ico != null)
        {
            ico.gameObject.SetActive(true);
            var img = ico.GetComponent<Image>();
            img.color = icono != null && icono == icoRecompensas ? Color.white : color;   // el trofeo va dorado
            if (icono != null) img.sprite = icono;
            var ri = (RectTransform)ico; ri.anchoredPosition = new Vector2(sangria, ri.anchoredPosition.y);
        }
        var t = Texto(fa, "Nombre", nombre);
        if (t != null) { t.color = color; t.rectTransform.offsetMin = new Vector2(sangria + 18f, t.rectTransform.offsetMin.y); }
        var c = Texto(fa, "Cuenta", cuenta);
        if (c != null) c.color = elegido ? new Color(0.9f, 0.97f, 1f) : new Color(0.35f, 0.45f, 0.56f);
        var ba = fa.GetComponent<Button>();
        if (ba != null) ba.onClick.AddListener(() => ElegirAlbum(idZona, fotos));
    }

    RectTransform Instanciar(RectTransform plantilla, RectTransform padre, ref float y)
    {
        var rt = Instantiate(plantilla, padre);
        rt.gameObject.SetActive(true);
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
        y -= rt.sizeDelta.y + 2f;
        filasZonas.Add(rt.gameObject);
        return rt;
    }

    static Text Texto(Transform padre, string hijo, string valor)
    {
        var t = padre.Find(hijo);
        var txt = t != null ? t.GetComponent<Text>() : null;
        if (txt != null) txt.text = valor;
        return txt;
    }

    // ---- cuadrícula agrupada (Picasa: por fecha)
    void DibujarCuadricula()
    {
        foreach (var c in celdas) if (c != null) Destroy(c.gameObject);
        foreach (var e in encabezados) if (e != null) Destroy(e.gameObject);
        celdas.Clear(); encabezados.Clear(); grupos.Clear();
        if (contenido == null || plantillaCelda == null) return;

        string grupoActual = null;
        int primero = 0;
        for (int i = 0; i < elementos.Count; i++)
        {
            var el = elementos[i];
            if (el.grupo != grupoActual)
            {
                if (grupos.Count > 0) grupos[grupos.Count - 1] = (grupos[grupos.Count - 1].rt, primero, i - primero);
                grupoActual = el.grupo; primero = i;
                RectTransform enc = null;
                if (plantillaFecha != null)
                {
                    enc = Instantiate(plantillaFecha, contenido);
                    enc.gameObject.SetActive(true);
                    encabezados.Add(enc);
                }
                grupos.Add((enc, i, 0));
            }
            var celda = Instantiate(plantillaCelda, contenido);
            celda.gameObject.SetActive(true);
            celda.indice = i; celda.dueño = this;
            bool conTitulo = !el.EsFoto;
            if (celda.titulo != null) { celda.titulo.text = conTitulo ? el.titulo : ""; celda.titulo.gameObject.SetActive(conTitulo); }
            if (celda.nuevo != null) celda.nuevo.SetActive(el.tipo == Tipo.Registro && !el.registro.visto);
            if (celda.iconoNota != null) celda.iconoNota.SetActive(el.EsFoto && !string.IsNullOrEmpty(el.nota));
            PonerEnCelda(celda, el);
            celdas.Add(celda);
        }
        if (grupos.Count > 0) grupos[grupos.Count - 1] = (grupos[grupos.Count - 1].rt, primero, elementos.Count - primero);
        foreach (var (rt, p, n) in grupos)
        {
            if (rt == null) continue;
            Texto(rt, "Fecha", elementos[p].grupo);
            string unidad = verFotos ? (n == 1 ? " foto" : " fotos") : EnRecompensas ? (n == 1 ? " recompensa" : " recompensas") : (n == 1 ? " entrada" : " entradas");
            Texto(rt, "Cuenta", n + unidad);
        }
        if (textoVacio != null)
        {
            textoVacio.gameObject.SetActive(elementos.Count == 0);
            bool buscando = buscar != null && buscar.text.Trim().Length > 0;
            textoVacio.text = buscando ? "No hay nada que coincida con la búsqueda."
                : verFotos ? "Todavía no hay fotos aquí.\nSaca la cámara con F y captura un buen momento."
                : "Aún no hay entradas en esta zona.\nBusca los puntos de información (E) y los momentos con el ícono de la cámara.";
        }
        anchoDibujado = -1f;
        Recolocar();
        MarcarCeldas();
        if (enfoque >= 0 && enfoque < celdas.Count) celdas[enfoque].Enfocar(true);
    }

    void PonerEnCelda(CeldaAeropedia celda, Elemento el)
    {
        var img = celda.foto;
        if (img == null) return;
        if (el.fija != null)
        {
            img.texture = el.fija; img.color = el.bloqueado ? new Color(1f, 1f, 1f, 0.9f) : Color.white;
            if (el.silueta) Encajar(img, celda.ventanaFoto); else Recortar(img, celda.ventanaFoto);
            return;
        }
        PonerMiniatura(img, el.archivo, celda.ventanaFoto);
    }

    /// <summary>Acomoda las celdas según el ancho y el tamaño del deslizador (sin volver a crearlas).</summary>
    void Recolocar()
    {
        if (contenido == null) return;
        float ancho = contenido.rect.width;
        if (ancho < 10f) return;
        float tam = Mathf.Lerp(120f, 280f, barraTamano != null ? barraTamano.valor : 0.35f);
        anchoDibujado = ancho;
        const float Margen = 18f, Espacio = 16f, AltoFecha = 46f;
        float altoFoto = tam * 0.66f, altoCelda = altoFoto + (verFotos ? 0f : 30f);
        int cols = Mathf.Max(1, Mathf.FloorToInt((ancho - 2f * Margen + Espacio) / (tam + Espacio)));
        float y = -10f;
        foreach (var (rt, p, n) in grupos)
        {
            if (rt != null) { rt.anchoredPosition = new Vector2(0f, y); rt.sizeDelta = new Vector2(0f, AltoFecha - 8f); }
            y -= AltoFecha;
            for (int k = 0; k < n; k++)
            {
                var celda = celdas[p + k];
                var rc = (RectTransform)celda.transform;
                int fila = k / cols, col = k % cols;
                rc.anchoredPosition = new Vector2(Margen + col * (tam + Espacio) + tam * 0.5f, y - fila * (altoCelda + Espacio) - altoCelda * 0.5f);
                rc.sizeDelta = new Vector2(tam, altoCelda);
                var marco = celda.ventanaFoto != null ? celda.ventanaFoto.parent as RectTransform : null;
                if (marco != null && marco != rc) marco.offsetMin = new Vector2(marco.offsetMin.x, verFotos ? 0f : 30f);
                var el = elementos[p + k];
                if (el.silueta) Encajar(celda.foto, celda.ventanaFoto); else Recortar(celda.foto, celda.ventanaFoto);
            }
            y -= Mathf.CeilToInt(n / (float)cols) * (altoCelda + Espacio) + 6f;
        }
        float extra = seleccion.Count > 0 ? 96f : 0f;                     // que la bandeja no tape la última fila
        contenido.sizeDelta = new Vector2(contenido.sizeDelta.x, Mathf.Max(-y + 10f + extra, 10f));
    }

    void MarcarCeldas()
    {
        for (int i = 0; i < celdas.Count; i++)
        {
            var el = elementos[i];
            celdas[i].Marcar(el.EsFoto && seleccion.Contains(el.ruta), modoSeleccion && el.EsFoto);
        }
    }

    // ================================================================== miniaturas (sin trabar el juego)
    void PonerMiniatura(RawImage img, string ruta, RectTransform marco)
    {
        if (img == null) return;
        if (string.IsNullOrEmpty(ruta)) { img.texture = null; img.color = new Color(0.8f, 0.9f, 1f); return; }
        if (miniaturas.TryGetValue(ruta, out var t) && t != null) { img.texture = t; img.color = Color.white; Recortar(img, marco); return; }
        img.texture = null; img.color = new Color(0.86f, 0.93f, 0.98f);
        if (!miniaturas.ContainsKey(ruta) && enCola.Add(ruta)) porCargar.Enqueue(ruta);
    }

    void CargarMiniaturas()
    {
        while (cargando < 3 && porCargar.Count > 0) StartCoroutine(CargarMiniatura(porCargar.Dequeue()));
    }

    static string CarpetaMiniaturas
    {
        get { string c = Path.Combine(RegistroAeropedia.Carpeta, "Miniaturas"); if (!Directory.Exists(c)) Directory.CreateDirectory(c); return c; }
    }

    static string RutaMiniatura(string ruta)
    {
        long largo = 0;
        try { largo = new FileInfo(ruta).Length; } catch { }
        return Path.Combine(CarpetaMiniaturas, Path.GetFileNameWithoutExtension(ruta) + "_" + largo + ".jpg");
    }

    /// <summary>
    /// Carga una miniatura: la decodificación del JPG va en otro hilo (UnityWebRequestTexture). La primera vez se reduce a
    /// 360 px y se guarda en Aeropedia/Miniaturas, así las siguientes veces se lee un archivo chiquito.
    /// </summary>
    IEnumerator CargarMiniatura(string ruta)
    {
        cargando++;
        Texture2D t = null;
        if (File.Exists(ruta))
        {
            string cache = RutaMiniatura(ruta);
            bool deCache = File.Exists(cache);
            using (var req = UnityWebRequestTexture.GetTexture(new Uri(deCache ? cache : ruta).AbsoluteUri, true))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success) t = DownloadHandlerTexture.GetContent(req);
            }
            if (t != null)
            {
                t.wrapMode = TextureWrapMode.Clamp;
                if (!deCache && t.width > AnchoMini)
                {
                    var chica = Reducir(t, AnchoMini, cache);
                    Destroy(t);
                    t = chica;
                }
            }
        }
        cargando--;
        enCola.Remove(ruta);
        if (this == null) { if (t != null) Destroy(t); yield break; }
        if (miniaturas.TryGetValue(ruta, out var vieja) && vieja != null && vieja != t) Destroy(vieja);
        miniaturas[ruta] = t;
        if (t == null) yield break;
        for (int i = 0; i < celdas.Count && i < elementos.Count; i++)
            if (elementos[i].archivo == ruta && elementos[i].fija == null) { celdas[i].foto.texture = t; celdas[i].foto.color = Color.white; Recortar(celdas[i].foto, celdas[i].ventanaFoto); }
        if (enDetalle >= 0 && enDetalle < elementos.Count && elementos[enDetalle].archivo == ruta) MostrarDetalles();
        foreach (var m in minis) if (m != null && m.name == ruta) { m.texture = t; m.color = Color.white; Recortar(m, m.rectTransform); }
    }

    /// <summary>Reduce en la tarjeta de video y guarda una copia JPG en "cache" (la escritura va en otro hilo).</summary>
    static Texture2D Reducir(Texture2D grande, int anchoMax, string cache)
    {
        int w = anchoMax, h = Mathf.Max(1, grande.height * anchoMax / grande.width);
        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var antes = RenderTexture.active;
        Graphics.Blit(grande, rt);
        RenderTexture.active = rt;
        var chica = new Texture2D(w, h, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };
        chica.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        byte[] jpg = chica.EncodeToJPG(85);
        chica.Apply(false, true);
        RenderTexture.active = antes;
        RenderTexture.ReleaseTemporary(rt);
        System.Threading.Tasks.Task.Run(() => { try { File.WriteAllBytes(cache, jpg); } catch { } });
        return chica;
    }

    /// <summary>La imagen llena su marco sin deformarse (recorta lo que sobra, centrado).</summary>
    static void Recortar(RawImage img, RectTransform marco)
    {
        if (img == null || img.texture == null) return;
        var r = (marco != null ? marco : img.rectTransform).rect;
        if (r.width < 1f || r.height < 1f) return;
        float asp = (float)img.texture.width / img.texture.height, objetivo = r.width / r.height;
        img.uvRect = asp > objetivo
            ? new Rect((1f - objetivo / asp) * 0.5f, 0f, objetivo / asp, 1f)
            : new Rect(0f, (1f - asp / objetivo) * 0.5f, 1f, asp / objetivo);
    }

    /// <summary>La silueta cabe entera y centrada en su marco, con aire alrededor.</summary>
    static void Encajar(RawImage img, RectTransform marco)
    {
        if (img == null || img.texture == null) return;
        var r = (marco != null ? marco : img.rectTransform).rect;
        if (r.width < 1f || r.height < 1f) return;
        float asp = (float)img.texture.width / img.texture.height, objetivo = r.width / r.height;
        const float Aire = 1.35f;
        float w = objetivo / asp * Aire, h = Aire;
        if (objetivo < asp) { w = Aire; h = asp / objetivo * Aire; }
        img.uvRect = new Rect((1f - w) * 0.5f, (1f - h) * 0.5f, w, h);
    }

    void LiberarMiniaturas()
    {
        StopAllCoroutines();
        cargando = 0;
        foreach (var t in miniaturas.Values) if (t != null) Destroy(t);
        miniaturas.Clear(); porCargar.Clear(); enCola.Clear();
        if (texVisor != null) { Destroy(texVisor); texVisor = null; }
    }

    // ================================================================== selección (HU-56)
    public void AlPasarCelda(CeldaAeropedia c, bool encima)
    {
        if (c.indice < 0 || c.indice >= elementos.Count) return;
        var el = elementos[c.indice];
        c.Marcar(el.EsFoto && seleccion.Contains(el.ruta), (modoSeleccion || encima) && el.EsFoto);
    }

    void MarcarVistoSiHaceFalta(int i)
    {
        var el = elementos[i];
        if (el.tipo != Tipo.Registro || el.registro.visto) return;
        RegistroAeropedia.MarcarVisto(el.registro.id);
        el.registro.visto = true;
        if (i < celdas.Count && celdas[i].nuevo != null) celdas[i].nuevo.SetActive(false);
    }

    public void AlHacerClic(int i)
    {
        if (i < 0 || i >= elementos.Count) return;
        var el = elementos[i];
        enDetalle = i;
        Enfocar(i);
        if (!el.EsFoto) { MarcarVistoSiHaceFalta(i); MostrarDetalles(); return; }
        var k = Keyboard.current;
        bool ctrl = k != null && k.ctrlKey.isPressed, shift = k != null && k.shiftKey.isPressed;
        if (shift && ancla >= 0 && ancla < elementos.Count)
        {
            if (!ctrl) seleccion.Clear();
            int a = Mathf.Min(ancla, i), b = Mathf.Max(ancla, i);
            for (int j = a; j <= b; j++) if (elementos[j].EsFoto) seleccion.Add(elementos[j].ruta);
        }
        else if (ctrl || modoSeleccion)
        {
            if (!seleccion.Remove(el.ruta)) seleccion.Add(el.ruta);
            ancla = i;
        }
        else
        {
            bool sola = seleccion.Count == 1 && seleccion.Contains(el.ruta);
            seleccion.Clear();
            if (!sola) seleccion.Add(el.ruta);
            ancla = i;
        }
        MarcarCeldas(); ActualizarBandeja(); MostrarDetalles();
    }

    void AlternarMarca(int i)
    {
        if (i < 0 || i >= elementos.Count || !elementos[i].EsFoto) return;
        var ruta = elementos[i].ruta;
        if (!seleccion.Remove(ruta)) seleccion.Add(ruta);
        ancla = i;
        MarcarCeldas(); ActualizarBandeja(); MostrarDetalles();
    }

    public void AlternarModoSeleccion()
    {
        if (!verFotos) { MostrarAviso("Abre \"Mis fotos\" para elegir fotos"); return; }
        modoSeleccion = !modoSeleccion;
        MarcarCeldas(); ActualizarTextos();
        MostrarAviso(modoSeleccion ? "Haz clic en las fotos que quieras elegir" : "Selección normal (Ctrl + clic para varias)");
    }

    public void SeleccionarTodo()
    {
        if (!verFotos) { MostrarAviso("Abre \"Mis fotos\" para elegir fotos"); return; }
        bool todas = elementos.Count > 0 && elementos.TrueForAll(e => seleccion.Contains(e.ruta));
        seleccion.Clear();
        if (!todas) foreach (var e in elementos) seleccion.Add(e.ruta);
        MarcarCeldas(); ActualizarBandeja(); MostrarDetalles();
    }

    public void QuitarSeleccion()
    {
        seleccion.Clear(); ancla = -1;
        MarcarCeldas(); ActualizarBandeja(); MostrarDetalles();
    }

    List<string> Elegidas()
    {
        var l = new List<string>();
        foreach (var e in elementos) if (e.EsFoto && seleccion.Contains(e.ruta)) l.Add(e.ruta);
        return l;
    }

    // ---- bandeja de Picasa: sube desde abajo cuando hay fotos elegidas
    float bandejaVisible;
    void AnimarBandeja(float dt)
    {
        if (grupoBandeja == null) return;
        bool ver = seleccion.Count > 0;
        bandejaVisible = Mathf.MoveTowards(bandejaVisible, ver ? 1f : 0f, dt * 6f);
        float e = bandejaVisible * bandejaVisible * (3f - 2f * bandejaVisible);
        grupoBandeja.alpha = e;
        grupoBandeja.blocksRaycasts = ver; grupoBandeja.interactable = ver;
        if (bandeja != null) bandeja.anchoredPosition = new Vector2(bandeja.anchoredPosition.x, Mathf.Lerp(-30f, 0f, e) + posBandejaY);
    }
    float posBandejaY = float.NaN;

    void ActualizarBandeja()
    {
        if (bandeja != null && float.IsNaN(posBandejaY)) posBandejaY = bandeja.anchoredPosition.y;
        int n = seleccion.Count;
        if (textoSeleccion != null) textoSeleccion.text = n == 1 ? "1 foto seleccionada" : n + " fotos seleccionadas";
        foreach (var m in minis) if (m != null) Destroy(m.gameObject);
        minis.Clear();
        Recolocar();
        if (contenedorMinis == null || plantillaMini == null) return;
        var elegidas = Elegidas();
        const int Max = 5;
        float w = plantillaMini.rectTransform.sizeDelta.x;
        for (int i = 0; i < Mathf.Min(Max, elegidas.Count); i++)
        {
            var m = Instantiate(plantillaMini, contenedorMinis);
            m.gameObject.SetActive(true);
            m.name = elegidas[i];
            m.rectTransform.anchoredPosition = new Vector2(i * (w * 0.62f), (i % 2 == 0 ? 0f : 3f));
            m.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (i % 3 - 1) * 4f);   // montoncito desordenado, como en Picasa
            if (miniaturas.TryGetValue(elegidas[i], out var t) && t != null) { m.texture = t; m.color = Color.white; Recortar(m, m.rectTransform); }
            else { m.texture = null; if (!miniaturas.ContainsKey(elegidas[i]) && enCola.Add(elegidas[i])) porCargar.Enqueue(elegidas[i]); }
            minis.Add(m);
        }
        if (textoMas != null) { textoMas.gameObject.SetActive(elegidas.Count > Max); textoMas.text = "+" + (elegidas.Count - Max); }
    }

    string NombreSeccion()
    {
        if (zona == Todas) return "Todas las zonas";
        if (EnRecompensas) return "Recompensas";
        return RegistroAeropedia.BuscarZona(zona).nombre;
    }

    void ActualizarTextos()
    {
        string album = EnRecompensas ? "Recompensas" : verFotos ? "Mis fotos" : "Registros";
        string seccion = NombreSeccion();
        if (textoRuta != null) textoRuta.text = EnRecompensas ? "Aeropedia   ›   Recompensas" : "Aeropedia   ›   " + seccion + "   ›   " + album;
        if (textoCentro != null) textoCentro.text = EnRecompensas ? "Recompensas" : album + "  ·  " + seccion;
        int n = elementos.Count;
        if (textoCuenta != null)
        {
            if (EnRecompensas) textoCuenta.text = RecompensasAeropedia.Logradas + " de " + RecompensasAeropedia.Todas.Count + " logradas";
            else if (verFotos) textoCuenta.text = n + (n == 1 ? " foto" : " fotos");
            else { var (h, t) = RegistroAeropedia.Progreso(zona); textoCuenta.text = h + " de " + t + " descubiertas"; }
        }
        if (textoEstado != null)
        {
            if (EnRecompensas) textoEstado.text = RecompensasAeropedia.Logradas + " de " + RecompensasAeropedia.Todas.Count + " recompensas";
            else if (zona == Todas) textoEstado.text = RegistroAeropedia.TotalFotos + " fotos en total";
            else { var (h, t) = RegistroAeropedia.Progreso(zona); textoEstado.text = seccion + ":  " + h + "/" + t + "  ·  " + RegistroAeropedia.Fotos(zona).Count + " fotos"; }
        }
        if (encendidoSeleccionar != null) encendidoSeleccionar.SetActive(modoSeleccion);
        foreach (var b in new[] { botonSeleccionar, botonTodo, botonEliminar })
            if (b != null) { var cg = b.GetComponent<CanvasGroup>(); if (cg != null) { cg.alpha = verFotos ? 1f : 0.4f; cg.interactable = verFotos; } }
    }

    // ---- panel de información (Windows Photo Gallery)
    void MostrarDetalles()
    {
        var elegidas = Elegidas();
        Elemento el = enDetalle >= 0 && enDetalle < elementos.Count ? elementos[enDetalle] : null;
        if (el == null && elegidas.Count > 0) el = elementos.Find(e => e.ruta == elegidas[0]);
        if (previa != null)
        {
            Texture t = el != null ? el.fija : null;
            if (t == null && el != null && el.archivo != null && miniaturas.TryGetValue(el.archivo, out var m)) t = m;
            previa.texture = t; previa.color = t != null ? Color.white : new Color(0.86f, 0.93f, 0.98f);
            if (el != null && el.silueta) Encajar(previa, previa.rectTransform); else Recortar(previa, previa.rectTransform);
        }
        if (botonPortada != null) botonPortada.gameObject.SetActive(false);
        if (el == null)
        {
            if (detTitulo != null) detTitulo.text = "Nada elegido";
            if (detDatos != null) detDatos.text = NombreSeccion();
            if (detTexto != null) detTexto.text = EnRecompensas ? "Haz clic en una recompensa para ver cómo se gana."
                                               : verFotos ? "Haz clic en una foto para ver su información." : "Haz clic en una entrada para leerla.";
            if (detNotaGrupo != null) detNotaGrupo.SetActive(false);
            if (botonNotaDetalle != null) botonNotaDetalle.gameObject.SetActive(false);
            return;
        }
        string zonaNombre = el.zona == "Recompensas" ? "Recompensa" : RegistroAeropedia.BuscarZona(el.zona).nombre;
        if (detTitulo != null) detTitulo.text = elegidas.Count > 1 ? elegidas.Count + " fotos seleccionadas" : el.titulo;
        if (detDatos != null)
            detDatos.text = el.tipo == Tipo.Pendiente ? zonaNombre + "  ·  Por descubrir"
                          : el.tipo == Tipo.Recompensa ? (el.bloqueado ? "Por lograr" : "¡Lograda!")
                          : zonaNombre + "  ·  " + el.fecha.ToString("d MMM yyyy", es);
        string texto = el.EsFoto ? (el.texto ?? "Foto tomada con la Glossy Cam.") : el.texto;
        if (el.tipo == Tipo.Registro && el.registro.tipo == "momento")
        {
            int n = RegistroAeropedia.FotosDelEvento(el.registro.id).Count;
            texto += "\n\n" + (n <= 1 ? "Tienes 1 foto de este momento." : "Tienes " + n + " fotos de este momento: elige la portada en Mis fotos.");
        }
        if (detTexto != null) detTexto.text = Parrafos(texto);
        if (scrollDetalle != null) scrollDetalle.verticalNormalizedPosition = 1f;
        if (detNotaGrupo != null) detNotaGrupo.SetActive(el.EsFoto && !string.IsNullOrEmpty(el.nota));
        if (detNota != null) detNota.text = el.nota ?? "";
        if (botonNotaDetalle != null)
        {
            botonNotaDetalle.gameObject.SetActive(el.EsFoto);
            Texto(botonNotaDetalle.transform, "Texto", string.IsNullOrEmpty(el.nota) ? "Agregar nota" : "Editar nota");
        }
        // HU-53, CA3: una foto de un momento puede ser la portada de su entrada
        if (botonPortada != null && el.EsFoto && elegidas.Count <= 1)
        {
            var d = RegistroAeropedia.Foto(el.ruta);
            var r = string.IsNullOrEmpty(d.evento) ? null : RegistroAeropedia.BuscarRegistro(d.evento);
            if (r != null)
            {
                botonPortada.gameObject.SetActive(true);
                bool yaEs = r.portada == Path.GetFileName(el.ruta);
                Texto(botonPortada.transform, "Texto", yaEs ? "Es la portada" : "Usar como portada");
                botonPortada.interactable = !yaEs;
            }
        }
    }

    void UsarComoPortada()
    {
        if (enDetalle < 0 || enDetalle >= elementos.Count || !elementos[enDetalle].EsFoto) return;
        var ruta = elementos[enDetalle].ruta;
        var d = RegistroAeropedia.Foto(ruta);
        if (string.IsNullOrEmpty(d.evento)) return;
        RegistroAeropedia.FijarPortada(d.evento, ruta);
        var r = RegistroAeropedia.BuscarRegistro(d.evento);
        MostrarAviso("Ahora es la portada de \"" + (r != null ? r.titulo : "el momento") + "\"");
        MostrarDetalles();
    }

    // ================================================================== visor y presentación
    public void AbrirVisor(int i)
    {
        if (visor == null || elementos.Count == 0) return;
        visor.SetActive(true);
        indiceVisor = -1;
        MostrarEnVisor(Mathf.Clamp(i, 0, elementos.Count - 1));
        PintarPresentacion();
    }

    public void IniciarPresentacion()
    {
        if (elementos.Count == 0) { MostrarAviso("No hay nada para mostrar aquí"); return; }
        presentacion = true; relojPresentacion = 0f;
        AbrirVisor(enfoque >= 0 ? enfoque : enDetalle >= 0 ? enDetalle : 0);
    }

    void PintarPresentacion()
    {
        if (iconoPresentacion != null) iconoPresentacion.sprite = presentacion ? spritePausa : spritePlay;
    }

    void MoverVisor(int paso)
    {
        if (elementos.Count == 0) return;
        MostrarEnVisor(((indiceVisor + paso) % elementos.Count + elementos.Count) % elementos.Count);
    }

    void MostrarEnVisor(int i)
    {
        if (i == indiceVisor) return;
        indiceVisor = i;
        var el = elementos[i];
        MarcarVistoSiHaceFalta(i);
        if (texVisor != null) { Destroy(texVisor); texVisor = null; }
        // primero la miniatura (al instante) y después la imagen grande (se carga en otro hilo)
        Texture t = el.fija;
        if (t == null && el.archivo != null) { miniaturas.TryGetValue(el.archivo, out var m); t = m; }
        PonerEnVisor(t, el.silueta);
        if (el.fija == null && el.archivo != null) StartCoroutine(CargarGrande(el.archivo, ++pedidoVisor));
        if (visorTitulo != null) visorTitulo.text = el.titulo;
        if (visorDatos != null)
            visorDatos.text = el.tipo == Tipo.Recompensa ? (el.bloqueado ? "Por lograr" : "Recompensa lograda")
                            : el.tipo == Tipo.Pendiente ? RegistroAeropedia.BuscarZona(el.zona).nombre + "  ·  Por descubrir"
                            : RegistroAeropedia.BuscarZona(el.zona).nombre + "  ·  " + (el.EsFoto ? "Tomada" : "Registrada") + " el " + el.fecha.ToString("d 'de' MMMM 'de' yyyy", es);
        string texto = el.EsFoto ? (string.IsNullOrEmpty(el.nota) ? el.texto : "Nota: " + el.nota) : el.texto;
        if (visorTexto != null) visorTexto.text = Parrafos(texto);
        if (scrollVisor != null) scrollVisor.verticalNormalizedPosition = 1f;
        if (visorContador != null) visorContador.text = (i + 1) + " / " + elementos.Count;
        enDetalle = i;
        Enfocar(i);
        MostrarDetalles();
    }

    void PonerEnVisor(Texture t, bool silueta)
    {
        if (visorFoto == null) return;
        visorFoto.texture = t;
        visorFoto.color = t != null ? Color.white : new Color(1f, 1f, 1f, 0.1f);
        visorFoto.uvRect = new Rect(0, 0, 1, 1);
        if (areaVisor == null || t == null) return;
        var r = areaVisor.rect;
        float asp = (float)t.width / t.height;
        float w = r.width, h = w / asp;
        if (h > r.height) { h = r.height; w = h * asp; }
        if (silueta) { w *= 0.5f; h *= 0.5f; }
        visorFoto.rectTransform.sizeDelta = new Vector2(w, h);
    }

    IEnumerator CargarGrande(string ruta, int pedido)
    {
        Texture2D t = null;
        using (var req = UnityWebRequestTexture.GetTexture(new Uri(ruta).AbsoluteUri, true))
        {
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success) t = DownloadHandlerTexture.GetContent(req);
        }
        if (t == null) yield break;
        if (pedido != pedidoVisor || visor == null || !visor.activeSelf) { Destroy(t); yield break; }
        if (texVisor != null) Destroy(texVisor);
        texVisor = t;
        PonerEnVisor(t, false);
    }

    public void CerrarVisor()
    {
        presentacion = false;
        pedidoVisor++;
        if (visor != null) visor.SetActive(false);
        if (texVisor != null) { Destroy(texVisor); texVisor = null; }
        indiceVisor = -1;
    }

    // ================================================================== acciones con confirmación
    List<string> ElegidasOEnfocada()
    {
        var l = Elegidas();
        int i = enfoque >= 0 ? enfoque : enDetalle;
        if (l.Count == 0 && i >= 0 && i < elementos.Count && elementos[i].EsFoto) l.Add(elementos[i].ruta);
        return l;
    }

    public void PedirBorrar()
    {
        if (!verFotos) { MostrarAviso("Solo se pueden borrar fotos (en Mis fotos)"); return; }
        var l = ElegidasOEnfocada();
        if (l.Count == 0) { MostrarAviso("Elige una o varias fotos primero"); return; }
        AbrirDialogo(l.Count == 1 ? "¿Borrar esta foto?" : "¿Borrar " + l.Count + " fotos?",
                     "Se borrarán de la Aeropedia y del juego. Esta acción no se puede deshacer.", "Borrar", "Cancelar", false, null, () =>
        {
            foreach (var r in l)
            {
                if (miniaturas.TryGetValue(r, out var t)) { if (t != null) Destroy(t); miniaturas.Remove(r); }
                try { var c = RutaMiniatura(r); if (File.Exists(c)) File.Delete(c); } catch { }
            }
            int n = RegistroAeropedia.BorrarFotos(l);
            seleccion.Clear(); enDetalle = -1; enfoque = -1;
            Recargar();
            MostrarAviso(n == 1 ? "Se borró 1 foto" : "Se borraron " + n + " fotos");
        });
    }

    public void PedirGuardar()
    {
        var l = ElegidasOEnfocada();
        if (l.Count == 0) { MostrarAviso("Elige una o varias fotos primero"); return; }
#if UNITY_WEBGL && !UNITY_EDITOR
        string mensaje = "Se descargarán con su marco, tal como las tomaste.";
#else
        string mensaje = "Se copiarán en JPG con su marco a la carpeta Imágenes › Glossy Horizons, con la zona y la fecha en el nombre. En la Aeropedia se quedan igual.";
#endif
        AbrirDialogo(l.Count == 1 ? "¿Guardar esta foto en tu PC?" : "¿Guardar " + l.Count + " fotos en tu PC?",
                     mensaje, "Guardar", "Cancelar", false, null, () =>
        {
            int n = RegistroAeropedia.ExportarFotos(l, out string error);
            if (error != null)
            {
                AbrirDialogo("No se pudieron guardar las fotos", error + (n > 0 ? "\n(Se guardaron " + n + " de " + l.Count + ".)" : ""), "Aceptar", null, false, null, null);
                return;
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            MostrarAviso(n == 1 ? "1 foto descargada" : n + " fotos descargadas");
#else
            AbrirDialogo(n == 1 ? "1 foto guardada en Imágenes/Glossy Horizons" : n + " fotos guardadas en Imágenes/Glossy Horizons",
                         (n == 1 ? "La foto quedó" : "Las fotos quedaron") + " en tu carpeta Imágenes › Glossy Horizons.", "Abrir carpeta", "Listo", false, null,
                         RegistroAeropedia.AbrirCarpetaExportar);
#endif
        });
    }

    public void PedirNota()
    {
        var l = ElegidasOEnfocada();
        if (l.Count == 0) { MostrarAviso("Elige una o varias fotos primero"); return; }
        string comun = RegistroAeropedia.Foto(l[0]).nota ?? "";
        foreach (var r in l) if ((RegistroAeropedia.Foto(r).nota ?? "") != comun) { comun = ""; break; }
        AbrirDialogo(l.Count == 1 ? "Nota de la foto" : "Nota para " + l.Count + " fotos",
                     "Escribe algo para recordar este momento (máximo " + MaxNota + " letras). Déjala vacía para borrarla.", "Guardar nota", "Cancelar", true, comun, () =>
        {
            string texto = dlgCampo != null ? dlgCampo.text : "";
            RegistroAeropedia.PonerNota(l, texto);
            Recargar();
            MostrarAviso(string.IsNullOrWhiteSpace(texto) ? "Nota borrada" : l.Count == 1 ? "Nota guardada" : "Nota guardada en " + l.Count + " fotos");
        });
    }

    void AbrirDialogo(string titulo, string mensaje, string aceptar, string cancelar, bool conCampo, string texto, Action accion, Action alCancelarDlg = null)
    {
        if (dialogo == null) { accion?.Invoke(); return; }
        alAceptar = accion; alCancelar = alCancelarDlg;
        dialogo.SetActive(true);
        if (dlgTitulo != null) dlgTitulo.text = titulo;
        if (dlgMensaje != null) dlgMensaje.text = mensaje;
        if (dlgTextoAceptar != null) dlgTextoAceptar.text = aceptar;
        if (dlgCancelar != null) dlgCancelar.gameObject.SetActive(cancelar != null);
        if (dlgTextoCancelar != null && cancelar != null) dlgTextoCancelar.text = cancelar;
        if (dlgCampo != null)
        {
            dlgCampo.gameObject.SetActive(conCampo);
            if (conCampo)
            {
                dlgCampo.text = texto ?? "";
                if (dlgContador != null) dlgContador.text = dlgCampo.text.Length + " / " + MaxNota;
                dlgCampo.Select(); dlgCampo.ActivateInputField();
            }
        }
        if (dlgContador != null) dlgContador.gameObject.SetActive(conCampo);
        if (cajaDialogo != null) cajaDialogo.sizeDelta = new Vector2(cajaDialogo.sizeDelta.x, conCampo ? 380f : 250f);
    }

    void AceptarDialogo()
    {
        var a = alAceptar;
        CerrarDialogo();
        a?.Invoke();
    }

    void CancelarDialogo()
    {
        var c = alCancelar;
        CerrarDialogo();
        c?.Invoke();
    }

    void CerrarDialogo()
    {
        alAceptar = null; alCancelar = null;
        if (dialogo != null) dialogo.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    // ================================================================== avisos (HU-50, HU-52, HU-55)
    void MostrarAviso(string texto)
    {
        if (textoAvisoVentana != null) textoAvisoVentana.text = texto;
        if (avisoVentana != null) avisoVentana.Mostrar();
    }

    void AlRegistrar(RegistroAeropedia.Registro r)
    {
        avisos.Enqueue(r);
        ActualizarInsignia();
    }

    void ActualizarInsignia()
    {
        int n = RegistroAeropedia.RegistrosNuevos;
        if (insignia != null) insignia.SetActive(n > 0);
        if (textoInsignia != null) textoInsignia.text = n > 9 ? "9+" : n.ToString();
    }

    void AbrirDesdeAviso()
    {
        if (registroToast == null || estado != Estado.Inactiva) return;
        abrirEnRegistro = registroToast;
        tToast = Mathf.Max(tToast, duracionToast - 0.3f);
        Abrir();
        if (estado == Estado.Inactiva) abrirEnRegistro = null;          // no se pudo abrir ahora
    }

    /// <summary>"¡Registro nuevo guardado en la Aeropedia!": sube desde abajo con la imagen, el título y una campanita.</summary>
    void Avisos(float dt)
    {
        if (toast == null || grupoToast == null) return;
        bool visibleHud = (lienzo == null || lienzo.enabled) && toast.gameObject.activeInHierarchy;   // los kioscos apagan el HUD
        if (tToast >= duracionToast && avisos.Count > 0 && visibleHud && estado == Estado.Inactiva)
        {
            var r = avisos.Dequeue();
            tToast = 0f;
            // muchos de golpe (el carrusel guarda 10): un solo aviso que los cuenta a todos
            int juntos = 1;
            if (avisos.Count >= 2) { juntos += avisos.Count; avisos.Clear(); }
            duracionToast = avisos.Count > 0 ? 2.6f : 3.8f;
            registroToast = r.id;
            if (toastTitulo != null) toastTitulo.text = juntos > 1 ? "¡" + juntos + " registros nuevos guardados en la Aeropedia!" : "¡Registro nuevo guardado en la Aeropedia!";
            if (toastTexto != null) toastTexto.text = r.titulo + (juntos > 1 ? " y " + (juntos - 1) + " más" : "") + "  ·  " + RegistroAeropedia.BuscarZona(r.zona).nombre + "     (I · abrir)";
            if (texToast != null) { Destroy(texToast); texToast = null; }
            var e = RegistroAeropedia.Entrada(r.id);
            Texture img = e != null && e.imagen != null && string.IsNullOrEmpty(r.portada) ? e.imagen : null;
            if (img == null) { texToast = CargarImagenDirecta(RegistroAeropedia.RutaImagen(r), 256); img = texToast; }
            if (toastImagen != null) { toastImagen.texture = img; toastImagen.color = img != null ? Color.white : new Color(0.8f, 0.9f, 1f); Recortar(toastImagen, toastImagen.rectTransform); }
            // ArchivoRegistro; los momentos ya sonaron con MomentoCaptado al tomar la foto
            var clip = sonidoArchivoRegistro != null ? sonidoArchivoRegistro : sonidoRegistro;
            if (fuenteAudio != null && clip != null && (r.tipo != "momento" || juntos > 1)) fuenteAudio.PlayOneShot(clip, 0.7f);
        }
        if (visibleHud) tToast += dt;
        float a = tToast < duracionToast ? Mathf.Clamp01(tToast * 5f) * Mathf.Clamp01((duracionToast - tToast) * 3f) : 0f;
        grupoToast.alpha = a;
        grupoToast.blocksRaycasts = a > 0.3f && estado == Estado.Inactiva;
        if (a <= 0f && tToast >= duracionToast) registroToast = null;
        float baja = 1f - Mathf.Clamp01(tToast * 4f);
        toast.anchoredPosition = posToast - new Vector2(0f, 90f * baja * baja);   // sube desde abajo
    }

    /// <summary>
    /// HU-52, CA2: cerca de un momento sin fotografiar aparece "¡Buen momento para tomar una foto!" (arriba, bajo el aviso).
    /// Cerca del carrusel del mariposario con imágenes por guardar, la misma píldora invita a hacerle clic.
    /// </summary>
    void PistaMomento(float dt)
    {
        if (pistaMomento == null) return;
        bool ver = false;
        if (estado == Estado.Inactiva && !ModoCamaraHUD.EnUso && (lienzo == null || lienzo.enabled))
        {
            if (jugador == null) jugador = FindAnyObjectByType<ControladorJugador>();
            if (jugador != null && jugador.enabled)
            {
                var pos = jugador.transform.position;
                bool carrusel = CarruselAeropedia.Cerca(pos);
                ver = carrusel || MomentoFoto.Cercano(pos) != null;
                if (ver) PintarPista(carrusel);
            }
        }
        pistaMomento.alpha = Mathf.MoveTowards(pistaMomento.alpha, ver ? 1f : 0f, dt * 4f);
        var rt = (RectTransform)pistaMomento.transform;
        rt.localScale = Vector3.one * (1f + 0.025f * Mathf.Sin(Time.unscaledTime * 4f) * pistaMomento.alpha);
    }

    int pistaPintada = -1;
    void PintarPista(bool carrusel)
    {
        int modo = carrusel ? 1 : 0;
        if (modo == pistaPintada) return;
        pistaPintada = modo;
        Texto(pistaMomento.transform, "Titulo", carrusel ? "¡Mira el carrusel de mariposas!" : "¡Buen momento para tomar una foto!");
        Texto(pistaMomento.transform, "Tecla", carrusel ? "Clic en una pantalla · guardar sus imágenes" : "F · sacar la cámara");
    }

    /// <summary>Lee una imagen chica del disco al instante (para el aviso: es una sola).</summary>
    static Texture2D CargarImagenDirecta(string ruta, int anchoMax)
    {
        try
        {
            if (string.IsNullOrEmpty(ruta) || !File.Exists(ruta)) return null;
            var t = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (!t.LoadImage(File.ReadAllBytes(ruta))) { Destroy(t); return null; }
            t.wrapMode = TextureWrapMode.Clamp;
            if (t.width <= anchoMax) return t;
            var chica = Reducir(t, anchoMax, Path.Combine(CarpetaMiniaturas, "aviso_" + Path.GetFileName(ruta)));
            Destroy(t);
            return chica;
        }
        catch (Exception e) { Debug.LogWarning("[Aeropedia] No se pudo leer " + ruta + ": " + e.Message); return null; }
    }

    /// <summary>Campanita de vidrio para el aviso de registro nuevo (generada: dos notas brillantes que suben).</summary>
    static AudioClip CrearCampanita()
    {
        const int Frec = 44100;
        float dur = 0.9f;
        int n = (int)(Frec * dur);
        var datos = new float[n];
        float[] notas = { 1318.5f, 1975.5f };   // mi y si agudos
        float[] inicio = { 0f, 0.11f };
        for (int k = 0; k < notas.Length; k++)
        {
            int i0 = (int)(inicio[k] * Frec);
            for (int i = i0; i < n; i++)
            {
                float t = (i - i0) / (float)Frec;
                float env = Mathf.Exp(-t * 5.5f) * Mathf.Clamp01(t * 200f);
                float s = Mathf.Sin(2f * Mathf.PI * notas[k] * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * notas[k] * 2.01f * t) * Mathf.Exp(-t * 9f);
                datos[i] += s * env * 0.32f;
            }
        }
        var clip = AudioClip.Create("Aeropedia_Registro", n, 1, Frec, false);
        clip.SetData(datos, 0);
        return clip;
    }
}

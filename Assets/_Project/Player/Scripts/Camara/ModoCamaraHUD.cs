// HU-45 (épica E11 · Cámara fotográfica): interfaz del modo cámara.
// Va en el Canvas del HUD (lo arma CrearHUDJugador.Camara). El orbe "Cámara" del HUD llama a Alternar().
//
// Al entrar:
//   - el personaje saca la cámara (la CamaraBot en miniatura, con su cara mirándolo) y la levanta
//   - la vista pasa por encima de su hombro y entra al visor (CamaraJugador.ModoFoto)
//   - el resto del HUD se oculta y aparece la interfaz de cámara digital de los 2000 + Frutiger Aero:
//       visor con esquinas, cuadrícula de tercios y retícula; arriba "REC", pila, zoom y "Glossy Cam";
//       a la derecha el panel de vidrio con los 4 botones: Tomar foto, Acercar, Alejar y Marcos;
//       abajo la fecha naranja (como las cámaras de antes) y la ayuda de controles
// Al salir todo vuelve como estaba (la vista de exploración no pierde su configuración).
//
// Controles (teclado y mouse / mando):
//   F  / cruceta arriba              -> entrar o salir del modo cámara
//   Esc / B (Circle)                 -> salir
//   mouse (sin clic, estilo Roblox) / palanca der. -> encuadrar;  Alt (mantener) -> cursor libre para los botones
//   WASD / palanca izq.              -> caminar con la cámara levantada (sin correr ni saltar)
//   clic o Espacio o Enter / RT o A  -> tomar foto
//   E o rueda arriba / RB            -> acercar
//   Q o rueda abajo  / LB            -> alejar
//   R / Y (Triangle)                 -> marcos
// Tomar foto lo hace DisparoCamara (HU-46), el zoom ZoomCamara (HU-47) y los marcos MarcosCamara (HU-48), en el mismo objeto.
// Las funciones de los botones llegan en sus propias historias (foto HU-46, zoom HU-47, marcos HU-48):
// se conectan a los eventos TomarFoto, Acercar, Alejar y AbrirMarcos. Mientras nadie los use, el botón
// responde (se hunde, la camarita presiona su botón) y avisa que esa función llega pronto.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ModoCamaraHUD : MonoBehaviour
{
    /// <summary>Súbela al cambiar la interfaz: el HUD se rearma solo al abrir Unity (ver CrearHUDJugador.Camara).</summary>
    public int versionUI;

    [Header("Interfaz (la arma CrearHUDJugador)")]
    public GameObject interfaz;                  // raíz de la interfaz de cámara (empieza oculta)
    public CanvasGroup grupo;
    public RectTransform barraSuperior, panelBotones, barraInferior, visor;
    public Image cortina;                        // negro del "obturador" que se abre al entrar
    public Button botonFoto, botonAcercar, botonAlejar, botonMarcos, botonSalir;
    public Text textoFecha, textoZoom, textoAyuda;
    public Image puntoRec;
    public BotonProximamente avisoNoSePuede;     // sobre el orbe de Cámara: "aquí no puedes usar la cámara"
    public BotonProximamente avisoCentro;        // mensajes cortos en el centro del visor
    public Text textoAvisoCentro;

    [Header("Cámara en manos")]
    public GameObject prefabCamaraMano;          // Core/Prefabs/CamaraBot.prefab

    [Header("Teclas")]
    public Key tecla = Key.F;

    /// <summary>true mientras el modo cámara está activo (las otras ventanas no se abren).</summary>
    public static bool EnUso { get; private set; }
    public bool Activo { get; private set; }
    /// <summary>La cámara que tiene el personaje en las manos (null antes de usar el modo cámara).</summary>
    public CamaraEnManos EnManos => enManos;
    public AnimacionGel AnimJugador => animJugador;
    public CamaraJugador CamaraJugador => camaraJugador;
    /// <summary>true si lo último que se usó fue el mando (para mostrar la ayuda de botones correcta).</summary>
    public bool UsandoMando => usandoMando;
    /// <summary>true mientras se mantiene la tecla / botón del mando de acercar (HU-47: zoom continuo).</summary>
    public bool AcercarMantenido => Activo && acercar.IsPressed();
    public bool AlejarMantenido => Activo && alejar.IsPressed();

    // Eventos para las siguientes historias (HU-46, HU-47, HU-48)
    public event Action TomarFoto, Acercar, Alejar, AbrirMarcos;

    InputAction alternar, salir, foto, acercar, alejar, marcos, bloqueoMouse;
    ControladorJugador jugador;
    CamaraJugador camaraJugador;
    AnimacionGel animJugador;
    CamaraEnManos enManos;
    readonly List<GameObject> ocultados = new List<GameObject>();
    float peso;                                  // 0..1 de la interfaz (sigue a la vista)
    float tCortina = 99f;
    bool cortinaHecha, usandoMando;
    Vector2 posBarraSup, posPanel, posBarraInf;
    readonly Dictionary<Button, float> golpe = new Dictionary<Button, float>();
    float siguienteFecha;

    void Awake()
    {
        alternar = new InputAction("CamaraAlternar", binding: "<Keyboard>/" + tecla.ToString().ToLower());
        alternar.AddBinding("<Gamepad>/dpad/up");
        salir = new InputAction("CamaraSalir", binding: "<Keyboard>/escape");
        salir.AddBinding("<Keyboard>/x");
        salir.AddBinding("<Gamepad>/buttonEast");
        // Shift: activar / quitar el "shift lock" (mouse que apunta solo, estilo Roblox)
        bloqueoMouse = new InputAction("CamaraBloqueoMouse", binding: "<Keyboard>/leftShift");
        bloqueoMouse.AddBinding("<Keyboard>/rightShift");
        foto = new InputAction("CamaraFoto", binding: "<Keyboard>/space");
        foto.AddBinding("<Keyboard>/enter"); foto.AddBinding("<Keyboard>/numpadEnter");
        foto.AddBinding("<Gamepad>/rightTrigger"); foto.AddBinding("<Gamepad>/buttonSouth");
        acercar = new InputAction("CamaraAcercar", binding: "<Keyboard>/e");
        acercar.AddBinding("<Gamepad>/rightShoulder");
        alejar = new InputAction("CamaraAlejar", binding: "<Keyboard>/q");
        alejar.AddBinding("<Gamepad>/leftShoulder");
        marcos = new InputAction("CamaraMarcos", binding: "<Keyboard>/r");
        marcos.AddBinding("<Gamepad>/buttonNorth");
    }

    void OnEnable() { alternar.Enable(); salir.Enable(); bloqueoMouse.Enable(); foto.Enable(); acercar.Enable(); alejar.Enable(); marcos.Enable(); }
    void OnDisable() { alternar.Disable(); salir.Disable(); bloqueoMouse.Disable(); foto.Disable(); acercar.Disable(); alejar.Disable(); marcos.Disable(); }

    void Start()
    {
        if (barraSuperior != null) posBarraSup = barraSuperior.anchoredPosition;
        if (panelBotones != null) posPanel = panelBotones.anchoredPosition;
        if (barraInferior != null) posBarraInf = barraInferior.anchoredPosition;
        if (interfaz != null) interfaz.SetActive(false);
        if (textoAyuda != null) { textoAyuda.resizeTextForBestFit = true; textoAyuda.resizeTextMinSize = 13; textoAyuda.resizeTextMaxSize = 20; }
        Conectar(botonFoto, PulsarFoto);
        Conectar(botonAcercar, PulsarAcercar);
        Conectar(botonAlejar, PulsarAlejar);
        Conectar(botonMarcos, PulsarMarcos);
        Conectar(botonSalir, Cerrar);
    }

    void OnDestroy() { if (Activo) EnUso = false; }

    static void Conectar(Button b, UnityEngine.Events.UnityAction accion) { if (b != null) b.onClick.AddListener(accion); }

    // ================================================================== abrir / cerrar
    public void Alternar() { if (Activo) Cerrar(); else Abrir(); }

    public void Abrir()
    {
        if (Activo || interfaz == null || AeropediaHUD.EnUso) return;
        if (IntroJuego.HerramientasBloqueadas) { IntroJuego.AvisarBloqueo(); return; }   // el HelperBot la entrega en la bienvenida
        jugador = FindAnyObjectByType<ControladorJugador>();
        if (jugador == null) return;
        animJugador = jugador.GetComponent<AnimacionGel>();
        camaraJugador = jugador.GetComponent<CamaraJugador>();
        // en el aire o derretido como charco no se puede sacar la cámara
        if (!jugador.EnSuelo || (animJugador != null && animJugador.EnCharco))
        {
            if (avisoNoSePuede != null) avisoNoSePuede.Mostrar();
            return;
        }

        // una ventana a la vez (Personalización pausa al jugador: se cierra antes de seguir)
        var colores = FindAnyObjectByType<PanelColoresHUD>(); if (colores != null && colores.Abierto) colores.Cerrar();
        var emotes = FindAnyObjectByType<PanelEmotesHUD>(); if (emotes != null && emotes.Abierto) emotes.Cerrar();
        var musica = FindAnyObjectByType<PanelMusicaHUD>(); if (musica != null && musica.Abierto) musica.Cerrar();
        if (!jugador.enabled) { if (avisoNoSePuede != null) avisoNoSePuede.Mostrar(); return; }

        Activo = EnUso = true;
        jugador.ModoCamara = true;                                 // camina despacio, sin correr ni saltar
        if (camaraJugador != null) camaraJugador.ModoFoto(true);
        enManos = jugador.GetComponent<CamaraEnManos>();
        if (enManos == null) enManos = jugador.gameObject.AddComponent<CamaraEnManos>();
        if (enManos.prefabCamara == null) enManos.prefabCamara = prefabCamaraMano;
        enManos.Sostener(true);
        // la vista se detiene frente a la pantalla de la camarita: se enciende, carga y sonríe; después entra al visor
        encendidoPedido = false; tListaCamara = -1f; tEntrada = 0f;
        if (camaraJugador != null) { camaraJugador.BotEnManos = enManos.Bot; camaraJugador.EntrarVisorFoto = enManos.Bot == null; }

        // el resto del HUD se oculta (se restaura tal cual al salir)
        ocultados.Clear();
        foreach (Transform hijo in transform)
            if (hijo.gameObject != interfaz && hijo.gameObject.activeSelf && hijo.name != "ToastAeropedia")   // el aviso de la Aeropedia sigue a la vista (HU-53)
            { ocultados.Add(hijo.gameObject); hijo.gameObject.SetActive(false); }

        interfaz.SetActive(true);
        cortinaHecha = false;
        tCortina = 99f;
        ActualizarFecha();
    }

    // ---- encendido de la camarita al sacarla
    [Tooltip("Player/Audio/Aeropedia/AntesDeHablar: el HelperBot al encenderse (el mismo de la Aeropedia); se entra al visor cuando termina")]
    public AudioClip sonidoAntesDeHablar;
    AudioSource fuenteEncendido;
    bool encendidoPedido;
    float tListaCamara = -1f, tEntrada, finSonidoCamara;

    void EncenderCamarita(float dt)
    {
        if (camaraJugador == null || camaraJugador.EntrarVisorFoto) return;
        tEntrada += dt;
        var bot = enManos != null ? enManos.Bot : null;
        if (bot == null || tEntrada > 5f) { camaraJugador.EntrarVisorFoto = true; return; }   // por si algo falla
        if (!encendidoPedido && camaraJugador.PesoFoto >= 0.42f)
        {
            encendidoPedido = true; bot.Encender();
            finSonidoCamara = tEntrada;
            if (sonidoAntesDeHablar != null)
            {
                if (fuenteEncendido == null)
                {
                    fuenteEncendido = gameObject.AddComponent<AudioSource>();
                    fuenteEncendido.playOnAwake = false; fuenteEncendido.spatialBlend = 0f; fuenteEncendido.ignoreListenerPause = true;
                }
                fuenteEncendido.PlayOneShot(sonidoAntesDeHablar, 0.85f);
                finSonidoCamara = tEntrada + sonidoAntesDeHablar.length;
            }
        }
        if (encendidoPedido && bot.Lista && tListaCamara < 0f) tListaCamara = tEntrada;
        // entra al visor cuando sonrió un momento y terminó el sonido
        if (tListaCamara >= 0f && tEntrada - tListaCamara >= 0.45f && tEntrada >= finSonidoCamara) camaraJugador.EntrarVisorFoto = true;
    }

    public void Cerrar()
    {
        if (!Activo) return;
        Activo = EnUso = false;
        if (camaraJugador != null) camaraJugador.ModoFoto(false);
        if (enManos != null) enManos.Sostener(false);
        if (jugador != null) jugador.ModoCamara = false;
        foreach (var go in ocultados) if (go != null) go.SetActive(true);
        ocultados.Clear();
        // la interfaz se desvanece en Update y luego se apaga
    }

    // ================================================================== botones
    public void PulsarFoto() => Pulsar(botonFoto, TomarFoto, 0, ExpresionBot.Feliz, "¡Muy pronto podrás guardar tus fotos!");
    public void PulsarAcercar() => Pulsar(botonAcercar, Acercar, 1, ExpresionBot.Sorpresa, "¡El zoom llega muy pronto!");
    public void PulsarAlejar() => Pulsar(botonAlejar, Alejar, 2, ExpresionBot.Guino, "¡El zoom llega muy pronto!");
    public void PulsarMarcos() => Pulsar(botonMarcos, AbrirMarcos, 3, ExpresionBot.Amor, "¡Los marcos llegan muy pronto!");

    void Pulsar(Button b, Action accion, int botonCamara, ExpresionBot cara, string pronto)
    {
        if (!Activo || peso < 0.6f) return;                        // todavía entrando o saliendo
        if (b != null) golpe[b] = 0f;
        if (enManos != null && enManos.Bot != null) { enManos.Bot.Clic(botonCamara); enManos.Bot.Expresar(cara, 1.4f); }
        if (accion != null) accion.Invoke();
        else MostrarAviso(pronto);
    }

    /// <summary>Cambia entre apuntar con el mouse fijo (estilo Roblox) y el mouse libre de exploración.</summary>
    public void AlternarBloqueoMouse()
    {
        if (camaraJugador == null) return;
        // Con el panel de marcos abierto el cursor está suelto a la fuerza (para las tarjetas): Shift lo cierra
        // y fija el mouse, en vez de cambiar un modo que no se vería.
        var panelMarcos = GetComponent<MarcosCamara>();
        if (panelMarcos != null && panelMarcos.PanelAbierto)
        {
            panelMarcos.CerrarPanel();
            camaraJugador.ApuntarConMouse = true;
        }
        else camaraJugador.ApuntarConMouse = !camaraJugador.ApuntarConMouse;
        // el botón que se pulsó con el mouse (Acercar, Marcos...) suelta el foco: así Espacio / Enter no lo vuelven a pulsar
        if (UnityEngine.EventSystems.EventSystem.current != null) UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        MostrarAviso(camaraJugador.ApuntarConMouse
            ? "Mouse fijo: muévelo para encuadrar"
            : "Mouse libre: clic derecho para encuadrar");
    }

    /// <summary>El visor se cierra un instante y se vuelve a abrir (obturador al tomar una foto).</summary>
    public void Obturar() { tCortina = 0f; }

    public void MostrarAviso(string texto)
    {
        if (textoAvisoCentro != null) textoAvisoCentro.text = texto;
        if (avisoCentro != null) avisoCentro.Mostrar();
    }

    /// <summary>Muestra el nivel de zoom en la barra de arriba (lo usará HU-47).</summary>
    public void MostrarZoom(float aumento)
    {
        if (textoZoom != null) textoZoom.text = "x" + aumento.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
    }

    // ================================================================== bucle
    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        DetectarControl();

        if (Activo) EncenderCamarita(dt);
        if (alternar.WasPressedThisFrame()) Alternar();
        else if (Activo)
        {
            if (salir.WasPressedThisFrame())
            {
                // HU-48: si el panel de marcos está abierto, Esc / X / B lo cierran primero
                var marcos = GetComponent<MarcosCamara>();
                if (marcos != null && marcos.PanelAbierto) marcos.CerrarPanel(); else Cerrar();
            }
            else if (bloqueoMouse.WasPressedThisFrame()) AlternarBloqueoMouse();
            else if (foto.WasPressedThisFrame()) PulsarFoto();
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked
                     && camaraJugador != null && camaraJugador.ApuntarConMouse) PulsarFoto();   // clic = foto (apuntando)
            else if (acercar.WasPressedThisFrame()) PulsarAcercar();
            else if (alejar.WasPressedThisFrame()) PulsarAlejar();
            else if (marcos.WasPressedThisFrame()) PulsarMarcos();
            else
            {
                var mouse = Mouse.current;
                float rueda = mouse != null ? mouse.scroll.ReadValue().y : 0f;
                if (rueda > 0.1f) PulsarAcercar();
                else if (rueda < -0.1f) PulsarAlejar();
            }
        }

        if (interfaz == null || !interfaz.activeSelf) return;

        // la interfaz aparece al final de la entrada (ya en el visor) y se va al principio de la salida
        float vista = camaraJugador != null ? camaraJugador.PesoFoto : (Activo ? 1f : 0f);
        peso = Activo ? Mathf.Clamp01((vista - 0.72f) / 0.28f) : Mathf.Min(peso, Mathf.Clamp01((vista - 0.75f) / 0.25f));
        float a = peso * peso * (3f - 2f * peso);
        if (grupo != null) { grupo.alpha = a; grupo.interactable = Activo; grupo.blocksRaycasts = Activo && a > 0.5f; }
        if (barraSuperior != null) barraSuperior.anchoredPosition = posBarraSup + new Vector2(0f, 140f * (1f - a));
        if (panelBotones != null) panelBotones.anchoredPosition = posPanel + new Vector2(300f * (1f - a), 0f);
        if (barraInferior != null) barraInferior.anchoredPosition = posBarraInf + new Vector2(0f, -140f * (1f - a));
        if (visor != null) visor.localScale = Vector3.one * Mathf.Lerp(1.08f, 1f, a);

        // obturador: al llegar al visor, un parpadeo negro que se abre (como al encender una cámara digital)
        if (Activo && !cortinaHecha && vista > 0.86f) { cortinaHecha = true; tCortina = 0f; }
        tCortina += dt;
        if (cortina != null)
        {
            float c = tCortina < 0.08f ? tCortina / 0.08f : Mathf.Clamp01(1f - (tCortina - 0.08f) / 0.3f);
            cortina.color = new Color(0f, 0f, 0f, c * 0.9f);
        }

        // "REC" que parpadea, fecha y ayuda
        if (puntoRec != null)
        {
            var col = puntoRec.color; col.a = Mathf.Repeat(Time.unscaledTime, 1.2f) < 0.7f ? 1f : 0.15f; puntoRec.color = col;
        }
        if (Time.unscaledTime >= siguienteFecha) ActualizarFecha();
        if (textoAyuda != null)
            textoAyuda.text = usandoMando
                ? "Palanca izq. · caminar    Palanca der. · encuadrar    RT · foto    RB / LB · zoom    Y · marcos    B · salir"
                : (camaraJugador == null || camaraJugador.ApuntarConMouse
                    ? "Mouse · encuadrar    WASD · caminar    Clic / Espacio · foto    E / Q · zoom    R · marcos    Shift · soltar mouse    X / Esc · salir"
                    : "Clic der. · encuadrar    WASD · caminar    Espacio · foto    E / Q · zoom    R · marcos    Shift · fijar mouse    X / Esc · salir");

        // golpecito de los botones (también al usar el teclado o el mando)
        foreach (var b in new List<Button>(golpe.Keys))
        {
            float t = golpe[b] += dt;
            var contenido = b.transform.Find("Contenido");
            if (contenido != null)
            {
                float s = t < 0.07f ? Mathf.Lerp(1f, 0.86f, t / 0.07f) : 1f - 0.14f * Mathf.Exp(-(t - 0.07f) * 9f) * Mathf.Cos((t - 0.07f) * 22f);
                contenido.localScale = Vector3.one * s;
            }
            if (t > 0.6f) { golpe.Remove(b); if (contenido != null) contenido.localScale = Vector3.one; }
        }

        if (!Activo && vista <= 0.75f && a <= 0.001f) interfaz.SetActive(false);
    }

    void ActualizarFecha()
    {
        siguienteFecha = Time.unscaledTime + 1f;
        if (textoFecha != null) textoFecha.text = DateTime.Now.ToString("dd  MM  yyyy   HH:mm");
    }

    // la ayuda muestra los controles del último dispositivo usado
    void DetectarControl()
    {
        var mando = Gamepad.current;
        if (mando != null && mando.wasUpdatedThisFrame &&
            (mando.leftStick.ReadValue().sqrMagnitude > 0.1f || mando.rightStick.ReadValue().sqrMagnitude > 0.1f ||
             mando.buttonSouth.isPressed || mando.buttonEast.isPressed || mando.buttonNorth.isPressed || mando.buttonWest.isPressed ||
             mando.rightTrigger.isPressed || mando.leftShoulder.isPressed || mando.rightShoulder.isPressed || mando.dpad.ReadValue().sqrMagnitude > 0.1f))
            usandoMando = true;
        var teclado = Keyboard.current; var mouse = Mouse.current;
        if ((teclado != null && teclado.anyKey.wasPressedThisFrame) || (mouse != null && mouse.delta.ReadValue().sqrMagnitude > 4f))
            usandoMando = false;
    }
}

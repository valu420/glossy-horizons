// HU-04: cámara en tercera y primera persona.
// Va en la raíz del prefab Player_Gel. Mueve la cámara principal de la escena
// (Camera.main), así funciona en cualquier escena sin cambiar nada.
//   Clic derecho + mouse / palanca derecha -> girar la cámara
//   (el mouse queda libre para hacer clic en la interfaz; mientras se mantiene
//    el clic derecho se oculta y se usa para mirar alrededor)
//   V / botón Y (Triangle)  -> cambiar entre tercera y primera persona
//   Si "Girar Con Clic Derecho" está desactivado: clic bloquea el cursor y Esc lo libera
// Modo vitrina (HU-02, panel de colores): la cámara se pone de frente al personaje,
// a la altura del cuerpo y un poco corrida para que el panel no lo tape.
// Modo cámara (HU-45, épica E11): la vista pasa por encima del hombro (se ve al personaje levantando
// la cámara) y entra al visor, delante de la cara. Se apunta estilo Roblox: el mouse mueve la vista
// directo (cursor bloqueado; Alt lo libera para los botones) o la palanca derecha; se puede caminar.
// Al salir vuelve por el mismo camino y recupera la vista de exploración tal como estaba
// (tercera o primera persona, inclinación, campo de visión).
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public class CamaraJugador : MonoBehaviour
{
    [Header("Tercera persona")]
    public float distancia = 3.5f;
    public float alturaPivote = 1.2f;
    public float radioColision = 0.2f;   // la cámara se acerca si hay una pared detrás
    public float inclinacionMinTercera = -30f;
    public float inclinacionMaxTercera = 70f;

    [Header("Primera persona")]
    [Tooltip("Pieza Cabeza del modelo. Si se deja vacío, se busca por nombre.")]
    public Transform cabeza;
    public float inclinacionMinPrimera = -80f;
    public float inclinacionMaxPrimera = 80f;

    [Header("Mouse")]
    [Tooltip("Activado: el mouse queda libre y la cámara gira manteniendo el clic derecho.")]
    public bool girarConClicDerecho = true;

    [Header("Modo vitrina (panel de colores)")]
    public float distanciaVitrina = 3.0f;
    public float alturaVitrina = 0.8f;        // altura a la que mira (centro del cuerpo)
    public float inclinacionVitrina = 6f;     // casi horizontal: lo ve de frente
    [Tooltip("Corre la cámara hacia un lado para que el personaje quede a la derecha del panel")]
    public float corrimientoVitrina = 0.6f;
    public float rapidezVitrina = 5f;

    [Header("Modo cámara (HU-45)")]
    [Tooltip("Distancia del visor delante de los ojos (por delante de la cámara que sostiene el personaje)")]
    public float distanciaVisor = 0.62f;
    [Tooltip("Punto por encima del hombro por el que pasa la vista al entrar y salir (x derecha, y arriba, z adelante)")]
    public Vector3 hombroFoto = new Vector3(0.75f, 0.55f, -1.0f);
    public float duracionTransicionFoto = 1.0f;
    [Tooltip("Al sacar la cámara: distancia desde la que se ve su pantalla encenderse (metros)")]
    public float distanciaMirarCamara = 0.42f;
    public float inclinacionMinFoto = -60f;
    public float inclinacionMaxFoto = 70f;

    [Header("Aeropedia (E12, HU-49)")]
    public float duracionAeropedia = 1.5f;
    [Tooltip("Punto detrás del hombro por el que pasa la vista antes de entrar a la pantalla (x derecha, y arriba, z adelante)")]
    public Vector3 hombroAeropedia = new Vector3(0.45f, 0.4f, -0.8f);
    [Tooltip("Parte del alto de la vista que ocupa la pantalla al final (de ahí sale la ventana de la Aeropedia)")]
    public float altoPantallaEnVista = 1.0f;
    [Tooltip("Mientras se despliega y se enciende: parte del alto de la vista que ocupa la pantalla (se ve el aparato entero)")]
    public float altoPantallaMirando = 0.36f;
    /// <summary>Ancho de la ventana de la Aeropedia (fracción del ancho de la vista). La vista se detiene donde la pantalla
    /// del aparato mide lo mismo que la ventana: el marco del aparato queda alrededor (0 = llenar el alto).</summary>
    [System.NonSerialized] public float anchoVentanaAero;

    [Header("Sensibilidad")]
    public float sensibilidadMouse = 0.12f;   // grados por píxel
    public float sensibilidadMando = 150f;    // grados por segundo

    public float Yaw { get; private set; }
    public float Inclinacion => inclinacion;
    public bool PrimeraPersona { get; private set; }
    /// <summary>true desde que se pide entrar al modo cámara hasta que se pide salir.</summary>
    public bool ModoFotoActivo => foto;
    /// <summary>0 = vista de exploración, 1 = dentro del visor (avanza durante la transición).</summary>
    public float PesoFoto => pesoFoto;
    /// <summary>
    /// HU-45: al sacar la cámara la vista se detiene frente a su pantalla (PesoFoto = 0.5) mientras se enciende, carga y
    /// sonríe; ModoCamaraHUD la deja entrar al visor con EntrarVisorFoto = true.
    /// </summary>
    public bool EntrarVisorFoto { get; set; } = true;
    /// <summary>La camarita que sostiene el personaje (la pone ModoCamaraHUD): la vista mira su pantalla.</summary>
    public CamaraBot BotEnManos { get; set; }
    Vector3 fotoCentroSuave; bool fotoSuaveListo, cabezaOcultaFoto;
    /// <summary>Campo de visión del visor (lo cambiará el zoom, HU-47). Empieza igual al de exploración.</summary>
    public float CampoVisionFoto { get; set; }
    /// <summary>Campo de visión de la vista de exploración (el zoom x1 del modo cámara parte de aquí).</summary>
    public float CampoVisionExploracion => fovExploracion;
    /// <summary>
    /// true: apuntar estilo Roblox (shift lock), el mouse mueve la vista sin clic.
    /// false: como en exploración, cursor libre y la vista gira manteniendo el clic derecho.
    /// Se conserva entre usos del modo cámara.
    /// </summary>
    public bool ApuntarConMouse { get; set; } = true;
    /// <summary>HU-48: con el panel de marcos abierto el cursor queda libre (para hacer clic), aunque se apunte con el mouse.</summary>
    public bool CursorLibre { get; set; }

    Camera cam;
    float inclinacion = 15f;
    float nearOriginal;
    bool arrastrando;
    bool vitrina, primeraAntesDeVitrina;
    float pesoVitrina;                         // 0 = cámara normal, 1 = vitrina (transición suave)
    float yawVitrina;
    Renderer[] piezasCabeza = new Renderer[0];
    InputAction mirarMouse, mirarMando, cambiarVista;

    // modo cámara
    bool foto, primeraAntesDeFoto, volverAPrimera;
    float pesoFoto, inclinacionAntesDeFoto, fovExploracion;
    Vector3 posEntradaFoto; Quaternion rotEntradaFoto;
    float alturaOjos = 1.35f;

    // Aeropedia
    bool aero, primeraAntesDeAero, volverAPrimeraAero;
    float pesoAero;
    AeropediaDispositivo aeroDispositivo;
    Vector3 posEntradaAero; Quaternion rotEntradaAero;
    /// <summary>0 = vista de exploración, 1 = frente a la pantalla de la Aeropedia.</summary>
    public float PesoAeropedia => pesoAero;
    /// <summary>
    /// HU-49: la vista espera a la altura de los ojos (se ve la Aeropedia desplegarse, encenderse y sonreír) hasta que
    /// AeropediaHUD pide entrar a la pantalla. Mientras tanto PesoAeropedia se queda en 0.5.
    /// </summary>
    public bool EntrarPantallaAero { get; set; }
    const float PesoMirarAero = 0.5f;
    Vector3 aeroCentroSuave, aeroNormalSuave, aeroArribaSuave;
    bool aeroSuaveListo, cabezaOcultaAero;

    void Awake()
    {
        cam = Camera.main;
        if (cam != null) { nearOriginal = cam.nearClipPlane; fovExploracion = cam.fieldOfView; }
        if (cabeza == null) cabeza = BuscarHijo(transform, "Cabeza");
        if (cabeza != null) piezasCabeza = cabeza.GetComponentsInChildren<Renderer>();
        if (cabeza != null) alturaOjos = transform.InverseTransformPoint(cabeza.position).y;
        Yaw = transform.eulerAngles.y;

        mirarMouse = new InputAction("MirarMouse", binding: "<Mouse>/delta");
        mirarMando = new InputAction("MirarMando", binding: "<Gamepad>/rightStick");
        cambiarVista = new InputAction("CambiarVista", binding: "<Keyboard>/v");
        cambiarVista.AddBinding("<Gamepad>/buttonNorth");
    }

    void OnEnable()
    {
        mirarMouse.Enable(); mirarMando.Enable(); cambiarVista.Enable();
        arrastrando = false;
        BloquearCursor(!girarConClicDerecho);
    }

    void OnDisable()
    {
        mirarMouse.Disable(); mirarMando.Disable(); cambiarVista.Disable();
        BloquearCursor(false);
    }

    // La usa PanelColoresHUD al abrir y cerrar el panel de colores
    public void ModoVitrina(bool activar)
    {
        if (activar == vitrina) return;
        vitrina = activar;
        if (activar)
        {
            primeraAntesDeVitrina = PrimeraPersona;
            if (PrimeraPersona) CambiarVista(false);       // en primera persona no se vería el personaje
            yawVitrina = Yaw;
            arrastrando = false;
            BloquearCursor(false);                         // mouse libre para hacer clic en los colores
        }
        else
        {
            if (primeraAntesDeVitrina) CambiarVista(true);
            BloquearCursor(!girarConClicDerecho);
        }
    }

    /// <summary>
    /// HU-45: entra o sale del modo cámara. Al entrar guarda la vista de exploración (tercera/primera persona,
    /// inclinación y campo de visión) y al salir la deja exactamente igual.
    /// </summary>
    public void ModoFoto(bool activar)
    {
        if (activar == foto || cam == null) return;
        foto = activar;
        arrastrando = false;
        BloquearCursor(false);                             // mouse libre para los botones de la cámara
        posEntradaFoto = cam.transform.position;           // la transición sale de donde esté la vista ahora
        rotEntradaFoto = cam.transform.rotation;
        if (activar)
        {
            if (pesoFoto <= 0f)                            // (si se vuelve a entrar a mitad de la salida, se conserva lo guardado)
            {
                primeraAntesDeFoto = PrimeraPersona;
                inclinacionAntesDeFoto = inclinacion;
                fovExploracion = cam.fieldOfView;
            }
            volverAPrimera = false;
            if (PrimeraPersona) CambiarVista(false);       // la cabeza vuelve a verse en la transición
            CampoVisionFoto = fovExploracion;
            inclinacion = Mathf.Clamp(inclinacion * 0.25f, -10f, 10f);   // el visor empieza casi horizontal
            cam.nearClipPlane = 0.05f;
        }
        else
        {
            inclinacion = inclinacionAntesDeFoto;
            volverAPrimera = primeraAntesDeFoto;
            arrastrando = false;
            BloquearCursor(!girarConClicDerecho);
        }
    }

    /// <summary>
    /// HU-49: la vista se acerca por detrás del hombro y entra a la pantalla de la Aeropedia que el personaje
    /// tiene en las manos (al final la pantalla llena casi todo el alto). Al salir vuelve igual que estaba.
    /// </summary>
    public void ModoAeropedia(bool activar, AeropediaDispositivo dispositivo)
    {
        if (activar == aero || cam == null) return;
        aero = activar;
        arrastrando = false;
        BloquearCursor(false);                             // mouse libre para la ventana
        posEntradaAero = cam.transform.position;
        rotEntradaAero = cam.transform.rotation;
        if (activar)
        {
            aeroDispositivo = dispositivo;
            EntrarPantallaAero = false;
            if (pesoAero <= 0f) { primeraAntesDeAero = PrimeraPersona; aeroSuaveListo = false; }
            volverAPrimeraAero = false;
            if (PrimeraPersona) CambiarVista(false);
            cam.nearClipPlane = 0.02f;
        }
        else
        {
            volverAPrimeraAero = primeraAntesDeAero;
            BloquearCursor(!girarConClicDerecho);
        }
    }

    void ActualizarAeropedia()
    {
        float dt = Time.unscaledDeltaTime;
        // ida: 0 -> 0.5 (mirar el aparato a la altura de los ojos), espera, 0.5 -> 1 (entrar a la pantalla). Vuelta: directo a 0.
        float meta = aero ? (EntrarPantallaAero ? 1f : PesoMirarAero) : 0f;
        float tramo = aero && pesoAero < PesoMirarAero ? 0.6f : 0.4f;
        pesoAero = Mathf.MoveTowards(pesoAero, meta, dt / Mathf.Max(0.05f, duracionAeropedia * tramo * (aero ? 1f : 0.8f)));

        Vector3 ojos = cabeza != null ? cabeza.position : transform.position + Vector3.up * alturaOjos;
        Quaternion giro = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

        // la pantalla: centro, hacia dónde mira y su alto final (si aún no aparece, un punto delante de la cara)
        Vector3 centro = ojos + giro * new Vector3(0f, -0.12f, 0.55f), normal = giro * Vector3.back, arriba = Vector3.up;
        float alto = 0.3f;
        if (aeroDispositivo != null && aeroDispositivo.pantalla != null && aeroDispositivo.pantalla.gameObject.activeInHierarchy)
        {
            centro = aeroDispositivo.pantalla.transform.position;
            normal = aeroDispositivo.NormalPantalla;
            arriba = aeroDispositivo.ArribaPantalla;
            alto = Mathf.Max(0.02f, aeroDispositivo.AltoPantallaFinal);
        }
        // suavizado: el aparato aparece, crece y sube; la vista lo sigue sin saltos
        if (!aeroSuaveListo) { aeroCentroSuave = centro; aeroNormalSuave = normal; aeroArribaSuave = arriba; aeroSuaveListo = true; }
        float k = 1f - Mathf.Exp(-dt * 12f);
        aeroCentroSuave = Vector3.Lerp(aeroCentroSuave, centro, k);
        aeroNormalSuave = Vector3.Slerp(aeroNormalSuave, normal, k).normalized;
        aeroArribaSuave = Vector3.Slerp(aeroArribaSuave, arriba, k).normalized;
        centro = aeroCentroSuave; normal = aeroNormalSuave; arriba = aeroArribaSuave;

        float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        Quaternion rotPantalla = Quaternion.LookRotation(-normal, arriba);
        // mirando: de frente a la pantalla, donde están los ojos del personaje (la cabeza se oculta, como en 1.ª persona)
        Vector3 posMirar = centro + normal * (alto * 0.5f / tanV / Mathf.Max(0.1f, altoPantallaMirando));
        float distCerca = alto * 0.5f / tanV / Mathf.Max(0.2f, altoPantallaEnVista);
        if (anchoVentanaAero > 0.05f && aeroDispositivo != null && aeroDispositivo.AltoPantallaMundo > 1e-4f)
        {
            // la pantalla del aparato apenas un poco más angosta que la ventana: la ventana la tapa y se ve el marco alrededor
            float ancho = alto * aeroDispositivo.AnchoPantallaMundo / aeroDispositivo.AltoPantallaMundo;
            distCerca = Mathf.Max(distCerca, ancho * 0.5f / (tanV * cam.aspect * anchoVentanaAero * 0.97f));
        }
        Vector3 posCerca = centro + normal * distCerca;

        Vector3 posFuera; Quaternion rotFuera;
        if (aero) { posFuera = posEntradaAero; rotFuera = rotEntradaAero; }
        else CalcularTercera(0f, out posFuera, out rotFuera);

        float s = pesoAero;
        Vector3 pos; Quaternion rot;
        if (s <= PesoMirarAero)
        {
            float u = Suave(s / PesoMirarAero);
            // pasa por encima del hombro para no atravesar la cabeza
            Vector3 hombro = ojos + giro * hombroAeropedia;
            Vector3 a = Vector3.Lerp(posFuera, hombro, u), b = Vector3.Lerp(hombro, posMirar, u);
            pos = Vector3.Lerp(a, b, u);
            rot = Quaternion.Slerp(rotFuera, rotPantalla, u);
        }
        else
        {
            float u = Suave((s - PesoMirarAero) / (1f - PesoMirarAero));
            pos = Vector3.Lerp(posMirar, posCerca, u); rot = rotPantalla;
        }
        cam.transform.SetPositionAndRotation(pos, rot);

        // la cabeza (y su contorno) se ocultan cuando la vista llega a los ojos
        bool ocultar = s > 0.3f;
        if (ocultar != cabezaOcultaAero)
        {
            cabezaOcultaAero = ocultar;
            foreach (var r in piezasCabeza)
                if (r != null) r.shadowCastingMode = ocultar ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }

        if (!aero && pesoAero <= 0f)
        {
            cam.nearClipPlane = nearOriginal;
            aeroDispositivo = null;
            aeroSuaveListo = false;
            if (cabezaOcultaAero) { cabezaOcultaAero = false; foreach (var r in piezasCabeza) if (r != null) r.shadowCastingMode = ShadowCastingMode.On; }
            if (volverAPrimeraAero) { volverAPrimeraAero = false; CambiarVista(true); }
        }
    }

    void LateUpdate()
    {
        if (cam == null) return;
        if (aero || pesoAero > 0f) { ActualizarAeropedia(); return; }
        if (foto || pesoFoto > 0f) { ActualizarFoto(); return; }
        pesoVitrina = Mathf.MoveTowards(pesoVitrina, vitrina ? 1f : 0f, Time.unscaledDeltaTime * rapidezVitrina * 0.5f);
        if (vitrina)
        {
            // Mientras está la vitrina no se lee el mouse ni el mando
            ColocarTercera(Suave(pesoVitrina));
            return;
        }

        bool sobreInterfaz = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        var mouse = Mouse.current;
        if (girarConClicDerecho)
        {
            // Mouse libre; mientras se mantiene el clic derecho se oculta y gira la cámara
            if (mouse != null && mouse.rightButton.wasPressedThisFrame && !sobreInterfaz) { arrastrando = true; BloquearCursor(true); }
            if (arrastrando && (mouse == null || !mouse.rightButton.isPressed)) { arrastrando = false; BloquearCursor(false); }
        }
        else
        {
            // Modo clásico: clic bloquea el cursor (salvo sobre la interfaz), Esc lo libera
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !sobreInterfaz) BloquearCursor(true);
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) BloquearCursor(false);
        }

        if (cambiarVista.WasPressedThisFrame()) CambiarVista(!PrimeraPersona);

        // Girar la cámara (el mouse solo cuenta si el cursor está bloqueado)
        Vector2 giro = mirarMando.ReadValue<Vector2>() * sensibilidadMando * Time.deltaTime;
        if (Cursor.lockState == CursorLockMode.Locked)
            giro += mirarMouse.ReadValue<Vector2>() * sensibilidadMouse;
        Yaw += giro.x;
        inclinacion -= giro.y;
        inclinacion = PrimeraPersona
            ? Mathf.Clamp(inclinacion, inclinacionMinPrimera, inclinacionMaxPrimera)
            : Mathf.Clamp(inclinacion, inclinacionMinTercera, inclinacionMaxTercera);
        Quaternion rotacion = Quaternion.Euler(inclinacion, Yaw, 0f);

        if (PrimeraPersona)
        {
            Vector3 ojos = cabeza != null ? cabeza.position : transform.position + Vector3.up * 1.35f;
            cam.transform.SetPositionAndRotation(ojos, rotacion);
        }
        else
        {
            ColocarTercera(Suave(pesoVitrina));   // al cerrar el panel vuelve suave a la cámara normal
        }
    }

    static float Suave(float t) => t * t * (3f - 2f * t);

    // ------------------------------------------------------------------ modo cámara (HU-45)
    // Camino de la vista: exploración -> encima del hombro -> visor (y al revés al salir).
    void ActualizarFoto()
    {
        float dt = Time.unscaledDeltaTime;
        float metaFoto = foto ? (EntrarVisorFoto ? 1f : 0.5f) : 0f;
        pesoFoto = Mathf.MoveTowards(pesoFoto, metaFoto, dt / Mathf.Max(0.05f, duracionTransicionFoto));

        if (foto)
        {
            bool bloquear;
            if (ApuntarConMouse)
            {
                // Apuntar estilo Roblox: el mouse mueve la vista directo (cursor bloqueado en el centro, sin clic).
                // Manteniendo Alt el cursor queda libre para hacer clic en los botones de la cámara.
                bool liberar = Keyboard.current != null && (Keyboard.current.leftAltKey.isPressed || Keyboard.current.rightAltKey.isPressed);
                bloquear = pesoFoto > 0.6f && !liberar && !CursorLibre && Application.isFocused;
                arrastrando = false;
            }
            else
            {
                // Como en exploración: cursor libre para los botones; con el clic derecho mantenido se gira la vista
                var raton = Mouse.current;
                bool sobreInterfaz = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                if (raton != null && raton.rightButton.wasPressedThisFrame && !sobreInterfaz) arrastrando = true;
                if (arrastrando && (raton == null || !raton.rightButton.isPressed)) arrastrando = false;
                bloquear = arrastrando && Application.isFocused;
            }
            if (bloquear != (Cursor.lockState == CursorLockMode.Locked)) BloquearCursor(bloquear);
            float lento = Mathf.Clamp(Mathf.Sqrt(CampoVisionFoto / Mathf.Max(1f, fovExploracion)), 0.45f, 1f);   // con zoom, más fino (sin quedarse pegado)
            Vector2 giro = mirarMando.ReadValue<Vector2>() * sensibilidadMando * Time.unscaledDeltaTime;
            if (Cursor.lockState == CursorLockMode.Locked) giro += mirarMouse.ReadValue<Vector2>() * sensibilidadMouse;
            giro *= lento;
            Yaw += giro.x;
            inclinacion = Mathf.Clamp(inclinacion - giro.y, inclinacionMinFoto, inclinacionMaxFoto);
            // el personaje se gira hacia donde apunta la cámara (si su control está apagado; si no, lo hace ControladorJugador)
            var control = GetComponent<ControladorJugador>();
            if (control == null || !control.enabled)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, Yaw, 0f), 1f - Mathf.Exp(-10f * dt));
        }

        Vector3 ojos = transform.position + Vector3.up * alturaOjos;
        Quaternion rotVisor = Quaternion.Euler(inclinacion, Yaw, 0f);
        Vector3 posVisor = ojos + rotVisor * new Vector3(0f, 0f, distanciaVisor);
        Quaternion giroYaw = Quaternion.Euler(0f, Yaw, 0f);
        Vector3 posHombro = ojos + giroYaw * hombroFoto;
        Quaternion rotHombro = Quaternion.LookRotation(ojos + giroYaw * Vector3.forward * 2.5f - posHombro);

        // a mitad del camino: frente a la pantalla de la camarita (donde están los ojos del personaje)
        Vector3 posMirar = posHombro; Quaternion rotMirar = rotHombro;
        var bot = BotEnManos;
        if (bot != null && bot.pantalla != null && bot.pantalla.gameObject.activeInHierarchy)
        {
            Vector3 centroBot = bot.pantalla.bounds.center;
            if (!fotoSuaveListo) { fotoCentroSuave = centroBot; fotoSuaveListo = true; }
            fotoCentroSuave = Vector3.Lerp(fotoCentroSuave, centroBot, 1f - Mathf.Exp(-dt * 12f));
            Vector3 cabezaPos = cabeza != null ? cabeza.position : ojos;
            Vector3 haciaOjos = cabezaPos - fotoCentroSuave;
            if (haciaOjos.sqrMagnitude < 1e-4f) haciaOjos = -(giroYaw * Vector3.forward);
            posMirar = fotoCentroSuave + haciaOjos.normalized * distanciaMirarCamara + Vector3.up * 0.05f;
            rotMirar = Quaternion.LookRotation(fotoCentroSuave - posMirar, Vector3.up);
        }
        else fotoSuaveListo = false;

        // lado "exploración": al entrar, de donde estaba la vista; al salir, la tercera persona en vivo
        Vector3 posFuera; Quaternion rotFuera;
        if (foto) { posFuera = posEntradaFoto; rotFuera = rotEntradaFoto; }
        else CalcularTercera(0f, out posFuera, out rotFuera);

        float s = pesoFoto;
        Vector3 pos; Quaternion rot;
        if (s <= 0.5f)
        {
            // pasa por encima del hombro (curva) y llega frente a la pantalla de la cámara
            float u = Suave(s / 0.5f);
            Vector3 a = Vector3.Lerp(posFuera, posHombro, u), b = Vector3.Lerp(posHombro, posMirar, u);
            pos = Vector3.Lerp(a, b, u); rot = Quaternion.Slerp(rotFuera, rotMirar, u);
        }
        else
        {
            float u = Suave((s - 0.5f) / 0.5f);
            pos = Vector3.Lerp(posMirar, posVisor, u); rot = Quaternion.Slerp(rotMirar, rotVisor, u);
        }
        // la cabeza no tapa la camarita mientras se mira su pantalla
        bool ocultarCabeza = s > 0.3f && bot != null;
        if (ocultarCabeza != cabezaOcultaFoto)
        {
            cabezaOcultaFoto = ocultarCabeza;
            foreach (var r in piezasCabeza)
                if (r != null) r.shadowCastingMode = ocultarCabeza ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }
        cam.transform.SetPositionAndRotation(pos, rot);
        cam.fieldOfView = Mathf.Lerp(fovExploracion, CampoVisionFoto > 1f ? CampoVisionFoto : fovExploracion, Suave(s));

        if (!foto && pesoFoto <= 0f)
        {
            // terminó de salir: la vista de exploración queda como estaba
            cam.fieldOfView = fovExploracion;
            cam.nearClipPlane = nearOriginal;
            fotoSuaveListo = false;
            if (cabezaOcultaFoto) { cabezaOcultaFoto = false; foreach (var r in piezasCabeza) if (r != null) r.shadowCastingMode = ShadowCastingMode.On; }
            if (volverAPrimera) { volverAPrimera = false; CambiarVista(true); }
        }
    }

    // Tercera persona, mezclada con la vitrina según "mezcla" (0 = normal, 1 = vitrina)
    void ColocarTercera(float mezcla)
    {
        CalcularTercera(mezcla, out var pos, out var rot);
        cam.transform.SetPositionAndRotation(pos, rot);
    }

    void CalcularTercera(float mezcla, out Vector3 posicion, out Quaternion rotacionFinal)
    {
        float yaw = Mathf.LerpAngle(Yaw, yawVitrina, mezcla);
        float incl = Mathf.Lerp(inclinacion, inclinacionVitrina, mezcla);
        float dist = Mathf.Lerp(distancia, distanciaVitrina, mezcla);
        float altura = Mathf.Lerp(alturaPivote, alturaVitrina, mezcla);
        Quaternion rotacion = Quaternion.Euler(incl, yaw, 0f);

        // el corrimiento mueve la cámara a la izquierda: el personaje queda a la derecha del panel
        Vector3 pivote = transform.position + Vector3.up * altura
                       + (rotacion * Vector3.left) * corrimientoVitrina * mezcla;
        Vector3 haciaAtras = rotacion * Vector3.back;
        float d = dist;
        // Si hay una pared entre el personaje y la cámara, la cámara se acerca
        foreach (var choque in Physics.SphereCastAll(pivote, radioColision, haciaAtras, dist,
                     ~0, QueryTriggerInteraction.Ignore))
        {
            if (choque.collider.transform.IsChildOf(transform)) continue;   // ignorar al propio jugador
            if (choque.rigidbody != null && choque.rigidbody.isKinematic) continue;   // vehiculos moviles no empujan la camara
            d = Mathf.Min(d, choque.distance);
        }
        posicion = pivote + haciaAtras * d;
        rotacionFinal = rotacion;
    }

    /// <summary>Apunta la cámara hacia un lado (grados, 0 = +Z) con cierta inclinación (la usa la intro al soltar al jugador).</summary>
    public void Orientar(float yaw, float inclinacionGrados)
    {
        Yaw = yaw;
        inclinacion = inclinacionGrados;
    }

    public void CambiarVista(bool primeraPersona)
    {
        PrimeraPersona = primeraPersona;
        // En 1.ª persona la cabeza (y los ojos) no se ven, pero siguen proyectando sombra
        foreach (var r in piezasCabeza)
            r.shadowCastingMode = primeraPersona ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        if (cam != null) cam.nearClipPlane = primeraPersona ? 0.05f : nearOriginal;
    }

    static void BloquearCursor(bool bloquear)
    {
        Cursor.lockState = bloquear ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !bloquear;
    }

    static Transform BuscarHijo(Transform padre, string nombre)
    {
        foreach (Transform t in padre.GetComponentsInChildren<Transform>(true))
            if (t.name == nombre) return t;
        return null;
    }
}

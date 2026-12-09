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
    public float inclinacionMinFoto = -60f;
    public float inclinacionMaxFoto = 70f;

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

    void LateUpdate()
    {
        if (cam == null) return;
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
        pesoFoto = Mathf.MoveTowards(pesoFoto, foto ? 1f : 0f, dt / Mathf.Max(0.05f, duracionTransicionFoto));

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

        // lado "exploración": al entrar, de donde estaba la vista; al salir, la tercera persona en vivo
        Vector3 posFuera; Quaternion rotFuera;
        if (foto) { posFuera = posEntradaFoto; rotFuera = rotEntradaFoto; }
        else CalcularTercera(0f, out posFuera, out rotFuera);

        float s = pesoFoto;
        Vector3 pos; Quaternion rot;
        if (s < 0.5f)
        {
            float u = Suave(s / 0.5f);
            pos = Vector3.Lerp(posFuera, posHombro, u); rot = Quaternion.Slerp(rotFuera, rotHombro, u);
        }
        else
        {
            float u = Suave((s - 0.5f) / 0.5f);
            pos = Vector3.Lerp(posHombro, posVisor, u); rot = Quaternion.Slerp(rotHombro, rotVisor, u);
        }
        cam.transform.SetPositionAndRotation(pos, rot);
        cam.fieldOfView = Mathf.Lerp(fovExploracion, CampoVisionFoto > 1f ? CampoVisionFoto : fovExploracion, Suave(s));

        if (!foto && pesoFoto <= 0f)
        {
            // terminó de salir: la vista de exploración queda como estaba
            cam.fieldOfView = fovExploracion;
            cam.nearClipPlane = nearOriginal;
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

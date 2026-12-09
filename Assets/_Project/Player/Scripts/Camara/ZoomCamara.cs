// HU-47 (épica E11 · Cámara fotográfica): acercar y alejar la cámara (zoom).
// Va en el HUD junto a ModoCamaraHUD (lo arma CrearHUDJugador.Camara) y escucha sus eventos Acercar / Alejar.
//
//   - cada toque (botón, E / Q, RB / LB, rueda del mouse) cambia el zoom un paso, y el cambio es suave
//   - manteniendo el botón o la tecla el zoom sigue avanzando de forma continua, como el motor de una cámara
//   - límites: x1 (la vista de exploración) a x4. En el límite el botón se atenúa y ya no cambia nada,
//     y al insistir aparece "Zoom máximo" / "Zoom mínimo"
//   - mientras se hace zoom: barra "W ━━●── T" de las cámaras digitales y zumbido del motor
//   - el nivel se conserva mientras se siga en el modo cámara; al salir vuelve a x1 y la vista de
//     exploración recupera su campo de visión (eso lo hace CamaraJugador.ModoFoto)
// El zoom es un cambio del campo de visión (como un lente de verdad): no estira ni deforma la imagen.
using UnityEngine;
using UnityEngine.UI;

public class ZoomCamara : MonoBehaviour
{
    [Header("Interfaz (la arma CrearHUDJugador)")]
    public CanvasGroup barra;                    // "W ━━●── T"
    public RectTransform riel, relleno, perilla;

    [Header("Zoom")]
    public float zoomMinimo = 1f;
    public float zoomMaximo = 4f;
    [Tooltip("Cuánto multiplica el zoom cada toque")]
    public float pasoPorToque = 1.25f;
    [Tooltip("Segundos manteniendo presionado antes de que el zoom avance solo")]
    public float esperaParaMantener = 0.3f;
    [Tooltip("Cuánto se multiplica el zoom por segundo al mantener presionado")]
    public float rapidezMantenido = 2.2f;
    public float suavidad = 9f;

    [Header("Sonido")]
    [Tooltip("Zumbido del motor (Player/Audio/Camara/MotorZoom.wav), en bucle mientras cambia el zoom")]
    public AudioClip sonidoMotor;
    [Range(0f, 1f)] public float volumenMotor = 0.35f;

    /// <summary>Nivel de zoom que se ve ahora (x1 .. x4).</summary>
    public float Aumento => aumento;
    /// <summary>Nivel de zoom al que se está yendo.</summary>
    public float AumentoObjetivo => objetivo;

    const float Margen = 0.001f;
    ModoCamaraHUD modo;
    BotonMantenido mantenerAcercar, mantenerAlejar;
    CanvasGroup grupoAcercar, grupoAlejar;
    AudioSource motor;
    float aumento = 1f, objetivo = 1f;
    float tMantenido, tBarra = 99f, tTopeBarra = 99f;
    bool estabaActivo;
    float finMantenidoAcercar = -99f, finMantenidoAlejar = -99f;   // último momento de zoom continuo con el botón de la interfaz

    void Awake()
    {
        modo = GetComponent<ModoCamaraHUD>();
        if (modo.botonAcercar != null) { mantenerAcercar = Mantener(modo.botonAcercar); grupoAcercar = GrupoContenido(modo.botonAcercar); }
        if (modo.botonAlejar != null) { mantenerAlejar = Mantener(modo.botonAlejar); grupoAlejar = GrupoContenido(modo.botonAlejar); }
        if (sonidoMotor != null)
        {
            motor = gameObject.AddComponent<AudioSource>();
            motor.clip = sonidoMotor; motor.loop = true; motor.playOnAwake = false;
            motor.spatialBlend = 0f; motor.volume = 0f; motor.ignoreListenerPause = true;
        }
        if (barra != null) barra.alpha = 0f;
    }

    static BotonMantenido Mantener(Button b)
    {
        var m = b.GetComponent<BotonMantenido>();
        return m != null ? m : b.gameObject.AddComponent<BotonMantenido>();
    }

    static CanvasGroup GrupoContenido(Button b)
    {
        var c = b.transform.Find("Contenido");
        if (c == null) return null;
        var g = c.GetComponent<CanvasGroup>();
        return g != null ? g : c.gameObject.AddComponent<CanvasGroup>();
    }

    void OnEnable() { if (modo != null) { modo.Acercar += Acercar; modo.Alejar += Alejar; } }
    void OnDisable() { if (modo != null) { modo.Acercar -= Acercar; modo.Alejar -= Alejar; } }

    // ================================================================== toques
    public void Acercar()
    {
        if (Time.unscaledTime - finMantenidoAcercar < 0.2f) return;   // soltó el botón después de mantenerlo: no es otro paso
        Paso(+1);
    }

    public void Alejar()
    {
        if (Time.unscaledTime - finMantenidoAlejar < 0.2f) return;
        Paso(-1);
    }

    void Paso(int dir)
    {
        if (EnLimite(dir))
        {
            // CA4: en el límite no cambia nada; se avisa y la barra da un golpecito
            modo.MostrarAviso(dir > 0 ? "Zoom máximo (x" + Texto(zoomMaximo) + ")" : "Zoom mínimo (x" + Texto(zoomMinimo) + ")");
            tTopeBarra = 0f; tBarra = 0f;
            return;
        }
        objetivo = Mathf.Clamp(objetivo * Mathf.Pow(pasoPorToque, dir), zoomMinimo, zoomMaximo);
        tBarra = 0f;
    }

    bool EnLimite(int dir) => dir > 0 ? objetivo >= zoomMaximo - Margen : objetivo <= zoomMinimo + Margen;

    static string Texto(float a) => a.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);

    // ================================================================== bucle
    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        var cj = modo.CamaraJugador;

        if (!modo.Activo || cj == null)
        {
            // CA6: al salir se olvida el zoom (la vista de exploración la restaura CamaraJugador)
            if (estabaActivo) { estabaActivo = false; aumento = objetivo = 1f; tMantenido = 0f; }
            if (motor != null) { motor.volume = Mathf.MoveTowards(motor.volume, 0f, dt * 4f); if (motor.volume <= 0f && motor.isPlaying) motor.Stop(); }
            if (barra != null) barra.alpha = Mathf.MoveTowards(barra.alpha, 0f, dt * 4f);
            return;
        }
        if (!estabaActivo) { estabaActivo = true; aumento = objetivo = Mathf.Clamp(1f, zoomMinimo, zoomMaximo); }

        // mantener presionado: el zoom avanza solo (CA1 / CA2 "progresivamente")
        // con el mouse fijo (shift lock) no hay puntero sobre los botones: si quedaron "presionados" se ignoran
        bool punteroLibre = Cursor.lockState != CursorLockMode.Locked;
        bool uiMas = punteroLibre && mantenerAcercar != null && mantenerAcercar.Presionado;
        bool uiMenos = punteroLibre && mantenerAlejar != null && mantenerAlejar.Presionado;
        bool mas = modo.AcercarMantenido || uiMas;
        bool menos = modo.AlejarMantenido || uiMenos;
        int dir = mas && !menos ? 1 : menos && !mas ? -1 : 0;
        if (dir != 0)
        {
            tMantenido += dt;
            if (tMantenido > esperaParaMantener)
            {
                if (dir > 0 && uiMas) finMantenidoAcercar = Time.unscaledTime;   // el clic al soltar no cuenta como otro paso
                if (dir < 0 && uiMenos) finMantenidoAlejar = Time.unscaledTime;
                if (!EnLimite(dir))
                    objetivo = Mathf.Clamp(objetivo * Mathf.Pow(rapidezMantenido, dir * dt), zoomMinimo, zoomMaximo);
                tBarra = 0f;
            }
        }
        else tMantenido = 0f;

        // avance suave hacia el objetivo (en escala logarítmica: cada paso se siente igual)
        float la = Mathf.Log(aumento), lo = Mathf.Log(objetivo);
        float antes = la;
        la = Mathf.Abs(lo - la) < 0.0005f ? lo : Mathf.Lerp(la, lo, 1f - Mathf.Exp(-suavidad * dt));
        aumento = Mathf.Exp(la);
        float velocidad = dt > 0f ? Mathf.Abs(la - antes) / dt : 0f;

        float baseFov = cj.CampoVisionExploracion;
        float fov = 2f * Mathf.Atan(Mathf.Tan(baseFov * 0.5f * Mathf.Deg2Rad) / aumento) * Mathf.Rad2Deg;
        cj.CampoVisionFoto = fov;
        modo.MostrarZoom(aumento);

        // CA4: el botón del límite se ve apagado
        Atenuar(grupoAcercar, EnLimite(+1), dt);
        Atenuar(grupoAlejar, EnLimite(-1), dt);

        ActualizarBarra(dt);

        // zumbido del motor mientras el zoom se mueve
        if (motor != null)
        {
            float meta = Mathf.Clamp01(velocidad / 1.2f) * volumenMotor;
            motor.volume = Mathf.MoveTowards(motor.volume, meta, dt * (meta > motor.volume ? 6f : 3f));
            motor.pitch = 0.9f + 0.25f * Mathf.InverseLerp(Mathf.Log(zoomMinimo), Mathf.Log(zoomMaximo), la);
            if (motor.volume > 0.001f && !motor.isPlaying) motor.Play();
            else if (motor.volume <= 0.001f && motor.isPlaying) motor.Stop();
        }
    }

    static void Atenuar(CanvasGroup g, bool apagado, float dt)
    {
        if (g == null) return;
        g.alpha = Mathf.MoveTowards(g.alpha, apagado ? 0.4f : 1f, dt * 5f);
    }

    void ActualizarBarra(float dt)
    {
        tBarra += dt; tTopeBarra += dt;
        if (barra != null)
        {
            bool ver = tBarra < 1.6f;
            barra.alpha = Mathf.MoveTowards(barra.alpha, ver ? 1f : 0f, dt * (ver ? 8f : 2.5f));
            float golpe = 1f + 0.08f * Mathf.Exp(-tTopeBarra * 9f) * Mathf.Sin(tTopeBarra * 30f);
            barra.transform.localScale = new Vector3(golpe, 1f, 1f);
        }
        if (riel == null) return;
        float t = Mathf.InverseLerp(Mathf.Log(zoomMinimo), Mathf.Log(zoomMaximo), Mathf.Log(aumento));
        float ancho = riel.rect.width;
        if (relleno != null) relleno.sizeDelta = new Vector2(ancho * t, relleno.sizeDelta.y);
        if (perilla != null) perilla.anchoredPosition = new Vector2(ancho * t, 0f);
    }
}

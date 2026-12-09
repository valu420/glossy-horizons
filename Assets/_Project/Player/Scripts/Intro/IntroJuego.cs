// Introducción y portada de Glossy Horizons (HU del lobby).
//
//   1. Vuelo: el personaje viaja en su globo aerostático sobre el mar hacia la isla. Antes de llegar, una
//      narración: "Es hora de unas vacaciones… quién sabe, tal vez por fin encuentres un lugar al cual llamar hogar".
//   2. Portada: aparece el logo animado (secuencia PNG de Blender, Resources/Intro/Logo) y el botón Iniciar.
//      Mientras no se pulsa, la cámara gira despacio alrededor del lobby.
//   3. Descenso: el globo baja junto al camino de la puerta Este y el personaje se baja; el globo se va.
//   4. Tutorial: "Ve al lobby…" con un marcador que guía a la puerta y luego a la recepción.
//   5. Bienvenida: el HelperBot habla (antes de cada línea suena AntesDeHablar, luego su voz con subtítulos)
//      y entrega la Glossy Cam y la Aeropedia. Hasta entonces las dos están bloqueadas.
//
// Se agrega sola al cargar el Hub la primera vez (no hay que tocar la escena). En el editor se ve en cada Play
// (menú Glossy Horizons > Intro > Mostrar intro al dar Play); en el juego, una sola vez.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class IntroJuego : MonoBehaviour
{
    // ------------------------------------------------------------------ estado global
    /// <summary>La Glossy Cam y la Aeropedia no se pueden abrir hasta que el HelperBot las entrega.</summary>
    public static bool HerramientasBloqueadas { get; private set; }
    /// <summary>Hay una cinemática en curso (vuelo, portada, descenso o diálogo).</summary>
    public static bool EnCinematica => instancia != null && instancia.estado != Estado.Tutorial && instancia.estado != Estado.Fin;
    static IntroJuego instancia;
    public const string ClaveHecha = "GH_IntroHecha";
    public const string ClaveEditor = "GH_IntroAlDarPlay";
    const string EscenaHub = "Hub";
    static bool vistaEstaSesion;
    static bool tutorialPendiente;          // se cruzó un portal antes de la bienvenida: al volver al Hub sigue el tutorial

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Limpiar() { HerramientasBloqueadas = false; instancia = null; vistaEstaSesion = false; tutorialPendiente = false; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AlEmpezar()
    {
        SceneManager.sceneLoaded -= AlCargar;
        SceneManager.sceneLoaded += AlCargar;
        Revisar(SceneManager.GetActiveScene());
    }

    static void AlCargar(Scene e, LoadSceneMode m) { if (m == LoadSceneMode.Single) Revisar(e); }

    static void Revisar(Scene escena)
    {
        if (escena.name != EscenaHub || instancia != null) return;
        if (tutorialPendiente) { new GameObject("IntroJuego").AddComponent<IntroJuego>(); return; }
        if (vistaEstaSesion) return;
#if UNITY_EDITOR
        bool mostrar = UnityEditor.EditorPrefs.GetBool(ClaveEditor, true);
#else
        bool mostrar = PlayerPrefs.GetInt(ClaveHecha, 0) == 0;
#endif
        if (!mostrar) return;
        vistaEstaSesion = true;
        new GameObject("IntroJuego").AddComponent<IntroJuego>();
    }

    /// <summary>Lo llaman la cámara y la Aeropedia si se intenta abrirlas antes de tiempo.</summary>
    public static void AvisarBloqueo()
    {
        if (instancia != null) instancia.MostrarObjetivo(instancia.estado == Estado.Tutorial
            ? "Primero ve a la recepción del lobby: allí te darán tus cosas" : null, true);
    }

    // ------------------------------------------------------------------ ajustes (posiciones del Hub)
    [Header("Lugares del Hub")]
    public Vector3 centroLobby = new Vector3(0f, 0f, 0f);
    public Vector3 puertaLobby = new Vector3(20.5f, 0f, 0f);          // puerta Este de la cúpula
    public Vector3 aterrizaje = new Vector3(33f, 0f, 1.5f);           // junto al camino de la puerta Este
    public Vector3 inicioVuelo = new Vector3(330f, 62f, 90f);         // sobre el mar
    public Vector3 esperaGlobo = new Vector3(58f, 30f, 10f);          // donde flota durante la portada
    public float radioLobby = 19f;

    [Header("Tiempos")]
    public float duracionVuelo = 20f;
    public float duracionDescenso = 7f;
    public float velocidadGiroPortada = 6f;                           // grados por segundo
    public float altoGlobo = 17f;

    static readonly string[] Narracion =
    {
        "Es hora de unas vacaciones…",
        "Quién sabe… tal vez por fin encuentres un lugar al cual llamar hogar.",
    };

    static readonly string[] Guion =
    {
        "¡Eyyy! ¡Por aquí!",
        "¡Hola! Bienvenido, veo que eres nuevo por aquí.",
        "Es un gusto darte la bienvenida a Glossy Horizons, una pequeña isla llena de diversión.",
        "Aquí podrás hacer muchos amigos, disfrutar y, sobre todo, pasar un buen rato.",
        "Como puedes observar, existen distintas zonas exteriores a las que puedes acceder para jugar, darte un baño o relajarte.",
        "Además, hay tres portales a los que puedes acceder. Cada uno contiene actividades muy diferentes. ¡Échales un vistazo cuando tengas tiempo!",
        "Por último, se me olvidaba: ¡aquí tienes una cámara! Con ella podrás tomar las fotos más locas y divertidas que imagines. Además, viene acompañada de lo siguiente:",
        "Tu Aeropedia. Está vinculada a tu cámara, así que cada foto que tomes podrás administrarla desde ahí. Además, yo estoy conectado a ella, je je je: podré brindarte información de los lugares que visites. ¿A que es muy guay?",
        "Bueno, eso es todo por ahora. ¡¡Disfruta tus vacaciones!!",
    };
    static readonly ExpresionBot[] Caras =
    {
        ExpresionBot.Emocionado, ExpresionBot.Feliz, ExpresionBot.Amor, ExpresionBot.Feliz, ExpresionBot.Guino,
        ExpresionBot.Emocionado, ExpresionBot.Emocionado, ExpresionBot.Guino, ExpresionBot.Feliz,
    };
    static readonly HelperBot.GestoBot[] Gestos =
    {
        HelperBot.GestoBot.Saludar, HelperBot.GestoBot.Saludar, HelperBot.GestoBot.Celebrar, HelperBot.GestoBot.Ninguno,
        HelperBot.GestoBot.Pensar, HelperBot.GestoBot.Ninguno, HelperBot.GestoBot.Aplaudir, HelperBot.GestoBot.Ninguno,
        HelperBot.GestoBot.Celebrar,
    };

    // ------------------------------------------------------------------ estado
    enum Estado { Vuelo, Portada, Descenso, Tutorial, Dialogo, Fin }
    Estado estado;
    float t;                                    // segundos en el estado actual

    ControladorJugador jugador; CharacterController cc; CamaraJugador camJugador; Camera cam;
    Canvas hud; HelperBot bot;
    float fovOriginal;

    Transform globo; Transform fuego; Light luzFuego; Vector3 escalaFuego = Vector3.one;
    Vector3 pieEnCanasta;                       // pies del personaje respecto al globo
    float bajoGlobo;                            // de la raíz del globo a la base de la canasta
    Vector3 posGloboFin;                        // dónde quedó al terminar el vuelo
    float suelo;

    // cámara
    Vector3 camPos; Quaternion camRot; bool camLista;
    float anguloPortada;

    // audio
    AudioSource fuente;
    AudioClip antesDeHablar;

    // ------------------------------------------------------------------ arranque
    void Start()
    {
        bool reanudar = tutorialPendiente;
        tutorialPendiente = false;
        instancia = this;
        jugador = FindAnyObjectByType<ControladorJugador>();
        cam = Camera.main;
        if (jugador == null || cam == null) { Destroy(gameObject); return; }
        cc = jugador.GetComponent<CharacterController>();
        camJugador = jugador.GetComponent<CamaraJugador>();
        bot = FindAnyObjectByType<HelperBot>();
        var colores = FindAnyObjectByType<PanelColoresHUD>();
        hud = colores != null ? colores.GetComponent<Canvas>() : null;
        fovOriginal = cam.fieldOfView;

        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false; fuente.spatialBlend = 0f;
        fuenteVoz = gameObject.AddComponent<AudioSource>();
        fuenteVoz.playOnAwake = false; fuenteVoz.spatialBlend = 0f;
        fuenteBip = gameObject.AddComponent<AudioSource>();
        fuenteBip.playOnAwake = false; fuenteBip.spatialBlend = 0f;
        antesDeHablar = Resources.Load<AudioClip>("Intro/AntesDeHablar");
        clipBip = IntroEfectos.Bip(); clipRebuscar = IntroEfectos.Rebuscar(); clipPop = IntroEfectos.Pop(); clipChispas = IntroEfectos.Chispas();

        HerramientasBloqueadas = true;
        animJugador = jugador.GetComponentInChildren<AnimacionGel>();
        if (animJugador != null) animJugador.sinSueno = true;            // nada de dormirse en la intro
        if (bot != null)
        {
            dormirBot = bot.segundosParaDormir;
            bot.segundosParaDormir = 1e6f;                                  // el HelperBot te espera despierto
            bot.Expresar(ExpresionBot.Neutral, 0.1f);
        }
        OcultarOrbes();
        suelo = AlturaSuelo(aterrizaje);
        aterrizaje.y = suelo;
        if (bot != null) centroLobby.y = bot.transform.position.y;

        CrearInterfaz();
        if (reanudar) { EmpezarTutorial(); return; }   // vuelve de un portal: directo a "Ve al lobby…", sin el vuelo
        CrearGlobo();
        CrearCielo();
        Bloquear(true);
        Cambiar(globo != null ? Estado.Vuelo : Estado.Portada);
        blanco = 1f;                             // la intro abre desde blanco
    }

    float dormirBot = 60f;

    void OnDestroy()
    {
        if (instancia == this)
        {
            instancia = null;
            // se cambió de escena (un portal) sin haber llegado a la recepción: el tutorial queda pendiente
            if (estado == Estado.Tutorial && HerramientasBloqueadas) tutorialPendiente = true;
        }
        if (animJugador != null) { animJugador.sinSueno = false; animJugador.velocidadExterna = 0f; }
        if (bot != null) bot.segundosParaDormir = dormirBot;
        MostrarJugador(true);
        foreach (var o in orbes) o.Restaurar();
        foreach (var x in burbujas) if (x.img != null) Destroy(x.img.gameObject);
        foreach (var s in creados) if (s != null) { Destroy(s.texture); Destroy(s); }
        if (globo != null) Destroy(globo.gameObject);
        if (globoSeVa != null) Destroy(globoSeVa.gameObject);
        if (lienzo != null) Destroy(lienzo.gameObject);
        QuitarCielo();
        if (nube != null) Destroy(nube.gameObject);
        foreach (var r in Regalos()) if (r.t != null) Destroy(r.t.gameObject);
        foreach (var c in new[] { clipBip, clipRebuscar, clipPop, clipChispas }) if (c != null) Destroy(c);
    }

    void Cambiar(Estado e) { estado = e; t = 0f; }

    /// <summary>Quita (o devuelve) el control al jugador: movimiento, cámara y HUD.</summary>
    void Bloquear(bool cinematica)
    {
        if (jugador != null) jugador.enabled = !cinematica;
        if (camJugador != null) camJugador.enabled = !cinematica;
        if (cc != null) cc.enabled = !cinematica;
        if (hud != null) hud.enabled = !cinematica;
        if (cinematica) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        else cam.fieldOfView = fovOriginal;
    }

    float AlturaSuelo(Vector3 p)
    {
        foreach (var h in Physics.RaycastAll(new Vector3(p.x, 200f, p.z), Vector3.down, 400f, ~0, QueryTriggerInteraction.Ignore))
            if (jugador == null || !h.collider.transform.IsChildOf(jugador.transform)) return Mathf.Max(h.point.y, -50f);
        return p.y;
    }

    // ------------------------------------------------------------------ globo
    void CrearGlobo()
    {
        var modelo = FindAnyObjectByType<GloboAerostatico>();
        if (modelo == null) return;
        var copia = Instantiate(modelo.gameObject);
        copia.name = "Globo_Jugador";
        var g = copia.GetComponent<GloboAerostatico>();
        fuego = g.fuego; luzFuego = g.luz;
        Destroy(g);
        foreach (var c in copia.GetComponentsInChildren<Collider>(true)) Destroy(c);
        globo = copia.transform;
        if (fuego != null) escalaFuego = fuego.localScale;

        // tamaño: un globo pequeño, para que el personaje se vea en la canasta
        var b = Limites(copia);
        float escala = altoGlobo / Mathf.Max(0.1f, b.size.y);
        globo.localScale *= escala;
        b = Limites(copia);
        bajoGlobo = globo.position.y - b.min.y;
        float alturaCanasta = b.size.y * 0.13f;
        pieEnCanasta = new Vector3(b.center.x - globo.position.x, b.min.y - globo.position.y + alturaCanasta * 0.25f, b.center.z - globo.position.z);
        radioCanasta = RadioCanasta(copia, b, alturaCanasta);
        globo.position = inicioVuelo;
    }

    /// <summary>Radio interior de la canasta: los vértices de la parte de abajo del globo (si el modelo se puede leer).</summary>
    static float RadioCanasta(GameObject go, Bounds b, float alturaCanasta)
    {
        float r = 0f;
        Vector3 c = b.center;
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
        {
            var m = mf.sharedMesh;
            if (m == null || !m.isReadable) continue;
            var mat = mf.transform.localToWorldMatrix;
            foreach (var v in m.vertices)
            {
                Vector3 w = mat.MultiplyPoint3x4(v);
                if (w.y > b.min.y + alturaCanasta) continue;
                r = Mathf.Max(r, new Vector2(w.x - c.x, w.z - c.z).magnitude);
            }
        }
        if (r <= 0.1f || r > b.size.x * 0.25f) r = b.size.x * 0.09f;
        return r;
    }

    static Bounds Limites(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    // ---- el personaje en la canasta: camina de un borde a otro, se asoma entusiasmado, saluda, aplaude…
    float radioCanasta = 1f;
    Vector3 paseo, metaPaseo, mirarAfuera = Vector3.forward;
    float esperaPaseo = 1.5f; bool paseando;
    AnimacionGel animJugador;

    void LlevarJugador()
    {
        if (globo == null || jugador == null) return;
        float dt = Time.deltaTime;
        float r = Mathf.Max(0f, radioCanasta - 0.5f);
        bool bajando = estado == Estado.Descenso;
        Vector3 haciaLobby = centroLobby - globo.position; haciaLobby.y = 0f; haciaLobby.Normalize();
        Vector3 mirar;
        float velocidad = 0f;

        if (bajando)
        {
            // al bajar: al centro de la canasta, mirando la puerta del lobby
            paseo = Vector3.MoveTowards(paseo, Vector3.zero, 1.1f * dt);
            velocidad = paseo.sqrMagnitude > 0.01f ? 1.1f : 0f;
            mirar = velocidad > 0f ? -paseo : haciaLobby;
        }
        else if (paseando)
        {
            Vector3 d = metaPaseo - paseo;
            float paso = 1.3f * dt;
            if (d.magnitude <= paso) { paseo = metaPaseo; paseando = false; esperaPaseo = Random.Range(1.6f, 3f); Entusiasmo(); }
            else { paseo += d.normalized * paso; velocidad = 1.3f; }
            mirar = d;
        }
        else
        {
            esperaPaseo -= dt;
            mirar = mirarAfuera;
            if (esperaPaseo <= 0f && (animJugador == null || !animJugador.EnEmote))
            {
                // otro punto del borde, lejos del actual
                float actual = Mathf.Atan2(paseo.z, paseo.x);
                float a = actual + Mathf.PI * Random.Range(0.45f, 1.3f) * (Random.value < 0.5f ? -1f : 1f);
                metaPaseo = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                // a veces se asoma hacia la isla
                if (Random.value < 0.35f) metaPaseo = haciaLobby * r;
                paseando = true;
            }
        }
        if (animJugador != null) animJugador.velocidadExterna = velocidad;

        jugador.transform.position = globo.position + pieEnCanasta + paseo;
        mirar.y = 0f;
        if (mirar.sqrMagnitude < 1e-4f) mirar = haciaLobby;
        // asomado al borde: se inclina un poco hacia afuera
        float asomar = !paseando && !bajando ? 9f * Mathf.Clamp01(1f - esperaPaseo / 3f + 0.5f) : 0f;
        var objetivo = Quaternion.LookRotation(mirar) * Quaternion.Euler(asomar, Mathf.Sin(Time.time * 1.7f) * (paseando ? 0f : 14f), 0f);
        jugador.transform.rotation = Quaternion.Slerp(jugador.transform.rotation, objetivo, 1f - Mathf.Exp(-6f * dt));
    }

    void Entusiasmo()
    {
        mirarAfuera = paseo.sqrMagnitude > 0.01f ? paseo : Vector3.forward;
        if (animJugador == null || Random.value < 0.4f) return;
        int[] emotes = { 0, 2, 7, 1 };                    // saludar, aplaudir, sorpresa, bailar
        int e = emotes[Random.Range(0, emotes.Length)];
        if (animJugador.HacerEmote(e, true)) esperaPaseo = Mathf.Max(esperaPaseo, AnimacionGel.Duracion(e) + 0.3f);
    }

    void Quemador(bool encendido)
    {
        if (fuego != null)
        {
            float f = encendido ? 1f + 0.35f * Mathf.PerlinNoise(Time.time * 7f, 0.3f) : 0.55f;
            fuego.localScale = escalaFuego * f;
        }
        if (luzFuego != null) luzFuego.intensity = encendido ? 5f + 2f * Mathf.PerlinNoise(Time.time * 9f, 1.7f) : 1.5f;
    }

    // ------------------------------------------------------------------ bucle
    void Update()
    {
        float dt = Time.deltaTime;
        t += dt;
        var k = Keyboard.current; var pad = Gamepad.current; var raton = Mouse.current;
        if (estado != Estado.Tutorial && grupoMarcador != null) grupoMarcador.alpha = Mathf.MoveTowards(grupoMarcador.alpha, 0f, dt * 4f);
        // (la E no: cerca de la recepción abre los kioscos)
        bool aceptar = (k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame))
                       || (pad != null && pad.buttonSouth.wasPressedThisFrame);
        bool clic = raton != null && raton.leftButton.wasPressedThisFrame;
        bool saltar = (k != null && k.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);

        switch (estado)
        {
            case Estado.Vuelo: Vuelo(dt, aceptar || saltar); break;
            case Estado.Portada: Portada(dt, aceptar || (clic && SobreBoton())); break;
            case Estado.Descenso: Descenso(dt); break;
            case Estado.Tutorial: Tutorial(dt); break;
            case Estado.Dialogo: Dialogo(dt, aceptar || clic, saltar); break;
            case Estado.Fin: Terminar(dt); break;
        }
        Interfaz(dt);
        AnimarOrbes(dt);
    }

    void LateUpdate()
    {
        if (estado == Estado.Vuelo || estado == Estado.Portada || estado == Estado.Descenso) LlevarJugador();
        if (estado != Estado.Tutorial && estado != Estado.Fin && camLista)
            cam.transform.SetPositionAndRotation(camPos, camRot);
        AnimarRegalos();
    }

    void PonerCamara(Vector3 pos, Quaternion rot, float suavidad, float dt)
    {
        if (!camLista || suavidad <= 0f) { camPos = pos; camRot = rot; camLista = true; return; }
        float k = 1f - Mathf.Exp(-suavidad * dt);
        camPos = Vector3.Lerp(camPos, pos, k);
        camRot = Quaternion.Slerp(camRot, rot, k);
    }

    static float Suave(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    // ---- cielo del vuelo: nubes de algodón y estelas de viento
    Transform cielo; Material[] matsNube; Texture2D[] texNube; Material matViento;
    TrailRenderer[] estelas; Vector3[] relEstela; float[] faseEstela;

    void CrearCielo()
    {
        if (globo == null) return;
        cielo = new GameObject("Intro_Cielo").transform;
        var frente = cielo.gameObject.AddComponent<NubesDeFrente>();
        texNube = new Texture2D[3]; matsNube = new Material[3];
        for (int i = 0; i < 3; i++)
        {
            texNube[i] = IntroEfectos.TexturaNube(128, i + 1);
            matsNube[i] = IntroEfectos.Linea();
            matsNube[i].mainTexture = texNube[i];
            matsNube[i].renderQueue = 3000;
        }
        // nubes a lo largo del camino sobre el mar (no tapan la isla): a los lados y por debajo, algunas cerca
        var azar = Random.state; Random.InitState(20261209);
        for (int i = 0; i < 18; i++)
        {
            float u = Mathf.Lerp(0f, 0.78f, i / 17f) + Random.Range(-0.02f, 0.02f);
            Vector3 p = PosVuelo(u);
            Vector3 dir = PosVuelo(u + 0.02f) - p; dir.y = 0f; dir.Normalize();
            Vector3 lado = Vector3.Cross(Vector3.up, dir);
            bool cerca = i % 3 == 0;
            float l = (Random.value < 0.5f ? -1f : 1f) * (cerca ? Random.Range(22f, 30f) : Random.Range(34f, 85f));
            float h = cerca ? Random.Range(-10f, -2f) : Random.Range(-30f, 14f);
            IntroEfectos.NubeRealista(cielo, p + lado * l + Vector3.up * h, cerca ? Random.Range(6f, 9f) : Random.Range(11f, 20f), matsNube, frente);
        }
        Random.state = azar;

        matViento = IntroEfectos.Linea();
        int n = 18;
        estelas = new TrailRenderer[n]; relEstela = new Vector3[n]; faseEstela = new float[n];
        var grosor = new AnimationCurve(new Keyframe(0f, 0.08f), new Keyframe(1f, 0f));
        var color = new Gradient();
        color.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.8f, 0.95f, 1f), 1f) },
                      new[] { new GradientAlphaKey(0.6f, 0f), new GradientAlphaKey(0f, 1f) });
        for (int i = 0; i < n; i++)
        {
            var go = new GameObject("Viento"); go.transform.SetParent(cielo, false);
            var tr = go.AddComponent<TrailRenderer>();
            tr.sharedMaterial = matViento; tr.time = 0.45f; tr.minVertexDistance = 0.25f;
            tr.widthCurve = grosor; tr.colorGradient = color;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; tr.receiveShadows = false;
            estelas[i] = tr; faseEstela[i] = Random.value * 10f;
            relEstela[i] = NuevaEstela(); relEstela[i].z = Random.Range(-20f, 26f);
        }
    }

    static Vector3 NuevaEstela()
    {
        float x = Random.Range(3f, 15f) * (Random.value < 0.5f ? -1f : 1f);
        return new Vector3(x, Random.Range(-5f, 12f), Random.Range(16f, 28f));
    }

    /// <summary>Estelas blancas que pasan junto al globo (x = lado, y = alto, z = adelante).</summary>
    void Viento(float dt, Vector3 dir, float fuerza)
    {
        if (estelas == null || globo == null) return;
        Vector3 lado = Vector3.Cross(Vector3.up, dir);
        Vector3 c = globo.position + pieEnCanasta;
        for (int i = 0; i < estelas.Length; i++)
        {
            var tr = estelas[i];
            tr.emitting = fuerza > 0.02f;
            tr.widthMultiplier = Mathf.Max(0.001f, fuerza);
            relEstela[i].z -= 32f * dt;
            bool nueva = relEstela[i].z < -22f;
            if (nueva) relEstela[i] = NuevaEstela();
            float f = faseEstela[i], ti = Time.time * 2.6f;
            Vector3 r = relEstela[i];
            tr.transform.position = c + dir * r.z + lado * (r.x + Mathf.Sin(ti + f) * 0.7f) + Vector3.up * (r.y + Mathf.Cos(ti + f) * 0.7f);
            if (nueva) tr.Clear();
        }
    }

    void QuitarCielo()
    {
        if (cielo != null) Destroy(cielo.gameObject);
        cielo = null; estelas = null;
        if (matsNube != null) foreach (var m in matsNube) Destroy(m);
        if (texNube != null) foreach (var x in texNube) Destroy(x);
        matsNube = null; texNube = null;
        if (matViento != null) Destroy(matViento);
    }

    // ---- 1. vuelo
    Vector3 PosVuelo(float u)
    {
        // curva suave (Bézier) del mar a la isla, frenando al llegar
        Vector3 control = Vector3.Lerp(inicioVuelo, esperaGlobo, 0.5f) + new Vector3(0f, 14f, 60f);
        float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(u), 1.6f);       // velocidad pareja que frena suave al llegar
        Vector3 a = Vector3.Lerp(inicioVuelo, control, e), b = Vector3.Lerp(control, esperaGlobo, e);
        return Vector3.Lerp(a, b, e);
    }

    Vector3 dirVuelo, offCam, offMirar;

    void Vuelo(float dt, bool adelantar)
    {
        cam.fieldOfView = 50f;
        float u = t / duracionVuelo;
        Vector3 p = PosVuelo(u) + Vector3.up * (0.8f * Mathf.Sin(t * 0.9f));
        Vector3 dir = PosVuelo(Mathf.Min(u, 0.97f) + 0.03f) - PosVuelo(Mathf.Min(u, 0.97f)); dir.y = 0f;
        if (dir.sqrMagnitude < 1e-4f) dir = esperaGlobo - inicioVuelo; dir.y = 0f; dir.Normalize();
        // el rumbo cambia despacio: así la cámara no da tirones en la curva
        dirVuelo = t < 0.1f || dirVuelo.sqrMagnitude < 0.5f ? dir : Vector3.Slerp(dirVuelo, dir, 1f - Mathf.Exp(-1.5f * dt)).normalized;
        dir = dirVuelo;
        globo.position = p;
        Quemador(u < 0.85f && Mathf.Repeat(t, 6f) < 2.2f);
        Viento(dt, dir, 1f - Suave((u - 0.8f) / 0.2f));

        // toma de lado que poco a poco se pone detrás del globo y descubre la isla
        Vector3 lado = Vector3.Cross(Vector3.up, dir);
        Vector3 canasta = p + pieEnCanasta + Vector3.up * 1.5f;
        float mezcla = Suave((u - 0.45f) / 0.45f);
        Vector3 posLado = canasta + lado * 17f - dir * 6f + Vector3.up * 2.5f;
        Vector3 posAtras = canasta - dir * 15f + lado * 4.5f + Vector3.up * 4.5f;
        Vector3 mirar = Vector3.Lerp(canasta + Vector3.up * 2.5f, centroLobby + Vector3.up * 8f, mezcla * 0.85f);
        Vector3 pos = Vector3.Lerp(posLado, posAtras, mezcla);
        // la cámara va pegada al globo (sin retraso en el mundo); solo se suaviza su posición relativa a él
        float k = t < 0.1f ? 1f : 1f - Mathf.Exp(-3f * dt);
        offCam = Vector3.Lerp(offCam, pos - canasta, k);
        offMirar = Vector3.Lerp(offMirar, mirar - canasta, k);
        camPos = canasta + offCam;
        camRot = Quaternion.LookRotation(canasta + offMirar - camPos);
        camLista = true;

        // narración
        if (t > 2f && t < 7.5f) Narrar(Narracion[0], t - 2f);
        else if (t >= 7.5f && t < 14.5f) Narrar(Narracion[1], t - 7.5f);
        else Narrar(null, 0f);

        if (u >= 1f || (adelantar && t > 0.5f))
        {
            if (u < 1f) { globo.position = esperaGlobo; blanco = 1f; }
            posGloboFin = globo.position;
            Narrar(null, 0f);
            Viento(0f, dir, 0f);
            Cambiar(Estado.Portada);
            anguloPortada = Mathf.Atan2(camPos.z - centroLobby.z, camPos.x - centroLobby.x) * Mathf.Rad2Deg;
        }
    }

    // ---- 2. portada
    void Portada(float dt, bool iniciar)
    {
        if (globo != null)
        {
            globo.position = esperaGlobo + Vector3.up * (0.9f * Mathf.Sin(Time.time * 0.8f));
            Quemador(Mathf.Repeat(Time.time, 7f) < 1.6f);
        }
        // giro lento alrededor del lobby (como la pantalla de título de un juego de plataformas)
        anguloPortada += velocidadGiroPortada * dt;
        float a = anguloPortada * Mathf.Deg2Rad;
        Vector3 pos = centroLobby + new Vector3(Mathf.Cos(a) * 46f, 17f + 2f * Mathf.Sin(Time.time * 0.3f), Mathf.Sin(a) * 46f);
        Quaternion rot = Quaternion.LookRotation(centroLobby + Vector3.up * 9f - pos);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 52f, 1f - Mathf.Exp(-2f * dt));
        PonerCamara(pos, rot, t < 3f ? Mathf.Lerp(0.6f, 4f, t / 3f) : 8f, dt);

        MostrarPortada(true);
        if (iniciar && tLogo > 2.2f)                                     // cuando ya se ve el botón
        {
            MostrarPortada(false);
            SonarBoton();
            if (globo == null) { EmpezarTutorial(); return; }
            posGloboFin = globo.position;
            Cambiar(Estado.Descenso);
        }
    }

    // ---- 3. descenso
    void Descenso(float dt)
    {
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 50f, 1f - Mathf.Exp(-2f * dt));
        float u = Suave(t / duracionDescenso);
        Vector3 destino = aterrizaje + Vector3.up * bajoGlobo;
        globo.position = Vector3.Lerp(posGloboFin, destino, u) + Vector3.up * (0.6f * Mathf.Sin(t * 0.9f) * (1f - u));
        Quemador(u < 0.3f);

        // la cámara espera en el camino, mirando cómo baja el globo, con la cúpula detrás
        Vector3 haciaPuerta = (puertaLobby - aterrizaje); haciaPuerta.y = 0f; haciaPuerta.Normalize();
        Vector3 lado = Vector3.Cross(Vector3.up, haciaPuerta);
        Vector3 pos = aterrizaje - haciaPuerta * 4f + lado * 18f + Vector3.up * 3.6f;
        Vector3 mirar = Vector3.Lerp(globo.position + pieEnCanasta + Vector3.up * 3f, aterrizaje + Vector3.up * 1.4f, u);
        PonerCamara(pos, Quaternion.LookRotation(mirar - pos), 2.2f, dt);

        if (t >= duracionDescenso + 0.6f) Bajar();
    }

    void Bajar()
    {
        // el personaje sale de la canasta hacia la puerta del lobby
        Vector3 haciaPuerta = puertaLobby - aterrizaje; haciaPuerta.y = 0f; haciaPuerta.Normalize();
        Vector3 pie = aterrizaje + haciaPuerta * 3.6f;
        pie.y = AlturaSuelo(pie) + 0.05f;
        jugador.transform.SetPositionAndRotation(pie, Quaternion.LookRotation(haciaPuerta));
        if (animJugador != null) animJugador.velocidadExterna = 0f;
        if (globo != null) { globoSeVa = globo; globoSeVaDesde = globo.position; tGloboSeVa = 0f; globo = null; }
        EmpezarTutorial();
        if (camJugador != null) camJugador.Orientar(Mathf.Atan2(haciaPuerta.x, haciaPuerta.z) * Mathf.Rad2Deg, 12f);
    }

    Transform globoSeVa; Vector3 globoSeVaDesde; float tGloboSeVa;

    void GloboSeVa(float dt)
    {
        if (globoSeVa == null) return;
        tGloboSeVa += dt;
        float s = Mathf.Max(0f, tGloboSeVa - 1.5f);
        globoSeVa.position = globoSeVaDesde + new Vector3(s * 4.5f, s * s * 0.35f + s * 1.5f, s * 1.5f);
        if (fuego != null) fuego.localScale = escalaFuego * (1f + 0.35f * Mathf.PerlinNoise(Time.time * 7f, 0.3f));
        if (tGloboSeVa > 30f) { Destroy(globoSeVa.gameObject); globoSeVa = null; }
    }

    // ---- 4. tutorial
    bool dentroLobby;
    void EmpezarTutorial()
    {
        QuitarCielo();
        Bloquear(false);
        Cambiar(Estado.Tutorial);
        MostrarObjetivo("Ve al lobby: te esperan en la recepción para darte la bienvenida", false);
    }

    void Tutorial(float dt)
    {
        GloboSeVa(dt);
        Vector3 pj = jugador.transform.position;
        Vector3 rel = pj - centroLobby; rel.y = 0f;
        if (!dentroLobby && rel.magnitude < radioLobby - 1f) dentroLobby = true;
        Vector3 meta = bot != null ? bot.transform.position + Vector3.up * 2.4f : centroLobby + Vector3.up * 3f;
        Vector3 objetivo = dentroLobby ? meta : puertaLobby + Vector3.up * (AlturaPuerta() + 3.2f);
        Marcar(objetivo, Vector3.Distance(pj, dentroLobby ? meta : puertaLobby));

        if (bot != null)
        {
            Vector3 d = bot.transform.position - pj; d.y = 0f;
            if (d.magnitude < 4.6f) EmpezarDialogo();
        }
        else if (dentroLobby) Cambiar(Estado.Fin);
    }

    float alturaPuerta = float.NaN;
    float AlturaPuerta() { if (float.IsNaN(alturaPuerta)) alturaPuerta = AlturaSuelo(puertaLobby + Vector3.right * 2f); return alturaPuerta; }

    // ---- 5. diálogo de bienvenida
    // Cada línea: suena AntesDeHablar → habla (su voz, o bips de robot si aún no tiene audio) con el texto a máquina →
    // espera a que el jugador haga clic (o Enter / A). Nada avanza solo.
    enum FaseLinea { Antes, Hablando, Espera }
    FaseLinea faseLinea;
    int linea = -1; float tFase; float letras; int escritas; bool escribiendo;
    AudioClip vozLinea, vozPrestada; float largoVoz; float proximoBip;
    AudioSource fuenteBucle;                           // voz 4 en bucle para las líneas que aún no tienen audio propio
    readonly Dictionary<int, AudioClip> voces = new Dictionary<int, AudioClip>();
    AudioSource fuenteVoz, fuenteBip;
    AudioClip clipBip, clipRebuscar, clipPop, clipChispas;
    const float LetrasPorSegundo = 17f;                // sin voz grabada: ritmo tranquilo

    // posiciones de la escena de la entrega
    Vector3 anclaRegalos, ladoRegalos, pantallaBot; float altoBot = 1f, altoOjos = 1.3f;
    bool primeraPersona, lineaPendiente;
    Renderer[] cuerpoJugador;

    void MostrarJugador(bool ver)
    {
        if (jugador == null) return;
        if (cuerpoJugador == null) cuerpoJugador = jugador.GetComponentsInChildren<Renderer>(true);
        foreach (var r in cuerpoJugador) if (r != null) r.forceRenderingOff = !ver;
    }

    void EmpezarDialogo()
    {
        Marcar(Vector3.zero, -1f);
        MostrarObjetivo(null, false);
        Bloquear(true);
        Cambiar(Estado.Dialogo);
        camPos = cam.transform.position; camRot = cam.transform.rotation; camLista = true;
        for (int i = 0; i < Guion.Length; i++) voces[i] = Resources.Load<AudioClip>("Intro/Voz/Bienvenida" + i);

        // primera persona frente a la recepción: el jugador se para delante del HelperBot y vemos con sus ojos
        var b = Limites(bot.gameObject);
        altoBot = Mathf.Max(0.5f, b.size.y);
        Vector3 d = bot.transform.forward; d.y = 0f;
        Vector3 haciaJugador = jugador.transform.position - bot.transform.position; haciaJugador.y = 0f;
        if (d.sqrMagnitude < 0.01f || Vector3.Dot(d, haciaJugador) < 0f) d = haciaJugador;
        d.Normalize();
        ladoRegalos = Vector3.Cross(Vector3.up, d);
        pantallaBot = new Vector3(b.center.x, b.center.y + altoBot * 0.18f, b.center.z);
        anclaRegalos = new Vector3(b.center.x, b.center.y + altoBot * 0.05f, b.center.z) + d * Mathf.Max(0.9f, altoBot * 0.85f);
        Vector3 frente = new Vector3(bot.transform.position.x, jugador.transform.position.y, bot.transform.position.z) + d * Mathf.Max(4.3f, altoBot * 3.8f);
        altoOjos = cc != null ? cc.height * 0.85f : 1.3f;
        Fundir(() =>
        {
            jugador.transform.SetPositionAndRotation(frente, Quaternion.LookRotation(-d));
            MostrarJugador(false);
            primeraPersona = true;
        });
        lineaPendiente = true;
    }

    void SiguienteLinea()
    {
        linea++;
        if (linea >= Guion.Length) { CerrarDialogo(); return; }
        faseLinea = FaseLinea.Antes; tFase = 0f;
        letras = 0f; escritas = 0; escribiendo = true;
        textoDialogo.text = "";
        fuenteVoz.Stop();
        if (antesDeHablar != null) fuenteVoz.PlayOneShot(antesDeHablar, 0.9f);
        if (bot != null && linea != 7) bot.Expresar(ExpresionBot.Pensando, 0.8f);
        vozLinea = null;
        voces.TryGetValue(linea, out vozLinea);
        // sin audio propio: se repite la voz de la línea 4 (la misma voz del robot) mientras escribe
        vozPrestada = null;
        if (vozLinea == null) voces.TryGetValue(4, out vozPrestada);
        CallarBucle();
        largoVoz = vozLinea != null ? vozLinea.length : Guion[linea].Length / LetrasPorSegundo;
    }

    bool LineaLista =>
        faseLinea == FaseLinea.Espera && !escribiendo && !enRecorrido && fundido < 0f
        && (linea != 6 || camaraRegalo != null)
        && (linea != 7 || (aeropediaRegalo != null && chispazoHecho));

    void Dialogo(float dt, bool aceptar, bool saltar)
    {
        CamaraDialogo(dt);
        if (lineaPendiente)
        {
            Recorrido(dt);                                    // (avanza el fundido de entrada)
            if (fundido < 0f) { lineaPendiente = false; SiguienteLinea(); }
            return;
        }
        if (saltar) { SaltarBienvenida(); return; }

        tFase += dt;
        string frase = Guion[linea];
        switch (faseLinea)
        {
            case FaseLinea.Antes:
                if (tFase >= (antesDeHablar != null ? antesDeHablar.length : 0.4f)) EmpezarAHablar();
                break;

            case FaseLinea.Hablando:
            case FaseLinea.Espera:
                if (escribiendo)
                {
                    float ritmo = vozLinea != null ? frase.Length / Mathf.Max(0.8f, largoVoz * 0.85f) : LetrasPorSegundo;
                    letras += ritmo * dt;
                    int n = Mathf.Min(frase.Length, Mathf.FloorToInt(letras));
                    if (n > escritas)
                    {
                        // sin voz grabada: la voz son bips de robot mientras escribe (salta espacios y signos)
                        char c = frase[n - 1];
                        if (vozLinea == null && vozPrestada == null && char.IsLetterOrDigit(c) && Time.time >= proximoBip)
                        {
                            fuenteBip.pitch = Random.Range(0.85f, 1.3f);
                            fuenteBip.PlayOneShot(clipBip, 0.45f);
                            proximoBip = Time.time + Random.Range(0.07f, 0.1f);
                        }
                        escritas = n;
                        textoDialogo.text = frase.Substring(0, n);
                    }
                    if (n >= frase.Length) { escribiendo = false; faseLinea = FaseLinea.Espera; }
                }
                EventosDeLinea(frase);
                // la voz repetida se apaga suave cuando termina de escribir
                if (!escribiendo && fuenteBucle != null && fuenteBucle.isPlaying)
                {
                    fuenteBucle.volume = Mathf.MoveTowards(fuenteBucle.volume, 0f, dt * 3f);
                    if (fuenteBucle.volume <= 0f) fuenteBucle.Stop();
                }
                if (aceptar)
                {
                    if (escribiendo) { escribiendo = false; escritas = frase.Length; textoDialogo.text = frase; faseLinea = FaseLinea.Espera; EventosDeLinea(frase); }
                    else if (enRecorrido) SaltarToma();
                    else if (LineaLista) SiguienteLinea();
                }
                break;
        }
        Recorrido(dt);
    }

    void EmpezarAHablar()
    {
        faseLinea = FaseLinea.Hablando; tFase = 0f;
        if (vozLinea != null) fuenteVoz.PlayOneShot(vozLinea);
        else if (vozPrestada != null)
        {
            if (fuenteBucle == null) { fuenteBucle = gameObject.AddComponent<AudioSource>(); fuenteBucle.playOnAwake = false; fuenteBucle.spatialBlend = 0f; }
            fuenteBucle.clip = vozPrestada; fuenteBucle.loop = true; fuenteBucle.volume = 1f;
            fuenteBucle.time = 0f; fuenteBucle.Play();
        }
        if (bot != null)
        {
            bot.Expresar(Caras[linea], largoVoz + 0.8f);
            if (Gestos[linea] != HelperBot.GestoBot.Ninguno) bot.Gesto(Gestos[linea], Mathf.Clamp(largoVoz, 1.6f, 2.6f));
        }
        if (linea == 4) EmpezarRecorrido(TomasZonas());
        if (linea == 5) EmpezarRecorrido(TomasPortales());
        if (linea == 7) EmpezarBusqueda();                 // "Tu Aeropedia…": la saca de inmediato
    }

    // ------------------------------------------------------------------ entrega (cámara y Aeropedia)
    NubePelea nube; float tNube;
    Regalo camaraRegalo, aeropediaRegalo;
    bool chispazoHecho; float tChispazo = -1f;

    static int Indice(string frase, string clave) { int i = frase.IndexOf(clave, System.StringComparison.Ordinal); return i < 0 ? 0 : i; }

    void EventosDeLinea(string frase)
    {
        if (faseLinea == FaseLinea.Antes) return;
        if (nube != null) tNube += Time.deltaTime;
        if (linea == 6)
        {
            // "se me olvidaba…" → rebusca dentro de una nube de caricatura → "¡aquí tienes una cámara!" → ¡pop!
            if (nube == null && camaraRegalo == null && escritas >= Indice(frase, "se me olvidaba")) EmpezarBusqueda();
            if (nube != null && camaraRegalo == null && tNube >= 2.2f && escritas >= Indice(frase, "una cámara")) camaraRegalo = SacarRegalo(true);
        }
        else if (linea == 7)
        {
            if (nube != null && aeropediaRegalo == null && tNube >= 2f && escritas >= Indice(frase, "Está vinculada")) aeropediaRegalo = SacarRegalo(false);
            // "…yo estoy conectado a ella" → chispazo: el bot se mete en los dos aparatos y los enciende con su cara
            if (aeropediaRegalo != null && tChispazo < 0f && escritas >= Indice(frase, "yo estoy conectado")) EmpezarChispazo();
        }
        if (tChispazo >= 0f && !chispazoHecho)
        {
            tChispazo += Time.deltaTime;
            if (tChispazo >= 1.9f) TerminarChispazo();
        }
    }

    void EmpezarBusqueda()
    {
        if (bot == null) return;
        tNube = 0f;
        var b = Limites(bot.gameObject);
        nube = NubePelea.Crear(b.center, altoBot * 0.55f, clipRebuscar);
        bot.Gesto(HelperBot.GestoBot.Buscar, 2.6f);
        bot.Expresar(ExpresionBot.Pensando, 2.6f);
    }

    Regalo SacarRegalo(bool camara)
    {
        if (nube != null) { nube.Reventar(); nube = null; }
        fuenteBip.pitch = 1f;
        fuenteBip.PlayOneShot(clipPop, 0.9f);
        if (bot != null) { bot.Expresar(ExpresionBot.Emocionado, 2f); bot.Gesto(HelperBot.GestoBot.Celebrar, 1.4f); }
        var r = CrearRegalo(camara);
        if (camara) Entregar("¡Nueva! Glossy Cam", "Tecla F · Botón de cámara del HUD");
        else Entregar("¡Nueva! Aeropedia", "Tecla I · Botón Select del mando");
        return r;
    }

    void EmpezarChispazo()
    {
        tChispazo = 0f;
        var destinos = new List<Transform>();
        if (camaraRegalo != null) destinos.Add(camaraRegalo.t);
        if (aeropediaRegalo != null) destinos.Add(aeropediaRegalo.t);
        if (bot != null)
        {
            Chispazo.Crear(bot.transform, Vector3.up * altoBot * 0.6f, destinos.ToArray(), 1.8f);
            bot.Gesto(HelperBot.GestoBot.Chispazo, 1.8f);
            bot.Expresar(ExpresionBot.Sorpresa, 1.8f);
        }
        fuenteBip.pitch = 1f;
        fuenteBip.PlayOneShot(clipChispas, 0.8f);
        foreach (var r in Regalos()) r.chispa = true;
    }

    void TerminarChispazo()
    {
        chispazoHecho = true;
        blanco = Mathf.Max(blanco, 0.45f);                      // destello
        if (bot != null) { bot.Expresar(ExpresionBot.Guino, 2.5f); bot.Gesto(HelperBot.GestoBot.Celebrar, 1.6f); }
        foreach (var r in Regalos()) { r.chispa = false; r.Encender(); }
        AeropediaHUD.SonarMomento();
    }

    IEnumerable<Regalo> Regalos()
    {
        if (camaraRegalo != null) yield return camaraRegalo;
        if (aeropediaRegalo != null) yield return aeropediaRegalo;
    }

    /// <summary>La cámara o la Aeropedia flotando frente al HelperBot (luego vuelan hacia el jugador).</summary>
    class Regalo
    {
        public Transform t; public CamaraBot camara; public AeropediaDispositivo aeropedia; public Light luz;
        public Quaternion rotBase; public Vector3 escala; public float lado, t0, tEncendido = -1f, tVuelo = -1f;
        public Vector3 desde; public bool chispa;
        public Quaternion pantallaLocal = Quaternion.identity;   // aeropedia: giro de la pantalla respecto a la raíz

        public void Encender()
        {
            tEncendido = Time.time;
            if (camara != null) camara.Encender();
            if (aeropedia != null) aeropedia.Abrir();
        }
    }

    Regalo CrearRegalo(bool camara)
    {
        GameObject prefab = null;
        if (camara) { var h = FindAnyObjectByType<ModoCamaraHUD>(FindObjectsInactive.Include); if (h != null) prefab = h.prefabCamaraMano; }
        else { var h = FindAnyObjectByType<AeropediaHUD>(FindObjectsInactive.Include); if (h != null) prefab = h.prefabAeropedia; }
        GameObject go;
        if (prefab != null) go = Instantiate(prefab);
        else { go = GameObject.CreatePrimitive(camara ? PrimitiveType.Cube : PrimitiveType.Capsule); }
        go.name = camara ? "Intro_GlossyCam" : "Intro_Aeropedia";
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
        var r = new Regalo { t = go.transform, rotBase = go.transform.rotation, lado = camara ? 1f : -1f, t0 = Time.time };
        r.camara = go.GetComponentInChildren<CamaraBot>();
        r.aeropedia = go.GetComponentInChildren<AeropediaDispositivo>();
        if (r.camara != null) { r.camara.enManos = true; r.camara.Apagar(); }
        if (r.aeropedia != null)
        {
            r.aeropedia.Reiniciar();
            r.pantallaLocal = Quaternion.Inverse(go.transform.rotation) * Quaternion.LookRotation(r.aeropedia.NormalPantalla, r.aeropedia.ArribaPantalla);
        }
        var b = Limites(go);
        float mayor = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        r.escala = go.transform.localScale * (altoBot * 0.42f / Mathf.Max(0.01f, mayor));
        go.transform.localScale = Vector3.zero;
        var luzGo = new GameObject("Brillo"); luzGo.transform.SetParent(go.transform, false);
        r.luz = luzGo.AddComponent<Light>(); r.luz.type = LightType.Point; r.luz.color = new Color(0.55f, 0.95f, 1f); r.luz.range = altoBot * 1.4f; r.luz.intensity = 0f;
        return r;
    }

    void AnimarRegalos()
    {
        foreach (var r in Regalos())
        {
            if (r.t == null) continue;
            float edad = Time.time - r.t0;
            Vector3 pos = anclaRegalos + ladoRegalos * r.lado * altoBot * 0.36f + Vector3.up * (Mathf.Sin(Time.time * 2.1f + r.lado) * 0.04f * altoBot);
            float escala = Rebote(edad / 0.45f);
            if (r.chispa) pos += Random.insideUnitSphere * 0.015f * altoBot;

            // mira a la cámara, con un vaivén suave
            Vector3 aCam = cam.transform.position - pos;
            Quaternion vaiven = Quaternion.AngleAxis(Mathf.Sin(Time.time * 1.3f + r.lado * 2f) * 12f, Vector3.up);
            Quaternion rot;
            if (r.aeropedia != null) rot = vaiven * Quaternion.LookRotation(aCam, Vector3.up) * Quaternion.Inverse(r.pantallaLocal);
            else rot = vaiven * Quaternion.LookRotation(-aCam, Vector3.up) * Quaternion.Euler(0f, 180f, 0f) * r.rotBase;   // como al tenerla en las manos

            // encendidos: brillan con la cara del HelperBot
            float brillo = r.chispa ? Random.Range(0.5f, 2.5f) : r.tEncendido >= 0f ? 1.3f + 0.3f * Mathf.Sin(Time.time * 3f) : 0f;
            r.luz.intensity = Mathf.MoveTowards(r.luz.intensity, brillo, Time.deltaTime * (r.chispa ? 60f : 4f));
            if (r.tEncendido >= 0f && Time.time - r.tEncendido > 1.4f && Time.time - r.tEncendido < 1.5f)
            {
                if (r.camara != null) r.camara.Expresar(ExpresionBot.Emocionado, 3f);
                if (r.aeropedia != null) r.aeropedia.Expresar(ExpresionBot.Guino, 3f);
            }

            // al final vuelan hacia el jugador
            if (r.tVuelo >= 0f)
            {
                float u = (Time.time - r.tVuelo) / 0.9f;
                Vector3 pecho = cam.transform.position - Vector3.up * 0.25f + cam.transform.forward * 0.3f;
                pos = Vector3.Lerp(r.desde, pecho, Suave(u)) + Vector3.up * Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI) * 0.7f;
                escala = Mathf.Lerp(1f, 0.05f, Suave(u));
                if (u >= 1f) { Destroy(r.t.gameObject); r.t = null; AeropediaHUD.SonarMomento(); continue; }
            }
            else r.desde = pos;
            r.t.SetPositionAndRotation(pos, rot);
            r.t.localScale = r.escala * Mathf.Max(0.001f, escala);
        }
    }

    // ------------------------------------------------------------------ recorrido por el Hub (líneas 4 y 5)
    struct Toma { public string nombre; public Vector3 desde, hasta, mirarDesde, mirarHasta; }
    readonly List<Toma> tomas = new List<Toma>();
    bool enRecorrido; int toma = -1; float tToma;
    const float DuracionToma = 5.5f;
    float fundido = -1f; System.Action alMedioDelFundido; bool medioHecho;

    void EmpezarRecorrido(List<Toma> lista)
    {
        if (lista.Count == 0) return;
        tomas.Clear(); tomas.AddRange(lista);
        enRecorrido = true; toma = -1;
        Fundir(() => { toma = 0; tToma = 0f; MostrarLugar(tomas[0].nombre); });
    }

    void SaltarToma() { if (fundido < 0f && toma >= 0) tToma = DuracionToma; }

    void Recorrido(float dt)
    {
        if (fundido >= 0f)
        {
            fundido += dt;
            if (!medioHecho && fundido >= 0.45f) { medioHecho = true; alMedioDelFundido?.Invoke(); camLista = false; }
            if (fundido >= 0.9f) fundido = -1f;
        }
        if (!enRecorrido || toma < 0) return;
        tToma += dt;
        if (tToma >= DuracionToma && fundido < 0f)
        {
            Fundir(() =>
            {
                toma++; tToma = 0f;
                if (toma >= tomas.Count) { enRecorrido = false; toma = -1; MostrarLugar(null); }
                else MostrarLugar(tomas[toma].nombre);
            });
        }
    }

    void Fundir(System.Action alMedio) { fundido = 0f; medioHecho = false; alMedioDelFundido = alMedio; }

    void CamaraDialogo(float dt)
    {
        if (enRecorrido && toma >= 0 && toma < tomas.Count)
        {
            var k = tomas[toma];
            float u = Mathf.Clamp01(tToma / DuracionToma);
            float s = Suave(u) * 0.6f + u * 0.4f;                  // movimiento lento y continuo
            Vector3 pos = Vector3.Lerp(k.desde, k.hasta, s);
            Vector3 mirar = Vector3.Lerp(k.mirarDesde, k.mirarHasta, s);
            cam.fieldOfView = 50f;
            PonerCamara(pos, Quaternion.LookRotation(mirar - pos), camLista ? 0f : 0f, dt);
            camLista = true;
            return;
        }
        if (bot == null || !primeraPersona) return;
        // primera persona: a la altura de los ojos, mirando al HelperBot en su recepción (y a lo que saca)
        Vector3 ojos = jugador.transform.position + Vector3.up * altoOjos
                     + Vector3.up * Mathf.Sin(Time.time * 1.6f) * 0.015f;
        // se mira un poco por debajo del bot para que quede en la mitad de arriba, libre del cuadro de diálogo
        Vector3 objetivo = Vector3.Lerp(pantallaBot, anclaRegalos, camaraRegalo != null ? 0.45f : 0f) - Vector3.up * altoBot * 0.55f;
        objetivo += ladoRegalos * Mathf.Sin(Time.time * 0.5f) * 0.04f;
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 50f, 1f - Mathf.Exp(-3f * dt));
        PonerCamara(ojos, Quaternion.LookRotation(objetivo - ojos), camLista ? 2.5f : 0f, dt);
    }

    Toma TomaDe(string nombre, Vector3 foco, float radio, float giro)
    {
        Vector3 d = foco - centroLobby; d.y = 0f;
        if (d.sqrMagnitude < 1f) d = Vector3.forward;
        d.Normalize();
        Vector3 lado = Vector3.Cross(Vector3.up, d);
        float r = Mathf.Clamp(radio, 8f, 34f);
        Vector3 desde = foco - d * r * 1.05f + lado * r * 0.55f + Vector3.up * (r * 0.42f + 4f);
        Vector3 hasta = foco + Quaternion.AngleAxis(giro, Vector3.up) * (desde - foco) * 0.88f;
        hasta.y = desde.y - r * 0.08f;
        return new Toma { nombre = nombre, desde = desde, hasta = hasta, mirarDesde = foco + Vector3.up * 2.5f, mirarHasta = foco + Vector3.up * 2f };
    }

    bool Zona(string raiz, out Vector3 foco, out float radio)
    {
        foco = Vector3.zero; radio = 0f;
        var go = GameObject.Find(raiz);
        if (go == null) return false;
        var b = Limites(go);
        foco = b.center; foco.y = AlturaSuelo(b.center);
        radio = Mathf.Max(b.extents.x, b.extents.z) * 0.8f;
        return true;
    }

    List<Toma> TomasZonas()
    {
        var l = new List<Toma>();
        if (Zona("Zona_Jardin", out var f, out var r)) l.Add(TomaDe("Mariposario", f, r, 14f));
        if (Zona("Zona_Mirador", out f, out r))
        {
            // el mirador mira al mar: la cámara va desde la plataforma hacia donde nadan los delfines
            Vector3 mar = f + (f - centroLobby).normalized * 30f;
            var delfines = FindObjectsByType<GlossyHorizons.Core.DolphinSwim>(FindObjectsSortMode.None);
            if (delfines.Length > 0) { mar = Vector3.zero; foreach (var x in delfines) mar += x.transform.position; mar /= delfines.Length; }
            Vector3 d = mar - f; d.y = 0f; d.Normalize();
            Vector3 lado = Vector3.Cross(Vector3.up, d);
            l.Add(new Toma
            {
                nombre = "Mirador de los delfines",
                desde = f - d * 7f + lado * 4f + Vector3.up * 6.5f, hasta = f + d * 3f - lado * 2f + Vector3.up * 4.5f,
                mirarDesde = mar + Vector3.up * 1f, mirarHasta = mar,
            });
        }
        if (Zona("Zona_Juegos", out f, out r)) l.Add(TomaDe("Parque de juegos", f, r, -14f));
        if (Zona("Zona_Piscina", out f, out r)) l.Add(TomaDe("Piscina", f, r, 14f));
        return l;
    }

    List<Toma> TomasPortales()
    {
        var l = new List<Toma>();
        var portales = new List<GlossyHorizons.Core.PortalZona>(FindObjectsByType<GlossyHorizons.Core.PortalZona>(FindObjectsSortMode.None));
        portales.Sort((a, b) => Orden(a.idPortal).CompareTo(Orden(b.idPortal)));
        foreach (var p in portales)
        {
            var b = Limites(p.gameObject);
            Vector3 foco = b.center;
            Vector3 d = centroLobby - foco; d.y = 0f;
            if (d.sqrMagnitude < 1f) d = -p.transform.forward;
            d.Normalize();
            Vector3 lado = Vector3.Cross(Vector3.up, d);
            float alto = Mathf.Clamp(b.size.y, 2f, 8f);
            float dist = Mathf.Max(5.5f, alto * 1.5f);
            l.Add(new Toma
            {
                nombre = NombrePortal(p.idPortal),
                desde = foco + d * dist * 1.25f + lado * dist * 0.45f + Vector3.up * alto * 0.25f,
                hasta = foco + d * dist + lado * -dist * 0.25f + Vector3.up * alto * 0.15f,
                mirarDesde = foco, mirarHasta = foco,
            });
        }
        return l;
    }

    static int Orden(string id) => id == "Aqua" ? 0 : id == "Evil" ? 1 : id == "DarkAero" ? 2 : 3;
    static string NombrePortal(string id) =>
        id == "Aqua" ? "Portal Frutiger Aqua" : id == "Evil" ? "Portal Frutiger Evil" : id == "DarkAero" ? "Portal Dark Aero" : "Portal " + id;

    // ------------------------------------------------------------------ fin del diálogo
    void CallarBucle() { if (fuenteBucle != null) fuenteBucle.Stop(); }

    void SaltarBienvenida()
    {
        fuenteVoz.Stop();
        CallarBucle();
        enRecorrido = false; toma = -1; MostrarLugar(null);
        if (nube != null) { nube.Reventar(); nube = null; }
        if (camaraRegalo == null) camaraRegalo = SacarRegalo(true);
        if (aeropediaRegalo == null) aeropediaRegalo = SacarRegalo(false);
        if (!chispazoHecho) TerminarChispazo();
        linea = Guion.Length - 2;
        SiguienteLinea();
    }

    void EntregarTodo()
    {
        if (!entregadaCamara) Entregar("¡Nueva! Glossy Cam", "Tecla F · Botón de cámara del HUD");
        if (!entregadaAeropedia) Entregar("¡Nueva! Aeropedia", "Tecla I · Botón Select del mando");
    }
    bool entregadaCamara, entregadaAeropedia;

    void Entregar(string titulo, string detalle)
    {
        if (titulo.Contains("Cam")) entregadaCamara = true; else entregadaAeropedia = true;
        tituloPremio.text = titulo; detallePremio.text = detalle;
        tPremio = 0f;
    }

    void CerrarDialogo()
    {
        CallarBucle();
        EntregarTodo();
        foreach (var r in Regalos()) if (r.t != null && r.tVuelo < 0f) r.tVuelo = Time.time + (r.lado > 0f ? 0f : 0.15f);
        HerramientasBloqueadas = false;
        PlayerPrefs.SetInt(ClaveHecha, 1); PlayerPrefs.Save();
        primeraPersona = false;
        MostrarJugador(true);
        if (animJugador != null) animJugador.sinSueno = false;
        if (bot != null) bot.segundosParaDormir = dormirBot;
        Bloquear(false);
        for (int i = 0; i < orbes.Count; i++) orbes[i].popEn = Time.time + 1.0f + i * 0.55f;
        if (camJugador != null && bot != null)
        {
            Vector3 d = bot.transform.position - jugador.transform.position;
            camJugador.Orientar(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 10f);
        }
        Cambiar(Estado.Fin);
    }

    void Terminar(float dt)
    {
        GloboSeVa(dt);
        if (orbes.Exists(o => !o.listo)) return;
        bool regalosFuera = (camaraRegalo == null || camaraRegalo.t == null) && (aeropediaRegalo == null || aeropediaRegalo.t == null);
        if ((t > 5f && globoSeVa == null && regalosFuera) || t > 32f) Destroy(gameObject);
    }

    // ------------------------------------------------------------------ orbes del HUD (Cámara y Aeropedia)
    // No se ven hasta que el HelperBot los entrega; entonces aparecen como burbujas que hacen ¡pop!
    class Orbe
    {
        public RectTransform rt; public Vector3 escala; public BotonOrbeVista vista; public CanvasGroup grupo; public bool grupoNuevo;
        public float popEn = -1f; public bool listo, reventado;
        public void Restaurar()
        {
            if (rt == null || listo) return;
            rt.localScale = escala;
            if (vista != null) vista.enabled = true;
            if (grupo != null) { grupo.alpha = 1f; grupo.blocksRaycasts = true; grupo.interactable = true; }
            listo = true;
        }
    }
    readonly List<Orbe> orbes = new List<Orbe>();
    struct Burbuja { public Image img; public Vector2 desde, vel; public float t0, vida, tam; public bool aro; }
    readonly List<Burbuja> burbujas = new List<Burbuja>();
    Sprite spAro, spBurbuja;

    void OcultarOrbes()
    {
        if (hud == null) return;
        foreach (var nombre in new[] { "BotonCamara", "BotonAeropedia" })
        {
            var t = Buscar(hud.transform, nombre) as RectTransform;
            if (t == null) continue;
            var o = new Orbe { rt = t, escala = t.localScale, vista = t.GetComponent<BotonOrbeVista>() };
            o.grupo = t.GetComponent<CanvasGroup>();
            if (o.grupo == null) { o.grupo = t.gameObject.AddComponent<CanvasGroup>(); o.grupoNuevo = true; }
            if (o.vista != null) o.vista.enabled = false;
            o.grupo.alpha = 0f; o.grupo.blocksRaycasts = false; o.grupo.interactable = false;
            t.localScale = Vector3.zero;
            orbes.Add(o);
        }
    }

    static Transform Buscar(Transform raiz, string nombre)
    {
        if (raiz.name == nombre) return raiz;
        foreach (Transform h in raiz) { var r = Buscar(h, nombre); if (r != null) return r; }
        return null;
    }

    void AnimarOrbes(float dt)
    {
        foreach (var o in orbes)
        {
            if (o.listo || o.popEn < 0f || o.rt == null || Time.time < o.popEn) continue;
            float u = (Time.time - o.popEn) / 0.55f;
            if (!o.reventado) { o.reventado = true; Reventar(o.rt); }
            o.grupo.alpha = Mathf.Clamp01(u * 4f);
            o.rt.localScale = o.escala * Mathf.Max(0f, Rebote(u));
            if (u >= 1f) { o.Restaurar(); if (o.grupoNuevo) Destroy(o.grupo); }
        }
        for (int i = burbujas.Count - 1; i >= 0; i--)
        {
            var b = burbujas[i];
            float u = (Time.time - b.t0) / b.vida;
            if (b.img == null || u >= 1f) { if (b.img != null) Destroy(b.img.gameObject); burbujas.RemoveAt(i); continue; }
            var rt = b.img.rectTransform;
            if (b.aro) { rt.sizeDelta = Vector2.one * b.tam * Mathf.Lerp(0.6f, 2.1f, 1f - Mathf.Pow(1f - u, 3f)); }
            else { rt.anchoredPosition = b.desde + b.vel * (1f - Mathf.Pow(1f - u, 2f)); rt.sizeDelta = Vector2.one * b.tam * (1f - u * 0.5f); }
            b.img.color = new Color(1f, 1f, 1f, (1f - u) * (b.aro ? 0.95f : 0.85f));
        }
    }

    /// <summary>¡Pop! un aro de burbuja que se expande y burbujitas que salen volando alrededor del orbe.</summary>
    void Reventar(RectTransform orbe)
    {
        if (spAro == null) { spAro = Circulo(128, true); spBurbuja = Circulo(64, false); }
        fuenteBip.pitch = 1.1f;
        fuenteBip.PlayOneShot(clipPop, 0.8f);
        var padre = orbe.parent as RectTransform;
        float tam = Mathf.Max(orbe.rect.width, orbe.rect.height) * Mathf.Max(0.5f, orbes.Find(o => o.rt == orbe)?.escala.x ?? 1f);
        Vector2 centro = orbe.anchoredPosition;
        burbujas.Add(NuevaBurbuja(padre, orbe, spAro, centro, Vector2.zero, tam, 0.5f, true));
        for (int i = 0; i < 9; i++)
        {
            float a = i / 9f * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            burbujas.Add(NuevaBurbuja(padre, orbe, spBurbuja, centro + dir * tam * 0.35f, dir * tam * Random.Range(0.45f, 0.8f), tam * Random.Range(0.1f, 0.2f), Random.Range(0.45f, 0.7f), false));
        }
    }

    Burbuja NuevaBurbuja(RectTransform padre, RectTransform orbe, Sprite sp, Vector2 pos, Vector2 vel, float tam, float vida, bool aro)
    {
        var go = new GameObject(aro ? "PopAro" : "PopBurbuja", typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        rt.anchorMin = orbe.anchorMin; rt.anchorMax = orbe.anchorMax; rt.pivot = new Vector2(0.5f, 0.5f);
        // centro del orbe aunque su pivote no esté al centro
        Vector2 ajuste = new Vector2((0.5f - orbe.pivot.x) * orbe.rect.width, (0.5f - orbe.pivot.y) * orbe.rect.height);
        rt.anchoredPosition = pos + ajuste;
        rt.sizeDelta = Vector2.one * tam;
        var img = go.AddComponent<Image>(); img.sprite = sp; img.raycastTarget = false;
        return new Burbuja { img = img, desde = pos + ajuste, vel = vel, t0 = Time.time, vida = vida, tam = tam, aro = aro };
    }

    /// <summary>Círculo de burbuja: aro con brillo, o burbujita rellena y translúcida.</summary>
    Sprite Circulo(int tam, bool aro)
    {
        var tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color[tam * tam];
        float r0 = tam * 0.5f - 1f;
        for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
            {
                Vector2 q = new Vector2(x + 0.5f - tam * 0.5f, y + 0.5f - tam * 0.5f);
                float d = q.magnitude / r0;
                float a;
                if (aro) a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.92f) / 0.07f);
                else a = d > 1f ? 0f : Mathf.Lerp(0.25f, 0.9f, Mathf.Pow(d, 3f)) * Mathf.Clamp01((1f - d) * r0);
                // brillo arriba a la izquierda
                float brillo = Mathf.Clamp01(1f - (q - new Vector2(-0.35f, 0.35f) * r0).magnitude / (r0 * 0.28f));
                var c = Color.Lerp(new Color(0.7f, 0.95f, 1f), Color.white, brillo);
                px[y * tam + x] = new Color(c.r, c.g, c.b, Mathf.Max(a, d < 1f ? brillo * 0.9f : 0f));
            }
        tex.SetPixels(px); tex.Apply();
        var s = Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f));
        creados.Add(s);
        return s;
    }

    // ================================================================== interfaz
    Canvas lienzo; Font letra;
    RectTransform franjaArriba, franjaAbajo;
    Text textoNarracion; CanvasGroup grupoNarracion;
    Image logo; Sprite[] cuadrosLogo; float tLogo = -1f, proximoBrillo;
    RectTransform boton; CanvasGroup grupoPortada; Text ayudaBoton;
    RectTransform objetivo; Text textoObjetivo; CanvasGroup grupoObjetivo; float tObjetivo = -1f; bool objetivoTemporal;
    RectTransform marcador; Text distanciaMarcador; CanvasGroup grupoMarcador;
    CanvasGroup grupoDialogo; Text textoDialogo, ayudaDialogo;
    RectTransform seguir; CanvasGroup grupoSeguir;
    CanvasGroup grupoLugar; Text textoLugar; string lugarActual;
    RectTransform premio; CanvasGroup grupoPremio; Text tituloPremio, detallePremio; float tPremio = 99f;
    Image capaBlanca; float blanco;
    readonly List<Sprite> creados = new List<Sprite>();
    bool portadaVisible; float pesoPortada, pesoFranjas;
    string narracionActual; float tNarracion;

    void CrearInterfaz()
    {
        letra = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var go = new GameObject("IntroInterfaz", typeof(RectTransform));
        lienzo = go.AddComponent<Canvas>(); lienzo.renderMode = RenderMode.ScreenSpaceOverlay; lienzo.sortingOrder = 60;
        var esc = go.AddComponent<CanvasScaler>();
        esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; esc.referenceResolution = new Vector2(1920f, 1080f); esc.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        var raiz = go.transform;

        var pildoraAqua = Redondeado(128, 62f, new Color(0.55f, 0.92f, 1f), new Color(0.05f, 0.5f, 0.92f), new Color(1f, 1f, 1f, 0.95f), 5f, 1f);
        var pildoraLima = Redondeado(128, 62f, new Color(0.85f, 1f, 0.5f), new Color(0.3f, 0.7f, 0.05f), new Color(1f, 1f, 1f, 0.95f), 5f, 1f);
        var panel = Redondeado(128, 34f, new Color(1f, 1f, 1f, 0.94f), new Color(0.86f, 0.96f, 1f, 0.94f), new Color(0.35f, 0.75f, 0.98f, 1f), 4f, 0.5f);
        var pildoraBlanca = Redondeado(128, 62f, new Color(1f, 1f, 1f, 0.92f), new Color(0.88f, 0.97f, 1f, 0.92f), new Color(0.4f, 0.78f, 1f, 1f), 4f, 0.6f);

        // franjas de cine
        franjaArriba = Rect("FranjaArriba", raiz, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 96f));
        franjaArriba.gameObject.AddComponent<Image>().color = new Color(0.01f, 0.03f, 0.08f, 1f);
        franjaAbajo = Rect("FranjaAbajo", raiz, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 96f));
        franjaAbajo.gameObject.AddComponent<Image>().color = new Color(0.01f, 0.03f, 0.08f, 1f);

        // narración
        var n = Rect("Narracion", raiz, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1500f, 120f));
        grupoNarracion = n.gameObject.AddComponent<CanvasGroup>(); grupoNarracion.alpha = 0f;
        textoNarracion = Texto(n, 44, Color.white, TextAnchor.MiddleCenter, FontStyle.Italic);
        Sombra(textoNarracion, new Color(0f, 0.15f, 0.35f, 0.9f));

        // portada: logo + Iniciar
        var p = Rect("Portada", raiz, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        grupoPortada = p.gameObject.AddComponent<CanvasGroup>(); grupoPortada.alpha = 0f; grupoPortada.blocksRaycasts = false;
        var l = Rect("Logo", p, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1240f, 581f));
        logo = l.gameObject.AddComponent<Image>(); logo.preserveAspect = true; logo.raycastTarget = false; logo.enabled = false;
        cuadrosLogo = Resources.LoadAll<Sprite>("Intro/Logo");
        System.Array.Sort(cuadrosLogo, (a, b) => string.CompareOrdinal(a.name, b.name));
        boton = Rect("BotonIniciar", p, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -250f), new Vector2(380f, 104f));
        var bi = boton.gameObject.AddComponent<Image>(); bi.sprite = pildoraLima; bi.type = Image.Type.Sliced;
        var tb = Texto(boton, 50, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold); tb.text = "Iniciar";
        Sombra(tb, new Color(0.1f, 0.35f, 0f, 0.85f));
        var ay = Rect("Ayuda", p, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -335f), new Vector2(800f, 40f));
        ayudaBoton = Texto(ay, 24, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold); ayudaBoton.text = "Enter  ·  Espacio  ·  Clic  ·  A";
        Sombra(ayudaBoton, new Color(0f, 0.2f, 0.4f, 0.8f));

        // objetivo (arriba)
        objetivo = Rect("Objetivo", raiz, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(980f, 78f));
        grupoObjetivo = objetivo.gameObject.AddComponent<CanvasGroup>(); grupoObjetivo.alpha = 0f;
        var io = objetivo.gameObject.AddComponent<Image>(); io.sprite = pildoraBlanca; io.type = Image.Type.Sliced;
        textoObjetivo = Texto(objetivo, 28, new Color(0.04f, 0.2f, 0.42f), TextAnchor.MiddleCenter, FontStyle.Bold);
        textoObjetivo.rectTransform.offsetMin = new Vector2(36f, 0f); textoObjetivo.rectTransform.offsetMax = new Vector2(-36f, 0f);

        // marcador que flota sobre la meta
        marcador = Rect("Marcador", raiz, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(64f, 64f));
        grupoMarcador = marcador.gameObject.AddComponent<CanvasGroup>(); grupoMarcador.alpha = 0f;
        var im = marcador.gameObject.AddComponent<Image>(); im.sprite = Flecha(96); im.raycastTarget = false;
        var dm = Rect("Distancia", marcador, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(200f, 36f));
        distanciaMarcador = Texto(dm, 26, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        Sombra(distanciaMarcador, new Color(0f, 0.2f, 0.4f, 0.9f));

        // diálogo del HelperBot
        var d = Rect("Dialogo", raiz, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(1320f, 230f));
        grupoDialogo = d.gameObject.AddComponent<CanvasGroup>(); grupoDialogo.alpha = 0f;
        var idg = d.gameObject.AddComponent<Image>(); idg.sprite = panel; idg.type = Image.Type.Sliced;
        var nombre = Rect("Nombre", d, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(230f, 56f));
        var inom = nombre.gameObject.AddComponent<Image>(); inom.sprite = pildoraAqua; inom.type = Image.Type.Sliced;
        var tn = Texto(nombre, 28, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold); tn.text = "HelperBot";
        Sombra(tn, new Color(0f, 0.25f, 0.55f, 0.8f));
        var td = Rect("Texto", d, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        td.offsetMin = new Vector2(44f, 46f); td.offsetMax = new Vector2(-44f, -38f);
        textoDialogo = Texto(td, 33, new Color(0.06f, 0.16f, 0.3f), TextAnchor.UpperLeft, FontStyle.Bold);
        textoDialogo.horizontalOverflow = HorizontalWrapMode.Wrap; textoDialogo.lineSpacing = 1.1f;
        var ad = Rect("Ayuda", d, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-30f, 10f), new Vector2(600f, 34f));
        ayudaDialogo = Texto(ad, 21, new Color(0.2f, 0.45f, 0.7f), TextAnchor.MiddleRight, FontStyle.Bold);
        ayudaDialogo.text = "Clic / Enter / A · continuar      Esc · saltar";
        seguir = Rect("Seguir", d, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 50f), new Vector2(46f, 46f));
        grupoSeguir = seguir.gameObject.AddComponent<CanvasGroup>(); grupoSeguir.alpha = 0f;
        var isg = seguir.gameObject.AddComponent<Image>(); isg.sprite = Flecha(96); isg.raycastTarget = false;

        // nombre del lugar que se está mostrando
        var lu = Rect("Lugar", raiz, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(760f, 86f));
        grupoLugar = lu.gameObject.AddComponent<CanvasGroup>(); grupoLugar.alpha = 0f;
        var ilu = lu.gameObject.AddComponent<Image>(); ilu.sprite = pildoraAqua; ilu.type = Image.Type.Sliced;
        textoLugar = Texto(lu, 38, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        Sombra(textoLugar, new Color(0f, 0.25f, 0.55f, 0.85f));

        // objeto recibido
        premio = Rect("Premio", raiz, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(640f, 120f));
        grupoPremio = premio.gameObject.AddComponent<CanvasGroup>(); grupoPremio.alpha = 0f;
        var ip = premio.gameObject.AddComponent<Image>(); ip.sprite = pildoraLima; ip.type = Image.Type.Sliced;
        var tp = Rect("Titulo", premio, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        tituloPremio = Texto(tp, 38, Color.white, TextAnchor.LowerCenter, FontStyle.Bold); Sombra(tituloPremio, new Color(0.1f, 0.35f, 0f, 0.85f));
        var dp = Rect("Detalle", premio, new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        detallePremio = Texto(dp, 24, new Color(0.1f, 0.3f, 0f), TextAnchor.UpperCenter, FontStyle.Bold);

        // capa blanca para entrar y para los saltos de escena
        var cb = Rect("Blanco", raiz, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        capaBlanca = cb.gameObject.AddComponent<Image>(); capaBlanca.color = new Color(1f, 1f, 1f, 0f); capaBlanca.raycastTarget = false;
    }

    void Interfaz(float dt)
    {
        // franjas de cine en vuelo, descenso y diálogo
        bool franjas = estado == Estado.Vuelo || estado == Estado.Descenso || estado == Estado.Dialogo;
        pesoFranjas = Mathf.MoveTowards(pesoFranjas, franjas ? 1f : 0f, dt * 1.6f);
        float f = Suave(pesoFranjas);
        franjaArriba.anchoredPosition = new Vector2(0f, 96f * (1f - f));
        franjaAbajo.anchoredPosition = new Vector2(0f, -96f * (1f - f));

        // narración: aparece con su texto a máquina
        if (narracionActual != null)
        {
            tNarracion += dt;
            int nl = Mathf.Min(narracionActual.Length, Mathf.FloorToInt(tNarracion * 26f));
            textoNarracion.text = narracionActual.Substring(0, nl);
        }
        grupoNarracion.alpha = Mathf.MoveTowards(grupoNarracion.alpha, narracionActual != null ? 1f : 0f, dt * 2f);

        // portada
        pesoPortada = Mathf.MoveTowards(pesoPortada, portadaVisible ? 1f : 0f, dt * (portadaVisible ? 1.2f : 2.2f));
        grupoPortada.alpha = pesoPortada;
        grupoPortada.blocksRaycasts = portadaVisible;
        if (portadaVisible || pesoPortada > 0f) AnimarLogo(dt);
        float pulso = 1f + 0.05f * Mathf.Sin(Time.time * 3.2f);
        float entradaBoton = Suave((tLogo - 1.9f) / 0.5f);
        boton.localScale = Vector3.one * pulso * Mathf.Lerp(0.6f, 1f, entradaBoton);
        boton.GetComponent<Image>().color = new Color(1f, 1f, 1f, entradaBoton);
        ayudaBoton.color = new Color(1f, 1f, 1f, entradaBoton * (0.65f + 0.35f * Mathf.Sin(Time.time * 2f)));

        // objetivo
        bool verObjetivo = tObjetivo >= 0f && (!objetivoTemporal || tObjetivo < 3.5f);
        if (tObjetivo >= 0f) tObjetivo += dt;
        grupoObjetivo.alpha = Mathf.MoveTowards(grupoObjetivo.alpha, verObjetivo ? 1f : 0f, dt * 3f);
        objetivo.anchoredPosition = new Vector2(0f, -40f + 30f * (1f - Suave(grupoObjetivo.alpha)));
        if (objetivoTemporal && tObjetivo > 4f && estado == Estado.Tutorial) MostrarObjetivo(textoTutorial, false);

        // diálogo, flecha para seguir (solo cuando ya se puede) y nombre del lugar
        grupoDialogo.alpha = Mathf.MoveTowards(grupoDialogo.alpha, estado == Estado.Dialogo ? 1f : 0f, dt * 3f);
        bool puedeSeguir = estado == Estado.Dialogo && LineaLista;
        grupoSeguir.alpha = Mathf.MoveTowards(grupoSeguir.alpha, puedeSeguir ? 1f : 0f, dt * 4f);
        seguir.anchoredPosition = new Vector2(-40f, 50f + Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 10f);
        grupoLugar.alpha = Mathf.MoveTowards(grupoLugar.alpha, lugarActual != null && fundido < 0f ? 1f : 0f, dt * 2.5f);

        // premio: entra con rebote y se va a los 3.5 s
        tPremio += dt;
        float pe = tPremio < 0.4f ? Rebote(tPremio / 0.4f) : (tPremio < 3.5f ? 1f : Mathf.Clamp01(1f - (tPremio - 3.5f) / 0.4f));
        grupoPremio.alpha = Mathf.Clamp01(pe);
        premio.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1f, pe);

        // blanco
        blanco = Mathf.MoveTowards(blanco, 0f, dt * 0.8f);
        float corte = fundido >= 0f ? Mathf.Sin(Mathf.Clamp01(fundido / 0.9f) * Mathf.PI) : 0f;   // fundido suave entre tomas
        capaBlanca.color = new Color(1f, 1f, 1f, Mathf.Max(Suave(blanco), corte));
    }

    static float Rebote(float x) { x = Mathf.Clamp01(x); return 1f + 2.7f * Mathf.Pow(x - 1f, 3f) + 1.7f * Mathf.Pow(x - 1f, 2f); }

    void MostrarLugar(string nombre) { lugarActual = nombre; if (nombre != null) textoLugar.text = nombre; }

    void Narrar(string texto, float desde)
    {
        if (texto != narracionActual) { narracionActual = texto; tNarracion = 0f; }
    }

    void MostrarPortada(bool ver)
    {
        if (ver && !portadaVisible) { tLogo = 0f; proximoBrillo = 0f; }
        portadaVisible = ver;
    }

    // secuencia del logo: 1-54 entrada (una vez), 55-82 brillo (cada 6 s mientras espera)
    void AnimarLogo(float dt)
    {
        if (cuadrosLogo == null || cuadrosLogo.Length == 0) { logo.enabled = false; return; }
        tLogo += dt;
        const float fps = 24f; const int finEntrada = 54;
        int total = cuadrosLogo.Length;
        int cuadro;
        float t0 = tLogo * fps;
        if (t0 < Mathf.Min(finEntrada, total)) cuadro = Mathf.FloorToInt(t0);
        else
        {
            if (proximoBrillo <= 0f) proximoBrillo = tLogo + 1.5f;
            float enBrillo = (tLogo - proximoBrillo) * fps;
            if (enBrillo >= 0f && finEntrada + enBrillo < total) cuadro = finEntrada + Mathf.FloorToInt(enBrillo);
            else
            {
                cuadro = Mathf.Min(finEntrada, total) - 1;
                if (enBrillo >= 0f) proximoBrillo = tLogo + 6f;
            }
        }
        logo.enabled = true;
        logo.sprite = cuadrosLogo[Mathf.Clamp(cuadro, 0, total - 1)];
        float flota = Mathf.Sin(Time.time * 1.1f) * 8f;
        logo.rectTransform.anchoredPosition = new Vector2(0f, 150f + flota);
    }

    bool SobreBoton()
    {
        var raton = Mouse.current;
        return raton != null && RectTransformUtility.RectangleContainsScreenPoint(boton, raton.position.ReadValue(), null);
    }

    string textoTutorial;
    void MostrarObjetivo(string texto, bool temporal)
    {
        if (texto == null) { tObjetivo = -1f; return; }
        if (!temporal) textoTutorial = texto;
        textoObjetivo.text = texto; tObjetivo = 0f; objetivoTemporal = temporal;
    }

    void Marcar(Vector3 mundo, float distancia)
    {
        bool ver = distancia >= 0f;
        Vector3 s = ver ? cam.WorldToScreenPoint(mundo) : Vector3.zero;
        if (s.z < 0.5f) ver = false;
        grupoMarcador.alpha = Mathf.MoveTowards(grupoMarcador.alpha, ver ? 1f : 0f, Time.deltaTime * 4f);
        if (!ver) return;
        var lienzoRt = (RectTransform)lienzo.transform;
        float escala = lienzoRt.rect.width / Mathf.Max(1f, Screen.width);
        Vector2 p = new Vector2(s.x, s.y) * escala;
        p.x = Mathf.Clamp(p.x, 60f, lienzoRt.rect.width - 60f);
        p.y = Mathf.Clamp(p.y, 80f, lienzoRt.rect.height - 140f);
        marcador.anchoredPosition = p + Vector2.up * (8f * Mathf.Sin(Time.time * 4f));
        distanciaMarcador.text = Mathf.RoundToInt(distancia) + " m";
    }

    void SonarBoton()
    {
        AeropediaHUD.SonarMomento();
        blanco = 0.35f;
    }

    // ---- utilidades de interfaz
    RectTransform Rect(string nombre, Transform padre, Vector2 min, Vector2 max, Vector2 pivote, Vector2 pos, Vector2 tam)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        var rt = (RectTransform)go.transform; rt.SetParent(padre, false);
        rt.anchorMin = min; rt.anchorMax = max; rt.pivot = pivote; rt.anchoredPosition = pos; rt.sizeDelta = tam;
        return rt;
    }

    Text Texto(RectTransform padre, int tam, Color color, TextAnchor alin, FontStyle estilo)
    {
        var rt = Rect("Texto", padre, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = letra; t.fontSize = tam; t.color = color; t.alignment = alin; t.fontStyle = estilo; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    static void Sombra(Text t, Color c)
    {
        var s = t.gameObject.AddComponent<Shadow>(); s.effectColor = c; s.effectDistance = new Vector2(2f, -3f);
        var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(c.r, c.g, c.b, c.a * 0.5f); o.effectDistance = new Vector2(1.5f, -1.5f);
    }

    /// <summary>Rectángulo redondeado de gel (degradado vertical, borde y brillo en la mitad de arriba), para Image Sliced.</summary>
    Sprite Redondeado(int tam, float radio, Color arriba, Color abajo, Color borde, float grosor, float brillo)
    {
        var tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color[tam * tam];
        for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
            {
                Vector2 q = new Vector2(x + 0.5f, y + 0.5f);
                Vector2 c = new Vector2(Mathf.Clamp(q.x, radio, tam - radio), Mathf.Clamp(q.y, radio, tam - radio));
                float d = radio - Vector2.Distance(q, c);                // distancia al borde (> 0 adentro)
                float v = q.y / tam;
                Color col = Color.Lerp(abajo, arriba, v);
                if (brillo > 0f && v > 0.55f && d > grosor + 3f)
                    col = Color.Lerp(col, new Color(1f, 1f, 1f, col.a), brillo * 0.45f * Suave((v - 0.55f) / 0.12f));
                if (d < grosor + 1f) col = Color.Lerp(borde, col, Mathf.Clamp01(d - grosor));
                col.a *= Mathf.Clamp01(d + 0.5f);
                px[y * tam + x] = col;
            }
        tex.SetPixels(px); tex.Apply();
        float b = radio + 2f;
        var s = Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        creados.Add(s);
        return s;
    }

    /// <summary>Flecha lima que apunta hacia abajo, con borde blanco.</summary>
    Sprite Flecha(int tam) { var s = CrearFlecha(tam); creados.Add(s); return s; }

    /// <summary>La flecha del tutorial (también la usa <see cref="FlechaGuia"/>). Quien la crea destruye su textura.</summary>
    public static Sprite CrearFlecha(int tam)
    {
        var tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color[tam * tam];
        Vector2 a = new Vector2(tam * 0.5f, tam * 0.08f), b = new Vector2(tam * 0.92f, tam * 0.86f), c = new Vector2(tam * 0.08f, tam * 0.86f);
        for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
            {
                Vector2 q = new Vector2(x + 0.5f, y + 0.5f);
                float d = Mathf.Min(Lado(q, a, b), Mathf.Min(Lado(q, b, c), Lado(q, c, a)));   // > 0 adentro
                float v = q.y / tam;
                Color col = Color.Lerp(new Color(0.3f, 0.7f, 0.05f), new Color(0.85f, 1f, 0.45f), v);
                if (d < 7f) col = Color.Lerp(Color.white, col, Mathf.Clamp01(d - 6f));
                col.a = Mathf.Clamp01(d + 0.5f);
                px[y * tam + x] = col;
            }
        tex.SetPixels(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0f), 100f);
    }

    static float Lado(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 e = b - a, n = new Vector2(-e.y, e.x).normalized;
        return Vector2.Dot(p - a, n);
    }
}

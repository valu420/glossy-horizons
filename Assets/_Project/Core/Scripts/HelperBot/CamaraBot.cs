// CamaraBot: la camarita-personaje (hermana del HelperBot). Va en la raíz del prefab CamaraBot (lo arma CamaraBotBuilder).
// El modelo (ArteFuente/CamaraBot/camarabot_blender.py) trae: Camara (pivote del cuerpo), Pantalla y Boton_1..4.
// La pantalla de atrás muestra la MISMA cara del HelperBot (HelperBotCara), con las mismas expresiones:
//   - Flota, se balancea y mira al jugador cuando está cerca (gira el cuerpo con límite y mueve los ojos).
//   - El jugador llega -> lo saluda (Feliz, saltito y "clic" de botones).
//   - Reacciona a los emotes del jugador igual que el HelperBot (saludar, bailar, aplaudir, pensar, amor, mareo,
//     enojo, sorpresa) y a cuando se vuelve charco.
//   - Solo: parpadea, mira alrededor, piensa, guiña... y si pasa mucho tiempo se queda dormida (se inclina y baja).
//   - Cada vez que cambia de expresión "presiona" uno de sus botones lima, como si se cambiara la cara ella misma.
//   - Al bailar / emocionarse hace una ráfaga de clics y saltitos ("modo foto").
//   - API para otros scripts: Expresar(expresion, segundos) y Clic(boton).
using UnityEngine;

public class CamaraBot : MonoBehaviour
{
    [HideInInspector] public int versionModelo;   // CamaraBotBuilder rearma el prefab si es de un modelo anterior

    [Header("Piezas (las asigna CamaraBotBuilder)")]
    public Transform cuerpo;                  // pivote "Camara": todo el cuerpo se mueve desde aquí
    public Renderer pantalla;
    public Transform[] botones = new Transform[0];
    [Tooltip("Ancho / alto de la pantalla (lo calcula el script de Blender)")]
    public float aspectoPantalla = 1.333f;

    [Header("Flotar")]
    public float alturaVuelo = 0.35f;         // sube el cuerpo sobre el piso del prefab
    public float alturaLevitacion = 0.06f;
    public float periodoLevitacion = 2.4f;
    public float balanceo = 5f;               // grados

    [Header("Botones")]
    public float hundimientoBoton = 0.012f;   // metros que entra un botón al presionarlo
    public float duracionClic = 0.16f;

    [Header("Jugador")]
    public float distanciaSaludo = 4.5f;
    public float distanciaMirar = 9f;
    public float giroMaximo = 70f;
    public float esperaEntreSaludos = 25f;

    [Header("Vida propia")]
    public Vector2 pausaIdle = new Vector2(4f, 9f);
    public float segundosParaDormir = 60f;

    [Header("En manos del jugador (modo cámara, HU-45)")]
    [Tooltip("Activado: no flota ni busca al jugador; solo mira hacia arriba (al jugador que la sostiene), cambia de cara y presiona sus botones")]
    public bool enManos;

    // ---- estado
    HelperBotCara cara;
    Material matPantalla;

    // ---- encendido al sacarla (HU-45): pantalla apagada -> chispazo de luz -> "cargando" (ojos que buscan) -> sonrisa
    [Header("Encendido en las manos")]
    public float duracionEncender = 0.3f;
    public float duracionCarga = 0.7f;
    float luz = 1f, finCarga;
    bool encendida = true, cargando;
    /// <summary>true cuando ya se encendió, cargó y sonrió (la vista puede entrar al visor).</summary>
    public bool Lista => encendida && luz >= 0.999f && !cargando;

    /// <summary>Deja la pantalla apagada (al sacarla de nuevo se vuelve a encender).</summary>
    public void Apagar() { encendida = false; cargando = false; luz = 0f; PintarLuz(0f); }
    /// <summary>Enciende la pantalla: chispazo, carga y sonrisa.</summary>
    public void Encender() { encendida = true; }

    void PintarLuz(float t)
    {
        if (matPantalla == null) return;
        float chispa = luz > 0f && luz < 1f ? Mathf.Lerp(0.55f, 1f, Mathf.PerlinNoise(t * 30f, 0.7f)) : 1f;
        matPantalla.SetColor("_BaseColor", Color.Lerp(new Color(0.02f, 0.08f, 0.12f), Color.white, luz * chispa));
    }

    void Encendido(float t, float dt)
    {
        float antes = luz;
        luz = Mathf.MoveTowards(luz, encendida ? 1f : 0f, dt / Mathf.Max(0.05f, duracionEncender));
        if (encendida && antes < 0.5f && luz >= 0.5f)
        {
            cargando = true;
            finCarga = t + duracionCarga;
            cara.CambiarExpresion(ExpresionBot.Pensando);
            finExpresion = finCarga;
        }
        if (cargando && t >= finCarga) { cargando = false; Expresar(ExpresionBot.Feliz, 1.6f); }
        if (antes != luz || (luz > 0f && luz < 1f)) PintarLuz(t);
    }
    Vector3 cuerpoBase;
    Quaternion cuerpoRotBase;
    Vector3[] botonBase;
    Vector3 direccionHundir;                  // en el espacio del cuerpo: hacia adentro de la tapa
    float[] clicBoton;                        // Time.time del último clic de cada botón
    float fase;

    ExpresionBot expresionBase = ExpresionBot.Neutral;
    float finExpresion;
    float parpadeo, siguienteParpadeo, finParpadeo;
    Vector2 mirada, miradaObjetivo;
    float siguienteIdle, ultimoSaludo = -999f, sinJugador;
    float giroCuerpo, ladeo;
    float rebote;
    float rafagaHasta, siguienteClicRafaga;
    bool jugadorCerca;
    int emoteVisto = -1;
    bool charcoVisto;

    ControladorJugador jugador;
    AnimacionGel animJugador;
    Camera camaraCache;

    const int EmSaludar = 0, EmBailar = 1, EmAplaudir = 2, EmPensar = 3, EmAmor = 4, EmMareado = 5, EmEnojado = 6, EmSorpresa = 7;

    void Awake()
    {
        if (cuerpo != null) { cuerpoBase = cuerpo.localPosition; cuerpoRotBase = cuerpo.localRotation; }
        botonBase = new Vector3[botones.Length];
        clicBoton = new float[botones.Length];
        for (int i = 0; i < botones.Length; i++)
        {
            clicBoton[i] = -999f;
            if (botones[i] != null) botonBase[i] = botones[i].localPosition;
        }
        // los botones están en la cara de la pantalla (frente del personaje): se hunden hacia atrás
        if (cuerpo != null) direccionHundir = cuerpo.InverseTransformDirection(-transform.forward).normalized;
        fase = Random.value * 10f;

        cara = new HelperBotCara(96, aspectoPantalla);
        if (pantalla != null)
        {
            matPantalla = pantalla.material;     // copia propia
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit != null && matPantalla.shader != unlit) matPantalla.shader = unlit;
            matPantalla.SetColor("_BaseColor", Color.white);
            matPantalla.SetTexture("_BaseMap", cara.Textura);
            matPantalla.SetTexture("_MainTex", cara.Textura);
        }
        siguienteParpadeo = Time.time + Random.Range(1.5f, 4f);
        siguienteIdle = Time.time + Random.Range(pausaIdle.x, pausaIdle.y);
        cara.CambiarExpresion(ExpresionBot.Neutral);
    }

    void OnDestroy()
    {
        if (cara != null && cara.Textura != null) Destroy(cara.Textura);
        if (matPantalla != null) Destroy(matPantalla);
    }

    // ================================================================== API
    public ExpresionBot ExpresionActual => cara != null ? cara.Expresion : ExpresionBot.Neutral;

    /// <summary>Muestra una expresión unos segundos (luego vuelve a la de reposo). Presiona un botón al cambiarla.</summary>
    public void Expresar(ExpresionBot e, float segundos = 2.5f)
    {
        if (cara.Expresion != e) Clic(BotonDe(e));
        cara.CambiarExpresion(e);
        finExpresion = Time.time + segundos;
        if (e == ExpresionBot.Sorpresa) rebote = Mathf.Max(rebote, 0.7f);
        if (e == ExpresionBot.Emocionado || e == ExpresionBot.Feliz) rebote = Mathf.Max(rebote, 0.4f);
        if (e != ExpresionBot.Dormido) sinJugador = 0f;
    }

    /// <summary>Hunde un botón (0 = el de arriba) un instante.</summary>
    public void Clic(int boton)
    {
        if (botones.Length == 0) return;
        clicBoton[Mathf.Abs(boton) % botones.Length] = Time.time;
    }

    /// <summary>Ráfaga de clics y saltitos ("modo foto") durante unos segundos.</summary>
    public void Rafaga(float segundos = 2f) { rafagaHasta = Time.time + segundos; }

    static int BotonDe(ExpresionBot e) => (int)e % 4;

    // ================================================================== bucle
    void Update()
    {
        float t = Time.time, dt = Time.deltaTime;
        if (dt <= 0f) return;

        if (enManos)
        {
            // en las manos: mira hacia arriba, a quien la sostiene, y no se duerme
            sinJugador = 0f;
            expresionBase = ExpresionBot.Neutral;
            miradaObjetivo = new Vector2(0f, 0.7f);
            giroCuerpo = Mathf.LerpAngle(giroCuerpo, 0f, 1f - Mathf.Exp(-8f * dt));
            Encendido(t, dt);
            if (cargando) miradaObjetivo = new Vector2(Mathf.Sin(t * 5f), 0.2f);   // los ojos "buscan" mientras carga
        }
        else
        {
            Percibir(t, dt);
            VidaPropia(t);
        }
        if (t >= finExpresion && cara.Expresion != expresionBase)
        {
            if (expresionBase != ExpresionBot.Dormido) Clic(BotonDe(expresionBase));
            cara.CambiarExpresion(expresionBase);
        }

        if (t >= siguienteParpadeo) { finParpadeo = t + 0.13f; siguienteParpadeo = t + Random.Range(2f, 5.5f) * (Random.value < 0.15f ? 0.1f : 1f); }
        parpadeo = t < finParpadeo ? 1f - Mathf.Abs((finParpadeo - t) / 0.13f * 2f - 1f) : 0f;
        mirada = Vector2.Lerp(mirada, miradaObjetivo, 1f - Mathf.Exp(-8f * dt));
        if (camaraCache == null) camaraCache = Camera.main;
        if (luz <= 0.001f) { Animar(t, dt); return; }                          // apagada: no se dibuja la cara
        if (pantalla == null || (pantalla.isVisible && (camaraCache == null || (camaraCache.transform.position - transform.position).sqrMagnitude < 35f * 35f)))
            cara.Actualizar(dt, parpadeo, mirada, t);

        // ráfaga: clics seguidos en botones al azar y saltitos
        if (t < rafagaHasta && t >= siguienteClicRafaga)
        {
            siguienteClicRafaga = t + Random.Range(0.12f, 0.22f);
            Clic(Random.Range(0, 4));
            rebote = Mathf.Max(rebote, 0.3f);
        }

        Animar(t, dt);
    }

    // ------------------------------------------------------------------ el jugador
    void Percibir(float t, float dt)
    {
        if (jugador == null)
        {
            jugador = FindAnyObjectByType<ControladorJugador>();
            if (jugador != null) animJugador = jugador.GetComponent<AnimacionGel>();
        }
        if (jugador == null) { jugadorCerca = false; sinJugador += dt; return; }

        var rel = jugador.transform.position - transform.position; rel.y = 0f;
        float dist = rel.magnitude;
        bool cerca = dist < distanciaSaludo;
        bool loMira = dist < distanciaMirar;

        if (cerca && !jugadorCerca && t - ultimoSaludo > esperaEntreSaludos)
        {
            ultimoSaludo = t;
            Expresar(cara.Expresion == ExpresionBot.Dormido ? ExpresionBot.Sorpresa : ExpresionBot.Feliz, 2.6f);
        }
        jugadorCerca = cerca;

        float objetivoGiro = 0f;
        if (loMira && dist > 0.3f)
        {
            var local = transform.InverseTransformDirection(rel.normalized);
            float ang = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            objetivoGiro = Mathf.Clamp(ang, -giroMaximo, giroMaximo);
            miradaObjetivo = new Vector2(Mathf.Clamp((ang - objetivoGiro) / 30f, -1f, 1f), 0f);
            sinJugador = 0f;
        }
        else sinJugador += dt;
        giroCuerpo = Mathf.LerpAngle(giroCuerpo, objetivoGiro, 1f - Mathf.Exp(-3f * dt));

        if (animJugador != null)
        {
            int em = animJugador.EmoteActual;
            if (em != emoteVisto)
            {
                emoteVisto = em;
                if (loMira) ReaccionarEmote(em);
            }
            bool charco = animJugador.EnCharco;
            if (charco && !charcoVisto && loMira) Expresar(ExpresionBot.Sorpresa, 2f);
            charcoVisto = charco;
            if (em == EmBailar && loMira && cara.Expresion != ExpresionBot.Emocionado) Expresar(ExpresionBot.Emocionado, 1.5f);
        }
    }

    void ReaccionarEmote(int em)
    {
        switch (em)
        {
            case EmSaludar: Expresar(ExpresionBot.Feliz, 2.5f); break;
            case EmBailar: Expresar(ExpresionBot.Emocionado, 3f); Rafaga(2.5f); break;
            case EmAplaudir: Expresar(ExpresionBot.Feliz, 2.2f); Rafaga(1.2f); break;
            case EmPensar: Expresar(ExpresionBot.Pensando, 3f); break;
            case EmAmor: Expresar(ExpresionBot.Amor, 3f); break;
            case EmMareado: Expresar(ExpresionBot.Confundido, 3f); break;
            case EmEnojado: Expresar(ExpresionBot.Triste, 3f); break;
            case EmSorpresa: Expresar(ExpresionBot.Sorpresa, 2f); break;
        }
    }

    // ------------------------------------------------------------------ sola
    void VidaPropia(float t)
    {
        expresionBase = sinJugador > segundosParaDormir ? ExpresionBot.Dormido : ExpresionBot.Neutral;
        if (t < siguienteIdle || t < finExpresion) return;
        siguienteIdle = t + Random.Range(pausaIdle.x, pausaIdle.y);
        if (expresionBase == ExpresionBot.Dormido) return;

        if (!jugadorCerca) miradaObjetivo = new Vector2(Random.Range(-1f, 1f), Random.Range(-0.6f, 0.8f));
        float r = Random.value;
        if (r < 0.22f) Expresar(ExpresionBot.Pensando, 2.5f);
        else if (r < 0.37f) Expresar(ExpresionBot.Guino, 1.2f);
        else if (r < 0.52f) Expresar(ExpresionBot.Feliz, 1.8f);
        else if (r < 0.6f) { Expresar(ExpresionBot.Emocionado, 1.5f); Rafaga(0.8f); }
        else if (r < 0.68f) Expresar(ExpresionBot.Confundido, 1.8f);
        // si no, solo mira alrededor
    }

    // ------------------------------------------------------------------ movimiento
    void Animar(float t, float dt)
    {
        var e = cara.Expresion;
        bool dormido = e == ExpresionBot.Dormido;
        bool triste = e == ExpresionBot.Triste;
        bool confundido = e == ExpresionBot.Confundido;
        bool pensando = e == ExpresionBot.Pensando;

        float w = 2f * Mathf.PI / Mathf.Max(0.5f, periodoLevitacion);
        float lev = Mathf.Sin((t + fase) * w);
        rebote = Mathf.MoveTowards(rebote, 0f, dt * 1.2f);
        float salto = Mathf.Abs(Mathf.Sin(t * 12f)) * rebote * 0.12f;
        float caida = dormido ? -0.12f : triste ? -0.05f : 0f;

        // ladeo (roll): confundida se ladea de lado a lado; pensando, inclinada hacia un lado
        float ladeoObjetivo = confundido ? Mathf.Sin(t * 3f) * 14f : pensando ? 12f : 0f;
        ladeo = Mathf.Lerp(ladeo, ladeoObjetivo, 1f - Mathf.Exp(-5f * dt));

        if (cuerpo != null)
        {
            // en manos: sin vuelo ni levitación; solo un temblorcito al saltar y un ladeo muy leve
            float vuelo = enManos ? 0f : alturaVuelo;
            float k = enManos ? 0.1f : 1f;
            cuerpo.localPosition = cuerpoBase + Vector3.up * (vuelo + (lev * alturaLevitacion * (dormido ? 0.4f : 1f) + salto + caida) * k);
            var inclinar = Quaternion.Euler((Mathf.Sin((t + fase) * w * 0.5f) * balanceo * 0.5f + (dormido ? 14f : triste ? 10f : 0f)) * k,
                                            giroCuerpo,
                                            (Mathf.Sin((t + fase) * w * 0.7f) * balanceo + ladeo) * k);
            cuerpo.localRotation = Quaternion.Slerp(cuerpo.localRotation, inclinar * cuerpoRotBase, 1f - Mathf.Exp(-10f * dt));
        }

        // botones: se hunden rápido y vuelven con un rebotecito
        for (int i = 0; i < botones.Length; i++)
        {
            if (botones[i] == null) continue;
            float k = (t - clicBoton[i]) / Mathf.Max(0.01f, duracionClic);
            float h = k < 0f || k > 1.6f ? 0f : k < 0.3f ? k / 0.3f : k < 1f ? 1f - (k - 0.3f) / 0.7f : -Mathf.Sin((k - 1f) / 0.6f * Mathf.PI) * 0.25f;
            botones[i].localPosition = botonBase[i] + direccionHundir * (h * hundimientoBoton);
        }
    }
}

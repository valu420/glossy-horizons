// HelperBot: el recepcionista robot del lobby. Va en la raíz del prefab HelperBot (lo arma HelperBotBuilder).
// El modelo viene en 3 piezas que se mueven por código: Cuerpo (cabeza-pantalla con antena y moño) y las dos manos.
//   - Levita: sube y baja suave, se balancea, y las manos flotan con un poco de retraso (sensación de "gelatina").
//   - Mira al jugador cuando está cerca (gira el cuerpo con límite y mueve los ojos de la pantalla).
//   - Expresivo: la cara se dibuja en la pantalla (HelperBotCara) y cambia según lo que pasa:
//       el jugador llega -> lo saluda (Feliz + mano arriba)       el jugador saluda -> devuelve el saludo
//       el jugador baila -> Emocionado y rebota                   el jugador manda amor -> Amor
//       el jugador se enoja -> Triste                             el jugador se sorprende / se vuelve gelatina -> Sorpresa
//       solo, sin nadie cerca -> parpadea, mira alrededor, piensa, guiña... y a veces se queda dormido
//   - API para otros scripts: Expresar(expresion, segundos) y Gesto(gesto).
using UnityEngine;

public class HelperBot : MonoBehaviour
{
    public enum GestoBot { Ninguno, Saludar, Aplaudir, Pensar, Celebrar, Encoger }

    [Header("Piezas (las asigna HelperBotBuilder)")]
    public Transform cuerpo;
    public Transform manoDerecha;
    public Transform manoIzquierda;
    public Renderer pantalla;                 // renderer del cuerpo (la pantalla es uno de sus materiales)
    public int indiceMaterialPantalla = 1;
    [Tooltip("Ancho / alto de la pantalla (lo calcula el script de Blender)")]
    public float aspectoPantalla = 1.2f;

    [Header("Levitar")]
    public float alturaLevitacion = 0.05f;
    public float periodoLevitacion = 2.6f;
    public float balanceo = 4f;               // grados
    public float retrasoManos = 0.18f;        // segundos de "gelatina" de las manos

    [Header("Jugador")]
    public float distanciaSaludo = 4.5f;
    public float distanciaMirar = 9f;
    public float giroMaximo = 55f;            // grados que gira el cuerpo para mirar al jugador
    public float esperaEntreSaludos = 25f;

    [Header("Vida propia")]
    public Vector2 pausaIdle = new Vector2(5f, 11f);
    public float segundosParaDormir = 60f;

    // ---- estado
    HelperBotCara cara;
    Material matPantalla;
    Vector3 cuerpoBase, manoDBase, manoIBase;
    Quaternion cuerpoRotBase, manoDRotBase, manoIRotBase;
    Vector3 manoDVel, manoIVel, manoDPos, manoIPos;
    float fase;

    ExpresionBot expresionBase = ExpresionBot.Neutral;
    float finExpresion;
    GestoBot gesto;
    float inicioGesto, duracionGesto;
    float parpadeo, siguienteParpadeo, finParpadeo;
    Vector2 mirada, miradaObjetivo;
    float siguienteIdle, ultimoSaludo = -999f, sinJugador;
    float giroCuerpo;
    float rebote;                             // salto extra (emocionado / sorpresa)
    bool jugadorCerca;
    int emoteVisto = -1;
    bool charcoVisto;

    ControladorJugador jugador;
    Camera camaraCache;
    AnimacionGel animJugador;

    const int EmSaludar = 0, EmBailar = 1, EmAplaudir = 2, EmPensar = 3, EmAmor = 4, EmMareado = 5, EmEnojado = 6, EmSorpresa = 7;

    void Awake()
    {
        if (cuerpo != null) { cuerpoBase = cuerpo.localPosition; cuerpoRotBase = cuerpo.localRotation; }
        if (manoDerecha != null) { manoDBase = manoDerecha.localPosition; manoDRotBase = manoDerecha.localRotation; manoDPos = manoDBase; }
        if (manoIzquierda != null) { manoIBase = manoIzquierda.localPosition; manoIRotBase = manoIzquierda.localRotation; manoIPos = manoIBase; }
        fase = Random.value * 10f;

        cara = new HelperBotCara(96, aspectoPantalla);
        if (pantalla != null)
        {
            var mats = pantalla.materials;       // copia propia (cada bot con su cara)
            if (indiceMaterialPantalla >= 0 && indiceMaterialPantalla < mats.Length)
            {
                matPantalla = mats[indiceMaterialPantalla];
                // la pantalla siempre encendida: sin luz ni sombra (por si el material quedó como Lit)
                var unlit = Shader.Find("Universal Render Pipeline/Unlit");
                if (unlit != null && matPantalla.shader != unlit) matPantalla.shader = unlit;
                matPantalla.SetColor("_BaseColor", Color.white);   // en el editor se ve cian liso; en juego, la cara
                matPantalla.SetTexture("_BaseMap", cara.Textura);
                matPantalla.SetTexture("_MainTex", cara.Textura);
                matPantalla.SetTexture("_EmissionMap", cara.Textura);
                matPantalla.EnableKeyword("_EMISSION");
            }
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
    /// <summary>Muestra una expresión unos segundos (luego vuelve a la de reposo).</summary>
    public void Expresar(ExpresionBot e, float segundos = 2.5f)
    {
        cara.CambiarExpresion(e);
        finExpresion = Time.time + segundos;
        if (e == ExpresionBot.Sorpresa) rebote = Mathf.Max(rebote, 0.6f);
        if (e == ExpresionBot.Emocionado || e == ExpresionBot.Feliz) rebote = Mathf.Max(rebote, 0.35f);
        if (e != ExpresionBot.Dormido) sinJugador = 0f;
    }

    public void Gesto(GestoBot g, float segundos = 2.2f)
    {
        gesto = g; inicioGesto = Time.time; duracionGesto = segundos;
    }

    // ================================================================== bucle
    void Update()
    {
        float t = Time.time, dt = Time.deltaTime;
        if (dt <= 0f) return;

        Percibir(t, dt);
        VidaPropia(t, dt);
        if (t >= finExpresion && cara.Expresion != expresionBase) cara.CambiarExpresion(expresionBase);

        // parpadeo (no al dormir ni con ojos especiales: la cara lo ignora si no aplica)
        if (t >= siguienteParpadeo) { finParpadeo = t + 0.13f; siguienteParpadeo = t + Random.Range(2f, 5.5f) * (Random.value < 0.15f ? 0.1f : 1f); }
        parpadeo = t < finParpadeo ? 1f - Mathf.Abs((finParpadeo - t) / 0.13f * 2f - 1f) : 0f;
        mirada = Vector2.Lerp(mirada, miradaObjetivo, 1f - Mathf.Exp(-8f * dt));
        // la cara (textura dibujada por código) solo se redibuja si la pantalla está en cámara y cerca
        if (pantalla == null || (pantalla.isVisible && (camaraCache == null || (camaraCache.transform.position - transform.position).sqrMagnitude < 35f * 35f)))
            cara.Actualizar(dt, parpadeo, mirada, t);
        if (camaraCache == null) camaraCache = Camera.main;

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
        if (jugador == null) { jugadorCerca = false; return; }

        var rel = jugador.transform.position - transform.position; rel.y = 0f;
        float dist = rel.magnitude;
        bool cerca = dist < distanciaSaludo;
        bool loMira = dist < distanciaMirar;

        // llega el jugador: lo saluda
        if (cerca && !jugadorCerca && t - ultimoSaludo > esperaEntreSaludos)
        {
            ultimoSaludo = t;
            Expresar(cara.Expresion == ExpresionBot.Dormido ? ExpresionBot.Sorpresa : ExpresionBot.Feliz, 2.6f);
            Gesto(GestoBot.Saludar, 2.2f);
        }
        jugadorCerca = cerca;

        // girar el cuerpo hacia el jugador (con límite) y los ojos también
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

        // reacciona a los emotes del jugador (cuando empieza uno) si está a la vista
        if (animJugador != null)
        {
            int em = animJugador.EmoteActual;
            if (em != emoteVisto)
            {
                emoteVisto = em;
                if (loMira) ReaccionarEmote(em);
            }
            bool charco = animJugador.EnCharco;
            if (charco && !charcoVisto && loMira) { Expresar(ExpresionBot.Sorpresa, 2f); Gesto(GestoBot.Encoger, 1.6f); }
            charcoVisto = charco;
            if (em == EmBailar && loMira && cara.Expresion != ExpresionBot.Emocionado) Expresar(ExpresionBot.Emocionado, 1.5f);
        }
    }

    void ReaccionarEmote(int em)
    {
        switch (em)
        {
            case EmSaludar: Expresar(ExpresionBot.Feliz, 2.5f); Gesto(GestoBot.Saludar, 2.2f); break;
            case EmBailar: Expresar(ExpresionBot.Emocionado, 3f); Gesto(GestoBot.Celebrar, 3f); break;
            case EmAplaudir: Expresar(ExpresionBot.Feliz, 2.2f); Gesto(GestoBot.Aplaudir, 2f); break;
            case EmPensar: Expresar(ExpresionBot.Pensando, 3f); Gesto(GestoBot.Pensar, 3f); break;
            case EmAmor: Expresar(ExpresionBot.Amor, 3f); break;
            case EmMareado: Expresar(ExpresionBot.Confundido, 3f); Gesto(GestoBot.Encoger, 1.8f); break;
            case EmEnojado: Expresar(ExpresionBot.Triste, 3f); break;
            case EmSorpresa: Expresar(ExpresionBot.Sorpresa, 2f); break;
        }
    }

    // ------------------------------------------------------------------ solo
    void VidaPropia(float t, float dt)
    {
        // se duerme si pasa mucho tiempo sin nadie
        expresionBase = sinJugador > segundosParaDormir ? ExpresionBot.Dormido : ExpresionBot.Neutral;
        if (t < siguienteIdle || t < finExpresion) return;
        siguienteIdle = t + Random.Range(pausaIdle.x, pausaIdle.y);
        if (expresionBase == ExpresionBot.Dormido) return;

        if (!jugadorCerca) miradaObjetivo = new Vector2(Random.Range(-1f, 1f), Random.Range(-0.6f, 0.8f));
        float r = Random.value;
        if (r < 0.25f) { Expresar(ExpresionBot.Pensando, 2.5f); Gesto(GestoBot.Pensar, 2.5f); }
        else if (r < 0.4f) Expresar(ExpresionBot.Guino, 1.2f);
        else if (r < 0.55f) Expresar(ExpresionBot.Feliz, 1.8f);
        else if (r < 0.62f) { Expresar(ExpresionBot.Emocionado, 1.5f); Gesto(GestoBot.Celebrar, 1.5f); }
        else if (r < 0.7f) { Expresar(ExpresionBot.Confundido, 1.8f); Gesto(GestoBot.Encoger, 1.5f); }
        // si no, solo mira alrededor
    }

    // ------------------------------------------------------------------ movimiento
    void Animar(float t, float dt)
    {
        float w = 2f * Mathf.PI / Mathf.Max(0.5f, periodoLevitacion);
        float lev = Mathf.Sin((t + fase) * w);
        rebote = Mathf.MoveTowards(rebote, 0f, dt * 1.2f);
        float salto = Mathf.Abs(Mathf.Sin(t * 12f)) * rebote * 0.12f;
        bool dormido = cara.Expresion == ExpresionBot.Dormido;
        bool triste = cara.Expresion == ExpresionBot.Triste;
        float caida = dormido ? -0.06f : triste ? -0.04f : 0f;

        if (cuerpo != null)
        {
            cuerpo.localPosition = cuerpoBase + Vector3.up * (lev * alturaLevitacion * (dormido ? 0.4f : 1f) + salto + caida);
            var inclinar = Quaternion.Euler(Mathf.Sin((t + fase) * w * 0.5f) * balanceo * 0.5f + (dormido ? 10f : triste ? 8f : 0f),
                                            giroCuerpo,
                                            Mathf.Sin((t + fase) * w * 0.7f) * balanceo);
            cuerpo.localRotation = Quaternion.Slerp(cuerpo.localRotation, inclinar * cuerpoRotBase, 1f - Mathf.Exp(-10f * dt));
        }

        // manos: posición de reposo (siguen al cuerpo y su giro) + gesto, con retraso de gelatina
        var giro = Quaternion.Euler(0f, giroCuerpo, 0f);
        float g = GestoPeso(t);
        Vector3 offD = Vector3.zero, offI = Vector3.zero;
        Quaternion rotD = Quaternion.identity, rotI = Quaternion.identity;
        float ancho = Mathf.Abs(manoDBase.x - manoIBase.x) * 0.5f + 0.001f;
        float tg = t - inicioGesto;
        switch (gesto)
        {
            case GestoBot.Saludar:   // mano derecha arriba, al lado de la cabeza, moviéndose de lado a lado
                offD = new Vector3(ancho * 0.25f, 0.5f, 0.05f); rotD = Quaternion.Euler(0f, 0f, Mathf.Sin(tg * 11f) * 28f + 15f); break;
            case GestoBot.Aplaudir:  // las dos al frente, juntándose
            {
                float a = Mathf.Abs(Mathf.Sin(tg * 9f));
                offD = new Vector3(-ancho * (0.55f + 0.3f * a), 0.25f, 0.2f); offI = new Vector3(ancho * (0.55f + 0.3f * a), 0.25f, 0.2f);
                rotD = Quaternion.Euler(0f, 0f, 60f); rotI = Quaternion.Euler(0f, 0f, -60f); break;
            }
            case GestoBot.Pensar:    // una mano bajo la "barbilla" (debajo de la pantalla)
                offI = new Vector3(ancho * 0.6f, 0.22f, 0.18f); rotI = Quaternion.Euler(-20f, 0f, -35f + Mathf.Sin(tg * 3f) * 5f); break;
            case GestoBot.Celebrar:  // las dos arriba, agitándose
                offD = new Vector3(0f, 0.55f + Mathf.Sin(tg * 14f) * 0.04f, 0f); offI = new Vector3(0f, 0.55f + Mathf.Sin(tg * 14f + 1.5f) * 0.04f, 0f);
                rotD = Quaternion.Euler(0f, 0f, 20f); rotI = Quaternion.Euler(0f, 0f, -20f); break;
            case GestoBot.Encoger:   // hombros arriba, palmas afuera
                offD = new Vector3(ancho * 0.25f, 0.12f, 0f); offI = new Vector3(-ancho * 0.25f, 0.12f, 0f);
                rotD = Quaternion.Euler(0f, 0f, 40f); rotI = Quaternion.Euler(0f, 0f, -40f); break;
        }
        if (dormido) { offD += Vector3.down * 0.05f; offI += Vector3.down * 0.05f; }

        float levManos = lev * alturaLevitacion;
        float desfase = Mathf.Sin((t + fase - 0.35f) * w) * alturaLevitacion * 0.6f;   // flotan un poco a destiempo
        var objD = cuerpoBase + giro * (manoDBase - cuerpoBase + offD * g) + Vector3.up * (levManos * 0.6f + desfase + salto * 0.8f + caida);
        var objI = cuerpoBase + giro * (manoIBase - cuerpoBase + offI * g) + Vector3.up * (levManos * 0.6f - desfase + salto * 0.8f + caida);
        manoDPos = Vector3.SmoothDamp(manoDPos, objD, ref manoDVel, retrasoManos);
        manoIPos = Vector3.SmoothDamp(manoIPos, objI, ref manoIVel, retrasoManos);
        if (manoDerecha != null)
        {
            manoDerecha.localPosition = manoDPos;
            manoDerecha.localRotation = Quaternion.Slerp(manoDerecha.localRotation, giro * Quaternion.Slerp(Quaternion.identity, rotD, g) * manoDRotBase, 1f - Mathf.Exp(-12f * dt));
        }
        if (manoIzquierda != null)
        {
            manoIzquierda.localPosition = manoIPos;
            manoIzquierda.localRotation = Quaternion.Slerp(manoIzquierda.localRotation, giro * Quaternion.Slerp(Quaternion.identity, rotI, g) * manoIRotBase, 1f - Mathf.Exp(-12f * dt));
        }
    }

    /// <summary>0..1: entra suave, se mantiene y sale suave.</summary>
    float GestoPeso(float t)
    {
        if (gesto == GestoBot.Ninguno) return 0f;
        float tg = t - inicioGesto;
        if (tg > duracionGesto) { gesto = GestoBot.Ninguno; return 0f; }
        return Mathf.SmoothStep(0f, 1f, Mathf.Min(tg / 0.3f, (duracionGesto - tg) / 0.4f));
    }
}

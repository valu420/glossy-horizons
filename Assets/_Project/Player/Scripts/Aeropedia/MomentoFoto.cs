// Épica E12 · Aeropedia: momentos para fotografiar (HU-52) y su registro con la foto del jugador (HU-53).
// No se edita ninguna escena: al cargar el HUD (AeropediaHUD.Start), Preparar() busca en la escena el objeto de cada entrada
// de tipo "momento" (EntradaAeropedia.objetoEnEscena, p. ej. Mascota_Burbuja o Zona_Capullos) y le pone encima un ícono
// flotante: orbe aqua de vidrio con la cámara y el "!" (T_Aero_MarcadorMomento). Ya fotografiado, cambia al orbe lima con la
// palomita (T_Aero_MarcadorListo).
//   - Cercano: el momento sin fotografiar que está cerca del jugador (la ventana muestra "¡Buen momento para tomar una foto!")
//   - Evaluar(cam): al disparar, el momento que cuenta para la foto (dentro del encuadre, cerca del centro, a una distancia
//     razonable y sin nada delante). DisparoCamara lo registra con la foto.
//   - Ocultar(true/false): DisparoCamara esconde los íconos mientras captura (no salen en las fotos, HU-52 CA4).
using System.Collections.Generic;
using UnityEngine;

public class MomentoFoto : MonoBehaviour
{
    public EntradaAeropedia entrada;
    public Transform objetivo;
    public Sprite icono, iconoListo;

    static readonly List<MomentoFoto> activos = new List<MomentoFoto>();
    public static IReadOnlyList<MomentoFoto> Activos => activos;

    SpriteRenderer sr;
    Vector3 puntoBase;
    float fase, golpe;
    bool listoAntes;

    /// <summary>true si el registro del momento ya existe (ya se fotografió).</summary>
    public bool Fotografiado => entrada != null && RegistroAeropedia.Tiene(entrada.id);

    /// <summary>Centro del objeto que se fotografía (centro de sus renderers).</summary>
    public Vector3 Centro
    {
        get
        {
            if (objetivo == null) return transform.position;
            var rs = objetivo.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return objetivo.position;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return b.center;
        }
    }

    // ================================================================== armado
    /// <summary>Pone los íconos sobre los objetos de los momentos que haya en la escena cargada.</summary>
    public static void Preparar(Sprite icono, Sprite iconoListo)
    {
        foreach (var e in RegistroAeropedia.Entradas)
        {
            if (e.tipo != "momento" || string.IsNullOrEmpty(e.objetoEnEscena)) continue;
            // varios objetos separados por coma (p. ej. los tres delfines): un ícono sobre cada uno, cualquiera cuenta
            foreach (var nombre in e.objetoEnEscena.Split(','))
            {
                var obj = GameObject.Find(nombre.Trim());
                if (obj == null) continue;
                if (activos.Exists(x => x != null && x.entrada == e && x.objetivo == obj.transform)) continue;
                var go = new GameObject("MomentoFoto_" + e.id);
                var m = go.AddComponent<MomentoFoto>();
                m.entrada = e; m.objetivo = obj.transform; m.icono = icono; m.iconoListo = iconoListo;
            }
        }
    }

    void Start()
    {
        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 50;
        sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        sr.receiveShadows = false;
        puntoBase = PuntoIcono();
        transform.position = puntoBase;
        fase = Random.value * 6f;
        listoAntes = Fotografiado;
        Pintar();
    }

    /// <summary>Encima del objeto: arriba de sus renderers (y de sus carteles).</summary>
    Vector3 PuntoIcono()
    {
        var rs = objetivo != null ? objetivo.GetComponentsInChildren<Renderer>() : new Renderer[0];
        if (rs.Length == 0) return (objetivo != null ? objetivo.position : transform.position) + Vector3.up * 2f;
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        // los carteles de texto (CartelMundo, canvas sin renderer) también cuentan: el ícono va encima, sin taparlos
        float arriba = b.max.y;
        foreach (var cartel in objetivo.GetComponentsInChildren<CartelMundo>())
            arriba = Mathf.Max(arriba, cartel.transform.position.y + cartel.tamano.y * 0.5f * cartel.transform.lossyScale.y);
        return new Vector3(b.center.x, arriba + (entrada != null ? entrada.alturaIcono : 0.6f), b.center.z);
    }

    void OnEnable() { if (!activos.Contains(this)) activos.Add(this); }
    void OnDisable() { activos.Remove(this); }

    void Pintar()
    {
        if (sr == null) return;
        sr.sprite = Fotografiado ? iconoListo : icono;
        float tam = sr.sprite != null ? sr.sprite.bounds.size.x : 1f;
        transform.localScale = Vector3.one * ((Fotografiado ? 0.55f : 0.8f) / Mathf.Max(0.01f, tam));
    }

    void LateUpdate()
    {
        if (objetivo == null) { Destroy(gameObject); return; }
        var cam = Camera.main;
        if (cam == null || sr == null) return;
        bool listo = Fotografiado;
        if (listo != listoAntes) { listoAntes = listo; golpe = 1f; Pintar(); }
        golpe = Mathf.MoveTowards(golpe, 0f, Time.deltaTime * 2.5f);

        // el objeto se mueve (delfines): el ícono lo sigue, sin bajar del agua
        if (entrada != null && entrada.seguirObjetivo)
        {
            var p = PuntoIcono();
            var oc = GlossyHorizons.Core.Oceano.Instancia;
            if (oc != null) p.y = Mathf.Max(p.y, oc.nivel + entrada.alturaIcono);
            puntoBase = Vector3.Lerp(puntoBase, p, Time.deltaTime * 6f);
        }

        // flota, late suave y siempre mira a la cámara
        float t = Time.time + fase;
        transform.position = puntoBase + Vector3.up * (Mathf.Sin(t * 2f) * 0.12f);
        transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position, cam.transform.up);
        float pulso = listo ? 1f : 1f + 0.06f * Mathf.Sin(t * 5f);
        float tamBase = sr.sprite != null ? sr.sprite.bounds.size.x : 1f;
        // se ve de lejos, pero no de muy lejos; más allá de 25 m crece con la distancia (el koi del cielo de Dark Aero)
        float d = Vector3.Distance(cam.transform.position, puntoBase);
        float lejania = Mathf.Max(1f, d / 25f);
        transform.localScale = Vector3.one * ((listo ? 0.55f : 0.8f) / Mathf.Max(0.01f, tamBase)) * (pulso + golpe * 0.5f * Mathf.Sin(golpe * 12f)) * lejania;

        var c = sr.color; float lejos = entrada != null ? Mathf.Max(40f, entrada.distanciaFoto + 5f) : 40f;
        c.a = IntroJuego.HerramientasBloqueadas ? 0f : Mathf.Clamp01((lejos - d) / 8f);   // sin cámara todavía no se ven
        sr.color = c;
    }

    // ================================================================== consultas
    /// <summary>HU-52, CA2: el momento sin fotografiar más cercano al jugador, si está a menos de su distancia de aviso.</summary>
    public static MomentoFoto Cercano(Vector3 jugador)
    {
        MomentoFoto mejor = null; float dMejor = float.MaxValue;
        if (IntroJuego.HerramientasBloqueadas) return null;
        foreach (var m in activos)
        {
            if (m == null || m.entrada == null || m.objetivo == null || m.Fotografiado) continue;
            var c = m.Centro; c.y = jugador.y;
            float d = Vector3.Distance(jugador, c);
            if (d < m.entrada.distanciaAviso && d < dMejor) { dMejor = d; mejor = m; }
        }
        return mejor;
    }

    /// <summary>
    /// HU-53, CA1: el momento que sale en la foto: delante de la cámara, cerca del centro del encuadre, a una distancia
    /// razonable y sin obstáculos entre la cámara y él. null si ninguno cumple.
    /// </summary>
    public static MomentoFoto Evaluar(Camera cam)
    {
        if (cam == null) return null;
        MomentoFoto mejor = null; float puntaje = float.MaxValue;
        var jugador = Object.FindAnyObjectByType<ControladorJugador>();
        foreach (var m in activos)
        {
            if (m == null || m.entrada == null || m.objetivo == null) continue;
            Vector3 centro = m.Centro;
            Vector3 vp = cam.WorldToViewportPoint(centro);
            if (vp.z <= 0.2f || vp.z > m.entrada.distanciaFoto) continue;
            float dx = Mathf.Abs(vp.x - 0.5f), dy = Mathf.Abs(vp.y - 0.5f);
            if (dx > 0.28f || dy > 0.3f) continue;                                    // cerca del centro
            if (!Despejado(cam.transform.position, centro, m.objetivo, jugador != null ? jugador.transform : null)) continue;
            float p = dx + dy;
            if (p < puntaje) { puntaje = p; mejor = m; }
        }
        return mejor;
    }

    static bool Despejado(Vector3 desde, Vector3 hasta, Transform objetivo, Transform jugador)
    {
        Vector3 dir = hasta - desde;
        float dist = dir.magnitude;
        if (dist < 0.01f) return true;
        var golpes = Physics.RaycastAll(desde, dir / dist, dist - 0.25f, ~0, QueryTriggerInteraction.Ignore);
        foreach (var g in golpes)
        {
            var t = g.collider.transform;
            if (t.IsChildOf(objetivo) || objetivo.IsChildOf(t)) continue;          // el mismo objeto (o lo que lo contiene)
            if (jugador != null && t.IsChildOf(jugador)) continue;
            if (g.distance < 0.35f) continue;                                         // lo que está pegado a la cámara (sus manos)
            return false;
        }
        return true;
    }

    /// <summary>HU-53: guarda el registro del momento con la foto del jugador (solo la primera vez sale el aviso).</summary>
    public void Registrar(Texture foto)
    {
        if (entrada == null) return;
        RegistroAeropedia.Registrar(entrada.id, entrada.zona, entrada.titulo, entrada.Ficha, foto, "momento");
        if (entrada.id == CarruselAeropedia.IdMomento) CarruselAeropedia.GuardarTodas();   // la foto del carrusel guarda sus imágenes
    }

    /// <summary>Esconde los íconos mientras la cámara captura la foto.</summary>
    public static void Ocultar(bool ocultar)
    {
        foreach (var m in activos) if (m != null && m.sr != null) m.sr.enabled = !ocultar;
    }
}

// Sonidos del personaje de gel: pasos, correr, salto, aterrizaje, ronquido y emotes.
// Va en la raíz del prefab Player_Gel (lo pone y llena SonidosGelSetup, menú Glossy Horizons > Sonidos).
// Los habitantes son variante de ese prefab, así que también lo tienen:
//   - Jugador: sonido "en primer plano" (2D).
//   - Habitante (sin ControladorJugador): sonido 3D desde donde está, más bajo, con un tono propio,
//     y solo suena si está cerca de quien escucha (no gasta voces con los lejanos).
// Lee el movimiento de IMovimientoGel (ControladorJugador o HabitanteGel) y los emotes de AnimacionGel.
//   - Caminar: un paso al azar (Step1..5) cada cierta distancia recorrida en el suelo.
//   - Correr: sonido de carrera en bucle; sobre el pasto usa el de pasto.
//   - Salto / aterrizaje: al saltar y al tocar el suelo después de estar en el aire.
//   - Dormido: ronquido en bucle.
//   - Emotes: CADA VEZ que empieza uno (aunque se repita) suena uno de sus sonidos, al azar y sin repetir el
//     anterior. Gelatina suena al derretirse y se corta al volver a la forma normal.
// Son sonidos de fondo: volúmenes bajos.
using UnityEngine;

[DefaultExecutionOrder(110)]   // después del movimiento (0) y de AnimacionGel (100): ya saben qué pasó este frame
public class SonidosGel : MonoBehaviour
{
    [Header("Movimiento")]
    public AudioClip[] pasos;
    public AudioClip correr;
    public AudioClip correrPasto;
    public AudioClip salto;
    public AudioClip aterrizar;
    public AudioClip roncar;

    [Header("Emotes (uno al azar)")]
    public AudioClip[] saludar;
    public AudioClip[] bailar;
    public AudioClip[] aplaudir;
    public AudioClip[] pensar;
    public AudioClip[] amor;
    public AudioClip[] mareado;
    public AudioClip[] enojado;
    public AudioClip[] sorpresa;
    public AudioClip[] gelatina;

    [Header("Volumen")]
    [Range(0f, 1f)] public float volumenPasos = 0.7f;
    [Range(0f, 1f)] public float volumenCorrer = 0.65f;
    [Range(0f, 1f)] public float volumenSalto = 0.4f;
    [Range(0f, 1f)] public float volumenRonquido = 0.4f;
    [Range(0f, 1f)] public float volumenEmotes = 0.7f;
    [Range(0f, 1f)] public float volumenSaludo = 0.35f;     // el saludo va aparte (más bajo)

    [Header("Habitantes (sonido 3D)")]
    [Range(0f, 1f)] public float volumenHabitantes = 0.75f;   // multiplica los volúmenes de arriba
    public float distanciaMinima = 1.5f;                       // a menos de esto se oye a todo volumen
    public float distanciaMaxima = 14f;                        // más lejos no suena

    [Header("Ajustes")]
    [Tooltip("Pasos al ritmo de la animación (un paso por cada pie que baja). Si se apaga, usa distanciaPaso.")]
    public bool pasosAlRitmoDeLaAnimacion = true;
    public float distanciaPaso = 0.9f;           // metros entre un paso y otro (si no se sigue a la animación)
    public float minimoEnAireParaAterrizar = 0.18f;
    [Tooltip("Si el nombre del suelo (objeto o material) contiene alguna de estas palabras, es pasto")]
    public string[] palabrasPasto = { "Pasto", "Cesped", "Césped", "Grass", "Isla_Superficie", "Terreno" };

    [HideInInspector] public int versionConfig;   // la usa SonidosGelSetup para saber si debe actualizar

    IMovimientoGel mov;
    AnimacionGel anim;
    AudioSource fuenteEfectos, fuenteEmote, fuenteCorrer, fuenteRonquido;
    bool esJugador;
    float tonoPropio = 1f, multVolumen = 1f;
    float distancia, tiempoEnAire;
    bool estabaEnSuelo = true;
    bool charcoAnterior;
    float siguienteRevisionSuelo;
    bool sobrePasto;
    readonly System.Collections.Generic.Dictionary<AudioClip[], int> ultimo = new System.Collections.Generic.Dictionary<AudioClip[], int>();

    static AudioListener oyente;

    void Awake()
    {
        esJugador = GetComponent<ControladorJugador>() != null;
        mov = GetComponent<IMovimientoGel>();
        anim = GetComponent<AnimacionGel>();
        if (!esJugador)
        {
            tonoPropio = Random.Range(0.95f, 1.15f);   // cada habitante con su "voz"
            multVolumen = volumenHabitantes;
        }
        fuenteEfectos = Fuente(false);
        fuenteEmote = Fuente(false);
        fuenteCorrer = Fuente(true);
        fuenteRonquido = Fuente(true);
    }

    void OnEnable() { if (anim != null) anim.EmoteEmpezado += AlEmpezarEmote; }
    void OnDisable() { if (anim != null) anim.EmoteEmpezado -= AlEmpezarEmote; }

    // Diagnóstico al empezar (solo el jugador): dice en la Console si algo impide oír los sonidos
    void Start()
    {
        if (!esJugador) return;
        int clips = (pasos?.Length ?? 0) + (saludar?.Length ?? 0) + (sorpresa?.Length ?? 0) + (salto != null ? 1 : 0);
        var oyentes = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        int activos = System.Array.FindAll(oyentes, o => o.isActiveAndEnabled).Length;
        string problema = clips == 0 ? "el componente no tiene sonidos asignados (usa Glossy Horizons > Sonidos > Configurar)"
                        : activos == 0 ? "no hay ningún AudioListener activo en la escena (la cámara debe tener uno)"
                        : AudioListener.volume <= 0.001f ? "AudioListener.volume está en 0"
                        : AudioListener.pause ? "el audio está en pausa (AudioListener.pause)"
                        : null;
        if (problema != null) Debug.LogWarning("[Sonidos] No se van a oír: " + problema, this);
        else Debug.Log($"[Sonidos] Listos ({clips}+ sonidos, AudioListener en '{oyentes[0].name}').", this);
    }

    AudioSource Fuente(bool loop)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        if (esJugador) s.spatialBlend = 0f;        // el jugador se oye "en primer plano"
        else
        {
            s.spatialBlend = 1f;                     // el habitante suena desde donde está
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = distanciaMinima;
            s.maxDistance = distanciaMaxima;
            s.dopplerLevel = 0f;
            s.priority = 200;                        // el jugador siempre tiene prioridad
        }
        return s;
    }

    /// <summary>Los habitantes lejanos no suenan (ahorra voces de audio).</summary>
    bool Audible()
    {
        if (esJugador) return true;
        if (oyente == null || !oyente.isActiveAndEnabled) oyente = FindAnyObjectByType<AudioListener>();
        if (oyente == null) return false;
        return (oyente.transform.position - transform.position).sqrMagnitude < distanciaMaxima * distanciaMaxima;
    }

    void Update()
    {
        if (mov == null) return;
        float dt = Time.deltaTime;
        bool audible = Audible();
        bool enCharco = anim != null && anim.EnCharco;
        bool enSuelo = mov.EnSuelo;
        float rapidez = mov.VelocidadHorizontal.magnitude;

        // ---- salto y aterrizaje
        if (mov.SaltoEsteFrame && audible) Uno(salto, volumenSalto, Random.Range(0.95f, 1.08f));
        if (!enSuelo) tiempoEnAire += dt;
        else
        {
            if (!estabaEnSuelo && tiempoEnAire > minimoEnAireParaAterrizar && audible) Uno(aterrizar, volumenSalto, Random.Range(0.95f, 1.05f));
            tiempoEnAire = 0f;
        }
        estabaEnSuelo = enSuelo;

        // ---- caminar y correr
        bool corriendo = audible && mov.Corriendo && enSuelo && rapidez > 0.5f && !enCharco;
        bool caminando = audible && !corriendo && enSuelo && rapidez > 0.3f && !enCharco;
        if (corriendo)
        {
            if (Time.time >= siguienteRevisionSuelo) { siguienteRevisionSuelo = Time.time + 0.25f; sobrePasto = EsPasto(); }
            var clip = sobrePasto && correrPasto != null ? correrPasto : correr;
            if (clip != null && (fuenteCorrer.clip != clip || !fuenteCorrer.isPlaying))
            {
                fuenteCorrer.clip = clip;
                fuenteCorrer.volume = volumenCorrer * multVolumen;
                fuenteCorrer.pitch = tonoPropio;
                fuenteCorrer.Play();
            }
        }
        else if (fuenteCorrer.isPlaying) fuenteCorrer.Stop();

        if (caminando)
        {
            distancia += rapidez * dt;
            // un ciclo de la animación son dos pasos (pie izquierdo y derecho): medio ciclo por paso
            float entrePasos = pasosAlRitmoDeLaAnimacion && anim != null && anim.ciclosPorMetro > 0.01f
                ? 0.5f / anim.ciclosPorMetro : distanciaPaso;
            if (distancia >= entrePasos) { distancia = 0f; Uno(Azar(pasos), volumenPasos, Random.Range(0.92f, 1.1f)); }
        }
        else distancia = 0.35f;                      // al empezar a caminar, el primer paso suena pronto

        // ---- ronquido
        bool dormido = audible && anim != null && anim.Durmiendo;
        if (dormido && roncar != null && !fuenteRonquido.isPlaying)
        {
            fuenteRonquido.clip = roncar; fuenteRonquido.volume = volumenRonquido * multVolumen; fuenteRonquido.pitch = tonoPropio;
            fuenteRonquido.Play();
        }
        else if (!dormido && fuenteRonquido.isPlaying) fuenteRonquido.Stop();

        // ---- gelatina: al salir del charco se corta su sonido
        if (!enCharco && charcoAnterior && fuenteEmote.isPlaying) fuenteEmote.Stop();
        charcoAnterior = enCharco;
    }

    // AnimacionGel avisa cada vez que empieza un emote (también si es el mismo otra vez)
    void AlEmpezarEmote(int indice)
    {
        if (!Audible()) return;
        AudioClip[] lista = indice switch
        {
            0 => saludar, 1 => bailar, 2 => aplaudir, 3 => pensar, 4 => amor,
            5 => mareado, 6 => enojado, 7 => sorpresa, 8 => gelatina, _ => null
        };
        var clip = Azar(lista);
        if (clip == null) return;
        fuenteEmote.Stop();                          // un emote nuevo corta al anterior
        fuenteEmote.clip = clip;
        fuenteEmote.volume = (indice == 0 ? volumenSaludo : volumenEmotes) * multVolumen;
        fuenteEmote.pitch = tonoPropio;
        fuenteEmote.Play();
    }

    void Uno(AudioClip clip, float volumen, float tono)
    {
        if (clip == null) return;
        fuenteEfectos.pitch = tono * tonoPropio;
        fuenteEfectos.PlayOneShot(clip, volumen * multVolumen);
    }

    /// <summary>Uno al azar de la lista, sin repetir el último que sonó (si hay más de uno).</summary>
    AudioClip Azar(AudioClip[] lista)
    {
        if (lista == null || lista.Length == 0) return null;
        if (lista.Length == 1) return lista[0];
        int i;
        if (!ultimo.TryGetValue(lista, out int anterior)) i = Random.Range(0, lista.Length);
        else { i = Random.Range(0, lista.Length - 1); if (i >= anterior) i++; }
        ultimo[lista] = i;
        return lista[i];
    }

    bool EsPasto()
    {
        if (!Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var hit, 1.2f, ~0, QueryTriggerInteraction.Ignore))
            return false;
        if (hit.collider is TerrainCollider) return true;
        string nombre = hit.collider.name;
        var r = hit.collider.GetComponent<Renderer>();
        string mat = r != null && r.sharedMaterial != null ? r.sharedMaterial.name : "";
        foreach (var p in palabrasPasto)
            if (nombre.Contains(p) || mat.Contains(p)) return true;
        return false;
    }
}

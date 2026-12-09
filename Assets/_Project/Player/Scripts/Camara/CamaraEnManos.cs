// HU-45 (épica E11 · Cámara fotográfica): la cámara que el personaje sostiene en el modo cámara.
// Lo agrega ModoCamaraHUD al jugador (Player_Gel) la primera vez que se entra al modo cámara.
// Usa la CamaraBot en miniatura (con su cara en la pantalla, mirando al jugador, y el lente hacia el mundo):
//   - la pone entre las dos manitos, así sube y baja con ellas cuando el personaje la levanta o la guarda
//   - aparece con un "pop" elástico y desaparece encogiéndose
//   - se inclina un poco hacia donde se apunta (arriba / abajo)
//   - al tomar una foto (HU-46) "patea": retrocede hacia la cara (lo hace la pose) y cabecea hacia arriba
using UnityEngine;

public class CamaraEnManos : MonoBehaviour
{
    public GameObject prefabCamara;              // Core/Prefabs/CamaraBot.prefab (lo pasa ModoCamaraHUD)
    [Tooltip("Cuánto de la inclinación de la vista sigue la cámara (0 = siempre derecha, 1 = toda)")]
    public float seguirInclinacion = 0.6f;

    AnimacionGel anim;
    CamaraJugador camaraJugador;
    Transform manoI, manoD;
    GameObject instancia;
    Transform cuerpoCamara;
    Vector3 cuerpoLocal;                         // centro de la cámara respecto a la raíz del prefab
    Quaternion rotBase = Quaternion.identity;
    Vector3 escalaRaiz = Vector3.one;
    float escalaBase = 0.36f, tAparicion;
    bool sosteniendo, guardando;
    [Tooltip("Cuánto más cerca de la cara que las manos va la cámara (metros)")]
    public float acercar = 0.12f;
    [Tooltip("Cuánto más arriba que las manos va la cámara (metros)")]
    public float levantar = 0.05f;
    /// <summary>true mientras este objeto está en las manos (la pose no es de otro).</summary>
    public bool Sosteniendo => sosteniendo;

    /// <summary>La CamaraBot que tiene en las manos (para que la interfaz le cambie la cara o le presione botones).</summary>
    public CamaraBot Bot { get; private set; }

    void Awake()
    {
        anim = GetComponent<AnimacionGel>();
        camaraJugador = GetComponent<CamaraJugador>();
        foreach (var t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Brazo_L") manoI = t;
            else if (t.name == "Brazo_R") manoD = t;
        }
        if (anim != null) escalaBase = anim.anchoCamaraEnManos;   // la CamaraBot mide 1 m de ancho
    }

    public void Sostener(bool sostener)
    {
        if (sostener && instancia == null) Crear();
        if (sostener && !sosteniendo) tAparicion = 0f;
        guardando = sosteniendo && !sostener;          // se ve mientras se guarda; después la pose puede ser de otro objeto
        if (sostener && !sosteniendo && Bot != null) Bot.Apagar();   // se enciende cuando la vista llega a verla (ModoCamaraHUD)
        sosteniendo = sostener;
        if (anim != null) anim.SostenerCamara(sostener);
    }

    void Crear()
    {
        if (prefabCamara == null) return;
        instancia = Instantiate(prefabCamara);
        instancia.name = "CamaraEnManos";
        Bot = instancia.GetComponent<CamaraBot>();
        if (Bot != null)
        {
            Bot.enManos = true;
            cuerpoCamara = Bot.cuerpo;
        }
        foreach (var c in instancia.GetComponentsInChildren<Collider>(true)) c.enabled = false;   // no empuja al jugador
        rotBase = instancia.transform.rotation;      // por si el prefab trae un giro propio en la raíz
        escalaRaiz = instancia.transform.localScale;
        cuerpoLocal = cuerpoCamara != null ? instancia.transform.InverseTransformPoint(cuerpoCamara.position) : new Vector3(0f, 0.377f, 0f);
        instancia.SetActive(false);
    }

    void OnDestroy()
    {
        if (instancia != null) Destroy(instancia);
    }

    void LateUpdate()
    {
        if (instancia == null) return;
        float peso = anim != null ? anim.PesoPoseCamara : (sosteniendo ? 1f : 0f);
        // la pose de "sostener" la comparten la cámara y la Aeropedia: solo se ve el objeto que la pidió
        if (peso <= 0.02f) guardando = false;
        var otro = GetComponent<AeropediaEnManos>();
        if (otro != null && otro.Sosteniendo) guardando = false;   // ya lo tomó el otro objeto
        bool visible = peso > 0.02f && (sosteniendo || guardando);
        if (instancia.activeSelf != visible) instancia.SetActive(visible);
        if (!visible) return;

        // tamaño: aparece con rebote elástico al levantarla, se encoge al guardarla
        tAparicion += Time.deltaTime;
        float crecer = Mathf.Clamp01((peso - 0.05f) / 0.55f);
        float pop = sosteniendo ? 1f + 0.18f * Mathf.Exp(-tAparicion * 6f) * Mathf.Sin(tAparicion * 18f) : 1f;
        float escala = escalaBase * crecer * crecer * (3f - 2f * crecer) * pop;

        // dónde: sube desde las manos (al sacarla) hasta delante de la cara (pose levantada)
        Vector3 manos = manoI != null && manoD != null
            ? (manoI.position + manoD.position) * 0.5f
            : transform.TransformPoint(new Vector3(0f, 1.0f, 0.3f));
        Vector3 cara = anim != null ? anim.PuntoCamaraMundo : manos;
        float subir = Mathf.Clamp01(peso);
        Vector3 centro = Vector3.Lerp(manos, cara, subir * subir * (3f - 2f * subir));
        // las manos la toman por detrás y por abajo: no tapan la pantalla (la que mira el personaje)
        float k = subir * subir * (3f - 2f * subir);
        centro += (-transform.forward * acercar + Vector3.up * levantar) * k;
        // hacia dónde: el lente hacia donde se apunta, la pantalla (la cara) hacia el jugador
        float incl = camaraJugador != null ? camaraJugador.Inclinacion * seguirInclinacion * peso : 0f;
        incl -= (anim != null ? anim.ImpulsoDisparo : 0f) * 9f;     // HU-46: al disparar el lente cabecea hacia arriba
        Quaternion apunta = transform.rotation * Quaternion.Euler(incl, 0f, 0f);
        Quaternion rot = apunta * Quaternion.Euler(0f, 180f, 0f) * rotBase;

        instancia.transform.localScale = escalaRaiz * Mathf.Max(0.0001f, escala);
        instancia.transform.rotation = rot;
        // el centro del cuerpo (no la raíz, que está en la base) queda en "centro"
        instancia.transform.position = centro - (instancia.transform.TransformPoint(cuerpoLocal) - instancia.transform.position);
    }
}

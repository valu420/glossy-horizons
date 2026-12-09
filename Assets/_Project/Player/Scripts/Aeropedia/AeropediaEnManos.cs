// Épica E12 · Aeropedia (HU-49): la Aeropedia que el personaje saca y abre en sus manos.
// La agrega AeropediaHUD al jugador (Player_Gel) la primera vez que se abre la Aeropedia.
// Usa la misma pose de "sostener" que la cámara (AnimacionGel.Camara): las manitos suben y toman las agarraderas.
//   - aparece cerrada con un "pop" elástico entre las manos y sube delante del pecho, inclinada hacia la cara
//   - al abrirse, las agarraderas se separan y las manos se abren con ellas (siguen a cada agarradera)
//   - la pantalla queda mirando al personaje (y a la vista, que se pone detrás de su hombro)
using UnityEngine;

public class AeropediaEnManos : MonoBehaviour
{
    public GameObject prefab;                    // Core/Prefabs/Aeropedia.prefab (lo pasa AeropediaHUD)
    [Tooltip("Escala del aparato: el modelo abierto mide 1 m de ancho")]
    public float escala = 0.78f;
    [Tooltip("Inclinación de la pantalla hacia la cara (grados)")]
    public float inclinacion = 18f;
    [Tooltip("Cuánto más abajo que la cámara la sostiene (metros; las manos van a la altura de la cámara)")]
    public float bajar = 0f;
    [Tooltip("Cuánto más cerca de la cara que las manos va el aparato (metros): las manos quedan detrás y no tapan la pantalla")]
    public float acercar = 0.14f;

    AnimacionGel anim;
    Transform manoI, manoD;
    GameObject instancia;
    Vector3 centroLocal;                         // centro del aparato respecto a su raíz (que está en la base)
    Quaternion rotBase = Quaternion.identity;
    bool pantallaEnMasZ = true;                  // la pantalla del modelo mira a +Z de la raíz (si no, a -Z)
    float anchoOriginal, tAparicion;
    bool sosteniendo, guardando;
    /// <summary>true mientras este objeto está en las manos (la pose no es de otro).</summary>
    public bool Sosteniendo => sosteniendo;

    public AeropediaDispositivo Dispositivo { get; private set; }
    /// <summary>0..1: cuánto se ve en las manos (sube al sacarla, baja al guardarla).</summary>
    public float Peso => anim != null ? anim.PesoPoseCamara : (sosteniendo ? 1f : 0f);

    void Awake()
    {
        anim = GetComponent<AnimacionGel>();
        foreach (var t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Brazo_L") manoI = t;
            else if (t.name == "Brazo_R") manoD = t;
        }
        if (anim != null) anchoOriginal = anim.anchoCamaraEnManos;
    }

    public void Sostener(bool sostener)
    {
        if (sostener && instancia == null) Crear();
        if (sostener && !sosteniendo) { tAparicion = 0f; if (Dispositivo != null) Dispositivo.Reiniciar(); }
        guardando = sosteniendo && !sostener;          // se ve mientras se guarda; después la pose puede ser de otro objeto
        sosteniendo = sostener;
        if (!sostener && Dispositivo != null) Dispositivo.Cerrar();
        if (anim != null) anim.SostenerCamara(sostener);
    }

    void Crear()
    {
        if (prefab == null) return;
        instancia = Instantiate(prefab);
        instancia.name = "AeropediaEnManos";
        Dispositivo = instancia.GetComponent<AeropediaDispositivo>();
        if (Dispositivo != null) Dispositivo.escalaFinal = escala;
        foreach (var c in instancia.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        rotBase = instancia.transform.rotation;
        // hacia dónde mira la pantalla según su malla: así la pantalla siempre queda hacia el personaje
        if (Dispositivo != null && Dispositivo.pantalla != null)
            pantallaEnMasZ = instancia.transform.InverseTransformDirection(Dispositivo.NormalPantalla).z >= 0f;
        // centro: el de las piezas (la raíz del modelo está en la base, abajo al centro)
        var rs = instancia.GetComponentsInChildren<Renderer>(true);
        if (rs.Length > 0)
        {
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            centroLocal = instancia.transform.InverseTransformPoint(b.center);
        }
        else centroLocal = new Vector3(0f, 0.248f, 0f);
        centroLocal.x = 0f;
        instancia.SetActive(false);
    }

    void OnDestroy()
    {
        if (anim != null) anim.anchoCamaraEnManos = anchoOriginal;
        if (instancia != null) Destroy(instancia);
    }

    void LateUpdate()
    {
        if (instancia == null) return;
        float peso = Peso;
        // la pose de "sostener" la comparten la cámara y la Aeropedia: solo se ve el objeto que la pidió
        if (peso <= 0.02f) guardando = false;
        var otro = GetComponent<CamaraEnManos>();
        if (otro != null && otro.Sosteniendo) guardando = false;   // ya lo tomó el otro objeto
        bool visible = peso > 0.02f && (sosteniendo || guardando);
        if (instancia.activeSelf != visible) instancia.SetActive(visible);

        // las manos toman las agarraderas: el ancho de la pose sigue a la apertura del aparato
        float apertura = Dispositivo != null ? Dispositivo.Apertura : 0f;
        if (anim != null)
        {
            if (sosteniendo || peso > 0.02f)
            {
                float s = apertura * apertura * (3f - 2f * apertura);
                // centro de cada agarradera: 0.12 m del borde del corte (modelo de 1 m), que se aleja 0.2545 al abrir
                anim.anchoCamaraEnManos = escala * 2f * (0.2545f * s + 0.12f) - 0.1f;
            }
            else anim.anchoCamaraEnManos = anchoOriginal;
        }
        if (!visible) return;

        tAparicion += Time.deltaTime;
        float crecer = Mathf.Clamp01((peso - 0.05f) / 0.55f);
        float pop = sosteniendo ? 1f + 0.16f * Mathf.Exp(-tAparicion * 6f) * Mathf.Sin(tAparicion * 18f) : 1f;
        float e = escala * crecer * crecer * (3f - 2f * crecer) * pop;

        Vector3 manos = manoI != null && manoD != null
            ? (manoI.position + manoD.position) * 0.5f
            : transform.TransformPoint(new Vector3(0f, 1.0f, 0.3f));
        Vector3 frente = anim != null ? anim.PuntoCamaraMundo - Vector3.up * bajar : manos;
        float subir = Mathf.Clamp01(peso);
        Vector3 centro = Vector3.Lerp(manos, frente, subir * subir * (3f - 2f * subir));
        centro -= transform.forward * (acercar * subir);   // las manos lo toman por detrás
        // la pantalla mira al personaje y se inclina hacia su cara
        Quaternion rot = pantallaEnMasZ
            ? transform.rotation * Quaternion.Euler(-inclinacion * subir, 180f, 0f) * rotBase
            : transform.rotation * Quaternion.Euler(inclinacion * subir, 0f, 0f) * rotBase;

        instancia.transform.localScale = Vector3.one * Mathf.Max(0.0001f, e);
        instancia.transform.rotation = rot;
        instancia.transform.position = centro - (instancia.transform.TransformPoint(centroLocal) - instancia.transform.position);
    }
}

// Épica E12 · Aeropedia: el aparato en 3D (va en la raíz del prefab Aeropedia, lo arma AeropediaBuilder).
// El modelo (ArteFuente/Aeropedia/aeropedia_blender.py) trae cuatro piezas:
//   TapaIzquierda / TapaDerecha  las agarraderas: su origen está en el borde del corte. Abierta = donde vienen en el
//                                FBX; cerrada = ese borde en x = 0 (las dos se juntan en el centro).
//   Vidrio                       la placa de vidrio del centro: se estira en X desde el centro al abrir.
//   Pantalla                     el rectángulo de adelante del vidrio: muestra la cara del HelperBot (HelperBotCara).
// Al encender la pantalla: aparece la luz, el bot "carga" (ojos con puntitos) y sonríe. Al apagarla, guiña y se va.
// API: Abrir(), Cerrar(), Apertura (0..1), PantallaEncendida, Expresar(...).
using UnityEngine;

public class AeropediaDispositivo : MonoBehaviour
{
    [HideInInspector] public int versionModelo;   // AeropediaBuilder rearma el prefab si es de un modelo anterior

    [Header("Piezas (las asigna AeropediaBuilder)")]
    public Transform tapaIzquierda, tapaDerecha, vidrio;
    public Renderer pantalla;
    [Tooltip("Ancho / alto de la pantalla (lo calcula el script de Blender)")]
    public float aspectoPantalla = 1.233f;

    [Header("Movimiento")]
    public float duracionAbrir = 0.45f;
    public float duracionEncender = 0.35f;
    [Tooltip("Segundos que el bot 'carga' antes de sonreír")]
    public float duracionCarga = 0.75f;

    /// <summary>0 = cerrada (agarraderas juntas), 1 = abierta (vidrio entero).</summary>
    public float Apertura { get; private set; }
    public bool Abierta => abrir;
    /// <summary>true cuando la pantalla ya cargó y la cara sonrió (la ventana de la Aeropedia puede aparecer).</summary>
    public bool Lista => abrir && Apertura >= 0.999f && luz >= 0.999f && Time.time >= finCarga;
    /// <summary>Centro de la pantalla en el mundo y su tamaño (para que la ventana salga de ahí).</summary>
    public Vector3 CentroPantalla => pantalla != null ? pantalla.transform.position : transform.position;
    /// <summary>Alto de la pantalla en metros (con la escala actual del aparato).</summary>
    public float AltoPantallaMundo => altoPantallaLocal * (pantalla != null ? pantalla.transform.lossyScale.y : 1f);
    /// <summary>Ancho de la pantalla abierta en metros (con la escala actual del aparato).</summary>
    public float AnchoPantallaMundo => AltoPantallaMundo * aspectoPantalla;
    float altoPantallaLocal = 0.38f;
    /// <summary>Escala con la que se sostiene al final (la pone AeropediaEnManos); 0 = la actual.</summary>
    [System.NonSerialized] public float escalaFinal;
    /// <summary>Alto de la pantalla cuando ya terminó de crecer (la vista se coloca con este, no salta mientras crece).</summary>
    public float AltoPantallaFinal => escalaFinal > 0f ? AltoPantallaMundo / Mathf.Max(1e-4f, transform.lossyScale.y) * escalaFinal : AltoPantallaMundo;
    /// <summary>Hacia dónde mira la pantalla en el mundo (sale de la normal de su malla, no de un eje supuesto).</summary>
    public Vector3 NormalPantalla => pantalla != null ? pantalla.transform.TransformDirection(normalLocal).normalized : transform.forward;
    /// <summary>"Arriba" de la pantalla en el mundo (perpendicular a su normal).</summary>
    public Vector3 ArribaPantalla
    {
        get
        {
            var n = NormalPantalla;
            var a = Vector3.ProjectOnPlane(pantalla != null ? pantalla.transform.up : transform.up, n);
            return a.sqrMagnitude > 1e-6f ? a.normalized : Vector3.up;
        }
    }
    Vector3 normalLocal = Vector3.forward;

    HelperBotCara cara;
    Material matPantalla;
    Vector3 izqAbierta, derAbierta, escalaVidrio, escalaPantalla;
    bool abrir;
    float luz, finCarga, parpadeo, siguienteParpadeo, finParpadeo, finExpresion;
    bool cargando;
    Vector2 mirada;

    void Awake()
    {
        if (tapaIzquierda != null) izqAbierta = tapaIzquierda.localPosition;
        if (tapaDerecha != null) derAbierta = tapaDerecha.localPosition;
        if (vidrio != null) escalaVidrio = vidrio.localScale;
        if (pantalla != null)
        {
            escalaPantalla = pantalla.transform.localScale;
            var mf = pantalla.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                altoPantallaLocal = mf.sharedMesh.bounds.size.y;
                // la normal de la cara visible de la pantalla (Unlit solo se ve por delante)
                var ns = mf.sharedMesh.normals;
                if (ns != null && ns.Length > 0) { var n = Vector3.zero; foreach (var v in ns) n += v; if (n.sqrMagnitude > 1e-6f) normalLocal = n.normalized; }
            }
        }
        cara = new HelperBotCara(96, aspectoPantalla);
        if (pantalla != null)
        {
            matPantalla = pantalla.material;
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit != null && matPantalla.shader != unlit) matPantalla.shader = unlit;
            matPantalla.SetTexture("_BaseMap", cara.Textura);
            matPantalla.SetTexture("_MainTex", cara.Textura);
            pantalla.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        cara.CambiarExpresion(ExpresionBot.Neutral);
        Poner(0f);
    }

    void OnDestroy()
    {
        if (cara != null && cara.Textura != null) Destroy(cara.Textura);
        if (matPantalla != null) Destroy(matPantalla);
    }

    public void Abrir() { if (!abrir) { abrir = true; cargando = false; } }

    public void Cerrar()
    {
        if (!abrir) return;
        abrir = false;
        Expresar(ExpresionBot.Guino, 0.6f);          // se despide al apagarse
    }

    /// <summary>Cerrada al instante (al guardarla del todo).</summary>
    public void Reiniciar() { abrir = false; cargando = false; Apertura = 0f; luz = 0f; Poner(0f); }

    public void Expresar(ExpresionBot e, float segundos = 2f)
    {
        cara.CambiarExpresion(e);
        finExpresion = Time.time + segundos;
    }

    void Update()
    {
        float dt = Time.deltaTime, t = Time.time;

        // primero se abre, después se enciende la pantalla; al cerrar, al revés
        bool apagando = !abrir;
        if (abrir) Apertura = Mathf.MoveTowards(Apertura, 1f, dt / duracionAbrir);
        else if (luz <= 0.001f) Apertura = Mathf.MoveTowards(Apertura, 0f, dt / duracionAbrir);
        float luzObjetivo = abrir && Apertura > 0.85f ? 1f : 0f;
        float antes = luz;
        luz = Mathf.MoveTowards(luz, luzObjetivo, dt / (apagando ? duracionEncender * 0.6f : duracionEncender));

        // al encender: "cargando" (puntitos) y luego la sonrisa
        if (antes < 0.5f && luz >= 0.5f && abrir)
        {
            cargando = true;
            finCarga = t + duracionCarga;
            cara.CambiarExpresion(ExpresionBot.Pensando);
            finExpresion = finCarga;
        }
        if (cargando && t >= finCarga)
        {
            cargando = false;
            Expresar(ExpresionBot.Feliz, 1.6f);
        }
        if (!cargando && t >= finExpresion && cara.Expresion != ExpresionBot.Neutral && abrir) cara.CambiarExpresion(ExpresionBot.Neutral);

        Poner(Apertura);

        if (matPantalla != null)
        {
            // apagada: vidrio oscuro; encendida: la cara con un parpadeo de "encendido"
            float chispa = luz > 0f && luz < 1f ? Mathf.Lerp(0.6f, 1f, Mathf.PerlinNoise(t * 30f, 0.3f)) : 1f;
            float b = luz * chispa;
            matPantalla.SetColor("_BaseColor", Color.Lerp(new Color(0.02f, 0.08f, 0.12f), Color.white, b));
        }

        if (luz > 0.01f)
        {
            if (t >= siguienteParpadeo) { finParpadeo = t + 0.13f; siguienteParpadeo = t + Random.Range(2f, 5f); }
            parpadeo = t < finParpadeo ? 1f - Mathf.Abs((finParpadeo - t) / 0.13f * 2f - 1f) : 0f;
            // mientras carga, los ojos miran de un lado a otro; luego miran al jugador (hacia arriba)
            var objetivo = cargando ? new Vector2(Mathf.Sin(t * 5f), 0.2f) : new Vector2(0f, 0.35f);
            mirada = Vector2.Lerp(mirada, objetivo, 1f - Mathf.Exp(-8f * dt));
            cara.Actualizar(dt, parpadeo, mirada, t);
        }
    }

    void Poner(float a)
    {
        float s = a * a * (3f - 2f * a);
        if (tapaIzquierda != null) tapaIzquierda.localPosition = new Vector3(izqAbierta.x * s, izqAbierta.y, izqAbierta.z);
        if (tapaDerecha != null) tapaDerecha.localPosition = new Vector3(derAbierta.x * s, derAbierta.y, derAbierta.z);
        float sx = Mathf.Max(0.0001f, s);
        if (vidrio != null)
        {
            vidrio.localScale = new Vector3(escalaVidrio.x * sx, escalaVidrio.y, escalaVidrio.z);
            vidrio.gameObject.SetActive(s > 0.01f);
        }
        if (pantalla != null)
        {
            pantalla.transform.localScale = new Vector3(escalaPantalla.x * sx, escalaPantalla.y, escalaPantalla.z);
            pantalla.gameObject.SetActive(s > 0.01f);
        }
    }
}

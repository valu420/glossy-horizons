// Épica E12 · Aeropedia: el carrusel de pantallas del mariposario (LookFrutiger.MariposarioCarrusel) como momento.
// No se edita la escena: al cargarse una escena se busca "Carrusel_Imagenes" y se le agrega este componente.
// Al hacer clic en una de sus pantallas (o apuntarle con el cursor bloqueado) se guardan en la Aeropedia los registros de
// todas sus imágenes (entradas "carrusel_Carrusel_01..10"); primero la pantalla en la que se hizo clic.
// Cerca del carrusel, AeropediaHUD muestra la pista "¡Mira el carrusel de mariposas!".
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class CarruselAeropedia : MonoBehaviour
{
    public const string Prefijo = "carrusel_";
    /// <summary>Entrada del momento: fotografiar el carrusel también guarda todas sus imágenes (MomentoFoto.Registrar).</summary>
    public const string IdMomento = "momento_carrusel";
    const float DistanciaClic = 70f, DistanciaPista = 14f;

    static CarruselAeropedia actual;
    readonly List<(Renderer r, string id)> pantallas = new List<(Renderer, string)>();
    float radio = 5.6f, yMin, yMax = 2.7f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar()
    {
        SceneManager.sceneLoaded -= AlCargar;
        SceneManager.sceneLoaded += AlCargar;
        Buscar();
    }

    static void AlCargar(Scene s, LoadSceneMode m) => Buscar();

    static void Buscar()
    {
        var go = GameObject.Find("Carrusel_Imagenes");
        if (go != null && go.GetComponent<CarruselAeropedia>() == null) go.AddComponent<CarruselAeropedia>();
    }

    void Awake()
    {
        actual = this;
        // pantallas (Pantalla_01..) y el tamaño del anillo, en el espacio local del carrusel (que gira)
        bool hay = false; Bounds b = default;
        foreach (var mf in GetComponentsInChildren<MeshFilter>())
        {
            if (!mf.name.StartsWith("Pantalla_") || mf.sharedMesh == null) continue;
            var r = mf.GetComponent<Renderer>();
            if (r == null) continue;
            pantallas.Add((r, Prefijo + "Carrusel_" + mf.name.Substring("Pantalla_".Length)));
            foreach (var v in mf.sharedMesh.vertices)
            {
                var p = transform.InverseTransformPoint(mf.transform.TransformPoint(v));
                if (!hay) { b = new Bounds(p, Vector3.zero); hay = true; } else b.Encapsulate(p);
            }
        }
        if (hay) { radio = Mathf.Max(b.extents.x, b.extents.z); yMin = b.min.y; yMax = b.max.y; }
    }

    void OnDestroy() { if (actual == this) actual = null; }

    /// <summary>true si quedan imágenes del carrusel por guardar.</summary>
    public bool Pendiente
    {
        get
        {
            foreach (var (_, id) in pantallas)
                if (RegistroAeropedia.Entrada(id) != null && !RegistroAeropedia.Tiene(id)) return true;
            return false;
        }
    }

    /// <summary>Para la pista del HUD: el jugador está cerca del carrusel y aún no guarda sus imágenes.</summary>
    public static bool Cerca(Vector3 jugador)
    {
        if (actual == null) return false;
        var c = actual.transform.position; c.y = jugador.y;
        return Vector3.Distance(c, jugador) < actual.radio + DistanciaPista && actual.Pendiente;
    }

    void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
        if (AeropediaHUD.EnUso || ModoCamaraHUD.EnUso) return;
        bool bloqueado = Cursor.lockState == CursorLockMode.Locked;
        if (!bloqueado && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        var cam = Camera.main;
        if (cam == null) return;
        Vector2 punto = bloqueado ? new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) : mouse.position.ReadValue();
        if (!Tocar(cam.ScreenPointToRay(punto), out Vector3 golpe)) return;

        // la pantalla tocada primero, después las demás
        string tocada = null; float mejor = float.MaxValue;
        foreach (var (r, id) in pantallas)
        {
            float d = (r.bounds.center - golpe).sqrMagnitude;
            if (d < mejor) { mejor = d; tocada = id; }
        }
        GuardarTodas(tocada);
    }

    /// <summary>Guarda todas las imágenes del carrusel que falten (primero "primera", si se da). Devuelve cuántas.</summary>
    public static int GuardarTodas(string primera = null)
    {
        if (actual == null) return 0;
        int nuevas = primera != null && Guardar(primera) ? 1 : 0;
        foreach (var (_, id) in actual.pantallas) if (id != primera && Guardar(id)) nuevas++;
        if (nuevas > 0) Debug.Log("[Aeropedia] Carrusel: " + nuevas + " imágenes guardadas.");
        return nuevas;
    }

    static bool Guardar(string id)
    {
        var e = RegistroAeropedia.Entrada(id);
        if (e == null || RegistroAeropedia.Tiene(id)) return false;
        return RegistroAeropedia.Registrar(e.id, e.zona, e.titulo, e.Ficha, e.imagen, "info");
    }

    /// <summary>Choque del rayo con el anillo (cilindro) en el espacio local del carrusel.</summary>
    bool Tocar(Ray rayo, out Vector3 golpe)
    {
        golpe = default;
        Vector3 o = transform.InverseTransformPoint(rayo.origin), d = transform.InverseTransformDirection(rayo.direction);
        float a = d.x * d.x + d.z * d.z;
        if (a < 1e-6f) return false;
        float bq = 2f * (o.x * d.x + o.z * d.z), c = o.x * o.x + o.z * o.z - radio * radio;
        float disc = bq * bq - 4f * a * c;
        if (disc < 0f) return false;
        float raiz = Mathf.Sqrt(disc);
        foreach (float t in new[] { (-bq - raiz) / (2f * a), (-bq + raiz) / (2f * a) })
        {
            if (t <= 0f) continue;
            var p = o + d * t;
            if (p.y < yMin || p.y > yMax) continue;
            golpe = transform.TransformPoint(p);
            if (Vector3.Distance(rayo.origin, golpe) > DistanciaClic) return false;
            return true;
        }
        return false;
    }
}

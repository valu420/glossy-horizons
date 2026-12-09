// La flecha lima del tutorial ("Ve al lobby…"), para guiar al jugador a otro lugar fuera de la intro.
// Misma flecha, mismo rebote y la distancia en metros encima. Desaparece al llegar (o al cambiar de escena).
//   FlechaGuia.Mostrar(portal, 3f);   // flota 3 m sobre el portal
using UnityEngine;
using UnityEngine.UI;

public class FlechaGuia : MonoBehaviour
{
    Transform meta; float altura, llegada;
    RectTransform lienzo, marcador; CanvasGroup grupo; Text distancia;
    Sprite flecha;
    bool llego;

    /// <summary>Guía al jugador hasta <paramref name="destino"/>. Reemplaza a la flecha anterior, si había.</summary>
    public static FlechaGuia Mostrar(Transform destino, float altura = 3f, float llegada = 3f)
    {
        if (destino == null) return null;
        foreach (var vieja in FindObjectsByType<FlechaGuia>(FindObjectsSortMode.None)) Destroy(vieja.gameObject);
        var f = new GameObject("FlechaGuia", typeof(RectTransform)).AddComponent<FlechaGuia>();
        f.meta = destino; f.altura = altura; f.llegada = llegada;
        return f;
    }

    void Awake()
    {
        var canvas = gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 55;
        var esc = gameObject.AddComponent<CanvasScaler>();
        esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; esc.referenceResolution = new Vector2(1920f, 1080f); esc.matchWidthOrHeight = 0.5f;
        lienzo = (RectTransform)transform;

        marcador = new GameObject("Marcador", typeof(RectTransform)).GetComponent<RectTransform>();
        marcador.SetParent(lienzo, false);
        marcador.anchorMin = marcador.anchorMax = Vector2.zero; marcador.pivot = new Vector2(0.5f, 0f); marcador.sizeDelta = new Vector2(64f, 64f);
        grupo = marcador.gameObject.AddComponent<CanvasGroup>(); grupo.alpha = 0f;
        flecha = IntroJuego.CrearFlecha(96);
        var im = marcador.gameObject.AddComponent<Image>(); im.sprite = flecha; im.raycastTarget = false;

        var d = new GameObject("Distancia", typeof(RectTransform)).GetComponent<RectTransform>();
        d.SetParent(marcador, false);
        d.anchorMin = d.anchorMax = new Vector2(0.5f, 1f); d.pivot = new Vector2(0.5f, 0f); d.anchoredPosition = new Vector2(0f, 4f); d.sizeDelta = new Vector2(200f, 36f);
        distancia = d.gameObject.AddComponent<Text>();
        distancia.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); distancia.fontSize = 26; distancia.fontStyle = FontStyle.Bold;
        distancia.alignment = TextAnchor.MiddleCenter; distancia.color = Color.white; distancia.raycastTarget = false;
        var c = new Color(0f, 0.2f, 0.4f, 0.9f);
        var s = d.gameObject.AddComponent<Shadow>(); s.effectColor = c; s.effectDistance = new Vector2(2f, -3f);
        var o = d.gameObject.AddComponent<Outline>(); o.effectColor = new Color(c.r, c.g, c.b, c.a * 0.5f); o.effectDistance = new Vector2(1.5f, -1.5f);
    }

    void OnDestroy() { if (flecha != null) { Destroy(flecha.texture); Destroy(flecha); } }

    void LateUpdate()
    {
        var cam = Camera.main;
        var jugador = FindAnyObjectByType<ControladorJugador>();
        if (meta == null || cam == null || jugador == null) { Destroy(gameObject); return; }

        Vector3 rel = meta.position - jugador.transform.position; rel.y = 0f;
        if (rel.magnitude < llegada) llego = true;
        // se ve mientras no se esté viendo una pantalla y hasta llegar
        bool ver = !llego && !PantallaGaleria.AlgunaAbierta;
        Vector3 s = cam.WorldToScreenPoint(meta.position + Vector3.up * altura);
        if (s.z < 0.5f) ver = false;
        grupo.alpha = Mathf.MoveTowards(grupo.alpha, ver ? 1f : 0f, Time.deltaTime * 4f);
        if (llego && grupo.alpha <= 0f) { Destroy(gameObject); return; }
        if (!ver) return;

        float escala = lienzo.rect.width / Mathf.Max(1f, Screen.width);
        Vector2 p = new Vector2(s.x, s.y) * escala;
        p.x = Mathf.Clamp(p.x, 60f, lienzo.rect.width - 60f);
        p.y = Mathf.Clamp(p.y, 80f, lienzo.rect.height - 140f);
        marcador.anchoredPosition = p + Vector2.up * (8f * Mathf.Sin(Time.time * 4f));
        distancia.text = Mathf.RoundToInt(Vector3.Distance(jugador.transform.position, meta.position)) + " m";
    }
}

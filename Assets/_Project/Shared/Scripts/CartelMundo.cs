// Cartel con texto en el mundo, con el mismo estilo de la interfaz del juego (ventanas Vista de la enciclopedia y
// del HUD): barra azul oscura con un orbe de vidrio y el título en blanco, cuerpo blanco con una ilustración, el
// subtítulo en azul marino y, si se quiere, una fila de orbes de colores. Va centrado en este objeto, mirando hacia -Z.
// Si no tiene los sprites, hace una placa simple de vidrio celeste. Con "imagen" muestra un cartel ya dibujado.
using UnityEngine;
using UnityEngine.UI;

public class CartelMundo : MonoBehaviour
{
    public string titulo = "Zona de capullos";
    [TextArea] public string subtitulo = "";
    public Vector2 tamano = new Vector2(1.6f, 0.5f);          // metros
    [Tooltip("Cartel ya dibujado: se muestra entero y no se arma nada más.")]
    public Texture2D imagen;
    [Header("Estilo del juego (sprites de las ventanas Vista)")]
    public Sprite barra, cliente, orbe;
    public Texture2D ilustracion;
    public Color[] puntos = new Color[0];
    [Tooltip("Solo el texto (blanco con contorno azul marino), sin placa: para escribir sobre un modelo 3D.")]
    public bool soloTexto;

    static readonly Color Marino = new Color(0.05f, 0.17f, 0.38f);
    Font fuente;

    void Start()
    {
        fuente = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Tahoma", "Arial" }, 32);
        const float Px = 400f;
        var go = new GameObject("Cartel", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        ((RectTransform)go.transform).sizeDelta = tamano * Px;
        go.transform.localScale = Vector3.one / Px;

        if (imagen != null)
        {
            var ri = Raw("Imagen", go.transform, imagen);
            Estirar(ri.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return;
        }
        if (soloTexto) { SoloTexto(go.transform); return; }
        if (barra != null && cliente != null) { EstiloJuego(go.transform); return; }

        // placa simple de vidrio celeste
        Estirar(Img("Borde", go.transform, null, Color.white).rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Estirar(Img("Fondo", go.transform, null, new Color(0.78f, 0.93f, 1f)).rectTransform, Vector2.zero, Vector2.one, Vector2.one * 8f, -Vector2.one * 8f);
        bool conSub = !string.IsNullOrEmpty(subtitulo);
        var t = Txt("Titulo", go.transform, titulo, Mathf.RoundToInt(tamano.y * Px * (conSub ? 0.36f : 0.5f)), Marino, TextAnchor.MiddleCenter, FontStyle.Bold);
        Estirar(t.rectTransform, new Vector2(0f, conSub ? 0.42f : 0f), Vector2.one, new Vector2(16f, 0f), new Vector2(-16f, 0f));
        if (conSub)
        {
            var s = Txt("Subtitulo", go.transform, subtitulo, Mathf.RoundToInt(tamano.y * Px * 0.2f), Marino, TextAnchor.MiddleCenter, FontStyle.Italic);
            Estirar(s.rectTransform, new Vector2(0f, 0.05f), new Vector2(1f, 0.45f), new Vector2(16f, 0f), new Vector2(-16f, 0f));
        }
    }

    void SoloTexto(Transform raiz)
    {
        float alto = ((RectTransform)raiz).sizeDelta.y;
        bool conSub = !string.IsNullOrEmpty(subtitulo);
        bool unaLinea = !titulo.Contains("\n");
        var t = Txt("Titulo", raiz, titulo, Mathf.RoundToInt(alto * (unaLinea ? 0.36f : 0.2f)), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        t.lineSpacing = 0.9f;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        Estirar(t.rectTransform, new Vector2(0f, conSub ? 0.36f : 0f), Vector2.one, Vector2.zero, Vector2.zero);
        // contorno grueso azul marino + sombra suave: se lee sobre el cielo, el pasto o el vidrio
        var o = t.gameObject.AddComponent<Outline>(); o.effectColor = Marino; o.effectDistance = new Vector2(5f, -5f);
        var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0.08f, 0.2f, 0.55f); sh.effectDistance = new Vector2(8f, -9f);
        if (!conSub) return;
        var s = Txt("Subtitulo", raiz, subtitulo, Mathf.RoundToInt(alto * 0.13f), Color.white, TextAnchor.UpperCenter, FontStyle.Bold);
        s.horizontalOverflow = HorizontalWrapMode.Overflow;
        Estirar(s.rectTransform, Vector2.zero, new Vector2(1f, 0.34f), Vector2.zero, Vector2.zero);
        var so = s.gameObject.AddComponent<Outline>(); so.effectColor = Marino; so.effectDistance = new Vector2(3.5f, -3.5f);
    }

    void EstiloJuego(Transform raiz)
    {
        float alto = ((RectTransform)raiz).sizeDelta.y;
        var cuerpo = Img("Cuerpo", raiz, cliente, Color.white);
        Estirar(cuerpo.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // barra de título
        var b = Img("Barra", raiz, barra, Color.white);
        Estirar(b.rectTransform, new Vector2(0f, 0.7f), Vector2.one, new Vector2(8f, 0f), new Vector2(-8f, -8f));
        float altoBarra = alto * 0.3f - 8f;
        if (orbe != null)
        {
            var o = Img("Orbe", b.transform, orbe, new Color(0.45f, 0.95f, 1f));
            o.preserveAspect = true;
            Fijar(o.rectTransform, new Vector2(0f, 0.5f), new Vector2(altoBarra * 0.62f, 0f), Vector2.one * altoBarra * 0.72f);
        }
        var t = Txt("Titulo", b.transform, titulo, Mathf.RoundToInt(altoBarra * 0.58f), Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
        Estirar(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(altoBarra * 1.15f, 0f), new Vector2(-12f, 0f));
        var sombra = t.gameObject.AddComponent<Shadow>();
        sombra.effectColor = new Color(0f, 0.1f, 0.25f, 0.6f); sombra.effectDistance = new Vector2(2f, -2f);
        var filo = Img("Filo", raiz, null, new Color(0.35f, 0.9f, 1f, 0.8f));
        Estirar(filo.rectTransform, new Vector2(0f, 0.7f), new Vector2(1f, 0.7f), new Vector2(12f, -4f), new Vector2(-12f, 0f));

        // ilustración a la izquierda
        float xTexto = 0.04f;
        if (ilustracion != null)
        {
            // el "encajar en el padre" usa el tamaño del padre: va dentro de su propio recuadro (si no, tapa el cartel)
            var hueco = new GameObject("Hueco_Ilustracion", typeof(RectTransform)).GetComponent<RectTransform>();
            hueco.SetParent(raiz, false);
            Estirar(hueco, new Vector2(0.02f, 0.04f), new Vector2(0.3f, 0.68f), Vector2.zero, Vector2.zero);
            var ri = Raw("Ilustracion", hueco, ilustracion);
            var fit = ri.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = ilustracion.width / (float)ilustracion.height;
            xTexto = 0.31f;
        }
        // subtítulo y orbes de colores
        bool conPuntos = puntos != null && puntos.Length > 0;
        var s = Txt("Subtitulo", raiz, subtitulo, Mathf.RoundToInt(alto * 0.12f), Marino, TextAnchor.MiddleLeft, FontStyle.Italic);
        Estirar(s.rectTransform, new Vector2(xTexto, conPuntos ? 0.36f : 0.06f), new Vector2(0.98f, 0.68f), Vector2.zero, Vector2.zero);
        if (conPuntos && orbe != null)
        {
            float d = alto * 0.16f;
            for (int i = 0; i < puntos.Length; i++)
            {
                var o = Img("Punto", raiz, orbe, puntos[i]);
                o.preserveAspect = true;
                var rt = o.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(xTexto, 0.2f); rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(i * d * 1.25f, 0f); rt.sizeDelta = Vector2.one * d;
            }
        }
    }

    // ------------------------------------------------------------------ utilidades
    Image Img(string nombre, Transform padre, Sprite sp, Color c)
    {
        var i = new GameObject(nombre, typeof(RectTransform)).AddComponent<Image>();
        i.transform.SetParent(padre, false);
        i.sprite = sp; i.color = c; i.raycastTarget = false;
        if (sp != null && sp.border != Vector4.zero) { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 0.5f; }
        return i;
    }

    RawImage Raw(string nombre, Transform padre, Texture t)
    {
        var r = new GameObject(nombre, typeof(RectTransform)).AddComponent<RawImage>();
        r.transform.SetParent(padre, false);
        r.texture = t; r.raycastTarget = false;
        return r;
    }

    Text Txt(string nombre, Transform padre, string contenido, int tam, Color c, TextAnchor ancla, FontStyle estilo)
    {
        var x = new GameObject(nombre, typeof(RectTransform)).AddComponent<Text>();
        x.transform.SetParent(padre, false);
        x.font = fuente; x.text = contenido; x.fontSize = tam; x.fontStyle = estilo; x.alignment = ancla; x.color = c;
        x.raycastTarget = false; x.horizontalOverflow = HorizontalWrapMode.Wrap; x.verticalOverflow = VerticalWrapMode.Overflow;
        return x;
    }

    static void Fijar(RectTransform rt, Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        rt.anchorMin = rt.anchorMax = ancla; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = tam;
    }

    static void Estirar(RectTransform rt, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
    {
        rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = offMin; rt.offsetMax = offMax;
    }
}

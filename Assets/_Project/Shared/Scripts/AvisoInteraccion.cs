// Aviso flotante de interacción ("E  Ver"), el mismo de los kioscos del lobby (PantallaGaleria): esfera de vidrio
// aqua con su aro de luz y la tecla E, y al lado la palabra en blanco con contorno azul marino.
// Crear() lo arma como canvas en el mundo (hijo de "padre"); quien lo use lo hace mirar a la cámara y lo muestra.
using UnityEngine;
using UnityEngine.UI;

public static class AvisoInteraccion
{
    static readonly Color Aqua = new Color(0.55f, 0.9f, 1f);
    static readonly Color AzulMarino = new Color(0.07f, 0.25f, 0.53f);
    static Font fuente;

    public static (Transform raiz, CanvasGroup grupo) Crear(Transform padre, Sprite orbe, Sprite brillo, string palabra = "Ver")
        => Crear(padre, orbe, brillo, palabra, Aqua, AzulMarino);

    /// <summary>El mismo aviso con otro color (la esfera se tiñe con "tinte" y el texto lleva contorno "contorno").</summary>
    public static (Transform raiz, CanvasGroup grupo) Crear(Transform padre, Sprite orbe, Sprite brillo, string palabra, Color tinte, Color contorno)
    {
        if (fuente == null) fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var go = new GameObject("Aviso_" + palabra, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        ((RectTransform)go.transform).sizeDelta = new Vector2(280f, 110f);
        go.transform.localScale = Vector3.one * 0.0032f;          // ~0.9 m de ancho
        var grupo = go.AddComponent<CanvasGroup>();
        grupo.alpha = 0f; grupo.blocksRaycasts = false; grupo.interactable = false;

        var tecla = Img("Tecla", go.transform, orbe, tinte);
        Colocar(tecla.rectTransform, new Vector2(-62f, 0f), new Vector2(96f, 96f));
        if (brillo != null)
        {
            var b = Img("Brillo", tecla.transform, brillo, new Color(1f, 1f, 1f, 0.9f));
            Colocar(b.rectTransform, Vector2.zero, new Vector2(104f, 104f));
        }
        var e = Txt("E", tecla.transform, "E", 50, contorno);
        Colocar(e.rectTransform, Vector2.zero, new Vector2(96f, 96f));
        e.alignment = TextAnchor.MiddleCenter;
        var t = Txt("Palabra", go.transform, palabra, 50, contorno);
        Colocar(t.rectTransform, new Vector2(72f, 0f), new Vector2(150f, 80f));
        t.alignment = TextAnchor.MiddleLeft;
        go.SetActive(false);
        return (go.transform, grupo);
    }

    static Image Img(string nombre, Transform padre, Sprite sp, Color color)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var img = go.AddComponent<Image>();
        img.sprite = sp; img.color = color; img.preserveAspect = true; img.raycastTarget = false;
        return img;
    }

    static Text Txt(string nombre, Transform padre, string contenido, int tamano, Color contorno)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var t = go.AddComponent<Text>();
        t.text = contenido; t.font = fuente; t.fontSize = tamano; t.color = Color.white;
        t.fontStyle = FontStyle.Bold; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Overflow;
        var o = go.AddComponent<Outline>();
        o.effectColor = contorno; o.effectDistance = new Vector2(2f, -2f);
        return t;
    }

    static void Colocar(RectTransform rt, Vector2 pos, Vector2 tam)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = tam;
    }
}

// Placa informativa del mariposario. Su pantalla es una "pantalla de bienvenida" estilo Frutiger: cielo con aurora y
// burbujas, la mariposa en 3D grande (la misma imagen del estudio de la enciclopedia), a la derecha su
// nombre grande, nombre científico, rareza y estrellas, y abajo una barra azul con "E  Ver". Si el jugador está
// delante flota el aviso "E  Ver" (el mismo de los kioscos, AvisoInteraccion); con E se abre la enciclopedia
// (Mariposapedia.cs). Si hay varias placas cerca, solo responde la más cercana.
// Este objeto va centrado sobre la cara de la pantalla, con +Z hacia adentro (lo coloca LookFrutiger.Mariposario).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MariposapediaPlaca : MonoBehaviour
{
    public DatosMariposapedia datos;
    public Vector2 tamano = new Vector2(1.7f, 1.06f);      // tamaño de la cara de la pantalla (m)
    public float distanciaAviso = 3.4f;

    static readonly List<MariposapediaPlaca> todas = new List<MariposapediaPlaca>();
    static readonly Color Marino = new Color(0.05f, 0.17f, 0.38f);
    Mariposapedia mp;
    Text tNombre, tCientifico, tRareza, tEstrellas, tEstado;
    Image insignia;
    CanvasGroup grupoAviso; Transform aviso;
    float avisoAlfa;
    int mostrada = -1;
    Transform jugador;
    Font fuente;

    void OnEnable() => todas.Add(this);
    void OnDisable() => todas.Remove(this);

    void Start()
    {
        fuente = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Tahoma", "Arial" }, 18);
        mp = Mariposapedia.Obtener(datos);
        CrearPantalla();
        (aviso, grupoAviso) = AvisoInteraccion.Crear(transform, datos.orbe, datos.brillo, "Ver");
    }

    Transform Jugador()
    {
        if (jugador == null) { var c = FindAnyObjectByType<ControladorJugador>(); if (c != null) jugador = c.transform; }
        return jugador;
    }

    float Distancia()
    {
        var j = Jugador();
        if (j == null) return float.MaxValue;
        var rel = j.position - transform.position;
        var frente = -transform.forward;                                   // la pantalla mira hacia -Z
        float delante = Vector3.Dot(new Vector3(rel.x, 0f, rel.z), new Vector3(frente.x, 0f, frente.z).normalized);
        float d = new Vector2(rel.x, rel.z).magnitude;
        return delante > 0.2f ? d : float.MaxValue;
    }

    void Update()
    {
        if (mp == null) return;
        float d = Distancia();
        var j = Jugador();
        if (j != null && (j.position - transform.position).sqrMagnitude < 35f * 35f) mp.Mantener();

        // la ficha de la especie que está mostrando el estudio
        if (datos != null && datos.especies.Length > 0 && tNombre != null && mp.EspecieActual != mostrada)
        {
            mostrada = mp.EspecieActual;
            var e = datos.especies[Mathf.Clamp(mostrada, 0, datos.especies.Length - 1)];
            tNombre.text = e.nombre; tCientifico.text = e.cientifico; tRareza.text = e.rareza; insignia.color = e.colorRareza;
            tEstrellas.text = new string('★', e.estrellas) + new string('☆', Mathf.Max(0, 4 - e.estrellas));
            tEstado.text = $"{datos.especies.Length} especies     •     {e.rareza.Substring(0, 1)}{e.rareza.Substring(1).ToLower()}     •     Glossy Horizons";
        }

        // solo la placa más cercana (y de frente) responde
        bool soyLaMasCercana = d < distanciaAviso;
        if (soyLaMasCercana)
            foreach (var p in todas) if (p != this && p.Distancia() < d) { soyLaMasCercana = false; break; }
        bool mostrar = soyLaMasCercana && !mp.Abierta;
        avisoAlfa = Mathf.MoveTowards(avisoAlfa, mostrar ? 1f : 0f, Time.deltaTime * 5f);
        var k = Keyboard.current;
        if (mostrar && k != null && k.eKey.wasPressedThisFrame && !AeropediaHUD.EnUso) mp.Abrir(mp.EspecieActual);
    }

    void LateUpdate()
    {
        if (aviso == null) return;
        grupoAviso.alpha = avisoAlfa;
        aviso.gameObject.SetActive(avisoAlfa > 0.001f);
        var c = Camera.main;
        if (c == null || avisoAlfa <= 0.001f) return;
        aviso.position = transform.position + Vector3.up * (tamano.y * 0.5f + 0.45f) + Vector3.up * 0.04f * Mathf.Sin(Time.time * 2.2f);
        aviso.rotation = Quaternion.LookRotation(aviso.position - c.transform.position, Vector3.up);
    }

    // ------------------------------------------------------------------ pantalla en el mundo
    // Versión resumida de la ventana de la enciclopedia (mismos sprites y colores): marco de vidrio Aero con el
    // título, barra azul con "E  Ver ficha completa", el visor con la mariposa a la izquierda, el panel de detalles
    // a la derecha (franja celeste con nombre y nombre científico, rareza y estrellas) y la barra de estado abajo.
    void CrearPantalla()
    {
        var go = new GameObject("Pantalla_Enciclopedia", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var rt = (RectTransform)go.transform;
        const float Px = 600f;
        rt.sizeDelta = tamano * Px;
        go.transform.localScale = Vector3.one / Px;
        go.transform.localPosition = new Vector3(0f, 0f, -0.002f);

        // marco de vidrio y título (como la ventana)
        var ventana = Img("Ventana", go.transform, datos.ventana, Color.white);
        Estirar(ventana.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var icono = Img("Icono", ventana.transform, datos.orbe, new Color(0.45f, 0.95f, 1f));
        Fijar(icono.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -34f), new Vector2(42f, 42f));
        var titulo = Txt("Titulo", ventana.transform, "Enciclopedia del mariposario", 36, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
        Estirar(titulo.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(74f, -62f), new Vector2(-20f, -6f));
        Sombra(titulo);

        // barra de herramientas: la tecla para abrir la ficha completa
        var barra = Img("Barra", ventana.transform, datos.barra, Color.white);
        Estirar(barra.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(14f, -128f), new Vector2(-14f, -68f));
        var tecla = Img("Tecla", barra.transform, datos.orbe, new Color(0.55f, 0.9f, 1f));
        Fijar(tecla.rectTransform, new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(48f, 48f));
        var e = Txt("E", tecla.transform, "E", 28, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        Estirar(e.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Contorno(e);
        var tb = Txt("Texto", barra.transform, "Ver ficha completa", 28, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
        Estirar(tb.rectTransform, Vector2.zero, Vector2.one, new Vector2(76f, 0f), new Vector2(-10f, 0f));
        Sombra(tb);

        // cuerpo: visor | detalles (mismas proporciones que la ventana, sin la lista)
        const float Arriba = -136f, Abajo = 64f;
        var visor = Img("Visor", ventana.transform, datos.cliente, Color.white);
        Estirar(visor.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(14f, Abajo), new Vector2(-6f, Arriba));
        var degrade = new GameObject("Fondo", typeof(RectTransform)).AddComponent<RawImage>();
        degrade.transform.SetParent(visor.transform, false);
        degrade.texture = Degradado(); degrade.raycastTarget = false;
        Estirar(degrade.rectTransform, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
        var hueco = new GameObject("Hueco_Modelo", typeof(RectTransform)).GetComponent<RectTransform>();
        hueco.SetParent(visor.transform, false);
        Estirar(hueco, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
        var img = new GameObject("Modelo3D", typeof(RectTransform)).AddComponent<RawImage>();
        img.transform.SetParent(hueco, false);
        img.texture = mp.Textura; img.raycastTarget = false;
        var fit = img.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = 1f;

        var det = Img("Detalles", ventana.transform, datos.cliente, Color.white);
        Estirar(det.rectTransform, new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(6f, Abajo), new Vector2(-14f, Arriba));
        var franja = Img("Franja", det.transform, datos.detalles, Color.white);
        Estirar(franja.rectTransform, new Vector2(0f, 0.5f), Vector2.one, new Vector2(4f, 0f), new Vector2(-4f, -4f));
        tNombre = Txt("Nombre", franja.transform, "", 46, Marino, TextAnchor.LowerLeft, FontStyle.Bold);
        Estirar(tNombre.rectTransform, new Vector2(0f, 0.36f), Vector2.one, new Vector2(22f, 0f), new Vector2(-12f, -10f));
        tCientifico = Txt("Cientifico", franja.transform, "", 28, new Color(0.13f, 0.32f, 0.58f), TextAnchor.UpperLeft, FontStyle.Italic);
        Estirar(tCientifico.rectTransform, Vector2.zero, new Vector2(1f, 0.34f), new Vector2(22f, 6f), new Vector2(-12f, 0f));
        insignia = Img("Rareza", det.transform, datos.boton, Color.white);
        Estirar(insignia.rectTransform, new Vector2(0f, 0.18f), new Vector2(0f, 0.42f), new Vector2(22f, 0f), new Vector2(262f, 0f));
        tRareza = Txt("Texto", insignia.transform, "", 30, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        Estirar(tRareza.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Sombra(tRareza);
        tEstrellas = Txt("Estrellas", det.transform, "", 42, new Color(1f, 0.6f, 0f), TextAnchor.MiddleLeft, FontStyle.Normal);
        Estirar(tEstrellas.rectTransform, new Vector2(0f, 0.15f), new Vector2(1f, 0.45f), new Vector2(278f, 0f), new Vector2(-8f, 0f));

        // barra de estado
        var estado = Img("Estado", ventana.transform, datos.detalles, Color.white);
        Estirar(estado.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(14f, 12f), new Vector2(-14f, 56f));
        tEstado = Txt("Texto", estado.transform, "", 24, new Color(0.15f, 0.25f, 0.38f), TextAnchor.MiddleLeft, FontStyle.Normal);
        Estirar(tEstado.rectTransform, Vector2.zero, Vector2.one, new Vector2(16f, 0f), new Vector2(-16f, 0f));
    }

    static void Contorno(Text t)
    {
        var o = t.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0.07f, 0.25f, 0.53f); o.effectDistance = new Vector2(2.5f, -2.5f);
    }

    static Texture2D degradadoVisor;
    static Texture2D Degradado()
    {
        if (degradadoVisor != null) return degradadoVisor;
        var t = new Texture2D(2, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 128; y++)
        {
            float v = y / 127f;
            var c = Color.Lerp(new Color(0.72f, 0.88f, 0.98f), new Color(0.98f, 1f, 1f), Mathf.SmoothStep(0f, 1f, v));
            if (v < 0.22f) c = Color.Lerp(new Color(0.6f, 0.82f, 0.96f), c, v / 0.22f);
            t.SetPixel(0, y, c); t.SetPixel(1, y, c);
        }
        t.Apply();
        return degradadoVisor = t;
    }

    // ------------------------------------------------------------------ utilidades
    static Texture2D cieloCompartido;
    static Texture2D Cielo()
    {
        if (cieloCompartido != null) return cieloCompartido;
        const int W = 256, H = 160;
        var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var r = new System.Random(3);
        var burbujas = new List<(float x, float y, float rad)>();
        for (int i = 0; i < 14; i++) burbujas.Add(((float)r.NextDouble() * W, (float)r.NextDouble() * H, 2f + (float)r.NextDouble() * 7f));
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = x / (float)W, v = y / (float)H;
                var c = Color.Lerp(new Color(0.08f, 0.38f, 0.82f), new Color(0.62f, 0.9f, 1f), Mathf.SmoothStep(0f, 1f, v));
                // dos bandas de aurora
                float a1 = Mathf.Exp(-Mathf.Pow((v - 0.42f - 0.08f * Mathf.Sin(u * 6.3f)) / 0.07f, 2f));
                float a2 = Mathf.Exp(-Mathf.Pow((v - 0.3f - 0.06f * Mathf.Sin(u * 9f + 1.3f)) / 0.03f, 2f));
                c = Color.Lerp(c, new Color(0.7f, 1f, 0.95f), a1 * 0.45f + a2 * 0.6f);
                foreach (var (bx, by, br) in burbujas)
                {
                    float d = Mathf.Sqrt((x - bx) * (x - bx) + (y - by) * (y - by)) / br;
                    if (d < 1f) c = Color.Lerp(c, Color.white, 0.18f + (d > 0.8f ? 0.25f : 0f));
                }
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return cieloCompartido = t;
    }

    Image Img(string nombre, Transform padre, Sprite sprite, Color color)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var i = go.AddComponent<Image>();
        i.sprite = sprite; i.color = color; i.raycastTarget = false;
        if (sprite != null && sprite.border != Vector4.zero) { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 0.5f; }
        return i;
    }

    Text Txt(string nombre, Transform padre, string texto, int tam, Color color, TextAnchor ancla, FontStyle estilo)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var t = go.AddComponent<Text>();
        t.font = fuente; t.text = texto; t.fontSize = tam; t.color = color; t.alignment = ancla; t.fontStyle = estilo;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static void Sombra(Text t)
    {
        var s = t.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0.1f, 0.25f, 0.6f); s.effectDistance = new Vector2(2f, -2f);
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

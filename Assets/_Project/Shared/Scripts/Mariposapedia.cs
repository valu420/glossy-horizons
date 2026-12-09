// Mariposapedia: la enciclopedia del mariposario, con el aspecto de un programa de Windows Vista (como las
// enciclopedias y "zoopedias" de esa época): ventana de vidrio Aero, barra de herramientas azul, panel de especies a
// la izquierda, el modelo 3D de la mariposa al centro (se gira arrastrando y se acerca con la rueda) y el panel de
// detalles a la derecha con la ficha. Abajo, la barra de estado.
//   - Estudio: lejos de la isla (y = -800) hay una cámara que solo ve la capa 30 y dibuja la mariposa en una
//     RenderTexture con fondo transparente. Esa misma imagen se ve en las pantallas de las placas (MariposapediaPlaca).
//   - Sin abrir, va mostrando una especie distinta cada pocos segundos, girando sola.
//   - Abierta: el jugador se queda quieto, aparece el cursor; ‹ › o las flechas cambian de especie; E, Esc o la X cierran.
// Se crea sola la primera vez que una placa la pide (Mariposapedia.Obtener).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Mariposapedia : MonoBehaviour
{
    public static Mariposapedia Instancia { get; private set; }
    public const int Capa = 30;

    public bool Abierta { get; private set; }
    public RenderTexture Textura => rt;
    public int EspecieActual => actual;
    public DatosMariposapedia Datos => datos;

    DatosMariposapedia datos;
    // estudio
    Camera camEstudio; Transform pivote; GameObject modelo; RenderTexture rt;
    // vista inicial (la de la captura que gustó): vista de arriba con la cabeza hacia arriba, un poco ladeada, las alas
    // levantadas en V hacia la cámara. Con la ventana abierta, la tecla P escribe en la consola la vista actual.
    const float YawInicial = 340f, PitchInicial = -68f;
    float yaw = YawInicial, pitch = PitchInicial, zoom = 1f, yawObj = YawInicial, pitchObj = PitchInicial, zoomObj = 1f;
    float ultimoToque = -100f, relojCiclo, ultimoUso = -100f;
    bool girarSola = true;
    int cuadroApertura = -1;                       // la misma E que abre no debe cerrar
    int actual = -1;
    // interfaz
    Canvas canvas; CanvasGroup grupo; RectTransform ventanaRT;
    Text tNombre, tCientifico, tRareza, tEstrellas, tAlas, tEstela, tHabitat, tDescripcion, tEstado, tGirar;
    Image insignia;
    readonly List<(Image fondo, Text nombre)> filas = new List<(Image, Text)>();
    Font fuente;
    float animacion;
    // jugador
    ControladorJugador jugador; CamaraJugador camaraJugador; Canvas hud;

    static readonly Color Marino = new Color(0.06f, 0.18f, 0.38f);
    static readonly Color Gris = new Color(0.28f, 0.37f, 0.5f);

    public static Mariposapedia Obtener(DatosMariposapedia datos)
    {
        if (Instancia == null && datos != null)
        {
            var go = new GameObject("Mariposapedia");
            Instancia = go.AddComponent<Mariposapedia>();
            Instancia.datos = datos;
            Instancia.Preparar();
        }
        return Instancia;
    }

    /// <summary>Las placas la llaman mientras el jugador está cerca, para que el estudio siga dibujando.</summary>
    public void Mantener() => ultimoUso = Time.time;

    void OnDestroy() { if (Instancia == this) Instancia = null; if (rt != null) rt.Release(); if (rtFichas != null) rtFichas.Release(); }

    // ------------------------------------------------------------------ estudio 3D
    void Preparar()
    {
        fuente = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Tahoma", "Arial" }, 18);
        var estudio = new GameObject("Estudio_Mariposapedia").transform;
        estudio.SetParent(transform, false);
        estudio.position = new Vector3(0f, -800f, 0f);
        pivote = new GameObject("Pivote").transform;
        pivote.SetParent(estudio, false);

        rt = new RenderTexture(1024, 1024, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "RT_Mariposapedia" };
        var cgo = new GameObject("Camara_Estudio");
        cgo.transform.SetParent(estudio, false);
        camEstudio = cgo.AddComponent<Camera>();
        camEstudio.targetTexture = rt;
        camEstudio.clearFlags = CameraClearFlags.SolidColor;
        camEstudio.backgroundColor = new Color(0f, 0f, 0f, 0f);
        camEstudio.cullingMask = 1 << Capa;
        camEstudio.fieldOfView = 28f;
        camEstudio.nearClipPlane = 0.05f; camEstudio.farClipPlane = 20f;
        camEstudio.allowHDR = false;

        foreach (var (rot, fuerza) in new[] { (new Vector3(35f, -30f, 0f), 1.3f), (new Vector3(-20f, 150f, 0f), 0.6f) })
        {
            var l = new GameObject("Luz").AddComponent<Light>();
            l.transform.SetParent(estudio, false);
            l.type = LightType.Directional; l.intensity = fuerza; l.cullingMask = 1 << Capa;
            l.transform.rotation = Quaternion.Euler(rot);
            l.shadows = LightShadows.None;
        }
        // que ninguna otra cámara vea el estudio
        foreach (var c in Camera.allCameras) if (c != camEstudio) c.cullingMask &= ~(1 << Capa);

        CrearInterfaz();
        Seleccionar(0);
    }

    void MostrarEspecie(int i)
    {
        if (datos == null || datos.especies.Length == 0) return;
        i = (i % datos.especies.Length + datos.especies.Length) % datos.especies.Length;
        if (i == actual && modelo != null) return;
        actual = i;
        if (modelo != null) Destroy(modelo);
        var e = datos.especies[i];
        if (e.prefab == null) return;
        modelo = Instantiate(e.prefab, pivote, false);
        PrepararModelo(modelo, pivote);
    }

    // deja el modelo de una especie quieto y centrado en el pivote del estudio
    void PrepararModelo(GameObject modelo, Transform pivote)
    {
        modelo.transform.localPosition = Vector3.zero;
        modelo.transform.localRotation = Quaternion.identity;
        foreach (var t in modelo.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Capa;
        var vuelo = modelo.GetComponent<MariposaCristal>();
        if (vuelo != null) { vuelo.posada = true; vuelo.aleteo = 0.4f; vuelo.alaMinima = 24f; vuelo.amplitudAleteo = 42f; }   // alas siempre levantadas: se ve la forma
        var estela = modelo.GetComponent<EstelaMariposa>();
        if (estela != null) estela.enabled = false;
        var hijoEstela = modelo.transform.Find("Estela");
        if (hijoEstela != null) hijoEstela.gameObject.SetActive(false);
        // centrar el modelo en el pivote
        var rs = modelo.GetComponentsInChildren<Renderer>();
        if (rs.Length > 0)
        {
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            modelo.transform.position -= b.center - pivote.position;
        }
    }

    float registrarEn = -1f;                     // Aeropedia (HU-51): cuándo guardar la especie abierta (ya dibujada en el estudio)

    // ------------------------------------------------------------------ Aeropedia (HU-51, CA1)
    // Al usar el punto con E se registran todas las especies que se exhiben: un segundo estudio, apartado y sin que se
    // vea, dibuja cada especie que falta (una cada pocos cuadros) y la guarda en la Aeropedia con su ficha.
    Camera camFichas; Transform pivoteFichas; RenderTexture rtFichas; GameObject modeloFicha;
    readonly System.Collections.Generic.Queue<int> porFichar = new System.Collections.Generic.Queue<int>();
    int indiceFicha, cuadrosFicha;

    void FicharTodas()
    {
        if (datos == null) return;
        for (int i = 0; i < datos.especies.Length; i++)
            if (!RegistroAeropedia.Tiene("mariposa_" + datos.especies[i].nombre) && !porFichar.Contains(i)) porFichar.Enqueue(i);
    }

    void ProcesarFichas()
    {
        if (camFichas == null)
        {
            var raiz = new GameObject("Estudio_Fichas").transform;
            raiz.SetParent(pivote.parent, false);
            raiz.localPosition = new Vector3(40f, 0f, 0f);
            pivoteFichas = new GameObject("Pivote").transform;
            pivoteFichas.SetParent(raiz, false);
            rtFichas = new RenderTexture(768, 768, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "RT_Fichas" };
            var cgo = new GameObject("Camara_Fichas");
            cgo.transform.SetParent(raiz, false);
            cgo.transform.localPosition = new Vector3(0f, 0f, -1.75f);
            camFichas = cgo.AddComponent<Camera>();
            camFichas.targetTexture = rtFichas;
            camFichas.clearFlags = CameraClearFlags.SolidColor;
            camFichas.backgroundColor = new Color(0f, 0f, 0f, 0f);
            camFichas.cullingMask = 1 << Capa;
            camFichas.fieldOfView = 28f;
            camFichas.nearClipPlane = 0.05f; camFichas.farClipPlane = 20f;
            camFichas.allowHDR = false;
            camFichas.enabled = false;
        }
        if (modeloFicha == null)
        {
            while (porFichar.Count > 0)
            {
                int i = porFichar.Dequeue();
                var e = datos.especies[i];
                if (e.prefab == null || RegistroAeropedia.Tiene("mariposa_" + e.nombre)) continue;
                modeloFicha = Instantiate(e.prefab, pivoteFichas, false);
                PrepararModelo(modeloFicha, pivoteFichas);
                pivoteFichas.localRotation = Quaternion.Euler(PitchInicial, YawInicial, 0f);
                indiceFicha = i; cuadrosFicha = 0;
                camFichas.enabled = true;
                return;
            }
            camFichas.enabled = false;
            return;
        }
        if (++cuadrosFicha < 4) return;                     // que la pose de las alas ya esté puesta
        CatalogoAeropedia.RegistrarMariposa(datos.especies[indiceFicha], rtFichas);
        Destroy(modeloFicha); modeloFicha = null;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        bool dibujar = Abierta || Time.time - ultimoUso < 0.5f;
        if (camEstudio.enabled != dibujar) camEstudio.enabled = dibujar;
        if (porFichar.Count > 0 || modeloFicha != null) ProcesarFichas();
        if (Abierta && registrarEn > 0f && Time.unscaledTime >= registrarEn && datos != null && actual >= 0 && actual < datos.especies.Length)
        {
            registrarEn = -1f;
            CatalogoAeropedia.RegistrarMariposa(datos.especies[actual], rt);
        }

        if (!Abierta)
        {
            relojCiclo += dt;
            if (relojCiclo > 8f) { relojCiclo = 0f; Seleccionar(actual + 1); }
            // en las placas: se mece despacio alrededor de la vista inicial, sin dar la vuelta entera
            yawObj = YawInicial + 32f * Mathf.Sin(Time.unscaledTime * 0.45f); pitchObj = PitchInicial; zoomObj = 1f;
        }
        else
        {
            var k = Keyboard.current;
            if (k != null && Time.frameCount != cuadroApertura)
            {
                if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) Seleccionar(actual - 1);
                else if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) Seleccionar(actual + 1);
                else if (k.eKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame) Cerrar();
                else if (k.pKey.wasPressedThisFrame)
                    Debug.Log($"[Enciclopedia] Vista actual: yaw {Mathf.Repeat(yaw, 360f):0}, pitch {pitch:0}, zoom {zoom:0.00} (para dejarla como inicial: YawInicial y PitchInicial en Mariposapedia.cs)");
            }
            if (girarSola && Time.unscaledTime - ultimoToque > 1.2f) yawObj += 32f * dt;
            animacion = Mathf.MoveTowards(animacion, 1f, dt * 5f);
            float s = Mathf.SmoothStep(0f, 1f, animacion);
            grupo.alpha = s;
            ventanaRT.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, s);
        }
        float f = 1f - Mathf.Exp(-10f * dt);
        yaw = Mathf.Lerp(yaw, yawObj, f); pitch = Mathf.Lerp(pitch, pitchObj, f); zoom = Mathf.Lerp(zoom, zoomObj, f);
        pivote.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        camEstudio.transform.localPosition = new Vector3(0f, 0f, -1.75f / zoom);
        camEstudio.transform.localRotation = Quaternion.identity;
    }

    // ------------------------------------------------------------------ abrir / cerrar
    public void Abrir(int especie)
    {
        if (Abierta) return;
        Abierta = true;
        cuadroApertura = Time.frameCount;
        jugador = FindAnyObjectByType<ControladorJugador>();
        if (jugador != null) { jugador.enabled = false; camaraJugador = jugador.GetComponent<CamaraJugador>(); }
        if (camaraJugador != null) camaraJugador.enabled = false;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        var panel = FindAnyObjectByType<PanelColoresHUD>();
        hud = panel != null ? panel.GetComponent<Canvas>() : null;
        if (hud != null) hud.enabled = false;
        canvas.enabled = true; grupo.blocksRaycasts = true; grupo.interactable = true;
        animacion = 0f; grupo.alpha = 0f;
        yaw = yawObj = YawInicial; pitch = pitchObj = PitchInicial; zoomObj = 1f; ultimoToque = Time.unscaledTime;
        Seleccionar(especie);
        FicharTodas();                                      // Aeropedia (HU-51): se registran todas las especies
    }

    public void Cerrar()
    {
        if (!Abierta) return;
        Abierta = false;
        canvas.enabled = false; grupo.blocksRaycasts = false;
        if (jugador != null) jugador.enabled = true;
        if (camaraJugador != null) camaraJugador.enabled = true;
        if (hud != null) hud.enabled = true;
        relojCiclo = 0f;
        yaw = YawInicial + Mathf.DeltaAngle(YawInicial, yaw);           // sin dar vueltas de más al volver a la vista de las placas
    }

    void Seleccionar(int i)
    {
        if (datos == null || datos.especies.Length == 0) return;
        MostrarEspecie(i);
        if (Abierta) registrarEn = Time.unscaledTime + 0.4f;   // Aeropedia (HU-51): cuando ya se vea en el estudio
        var e = datos.especies[actual];
        if (tNombre == null) return;
        tNombre.text = e.nombre;
        tCientifico.text = e.cientifico;
        tRareza.text = e.rareza;
        insignia.color = e.colorRareza;
        tEstrellas.text = new string('★', e.estrellas) + new string('☆', Mathf.Max(0, 4 - e.estrellas));
        tAlas.text = e.alas; tEstela.text = e.estela; tHabitat.text = e.habitat;
        tDescripcion.text = e.descripcion;
        tEstado.text = $"{datos.especies.Length} especies     •     Especie {actual + 1} de {datos.especies.Length}: {e.nombre}     •     Glossy Horizons";
        for (int k = 0; k < filas.Count; k++)
        {
            bool sel = k == actual;
            filas[k].fondo.sprite = sel ? datos.botonAzul : datos.boton;
            filas[k].fondo.color = sel ? Color.white : new Color(1f, 1f, 1f, 0f);
            filas[k].nombre.fontStyle = sel ? FontStyle.Bold : FontStyle.Normal;
        }
    }

    // ------------------------------------------------------------------ interfaz (estilo Windows Vista)
    void CrearInterfaz()
    {
        var raiz = new GameObject("UI_Mariposapedia", typeof(RectTransform));
        raiz.transform.SetParent(transform, false);
        canvas = raiz.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        var esc = raiz.AddComponent<CanvasScaler>();
        esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        esc.referenceResolution = new Vector2(1920f, 1080f);
        esc.matchWidthOrHeight = 0.5f;
        raiz.AddComponent<GraphicRaycaster>();
        grupo = raiz.AddComponent<CanvasGroup>();
        grupo.alpha = 0f; grupo.blocksRaycasts = false;
        canvas.enabled = false;

        // velo oscuro detrás de la ventana
        var velo = Img("Velo", raiz.transform, null, new Color(0.0f, 0.05f, 0.16f, 0.5f));
        Estirar(velo.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // ventana de vidrio Aero (casi toda la pantalla: el texto se lee cómodo)
        var ventana = Img("Ventana", raiz.transform, datos.ventana, Color.white);
        ventanaRT = ventana.rectTransform;
        Fijar(ventanaRT, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1760f, 1000f));
        var reflejo = Img("Reflejo", ventana.transform, datos.reflejo, new Color(1f, 1f, 1f, 0.3f));
        reflejo.raycastTarget = false;
        Estirar(reflejo.rectTransform, new Vector2(0f, 0.6f), Vector2.one, new Vector2(6f, 0f), new Vector2(-6f, -6f));

        // título con su orbe
        var icono = Img("Icono", ventana.transform, datos.orbe, new Color(0.45f, 0.95f, 1f));
        Fijar(icono.rectTransform, new Vector2(0f, 1f), new Vector2(44f, -30f), new Vector2(38f, 38f));
        var titulo = Txt("Titulo", ventana.transform, "Enciclopedia del mariposario", 32, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
        Estirar(titulo.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(74f, -54f), new Vector2(-150f, -6f));
        Sombra(titulo);
        var cerrar = Img("Cerrar", ventana.transform, datos.cerrar, Color.white);
        Fijar(cerrar.rectTransform, new Vector2(1f, 1f), new Vector2(-70f, -28f), new Vector2(92f, 42f));
        Boton(cerrar.gameObject, null).onClick.AddListener(Cerrar);

        // barra de herramientas
        var barra = Img("Barra", ventana.transform, datos.barra, Color.white);
        Estirar(barra.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(14f, -118f), new Vector2(-14f, -60f));
        float x = 14f;
        foreach (var (texto, accion, ancho) in new (string, System.Action, float)[]
                 {
                     ("◄  Anterior", () => Seleccionar(actual - 1), 190f),
                     ("Siguiente  ►", () => Seleccionar(actual + 1), 200f),
                     ("Vista inicial", () => { yawObj = YawInicial + Mathf.Round((yawObj - YawInicial) / 360f) * 360f; pitchObj = PitchInicial; zoomObj = 1f; ultimoToque = Time.unscaledTime; }, 230f),
                     ("", () => { girarSola = !girarSola; tGirar.text = TextoGirar(); tGirar.color = girarSola ? new Color(0.6f, 1f, 0.95f) : new Color(0.8f, 0.86f, 0.95f); ultimoToque = -100f; }, 260f),
                 })
        {
            var b = Img("Herramienta", barra.transform, datos.boton, new Color(1f, 1f, 1f, 0f));
            Estirar(b.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(x, 6f), new Vector2(x + ancho, -6f));
            var t = Txt("Texto", b.transform, texto, 24, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            Estirar(t.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Sombra(t);
            if (texto == "") { tGirar = t; t.text = TextoGirar(); t.color = new Color(0.6f, 1f, 0.95f); }
            var bt = Boton(b.gameObject, b);
            var cb = bt.colors; cb.normalColor = new Color(1f, 1f, 1f, 0f); cb.highlightedColor = new Color(1f, 1f, 1f, 0.55f);
            cb.pressedColor = new Color(0.8f, 0.95f, 1f, 0.8f); cb.selectedColor = cb.normalColor; bt.colors = cb;
            bt.onClick.AddListener(() => accion());
            x += ancho + 8f;
        }

        // cuerpo: especies | visor | detalles
        const float Arriba = -128f, Abajo = 78f, Izq = 380f, Der = 640f;
        var nav = Img("Especies", ventana.transform, datos.cliente, Color.white);
        Estirar(nav.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(14f, Abajo), new Vector2(14f + Izq, Arriba));
        var cab = Txt("Cabecera", nav.transform, "Especies", 28, Marino, TextAnchor.MiddleLeft, FontStyle.Bold);
        Estirar(cab.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -62f), new Vector2(-10f, -12f));
        // agrupadas por rareza (vienen ordenadas de la más común a la más rara): un rótulo por grupo y su mariposa
        float yLista = -70f;
        for (int i = 0; i < datos.especies.Length; i++)
        {
            int indice = i;
            var e = datos.especies[i];
            var grupo = Txt("Grupo", nav.transform, Capitalizar(e.rareza), 19, Oscurecer(e.colorRareza, 0.8f), TextAnchor.LowerLeft, FontStyle.Bold);
            Estirar(grupo.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(26f, yLista - 30f), new Vector2(-10f, yLista));
            var linea = Img("Linea", nav.transform, null, new Color(e.colorRareza.r, e.colorRareza.g, e.colorRareza.b, 0.45f));
            Estirar(linea.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(26f, yLista - 33f), new Vector2(-18f, yLista - 31f));
            yLista -= 36f;
            var fila = Img("Fila_" + i, nav.transform, datos.boton, new Color(1f, 1f, 1f, 0f));
            Estirar(fila.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(10f, yLista - 70f), new Vector2(-10f, yLista));
            var orbe = Img("Orbe", fila.transform, e.colores != null && e.colores.Length > 1 ? OrbeMulticolor(e.colores) : datos.orbe,
                           e.colores != null && e.colores.Length > 1 ? Color.white : e.color);
            Fijar(orbe.rectTransform, new Vector2(0f, 0.5f), new Vector2(42f, 0f), new Vector2(56f, 56f));
            var n = Txt("Nombre", fila.transform, e.nombre, 25, Marino, TextAnchor.MiddleLeft, FontStyle.Normal);
            Estirar(n.rectTransform, Vector2.zero, Vector2.one, new Vector2(82f, 0f), new Vector2(-6f, 0f));
            Boton(fila.gameObject, null).onClick.AddListener(() => Seleccionar(indice));
            filas.Add((fila, n));
            yLista -= 84f;
        }

        var visor = Img("Visor", ventana.transform, datos.cliente, Color.white);
        Estirar(visor.rectTransform, Vector2.zero, Vector2.one, new Vector2(14f + Izq + 12f, Abajo), new Vector2(-14f - Der - 12f, Arriba));
        var degrade = new GameObject("Fondo", typeof(RectTransform)).AddComponent<RawImage>();
        degrade.transform.SetParent(visor.transform, false);
        degrade.texture = Degradado();
        degrade.raycastTarget = false;
        Estirar(degrade.rectTransform, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
        var imagen = new GameObject("Modelo3D", typeof(RectTransform)).AddComponent<RawImage>();
        imagen.transform.SetParent(visor.transform, false);
        imagen.texture = rt;
        Estirar(imagen.rectTransform, Vector2.zero, Vector2.one, new Vector2(4f, 58f), new Vector2(-4f, -4f));
        var fit = imagen.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = 1f;
        var arrastre = imagen.gameObject.AddComponent<VisorArrastre>();
        arrastre.alArrastrar = d => { yawObj -= d.x * 0.4f; pitchObj = Mathf.Clamp(pitchObj + d.y * 0.3f, -70f, 80f); ultimoToque = Time.unscaledTime; };
        arrastre.alRueda = s => { zoomObj = Mathf.Clamp(zoomObj * (1f + s * 0.1f), 0.6f, 2.6f); ultimoToque = Time.unscaledTime; };
        arrastre.alTocar = () => ultimoToque = Time.unscaledTime;
        var pista = Txt("Pista", visor.transform, "Arrastra para girar   ·   Rueda para acercar", 26, Gris, TextAnchor.MiddleCenter, FontStyle.Normal);
        Estirar(pista.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 10f), new Vector2(0f, 56f));

        // detalles: fondo blanco (máximo contraste) con una franja celeste arriba para el nombre
        var det = Img("Detalles", ventana.transform, datos.cliente, Color.white);
        Estirar(det.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-14f - Der, Abajo), new Vector2(-14f, Arriba));
        var franja = Img("Franja", det.transform, datos.detalles, Color.white);
        Estirar(franja.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(4f, -200f), new Vector2(-4f, -4f));
        tNombre = Txt("Nombre", det.transform, "", 46, Marino, TextAnchor.UpperLeft, FontStyle.Bold);
        Estirar(tNombre.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -82f), new Vector2(-20f, -18f));
        tCientifico = Txt("Cientifico", det.transform, "", 27, new Color(0.13f, 0.32f, 0.58f), TextAnchor.UpperLeft, FontStyle.Italic);
        Estirar(tCientifico.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -124f), new Vector2(-20f, -84f));
        insignia = Img("Rareza", det.transform, datos.boton, Color.white);
        Fijar(insignia.rectTransform, new Vector2(0f, 1f), new Vector2(28f + 125f, -162f), new Vector2(250f, 50f));
        tRareza = Txt("Texto", insignia.transform, "", 25, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        Estirar(tRareza.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Sombra(tRareza);
        tEstrellas = Txt("Estrellas", det.transform, "", 40, new Color(1f, 0.6f, 0.0f), TextAnchor.MiddleLeft, FontStyle.Normal);
        Fijar(tEstrellas.rectTransform, new Vector2(0f, 1f), new Vector2(28f + 250f + 24f + 110f, -162f), new Vector2(220f, 56f));
        var etiquetaColor = new Color(0.2f, 0.3f, 0.44f);
        float y = -224f;
        foreach (var (etiqueta, asignar) in new (string, System.Action<Text>)[] { ("Alas", t => tAlas = t), ("Estela", t => tEstela = t), ("Origen", t => tHabitat = t) })
        {
            var et = Txt("Etiqueta", det.transform, etiqueta, 23, etiquetaColor, TextAnchor.UpperLeft, FontStyle.Bold);
            Estirar(et.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, y - 66f), new Vector2(140f, y));
            var v = Txt("Valor", det.transform, "", 23, Marino, TextAnchor.UpperLeft, FontStyle.Normal);
            Estirar(v.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(144f, y - 66f), new Vector2(-22f, y));
            asignar(v);
            y -= 70f;
        }
        Linea(det.transform, y - 2f);
        var dcab = Txt("Descripcion_Cabecera", det.transform, "Descripción", 25, Marino, TextAnchor.UpperLeft, FontStyle.Bold);
        Estirar(dcab.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, y - 48f), new Vector2(-20f, y - 12f));
        tDescripcion = Txt("Descripcion", det.transform, "", 24, new Color(0.08f, 0.15f, 0.28f), TextAnchor.UpperLeft, FontStyle.Normal);
        tDescripcion.lineSpacing = 1.12f;
        Estirar(tDescripcion.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(28f, 18f), new Vector2(-22f, y - 56f));

        // barra de estado
        var estado = Img("Estado", ventana.transform, datos.detalles, Color.white);
        Estirar(estado.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(14f, 12f), new Vector2(-14f, 70f));
        tEstado = Txt("Texto", estado.transform, "", 25, new Color(0.15f, 0.25f, 0.38f), TextAnchor.MiddleLeft, FontStyle.Normal);
        Estirar(tEstado.rectTransform, Vector2.zero, Vector2.one, new Vector2(18f, 0f), new Vector2(-18f, 0f));
    }

    static Color Oscurecer(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);

    string TextoGirar() => girarSola ? "Girar solo:  SÍ" : "Girar solo:  NO";
    static string Capitalizar(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1).ToLower();

    /// <summary>Orbe de vidrio repartido en sectores, uno por color (la Prisma muestra sus cuatro colores).</summary>
    static Sprite OrbeMulticolor(Color[] colores)
    {
        const int N = 96;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f, r = Mathf.Sqrt(u * u + v * v);
                if (r > 1f) { t.SetPixel(x, y, Color.clear); continue; }
                float ang = (Mathf.Atan2(v, u) * Mathf.Rad2Deg + 360f + 45f) % 360f;
                var c = colores[Mathf.Clamp((int)(ang / 360f * colores.Length), 0, colores.Length - 1)];
                // relieve de vidrio: más oscuro al borde, brillo arriba a la izquierda, aro blanco
                c *= Mathf.Lerp(1.05f, 0.7f, r * r);
                float brillo = Mathf.Exp(-((u + 0.3f) * (u + 0.3f) + (v - 0.38f) * (v - 0.38f)) * 9f) * 0.75f;
                c = Color.Lerp(c, Color.white, brillo);
                if (r > 0.88f) c = Color.Lerp(c, Color.white, (r - 0.88f) / 0.12f);
                c.a = Mathf.Clamp01((1f - r) * N * 0.5f);
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
    }


    static Texture2D Degradado()
    {
        var t = new Texture2D(2, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 128; y++)
        {
            float v = y / 127f;
            var c = Color.Lerp(new Color(0.72f, 0.88f, 0.98f), new Color(0.98f, 1f, 1f), Mathf.SmoothStep(0f, 1f, v));
            if (v < 0.22f) c = Color.Lerp(new Color(0.6f, 0.82f, 0.96f), c, v / 0.22f);
            t.SetPixel(0, y, c); t.SetPixel(1, y, c);
        }
        t.Apply();
        return t;
    }

    // ------------------------------------------------------------------ utilidades de UI
    Image Img(string nombre, Transform padre, Sprite sprite, Color color)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var i = go.AddComponent<Image>();
        i.sprite = sprite; i.color = color;
        if (sprite != null && sprite.border != Vector4.zero) i.type = Image.Type.Sliced;
        return i;
    }

    Text Txt(string nombre, Transform padre, string texto, int tam, Color color, TextAnchor ancla, FontStyle estilo)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var t = go.AddComponent<Text>();
        t.font = fuente; t.text = texto; t.fontSize = tam; t.color = color; t.alignment = ancla; t.fontStyle = estilo;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
        t.raycastTarget = false;
        return t;
    }

    static void Sombra(Text t)
    {
        var s = t.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0.1f, 0.25f, 0.6f); s.effectDistance = new Vector2(1f, -1.5f);
    }

    void Linea(Transform padre, float y)
    {
        var l = Img("Linea", padre, null, new Color(0.62f, 0.8f, 0.94f));
        Estirar(l.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, y - 2f), new Vector2(-20f, y));
    }

    static Button Boton(GameObject go, Graphic objetivo)
    {
        var b = go.AddComponent<Button>();
        if (objetivo != null) b.targetGraphic = objetivo; else b.transition = Selectable.Transition.None;
        var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
        return b;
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

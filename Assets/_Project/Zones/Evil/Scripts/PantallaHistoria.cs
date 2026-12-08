using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace GlossyHorizons.Evil
{
    /// <summary>
    /// Terminal interactivo del vestibulo de Frutiger Evil. Cerca de la pantalla aparece el aviso "E  Leer";
    /// al pulsar E se abre un visor a pantalla completa con la historia de la estetica en 6 paginas
    /// (imagen de referencia + texto). Se cambia de pagina con los botones, A / D o las flechas, y se cierra
    /// con E, Esc o el boton X. Mientras esta abierto el jugador y su camara quedan quietos.
    /// La pantalla fisica del terminal repasa las imagenes por si sola.
    /// </summary>
    public class PantallaHistoria : MonoBehaviour
    {
        public Texture2D[] imagenes = new Texture2D[0];
        public Renderer lienzo;
        public float distanciaAviso = 3.4f;
        public float segundosPorImagen = 6f;

        static readonly string[] Titulos =
        {
            "¿QUÉ ES FRUTIGER AERO?",
            "LA PROMESA",
            "DARK AERO: LA NOCHE",
            "FRUTIGER EVIL: ALGO SE ROMPE",
            "LAS OFICINAS ROJAS",
            "TU MISIÓN"
        };

        static readonly string[] Textos =
        {
            "Es la estética digital que dominó desde mediados de los 2000 hasta inicios de los 2010: superficies brillantes y translúcidas, burbujas, gotas de agua, cielos azules, pasto y naturaleza mezclada con tecnología. Piensa en las interfaces de cristal de aquella época (como Windows Aero), los fondos de pantalla con peces y los botones que parecían de gel.",
            "Frutiger Aero vendía una idea simple: la tecnología es limpia, amable y transparente, y el futuro es un lugar soleado. Todo se veía fresco y húmedo, como recién lavado. En este juego esa cara es la zona Frutiger Aqua: agua clara, luz y calma.",
            "Dark Aero es la misma ciudad cuando se apaga el cielo: neón, calles mojadas y reflejos, sin nadie alrededor. Conserva el brillo y la suavidad de Aero, pero lo vuelve nostálgico y solitario. Es la segunda zona del juego.",
            "Frutiger Evil es la versión que inventamos para este juego: qué pasa cuando el optimismo caduca. Las ventanas emergentes no paran, los premios son mentira, aparecen virus y errores, y la interfaz amable empieza a insistir demasiado. El brillo sigue ahí, pero ya no es de fiar.",
            "El escenario son oficinas abandonadas, de pasillos infinitos al estilo Backrooms: luz roja tenue, alfombras quemadas, humo, murciélagos y carteles de peligro. Aun así quedan restos de Aero: burbujas rojas translúcidas con esqueletos de peces dentro y una piscina de agua roja contaminada, en la que puedes meterte y hundirte.",
            "Cierra las 12 ventanas emergentes caminando hasta ellas. Cuidado con las ventanas trampa: en vez de cerrarse, se multiplican. Aquí la luz no mejora al ganar; el sistema solo queda limpio. Al terminar, vuelve al Lobby por el portal. Si caes al agua roja, sal por la rampa del lado oeste."
        };

        enum Estado { Libre, Leyendo }
        Estado estado = Estado.Libre;
        int pagina, paginaMundo; float relojMundo, fundido = 1f, fundidoObjetivo = 1f; int pendienteMundo; bool hayPendiente;
        MaterialPropertyBlock bloque;

        ControladorJugador jugador; CamaraJugador camaraJugador; Canvas hudJugador;
        CanvasGroup grupo; RawImage imagen; Text titulo, cuerpo, contador, puntos;
        Sprite redondo; Font fuente; float avisoAlfa;
        GUIStyle estiloAviso, estiloAvisoTxt;

        static readonly Color Rojo = new Color(0.85f, 0.10f, 0.14f);
        static readonly Color RojoClaro = new Color(1f, 0.40f, 0.45f);

        void Start()
        {
            bloque = new MaterialPropertyBlock();
            fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            redondo = CrearSpriteRedondo(64, 22);
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            CrearVisor();
            MostrarMundo(0);
        }

        // ------------------------------------------------------------ pantalla fisica del terminal
        void MostrarMundo(int i)
        {
            if (imagenes == null || imagenes.Length == 0 || lienzo == null) return;
            paginaMundo = (i % imagenes.Length + imagenes.Length) % imagenes.Length;
            lienzo.GetPropertyBlock(bloque);
            bloque.SetTexture("_BaseMap", imagenes[paginaMundo]);
            lienzo.SetPropertyBlock(bloque);
        }

        void ActualizarMundo(float dt)
        {
            relojMundo += dt;
            if (relojMundo >= segundosPorImagen) { relojMundo = 0f; pendienteMundo = paginaMundo + 1; hayPendiente = true; fundidoObjetivo = 0f; }
            fundido = Mathf.MoveTowards(fundido, fundidoObjetivo, dt * 4f);
            if (fundido <= 0.001f && hayPendiente) { MostrarMundo(pendienteMundo); hayPendiente = false; fundidoObjetivo = 1f; }
            if (lienzo != null)
            {
                float b = Mathf.Lerp(0.2f, 1.25f, fundido);
                lienzo.GetPropertyBlock(bloque);
                bloque.SetColor("_BaseColor", new Color(b, b, b, 1f));
                lienzo.SetPropertyBlock(bloque);
            }
        }

        // ------------------------------------------------------------ ciclo
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            var k = Keyboard.current;
            grupo.alpha = Mathf.MoveTowards(grupo.alpha, estado == Estado.Leyendo ? 1f : 0f, dt * 6f);
            ActualizarMundo(Time.deltaTime);

            if (estado == Estado.Libre)
            {
                bool cerca = JugadorCerca();
                avisoAlfa = Mathf.MoveTowards(avisoAlfa, cerca ? 1f : 0f, dt * 5f);
                if (cerca && k != null && k.eKey.wasPressedThisFrame) Abrir();
            }
            else if (k != null)
            {
                if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) Cambiar(-1);
                else if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) Cambiar(1);
                else if (k.eKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame) Cerrar();
            }
        }

        bool JugadorCerca()
        {
            if (jugador == null)
            {
                jugador = FindAnyObjectByType<ControladorJugador>();
                if (jugador == null) return false;
                camaraJugador = jugador.GetComponent<CamaraJugador>();
            }
            var rel = jugador.transform.position - transform.position;
            var frente = -transform.forward;
            float delante = Vector3.Dot(new Vector3(rel.x, 0f, rel.z), new Vector3(frente.x, 0f, frente.z).normalized);
            return delante > -0.2f && new Vector2(rel.x, rel.z).magnitude < distanciaAviso;
        }

        void Abrir()
        {
            if (jugador != null) jugador.enabled = false;
            if (camaraJugador != null) camaraJugador.enabled = false;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            var hud = FindAnyObjectByType<PanelColoresHUD>();
            hudJugador = hud != null ? hud.GetComponent<Canvas>() : null;
            if (hudJugador != null) hudJugador.enabled = false;
            grupo.blocksRaycasts = true; grupo.interactable = true;
            estado = Estado.Leyendo; pagina = 0; Mostrar(0);
        }

        public void Cerrar()
        {
            if (estado != Estado.Leyendo) return;
            estado = Estado.Libre;
            grupo.blocksRaycasts = false; grupo.interactable = false;
            if (jugador != null) jugador.enabled = true;
            if (camaraJugador != null) camaraJugador.enabled = true;
            if (hudJugador != null) hudJugador.enabled = true;
        }

        public void Cambiar(int paso) { Mostrar(pagina + paso); }

        void Mostrar(int i)
        {
            int n = Titulos.Length;
            pagina = (i % n + n) % n;
            if (imagen != null && imagenes != null && pagina < imagenes.Length) imagen.texture = imagenes[pagina];
            titulo.text = Titulos[pagina]; cuerpo.text = Textos[pagina];
            contador.text = $"{pagina + 1} / {n}";
            var sb = new System.Text.StringBuilder();
            for (int j = 0; j < n; j++) sb.Append(j == pagina ? "●  " : "○  ");
            puntos.text = sb.ToString().TrimEnd();
            if (imagenes != null && imagenes.Length > 0) { MostrarMundo(pagina); relojMundo = 0f; }
        }

        // aviso en pantalla: "E  Leer"
        void OnGUI()
        {
            if (avisoAlfa <= 0.01f || estado != Estado.Libre) return;
            if (estiloAviso == null)
            {
                estiloAviso = new GUIStyle { border = new RectOffset(22, 22, 22, 22) };
                estiloAviso.normal.background = redondo.texture;
                estiloAvisoTxt = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            }
            float s = Screen.height / 1080f; float w = 820f * s, h = 84f * s;
            var r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.78f, w, h);
            var c = GUI.color; GUI.color = new Color(0.25f, 0.02f, 0.04f, 0.9f * avisoAlfa);
            GUI.Box(r, GUIContent.none, estiloAviso);
            GUI.color = new Color(1f, 0.85f, 0.85f, avisoAlfa); estiloAvisoTxt.fontSize = Mathf.RoundToInt(32 * s);
            GUI.Label(r, "E   Leer el archivo de Frutiger Evil", estiloAvisoTxt);
            GUI.color = c;
        }

        // ------------------------------------------------------------ interfaz
        void CrearVisor()
        {
            var raiz = new GameObject("UI_Historia_Evil", typeof(RectTransform));
            raiz.transform.SetParent(transform, false);
            var canvas = raiz.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 40;
            var esc = raiz.AddComponent<CanvasScaler>();
            esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            esc.referenceResolution = new Vector2(1920f, 1080f); esc.matchWidthOrHeight = 0.5f;
            raiz.AddComponent<GraphicRaycaster>();
            grupo = raiz.AddComponent<CanvasGroup>(); grupo.alpha = 0f; grupo.blocksRaycasts = false; grupo.interactable = false;

            var fondo = Img("Fondo", raiz.transform, null, new Color(0.03f, 0f, 0.01f, 0.82f));
            Ancla(fondo.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var borde = Img("Borde", raiz.transform, redondo, new Color(1f, 0.35f, 0.38f, 0.95f), true);
            Centro(borde.rectTransform, Vector2.zero, new Vector2(1576f, 856f));
            var panel = Img("Panel", borde.transform, redondo, new Color(0.14f, 0.02f, 0.04f, 0.97f), true);
            Centro(panel.rectTransform, Vector2.zero, new Vector2(1560f, 840f));
            var brillo = Img("Brillo", panel.transform, redondo, new Color(1f, 1f, 1f, 0.025f), true);
            Ancla(brillo.rectTransform, new Vector2(0f, 0.9f), Vector2.one, new Vector2(10f, 0f), new Vector2(-10f, -8f));

            var marco = Img("MarcoImagen", panel.transform, redondo, new Color(1f, 0.45f, 0.5f, 0.9f), true);
            Centro(marco.rectTransform, new Vector2(-340f, 50f), new Vector2(828f, 478f));
            var go = new GameObject("Imagen", typeof(RectTransform)); go.transform.SetParent(marco.transform, false);
            imagen = go.AddComponent<RawImage>(); imagen.raycastTarget = false;
            Centro((RectTransform)go.transform, Vector2.zero, new Vector2(800f, 450f));

            titulo = Txt("Titulo", panel.transform, 50, RojoClaro, TextAnchor.UpperLeft);
            Centro(titulo.rectTransform, new Vector2(400f, 270f), new Vector2(640f, 150f));
            cuerpo = Txt("Cuerpo", panel.transform, 31, new Color(1f, 0.92f, 0.92f), TextAnchor.UpperLeft, false);
            cuerpo.resizeTextForBestFit = true; cuerpo.resizeTextMinSize = 20; cuerpo.resizeTextMaxSize = 31;
            Centro(cuerpo.rectTransform, new Vector2(400f, -40f), new Vector2(640f, 470f));

            contador = Txt("Contador", panel.transform, 30, new Color(1f, 0.8f, 0.8f), TextAnchor.MiddleCenter);
            Centro(contador.rectTransform, new Vector2(-340f, -235f), new Vector2(300f, 50f));
            puntos = Txt("Puntos", panel.transform, 30, RojoClaro, TextAnchor.MiddleCenter);
            Centro(puntos.rectTransform, new Vector2(-340f, -285f), new Vector2(500f, 50f));

            Boton("Anterior", panel.transform, "‹  Anterior", new Vector2(-560f, -355f), new Vector2(230f, 72f), () => Cambiar(-1));
            Boton("Siguiente", panel.transform, "Siguiente  ›", new Vector2(-120f, -355f), new Vector2(230f, 72f), () => Cambiar(1));
            Boton("Cerrar", panel.transform, "X", new Vector2(715f, 372f), new Vector2(86f, 58f), Cerrar);
            var ayuda = Txt("Ayuda", panel.transform, 22, new Color(1f, 0.75f, 0.75f, 0.85f), TextAnchor.MiddleLeft);
            ayuda.text = "A / D o ← → cambian de página     E o Esc cierran";
            Centro(ayuda.rectTransform, new Vector2(440f, -355f), new Vector2(560f, 50f));
        }

        void Boton(string nombre, Transform padre, string texto, Vector2 pos, Vector2 tam, UnityEngine.Events.UnityAction accion)
        {
            var img = Img(nombre, padre, redondo, Rojo, true);
            Centro(img.rectTransform, pos, tam); img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>(); b.targetGraphic = img;
            var c = b.colors; c.normalColor = Color.white; c.highlightedColor = new Color(1.3f, 1.1f, 1.1f); c.pressedColor = new Color(0.7f, 0.5f, 0.5f); c.fadeDuration = 0.08f; b.colors = c;
            b.onClick.AddListener(accion);
            var t = Txt("Texto", img.transform, 32, Color.white, TextAnchor.MiddleCenter);
            t.text = texto; Ancla(t.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }

        Image Img(string nombre, Transform padre, Sprite sp, Color color, bool sliced = false)
        {
            var go = new GameObject(nombre, typeof(RectTransform)); go.transform.SetParent(padre, false);
            var img = go.AddComponent<Image>(); img.sprite = sp; img.color = color; img.raycastTarget = false;
            if (sp != null && sliced) img.type = Image.Type.Sliced;
            return img;
        }

        Text Txt(string nombre, Transform padre, int tam, Color color, TextAnchor al, bool negrita = true)
        {
            var go = new GameObject(nombre, typeof(RectTransform)); go.transform.SetParent(padre, false);
            var t = go.AddComponent<Text>(); t.font = fuente; t.fontSize = tam; t.color = color; t.alignment = al;
            t.fontStyle = negrita ? FontStyle.Bold : FontStyle.Normal; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        static void Centro(RectTransform rt, Vector2 pos, Vector2 tam)
        { rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = tam; }

        static void Ancla(RectTransform rt, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
        { rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = offMin; rt.offsetMax = offMax; }

        // rectangulo blanco de esquinas redondeadas (9-slice)
        static Sprite CrearSpriteRedondo(int tam, int radio)
        {
            var tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < tam; y++)
                for (int x = 0; x < tam; x++)
                {
                    float dx = Mathf.Max(radio - x - 0.5f, x + 0.5f - (tam - radio), 0f);
                    float dy = Mathf.Max(radio - y - 0.5f, y + 0.5f - (tam - radio), 0f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(radio - d + 0.5f)));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radio, radio, radio, radio));
        }
    }
}

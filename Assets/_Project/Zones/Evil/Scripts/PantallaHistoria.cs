using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace GlossyHorizons.Evil
{
    /// <summary>
    /// Terminal de la historia en el vestibulo de Frutiger Evil. Es el mismo kiosco del lobby del Hub, pero en rojo
    /// (lo arma LookFrutiger.Evil), y funciona igual que sus pantallas (PantallaGaleria):
    ///   - en el mapa la pantalla repasa sola las imagenes;
    ///   - de cerca flota el aviso "E  Leer" (la misma esfera de vidrio del Hub, en rojo);
    ///   - con E la camara vuela hasta quedar frente a la pantalla. A la derecha sale la ficha de vidrio rojo con
    ///     el titulo y el texto de la pagina; a los lados las esferas ‹ › (tambien A / D o las flechas) y abajo
    ///     el contador. E, Esc o el boton rojo vuelven al juego.
    /// Cada pagina que se lee queda registrada en la Aeropedia (zona Frutiger Evil) con su imagen.
    /// </summary>
    public class PantallaHistoria : MonoBehaviour
    {
        public Texture2D[] imagenes = new Texture2D[0];
        public Renderer lienzo;
        public float distanciaAviso = 3.4f;
        public float segundosPorImagen = 6f;

        [Header("Kiosco (lo asigna LookFrutiger.Evil)")]
        public Transform pantalla;                               // quad de la pantalla: la imagen mira hacia -forward
        public Vector2 tamanoPantalla = new Vector2(1.6f, 1f);
        public float duracionVuelo = 0.6f;
        public Sprite orbe, brillo, cerrar;                      // sprites del HUD (los mismos de los kioscos del Hub)

        struct Pagina { public string imagen, titulo, texto; }

        static readonly Pagina[] Paginas =
        {
            new Pagina { imagen = "Hist_1_Aero", titulo = "¿QUÉ ES FRUTIGER AERO?",
                texto = "Es la estética digital que dominó desde mediados de los 2000 hasta inicios de los 2010: superficies brillantes y translúcidas, burbujas, gotas de agua, cielos azules, pasto y naturaleza mezclada con tecnología. Piensa en las interfaces de cristal de aquella época (como Windows Aero), los fondos de pantalla con peces y los botones que parecían de gel." },
            new Pagina { imagen = "Hist_2_Aqua", titulo = "LA PROMESA",
                texto = "Frutiger Aero vendía una idea simple: la tecnología es limpia, amable y transparente, y el futuro es un lugar soleado. Todo se veía fresco y húmedo, como recién lavado. En este juego esa cara es la zona Frutiger Aqua: agua clara, luz y calma." },
            new Pagina { imagen = "Hist_4_Rotura", titulo = "FRUTIGER EVIL: ALGO SE ROMPE",
                texto = "Frutiger Evil es la versión que inventamos para este juego: qué pasa cuando el optimismo caduca. Las ventanas emergentes no paran, los premios son mentira, aparecen virus y errores, y la interfaz amable empieza a insistir demasiado. El brillo sigue ahí, pero ya no es de fiar." },
            new Pagina { imagen = "Hist_5_Oficinas", titulo = "LAS OFICINAS ROJAS",
                texto = "El escenario son oficinas abandonadas, de pasillos infinitos al estilo Backrooms: luz roja tenue, alfombras quemadas, humo, murciélagos y carteles de peligro. Aun así quedan restos de Aero: burbujas rojas translúcidas con esqueletos de peces dentro y una piscina de agua roja contaminada, en la que puedes meterte y hundirte." },
            new Pagina { imagen = "Hist_6_Mision", titulo = "TU MISIÓN",
                texto = "Cierra las 12 ventanas emergentes caminando hasta ellas. Cuidado con las ventanas trampa: en vez de cerrarse, se multiplican. Aquí la luz no mejora al ganar; el sistema solo queda limpio. Al terminar, vuelve al Lobby por el portal. Si caes al agua roja, sal por la rampa del lado oeste." },
        };

        enum Estado { Libre, Entrando, Viendo, Saliendo }
        Estado estado = Estado.Libre;
        int pagina, paginaMundo; float relojMundo, fundido = 1f, fundidoObjetivo = 1f, vuelo, avisoAlfa;
        int pendienteMundo; bool hayPendiente;
        MaterialPropertyBlock bloque;
        Texture2D[] porPagina;

        ControladorJugador jugador; CamaraJugador camaraJugador; Canvas hudJugador; Camera cam;
        Vector3 camDesdePos, vistaPos; Quaternion camDesdeRot, vistaRot;

        CanvasGroup grupo, grupoAviso; Transform aviso;
        Text titulo, cuerpo, contador, puntos;
        Sprite redondo, circulo; Font fuente;

        static readonly Color Rojo = new Color(0.85f, 0.10f, 0.14f);
        static readonly Color RojoClaro = new Color(1f, 0.42f, 0.46f);
        static readonly Color RojoOrbe = new Color(1f, 0.36f, 0.40f);
        static readonly Color Vino = new Color(0.32f, 0.02f, 0.06f);

        Transform P => pantalla != null ? pantalla : transform;
        Vector3 CentroPantalla => pantalla != null ? pantalla.position : transform.position + Vector3.up * 1.3f;

        void Start()
        {
            bloque = new MaterialPropertyBlock();
            fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            redondo = CrearSpriteRedondo(64, 22);
            circulo = CrearSpriteRedondo(64, 32);
            if (orbe == null) orbe = circulo;
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // una imagen por pagina (por nombre; la de Dark Aero ya no se usa)
            porPagina = new Texture2D[Paginas.Length];
            for (int i = 0; i < Paginas.Length; i++) porPagina[i] = Imagen(Paginas[i].imagen);

            CrearVisor();
            (aviso, grupoAviso) = AvisoInteraccion.Crear(transform, orbe, brillo, "Leer", RojoOrbe, Vino);
            MostrarMundo(0);
        }

        /// <summary>Imagen cuyo nombre contiene "clave" (null si no esta).</summary>
        public Texture2D Imagen(string clave)
        {
            if (imagenes == null) return null;
            foreach (var t in imagenes) if (t != null && t.name == clave) return t;
            foreach (var t in imagenes) if (t != null && t.name.Contains(clave)) return t;
            return null;
        }

        // ------------------------------------------------------------ pantalla fisica del kiosco
        void MostrarMundo(int i)
        {
            int n = Paginas.Length;
            paginaMundo = (i % n + n) % n;
            var tex = porPagina[paginaMundo];
            if (lienzo == null || tex == null) return;
            lienzo.GetPropertyBlock(bloque);
            bloque.SetTexture("_BaseMap", tex);
            if (pantalla != null)
            {
                // la imagen cubre toda la cara de la pantalla, recortando lo que sobre (como en el Hub)
                float asp = (float)tex.width / tex.height, cara = tamanoPantalla.x / Mathf.Max(tamanoPantalla.y, 1e-3f);
                bloque.SetVector("_BaseMap_ST", asp > cara
                    ? new Vector4(cara / asp, 1f, (1f - cara / asp) * 0.5f, 0f)
                    : new Vector4(1f, asp / cara, 0f, (1f - asp / cara) * 0.5f));
            }
            lienzo.SetPropertyBlock(bloque);
        }

        void ActualizarMundo(float dt)
        {
            if (estado == Estado.Libre)
            {
                relojMundo += dt;
                if (relojMundo >= segundosPorImagen) Pasar(paginaMundo + 1);
            }
            fundido = Mathf.MoveTowards(fundido, fundidoObjetivo, dt * 5f);
            if (fundido <= 0.001f && hayPendiente) { MostrarMundo(pendienteMundo); hayPendiente = false; fundidoObjetivo = 1f; }
            if (lienzo != null)
            {
                float b = Mathf.Lerp(0.2f, 1.1f, fundido);
                lienzo.GetPropertyBlock(bloque);
                bloque.SetColor("_BaseColor", new Color(b, b, b, 1f));
                lienzo.SetPropertyBlock(bloque);
            }
        }

        void Pasar(int i) { relojMundo = 0f; pendienteMundo = i; hayPendiente = true; fundidoObjetivo = 0f; }

        // ------------------------------------------------------------ ciclo
        void Update()
        {
            float dt = Time.deltaTime;
            var k = Keyboard.current;
            ActualizarMundo(dt);

            switch (estado)
            {
                case Estado.Libre:
                    bool cerca = JugadorCerca();
                    avisoAlfa = Mathf.MoveTowards(avisoAlfa, cerca ? 1f : 0f, dt * 5f);
                    if (cerca && k != null && k.eKey.wasPressedThisFrame && !AeropediaHUD.EnUso) Abrir();
                    break;

                case Estado.Entrando:
                case Estado.Saliendo:
                    vuelo = Mathf.Min(1f, vuelo + dt / Mathf.Max(0.05f, duracionVuelo));
                    float s = Mathf.SmoothStep(0f, 1f, vuelo);
                    bool entrando = estado == Estado.Entrando;
                    if (cam != null)
                    {
                        cam.transform.position = entrando ? Vector3.Lerp(camDesdePos, vistaPos, s) : Vector3.Lerp(vistaPos, camDesdePos, s);
                        cam.transform.rotation = entrando ? Quaternion.Slerp(camDesdeRot, vistaRot, s) : Quaternion.Slerp(vistaRot, camDesdeRot, s);
                    }
                    grupo.alpha = entrando ? s : 1f - s;
                    if (vuelo >= 1f) { if (entrando) estado = Estado.Viendo; else Terminar(); }
                    break;

                case Estado.Viendo:
                    if (k == null) break;
                    if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) Cambiar(-1);
                    else if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) Cambiar(1);
                    else if (k.eKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame) Cerrar();
                    break;
            }
        }

        // el aviso "E  Leer" flota sobre la pantalla y siempre mira a la camara
        void LateUpdate()
        {
            if (aviso == null) return;
            if (estado != Estado.Libre) avisoAlfa = 0f;
            grupoAviso.alpha = avisoAlfa;
            aviso.gameObject.SetActive(avisoAlfa > 0.001f);
            var c = Camera.main;
            if (c == null || avisoAlfa <= 0.001f) return;
            float alto = pantalla != null ? tamanoPantalla.y * 0.5f + 0.45f : 1.2f;
            aviso.position = CentroPantalla + Vector3.up * (alto + 0.04f * Mathf.Sin(Time.time * 2.2f));
            aviso.rotation = Quaternion.LookRotation(aviso.position - c.transform.position, Vector3.up);
        }

        bool JugadorCerca()
        {
            if (jugador == null)
            {
                jugador = FindAnyObjectByType<ControladorJugador>();
                if (jugador == null) return false;
                camaraJugador = jugador.GetComponent<CamaraJugador>();
            }
            var rel = jugador.transform.position - CentroPantalla;
            var frente = -P.forward;
            float delante = Vector3.Dot(new Vector3(rel.x, 0f, rel.z), new Vector3(frente.x, 0f, frente.z).normalized);
            return delante > -0.2f && new Vector2(rel.x, rel.z).magnitude < distanciaAviso;
        }

        void Abrir()
        {
            cam = Camera.main;
            if (cam == null) return;
            camDesdePos = cam.transform.position; camDesdeRot = cam.transform.rotation;

            // la pantalla queda a la izquierda del cuadro y la ficha de texto a la derecha
            Vector2 tam = pantalla != null ? tamanoPantalla : new Vector2(0.9f, 0.6f);
            float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), asp = cam.aspect;
            float d = Mathf.Max(tam.y * 0.5f / (tanV * 0.6f), tam.x / (0.9f * tanV * asp), 0.25f);
            float lado = 0.42f * d * tanV * asp;
            var p = P;
            vistaPos = CentroPantalla - p.forward * d + p.right * lado;
            vistaRot = Quaternion.LookRotation(p.forward, Vector3.up);

            if (jugador != null) jugador.enabled = false;
            if (camaraJugador != null) camaraJugador.enabled = false;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            var hud = FindAnyObjectByType<PanelColoresHUD>();
            hudJugador = hud != null ? hud.GetComponent<Canvas>() : null;
            if (hudJugador != null) hudJugador.enabled = false;
            grupo.blocksRaycasts = true; grupo.interactable = true;
            estado = Estado.Entrando; vuelo = 0f;
            Mostrar(paginaMundo);
        }

        public void Cerrar()
        {
            if (estado != Estado.Viendo && estado != Estado.Entrando) return;
            grupo.blocksRaycasts = false; grupo.interactable = false;
            estado = Estado.Saliendo; vuelo = 0f;
        }

        void Terminar()
        {
            estado = Estado.Libre;
            grupo.alpha = 0f;
            if (jugador != null) jugador.enabled = true;
            if (camaraJugador != null) camaraJugador.enabled = true;
            if (hudJugador != null) hudJugador.enabled = true;
            relojMundo = 0f;
        }

        public void Cambiar(int paso) { if (estado == Estado.Viendo || estado == Estado.Entrando) Mostrar(pagina + paso); }

        void Mostrar(int i)
        {
            int n = Paginas.Length;
            pagina = (i % n + n) % n;
            var pg = Paginas[pagina];
            titulo.text = pg.titulo; cuerpo.text = pg.texto;
            contador.text = $"{pagina + 1} / {n}";
            var sb = new System.Text.StringBuilder();
            for (int j = 0; j < n; j++) sb.Append(j == pagina ? "●  " : "○  ");
            puntos.text = sb.ToString().TrimEnd();
            if (pagina != paginaMundo || hayPendiente) Pasar(pagina);
            // Aeropedia: la pagina leida queda registrada con su imagen
            var tex = porPagina[pagina];
            if (tex != null) CatalogoAeropedia.RegistrarEvil("evil_" + tex.name, Capital(pg.titulo), pg.texto, tex);
        }

        static string Capital(string s)
        {
            s = s.ToLowerInvariant();
            int i = 0; while (i < s.Length && !char.IsLetter(s[i])) i++;
            return i < s.Length ? s.Substring(0, i) + char.ToUpperInvariant(s[i]) + s.Substring(i + 1) : s;
        }

        // ------------------------------------------------------------ interfaz (la de los kioscos del Hub, en rojo)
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

            // ficha de vidrio rojo a la derecha
            var borde = Img("Ficha", raiz.transform, redondo, new Color(1f, 0.42f, 0.46f, 0.95f), true);
            Ancla(borde.rectTransform, new Vector2(0.555f, 0.17f), new Vector2(0.905f, 0.86f), Vector2.zero, Vector2.zero);
            var panel = Img("Vidrio", borde.transform, redondo, new Color(0.17f, 0.02f, 0.045f, 0.93f), true);
            Ancla(panel.rectTransform, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
            var brilloFicha = Img("Brillo", panel.transform, redondo, new Color(1f, 1f, 1f, 0.06f), true);
            Ancla(brilloFicha.rectTransform, new Vector2(0f, 0.86f), Vector2.one, new Vector2(10f, 0f), new Vector2(-10f, -8f));

            titulo = Txt("Titulo", panel.transform, 46, RojoClaro, TextAnchor.UpperLeft);
            Ancla(titulo.rectTransform, new Vector2(0f, 0.74f), Vector2.one, new Vector2(40f, 0f), new Vector2(-40f, -30f));
            var linea = Img("Linea", panel.transform, null, new Color(1f, 0.42f, 0.46f, 0.5f));
            Ancla(linea.rectTransform, new Vector2(0f, 0.74f), new Vector2(1f, 0.74f), new Vector2(40f, -1f), new Vector2(-40f, 1f));
            cuerpo = Txt("Cuerpo", panel.transform, 31, new Color(1f, 0.93f, 0.93f), TextAnchor.UpperLeft, false);
            cuerpo.resizeTextForBestFit = true; cuerpo.resizeTextMinSize = 20; cuerpo.resizeTextMaxSize = 31;
            cuerpo.lineSpacing = 1.1f;
            Ancla(cuerpo.rectTransform, new Vector2(0f, 0.13f), new Vector2(1f, 0.72f), new Vector2(40f, 0f), new Vector2(-40f, -22f));
            var ayuda = Txt("Ayuda", panel.transform, 21, new Color(1f, 0.75f, 0.77f, 0.85f), TextAnchor.MiddleCenter);
            ayuda.text = "A / D o ← → cambian de página     E o Esc cierran";
            Ancla(ayuda.rectTransform, Vector2.zero, new Vector2(1f, 0.12f), new Vector2(20f, 8f), new Vector2(-20f, 0f));

            // esferas ‹ › a los lados (como en el Hub)
            Boton(Orbe("Anterior", raiz.transform, new Vector2(0f, 0.5f), new Vector2(110f, 0f), 120f, "‹", 86).gameObject).onClick.AddListener(() => Cambiar(-1));
            Boton(Orbe("Siguiente", raiz.transform, new Vector2(1f, 0.5f), new Vector2(-110f, 0f), 120f, "›", 86).gameObject).onClick.AddListener(() => Cambiar(1));

            // contador y puntos debajo de la pantalla
            contador = Txt("Contador", raiz.transform, 42, Color.white, TextAnchor.MiddleCenter);
            Colocar(contador.rectTransform, new Vector2(0.29f, 0f), new Vector2(0f, 120f), new Vector2(300f, 64f));
            Contorno(contador);
            puntos = Txt("Puntos", raiz.transform, 30, RojoClaro, TextAnchor.MiddleCenter);
            Colocar(puntos.rectTransform, new Vector2(0.29f, 0f), new Vector2(0f, 70f), new Vector2(500f, 50f));
            Contorno(puntos);

            // boton rojo de cerrar (arriba a la derecha, como en el Hub)
            if (cerrar != null)
            {
                var c = Img("Cerrar", raiz.transform, cerrar, Color.white); c.preserveAspect = true; c.raycastTarget = true;
                Colocar(c.rectTransform, new Vector2(1f, 1f), new Vector2(-110f, -70f), new Vector2(144f, 66f));
                Boton(c.gameObject).onClick.AddListener(Cerrar);
            }
            else
            {
                var c = Img("Cerrar", raiz.transform, redondo, Rojo, true); c.raycastTarget = true;
                Colocar(c.rectTransform, new Vector2(1f, 1f), new Vector2(-110f, -70f), new Vector2(120f, 62f));
                Boton(c.gameObject).onClick.AddListener(Cerrar);
                var x = Txt("X", c.transform, 34, Color.white, TextAnchor.MiddleCenter); x.text = "X";
                Ancla(x.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }
        }

        // esfera de vidrio roja con su aro de luz y un simbolo encima
        Image Orbe(string nombre, Transform padre, Vector2 ancla, Vector2 pos, float tam, string simbolo, int tamTexto)
        {
            var img = Img(nombre, padre, orbe, RojoOrbe); img.preserveAspect = true; img.raycastTarget = true;
            Colocar(img.rectTransform, ancla, pos, new Vector2(tam, tam));
            if (brillo != null)
            {
                var b = Img("Brillo", img.transform, brillo, new Color(1f, 1f, 1f, 0.9f)); b.preserveAspect = true;
                Colocar(b.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(tam * 1.08f, tam * 1.08f));
            }
            var t = Txt("Simbolo", img.transform, tamTexto, Color.white, TextAnchor.MiddleCenter);
            t.text = simbolo; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            Colocar(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(tam, tam));
            Contorno(t);
            return img;
        }

        static Button Boton(GameObject go)
        {
            var b = go.AddComponent<Button>();
            var c = b.colors;
            c.normalColor = new Color(1f, 0.94f, 0.94f); c.highlightedColor = Color.white; c.pressedColor = new Color(0.8f, 0.6f, 0.6f); c.fadeDuration = 0.08f;
            b.colors = c;
            return b;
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

        static void Contorno(Text t)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = Vino; o.effectDistance = new Vector2(2f, -2f);
        }

        static void Colocar(RectTransform rt, Vector2 ancla, Vector2 pos, Vector2 tam)
        { rt.anchorMin = rt.anchorMax = ancla; rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = tam; }

        static void Ancla(RectTransform rt, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
        { rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = offMin; rt.offsetMax = offMax; }

        // rectangulo blanco de esquinas redondeadas (9-slice); con radio = tam/2 es un circulo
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
            var borde = Mathf.Min(radio, tam / 2 - 1);
            return Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(borde, borde, borde, borde));
        }
    }
}

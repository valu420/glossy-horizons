// Mariposario (parte 5): especies de mariposas para el minijuego y estelas de color. Lo llama LookFrutiger.Mariposario.
//   - Tres especies especiales, modeladas en Blender (ArteFuente/Mariposario/mariposario_blender.py):
//       Prisma       : alas facetadas de vidrio tallado, cada una de un color (azul, naranja, lima, amarillo).
//       Mensajera    : cromo verde líquido, alas infladas con borde grueso.
//       Cuarzo Rosa  : gelatina rosa con nervaduras en relieve y antenas en gancho.
//     Cada una se guarda como prefab en Shared/Prefabs/Mariposas (para usarlas en el minijuego) y se sueltan 4 de
//     cada una en el mariposario. MariposaCristal.especie / .color dicen qué mariposa es.
//   - Estelas onduladas (EstelaMariposa): una cinta ancha y suave con hilos de luz finos que la cruzan haciendo olas,
//     y burbujitas translúcidas (como las ondas de luz Frutiger). Las especiales tienen estelas más vistosas:
//       Prisma      : cuatro cintas de colores trenzadas en espiral + destellos de arcoíris.
//       Mensajera   : cinta verde cromada en zigzag rápido + gotitas de cromo líquido que caen.
//       Cuarzo Rosa : cinta de seda rosa-lila ancha y lenta + lluvia de destellos rosados que titilan.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using HP = GlossyHorizons.Core.EditorTools.HubPlaygroundBuilder;
using Object = UnityEngine.Object;

public static partial class LookFrutiger
{
    const string CarpetaPrefabsMariposas = "Assets/_Project/Shared/Prefabs/Mariposas";
    enum EstiloEstela { Normal, Prisma, Mensajera, Cuarzo, Dorada }

    // ------------------------------------------------------------------ materiales de la estela
    static Material matOla, matHilo, matBurbujaEstela, matDestello;

    static Material MaterialParticulaMariposario(string nombre, Texture2D tex, bool aditivo)
    {
        var m = MaterialNuevo($"{CarpetaMatsMariposario}/{nombre}.mat", "Universal Render Pipeline/Particles/Unlit");
        if (m == null) return null;
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", aditivo ? 2f : 0f); m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)(aditivo ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (aditivo) m.EnableKeyword("_BLENDMODE_ADD"); else m.DisableKeyword("_BLENDMODE_ADD");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void CargarMaterialesEstela()
    {
        if (matOla != null && matHilo != null && matBurbujaEstela != null && matDestello != null) return;
        const string T = "Assets/_Project/Shared/Textures/";
        // ola: banda suave con un filo de luz cerca de un borde (como las cintas de luz del fondo Frutiger)
        var ola = TexturaGenerada(T + "T_EstelaOla.png", 8, 128, (u, v) =>
        {
            float d = (v - 0.5f) * 2f;
            float banda = 0.5f * Mathf.Exp(-d * d / 0.35f);
            float filo = 0.75f * Mathf.Exp(-Mathf.Pow((v - 0.36f) / 0.025f, 2f)) + 0.35f * Mathf.Exp(-Mathf.Pow((v - 0.66f) / 0.04f, 2f));
            return new Color(1f, 1f, 1f, Mathf.Clamp01(banda + filo));
        });
        // hilo: línea fina de luz con halo
        var hilo = TexturaGenerada(T + "T_EstelaHilo.png", 8, 64, (u, v) =>
        {
            float d = Mathf.Abs(v - 0.5f) * 2f;
            return new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Exp(-(d / 0.18f) * (d / 0.18f)) + 0.3f * Mathf.Exp(-(d / 0.6f) * (d / 0.6f))));
        });
        // burbujita: disco translúcido lleno, borde apenas marcado y un brillito
        var burbuja = TexturaGenerada(T + "T_BurbujaEstela2.png", 64, 64, (u, v) =>
        {
            float r = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;
            float a = Mathf.SmoothStep(1f, 0.92f, r) * (0.45f + 0.35f * Mathf.SmoothStep(0.7f, 0.95f, r));
            float brillo = Mathf.Exp(-((u - 0.38f) * (u - 0.38f) + (v - 0.64f) * (v - 0.64f)) * 160f) * 0.8f;
            return new Color(1f, 1f, 1f, Mathf.Clamp01(a + brillo));
        });
        // destello: estrella de cuatro puntas
        var destello = TexturaGenerada(T + "T_DestelloEstrella.png", 64, 64, (u, v) =>
        {
            float x = Mathf.Abs(u - 0.5f) * 2f, y = Mathf.Abs(v - 0.5f) * 2f;
            float rayos = Mathf.Exp(-x * 14f) * Mathf.Exp(-y * 2.2f) + Mathf.Exp(-y * 14f) * Mathf.Exp(-x * 2.2f);
            float centro = Mathf.Exp(-(x * x + y * y) * 18f);
            return new Color(1f, 1f, 1f, Mathf.Clamp01(rayos + centro));
        });
        matOla = MaterialParticulaMariposario("Mariposario_EstelaOla", ola, false);
        matHilo = MaterialParticulaMariposario("Mariposario_EstelaHilo", hilo, true);
        matBurbujaEstela = MaterialParticulaMariposario("Mariposario_BurbujaEstela", burbuja, false);
        matDestello = MaterialParticulaMariposario("Mariposario_Destello", destello, true);
    }

    // ------------------------------------------------------------------ estela
    static Gradient Degrade(Color[] colores, float alfa)
    {
        var gr = new Gradient();
        int n = Mathf.Clamp(colores.Length, 1, 7);
        var ck = new GradientColorKey[Mathf.Max(n, 2)];
        for (int i = 0; i < ck.Length; i++) ck[i] = new GradientColorKey(colores[Mathf.Min(i, n - 1)], ck.Length == 1 ? 0f : i / (float)(ck.Length - 1));
        gr.SetKeys(ck, new[] { new GradientAlphaKey(alfa, 0f), new GradientAlphaKey(alfa * 0.6f, 0.45f), new GradientAlphaKey(0f, 1f) });
        return gr;
    }

    static EstelaMariposa.Cinta Cinta(Transform padre, string nombre, Material mat, float ancho, float tiempo, Gradient color,
                                     float lado, float alto, float frecuencia, float fase, bool helice)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        var tr = go.AddComponent<TrailRenderer>();
        tr.sharedMaterial = mat;
        tr.time = tiempo;
        tr.minVertexDistance = 0.04f;
        tr.widthMultiplier = ancho;
        tr.widthCurve = new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(0.12f, 1f), new Keyframe(0.6f, 0.7f), new Keyframe(1f, 0f));
        tr.numCapVertices = 4; tr.numCornerVertices = 2;
        tr.textureMode = LineTextureMode.Stretch;
        tr.alignment = LineAlignment.View;
        tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tr.receiveShadows = false;
        tr.colorGradient = color;
        return new EstelaMariposa.Cinta { punto = go.transform, base_ = new Vector3(0f, 0f, -0.06f), amplitudLado = lado, amplitudAlto = alto, frecuencia = frecuencia, fase = fase, helice = helice };
    }

    static ParticleSystem ParticulasEstela(Transform padre, string nombre, Material mat, Color a, Color b, float porMetro,
                                           Vector2 vida, Vector2 tam, float gravedad, bool titilar)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = new Vector3(0f, 0f, -0.06f);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true; main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(vida.x, vida.y);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
        main.startSize = new ParticleSystem.MinMaxCurve(tam.x, tam.y);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = gravedad;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 80;
        main.startColor = new ParticleSystem.MinMaxGradient(a, b);
        var em = ps.emission; em.rateOverTime = 0f; em.rateOverDistance = porMetro;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.1f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.12f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        if (titilar)
        {
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.2f), new Keyframe(0.15f, 1f), new Keyframe(0.3f, 0.45f),
                                                                            new Keyframe(0.45f, 1f), new Keyframe(0.65f, 0.4f), new Keyframe(0.8f, 0.9f), new Keyframe(1f, 0f)));
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
        }
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }

    /// <summary>Estela ondulada detrás de una mariposa, según el estilo. "colores" es su color (o sus colores, la Prisma).</summary>
    static void AgregarEstela(Transform mariposa, EstiloEstela estilo, params Color[] colores)
    {
        CargarMaterialesEstela();
        if (colores == null || colores.Length == 0) return;
        var vieja = mariposa.Find("Estela");
        if (vieja != null) Object.DestroyImmediate(vieja.gameObject);
        var raizEstela = new GameObject("Estela").transform;
        raizEstela.SetParent(mariposa, false);
        var cintas = new List<EstelaMariposa.Cinta>();
        Color c = colores[0];
        Color Claro(Color x, float k) => Color.Lerp(x, Color.white, k);

        switch (estilo)
        {
            case EstiloEstela.Prisma:
                // cuatro cintas de colores trenzadas en espiral, con un hilo blanco al centro
                for (int i = 0; i < colores.Length; i++)
                    cintas.Add(Cinta(raizEstela, "Cinta_" + i, matOla, 0.16f, 2.0f, Degrade(new[] { Claro(colores[i], 0.2f), colores[i] }, 0.75f),
                                     0.14f, 0.14f, 6.5f, i * Mathf.PI * 2f / colores.Length, true));
                cintas.Add(Cinta(raizEstela, "Hilo", matHilo, 0.035f, 1.6f, Degrade(new[] { Color.white, Claro(colores[0], 0.5f) }, 0.9f), 0.03f, 0.03f, 9f, 0f, true));
                var arcoiris = ParticulasEstela(raizEstela, "Destellos", matDestello, Color.white, Color.white, 9f, new Vector2(0.8f, 1.6f), new Vector2(0.08f, 0.2f), -0.02f, true);
                var m = arcoiris.main;
                var rg = new Gradient();
                rg.SetKeys(new[] { new GradientColorKey(colores[0], 0f), new GradientColorKey(colores[1 % colores.Length], 0.33f),
                                   new GradientColorKey(colores[2 % colores.Length], 0.66f), new GradientColorKey(colores[3 % colores.Length], 1f) },
                           new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
                m.startColor = new ParticleSystem.MinMaxGradient(rg) { mode = ParticleSystemGradientMode.RandomColor };
                break;

            case EstiloEstela.Mensajera:
                // cinta verde cromada en zigzag rápido, dos hilos de luz y gotitas de cromo líquido que caen
                cintas.Add(Cinta(raizEstela, "Cinta", matOla, 0.3f, 1.8f, Degrade(new[] { Claro(c, 0.45f), c, new Color(0.1f, 0.55f, 0.1f) }, 0.6f), 0.1f, 0.03f, 10f, 0f, false));
                cintas.Add(Cinta(raizEstela, "Hilo_1", matHilo, 0.035f, 1.5f, Degrade(new[] { Color.white, Claro(c, 0.5f) }, 0.95f), 0.2f, 0.05f, 10f, 0.6f, false));
                cintas.Add(Cinta(raizEstela, "Hilo_2", matHilo, 0.025f, 1.5f, Degrade(new[] { Claro(c, 0.6f), c }, 0.9f), 0.17f, 0.08f, 10f, Mathf.PI + 0.6f, false));
                ParticulasEstela(raizEstela, "Gotas", matBurbujaEstela, Claro(c, 0.3f), new Color(0.15f, 0.6f, 0.1f), 7f, new Vector2(0.7f, 1.3f), new Vector2(0.04f, 0.1f), 0.35f, false);
                ParticulasEstela(raizEstela, "Brillos", matDestello, Color.white, Claro(c, 0.6f), 4f, new Vector2(0.3f, 0.6f), new Vector2(0.06f, 0.14f), 0f, true);
                break;

            case EstiloEstela.Cuarzo:
                // seda rosa-lila ancha y lenta, hilos claros y lluvia de destellos rosados
                cintas.Add(Cinta(raizEstela, "Seda", matOla, 0.42f, 2.2f, Degrade(new[] { Claro(c, 0.35f), c, new Color(0.75f, 0.45f, 1f) }, 0.55f), 0.18f, 0.08f, 3.5f, 0f, false));
                cintas.Add(Cinta(raizEstela, "Hilo_1", matHilo, 0.03f, 1.8f, Degrade(new[] { Color.white, Claro(c, 0.4f) }, 0.9f), 0.24f, 0.1f, 3.5f, 1.1f, false));
                cintas.Add(Cinta(raizEstela, "Hilo_2", matHilo, 0.025f, 1.8f, Degrade(new[] { Claro(c, 0.7f), new Color(0.85f, 0.6f, 1f) }, 0.85f), 0.2f, 0.12f, 3.5f, Mathf.PI + 0.4f, false));
                ParticulasEstela(raizEstela, "Destellos", matDestello, Color.white, Claro(c, 0.2f), 14f, new Vector2(0.9f, 1.8f), new Vector2(0.07f, 0.18f), 0.05f, true);
                ParticulasEstela(raizEstela, "Burbujas", matBurbujaEstela, Claro(c, 0.3f), new Color(0.8f, 0.55f, 1f), 4f, new Vector2(1f, 1.8f), new Vector2(0.04f, 0.1f), -0.03f, false);
                break;

            case EstiloEstela.Dorada:
            {
                // seda de oro: tres cintas anchas que se entrelazan despacio (como ondas de luz dorada), dos hilos de
                // luz casi blancos y polvo de oro que titila y cae despacito
                var oroClaro = new Color(1f, 0.92f, 0.6f); var oro = new Color(1f, 0.74f, 0.18f); var oroHondo = new Color(0.85f, 0.5f, 0.05f);
                cintas.Add(Cinta(raizEstela, "Seda_1", matOla, 0.44f, 2.8f, Degrade(new[] { oroClaro, oro, oroHondo }, 0.6f), 0.18f, 0.1f, 3f, 0f, false));
                cintas.Add(Cinta(raizEstela, "Seda_2", matOla, 0.32f, 2.6f, Degrade(new[] { Color.white, oroClaro, oro }, 0.5f), 0.22f, 0.12f, 3f, 2.1f, false));
                cintas.Add(Cinta(raizEstela, "Seda_3", matOla, 0.24f, 2.4f, Degrade(new[] { oro, oroHondo }, 0.45f), 0.16f, 0.14f, 3f, 4.2f, false));
                cintas.Add(Cinta(raizEstela, "Hilo_1", matHilo, 0.035f, 2.2f, Degrade(new[] { Color.white, oroClaro }, 0.95f), 0.26f, 0.08f, 3f, 1.0f, false));
                cintas.Add(Cinta(raizEstela, "Hilo_2", matHilo, 0.025f, 2.2f, Degrade(new[] { oroClaro, oro }, 0.9f), 0.2f, 0.15f, 3f, 3.6f, false));
                ParticulasEstela(raizEstela, "Polvo_de_Oro", matDestello, Color.white, oro, 34f, new Vector2(1f, 2.2f), new Vector2(0.06f, 0.18f), 0.08f, true);
                ParticulasEstela(raizEstela, "Escarcha", matDestello, oroClaro, Color.white, 26f, new Vector2(1.4f, 2.6f), new Vector2(0.02f, 0.06f), 0.35f, true);
                ParticulasEstela(raizEstela, "Chispas", matBurbujaEstela, oroClaro, oro, 6f, new Vector2(1.2f, 2.2f), new Vector2(0.025f, 0.06f), 0.15f, false);
                break;
            }

            default:
                // armoniosa: una ola suave del color de la mariposa y dos hilos de luz que la cruzan
                cintas.Add(Cinta(raizEstela, "Ola", matOla, 0.26f, 1.5f, Degrade(new[] { Claro(c, 0.25f), c }, 0.5f), 0.07f, 0.03f, 5f, 0f, false));
                cintas.Add(Cinta(raizEstela, "Hilo_1", matHilo, 0.025f, 1.3f, Degrade(new[] { Color.white, Claro(c, 0.55f) }, 0.85f), 0.15f, 0.05f, 6.5f, 0f, false));
                cintas.Add(Cinta(raizEstela, "Hilo_2", matHilo, 0.018f, 1.3f, Degrade(new[] { Claro(c, 0.7f), Claro(c, 0.3f) }, 0.7f), 0.11f, 0.06f, 6.5f, Mathf.PI, false));
                ParticulasEstela(raizEstela, "Burbujas", matBurbujaEstela, Claro(c, 0.2f), c, 2.5f, new Vector2(0.8f, 1.5f), new Vector2(0.03f, 0.09f), -0.02f, false);
                break;
        }
        var est = mariposa.gameObject.GetComponent<EstelaMariposa>();
        if (est == null) est = mariposa.gameObject.AddComponent<EstelaMariposa>();
        est.cintas = cintas.ToArray();
    }

    // ------------------------------------------------------------------ especies
    struct Especie
    {
        public string nombre, modelo;
        public EstiloEstela estilo;
        public Color[] estela;
        public Func<string, Material> material;
        public Vector2 escala;
        public bool especial;                                   // se sueltan aparte en el mariposario
        public int cantidad;                                    // cuántas se sueltan (0 = las de siempre)
        // ficha de la Mariposapedia
        public string cientifico, rareza, alas, textoEstela, habitat, descripcion;
        public int estrellas;
        public Color colorRareza;
    }

    static readonly Dictionary<string, GameObject> prefabsEspecies = new Dictionary<string, GameObject>();

    /// <summary>Guarda los prefabs de todas las especies y arma en la escena los datos de la Mariposapedia
    /// (fichas + prefabs + sprites estilo Windows Vista del HUD).</summary>
    static DatosMariposapedia CrearDatosMariposapedia(Transform raiz)
    {
        prefabsEspecies.Clear();
        var go = new GameObject("Mariposapedia_Datos");
        go.transform.SetParent(raiz, false);
        var datos = go.AddComponent<DatosMariposapedia>();
        var lista = new List<DatosMariposapedia.Especie>();
        foreach (var e in Especies())
        {
            var prefab = PrefabEspecie(e);
            if (prefab == null) continue;
            prefabsEspecies[e.nombre] = prefab;
            lista.Add(new DatosMariposapedia.Especie
            {
                nombre = "Mariposa " + (e.nombre.StartsWith("Cristal") ? "de Cristal" : e.nombre), cientifico = e.cientifico, prefab = prefab,
                rareza = e.rareza, estrellas = e.estrellas, colorRareza = e.colorRareza, color = e.estela[0],
                alas = e.alas, estela = e.textoEstela, habitat = e.habitat, descripcion = e.descripcion, colores = e.estela,
            });
        }
        lista.Sort((a, b) => a.estrellas.CompareTo(b.estrellas));     // por rareza: común, rara, ultra rara, mega rara, vulnerable
        datos.especies = lista.ToArray();
        Sprite S(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(SpritesHUD + n);
        datos.ventana = S("T_VistaVentana.png"); datos.reflejo = S("T_VistaReflejo.png"); datos.barra = S("T_VistaBarraHerramientas.png");
        datos.boton = S("T_VistaBoton.png"); datos.botonAzul = S("T_VistaBotonAzul.png"); datos.cliente = S("T_VistaCliente.png");
        datos.detalles = S("T_VistaDetalles.png"); datos.cerrar = S("T_VistaCerrar.png"); datos.orbe = S("T_BotonColor.png");
        datos.brillo = S("T_BotonOrbeBrillo.png");
        return datos;
    }

    static List<Especie> Especies()
    {
        var sR = Cristal("Mariposa_Prisma_Naranja", new Color(1f, 0.35f, 0.12f), 0.8f, 0.45f);
        var iR = Cristal("Mariposa_Prisma_Amarillo", new Color(1f, 0.8f, 0.08f), 0.8f, 0.45f);
        var sL = Cristal("Mariposa_Prisma_Azul", new Color(0.08f, 0.6f, 0.95f), 0.8f, 0.45f);
        var iL = Cristal("Mariposa_Prisma_Lima", new Color(0.45f, 0.9f, 0.12f), 0.8f, 0.45f);
        var cuerpoP = Cristal("Mariposa_Prisma_Cuerpo", new Color(0.25f, 0.4f, 1f), 0.85f, 0.35f);

        var cromo = MaterialNuevo($"{CarpetaMatsMariposario}/Mariposa_Mensajera_CromoVerde.mat", "Universal Render Pipeline/Lit");
        if (cromo != null)
        {
            cromo.SetColor("_BaseColor", new Color(0.32f, 0.85f, 0.1f));
            cromo.SetFloat("_Metallic", 0.85f); cromo.SetFloat("_Smoothness", 0.95f);
            cromo.EnableKeyword("_EMISSION"); cromo.SetColor("_EmissionColor", new Color(0.1f, 0.3f, 0.02f));
            cromo.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(cromo);
        }
        var rosa = Cristal("Mariposa_CuarzoRosa", new Color(1f, 0.32f, 0.6f), 0.86f, 0.35f);

        var azulCristal = Cristal("Mariposa_Cristal_Azul", new Color(0.12f, 0.40f, 1.00f), 0.72f, 0.3f);

        // textos cortos: caben en el panel de la enciclopedia sin cortarse
        return new List<Especie>
        {
            new Especie { nombre = "Cristal", modelo = "Mariposa_Cristal", estilo = EstiloEstela.Normal, escala = Vector2.one,
                          estela = new[] { new Color(0.12f, 0.45f, 1f) }, material = _ => azulCristal,
                          cientifico = "Vitrea aeroensis", rareza = "COMÚN", estrellas = 1, colorRareza = new Color(0.2f, 0.68f, 0.45f),
                          alas = "Vidrio grueso y transparente, en seis colores.",
                          textoEstela = "Una ola suave de su color.",
                          habitat = "Glaciar de Vítrea (Cyber Glacier).",
                          descripcion = "Nació en el Glaciar de Vítrea, donde la luz queda atrapada en el hielo y se vuelve color. " +
                                        "Sus alas de vidrio dejan pasar el cielo y lo devuelven más brillante. Vuela en bandadas " +
                                        "que parecen vitrales en movimiento." },
            new Especie { nombre = "Prisma", modelo = "Mariposa_Prisma", estilo = EstiloEstela.Prisma, escala = new Vector2(0.95f, 1.15f), especial = true,
                          estela = new[] { new Color(0.1f, 0.6f, 1f), new Color(1f, 0.4f, 0.12f), new Color(0.45f, 0.95f, 0.15f), new Color(1f, 0.85f, 0.1f) },
                          material = n => n.StartsWith("Ala_Sup_R") ? sR : n.StartsWith("Ala_Inf_R") ? iR : n.StartsWith("Ala_Sup_L") ? sL : n.StartsWith("Ala_Inf_L") ? iL : cuerpoP,
                          cientifico = "Prismatica quadricolor", rareza = "MEGA RARA", estrellas = 4, colorRareza = new Color(1f, 0.55f, 0.08f),
                          alas = "Cuatro alas talladas: azul, naranja, lima y amarillo.",
                          textoEstela = "Cuatro cintas trenzadas y destellos de arcoíris.",
                          habitat = "Bahía Portalia (Frutiger Metro).",
                          descripcion = "Viene de Bahía Portalia, un puerto digital donde las páginas de inicio brillaban en cuatro " +
                                        "colores. Sus alas facetadas descomponen la luz como un prisma. Casi nunca se deja ver: " +
                                        "al pasar deja un arcoíris trenzado." },
            new Especie { nombre = "Mensajera", modelo = "Mariposa_Mensajera", estilo = EstiloEstela.Mensajera, escala = new Vector2(0.95f, 1.1f), especial = true,
                          estela = new[] { new Color(0.35f, 1f, 0.15f) }, material = _ => cromo,
                          cientifico = "Nuntia chromata", rareza = "ULTRA RARA", estrellas = 3, colorRareza = new Color(0.55f, 0.28f, 0.95f),
                          alas = "Cromo verde líquido, con borde grueso.",
                          textoEstela = "Zigzag verde con gotitas de cromo.",
                          habitat = "Archipiélago En Línea (Technozen).",
                          descripcion = "Viaja entre las islas del Archipiélago En Línea llevando mensajes por cables de luz. Es tan " +
                                        "rápida que su estela hace zigzag. Si te mira fijamente, quizá te mande un zumbido." },
            new Especie { nombre = "Cuarzo Rosa", modelo = "Mariposa_CuarzoRosa", estilo = EstiloEstela.Cuarzo, escala = new Vector2(0.95f, 1.1f), especial = true,
                          estela = new[] { new Color(1f, 0.35f, 0.65f) }, material = _ => rosa,
                          cientifico = "Gelatina rosea", rareza = "RARA", estrellas = 2, colorRareza = new Color(0.95f, 0.3f, 0.6f),
                          alas = "Gelatina rosa con nervaduras y antenas en gancho.",
                          textoEstela = "Seda rosa y lila con destellos.",
                          habitat = "Rosaluz, la isla caramelo (Frutiger rosa).",
                          descripcion = "Llega de Rosaluz, una isla de playas de azúcar y burbujas rosadas. Es dulce, brillante y " +
                                        "blandita como una gomita, y vuela despacio dejando una seda llena de destellos." },
            new Especie { nombre = "Dorada", modelo = "Mariposa_Dorada", estilo = EstiloEstela.Dorada, escala = new Vector2(1.15f, 1.25f), especial = true, cantidad = 1,
                          estela = new[] { new Color(1f, 0.78f, 0.25f) }, material = _ => MaterialOro(),
                          cientifico = "Aurea solennis", rareza = "VULNERABLE", estrellas = 5, colorRareza = new Color(0.82f, 0.56f, 0.04f),
                          alas = "Oro tallado en facetas, con filigrana y colas largas.",
                          textoEstela = "Seda dorada y lluvia de escarcha de oro.",
                          habitat = "Solenne, la ciudad áurea (Golden Aero).",
                          descripcion = "La reina del mariposario, nacida en Solenne, donde el atardecer vuelve oro el cristal. Está " +
                                        "en peligro de extinción: en los mercados ilegales de la Zona Dark Aero venden sus alas como " +
                                        "joyas. Este jardín es uno de sus últimos refugios." },
        };
    }

    /// <summary>Oro con escarcha (shader Glossy/OroEscarcha): brilla en cualquier lugar y chispea al moverse.</summary>
    static Material MaterialOro()
    {
        var m = MaterialNuevo($"{CarpetaMatsMariposario}/Mariposa_Dorada_Escarcha.mat", "Glossy/OroEscarcha");
        if (m == null)
        {
            m = MaterialNuevo($"{CarpetaMatsMariposario}/Mariposa_Dorada_Oro.mat", "Universal Render Pipeline/Lit");
            if (m == null) return HP.mChrome;
            m.SetColor("_BaseColor", new Color(1f, 0.8f, 0.32f)); m.SetFloat("_Metallic", 1f); m.SetFloat("_Smoothness", 0.93f);
            EditorUtility.SetDirty(m);
            return m;
        }
        m.SetFloat("_Escarcha", 90f); m.SetFloat("_Intensidad", 3f); m.SetFloat("_Emision", 0.22f);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Las piezas que en el modelo tienen el material "Gema" (diamantes de la Dorada) usan "gema"; Instanciar
    /// pone un solo material por pieza, así que se corrige casilla por casilla mirando el modelo original.</summary>
    static void AplicarGemas(GameObject inst, GameObject modelo, Material gema)
    {
        var originales = new Dictionary<string, Material[]>();
        foreach (var r in modelo.GetComponentsInChildren<Renderer>(true)) originales[r.name] = r.sharedMaterials;
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
        {
            if (!originales.TryGetValue(r.name, out var orig)) continue;
            var lista = r.sharedMaterials;
            bool cambio = false;
            for (int i = 0; i < lista.Length && i < orig.Length; i++)
                if (orig[i] != null && orig[i].name.StartsWith("Gema")) { lista[i] = gema; cambio = true; }
            if (cambio) r.sharedMaterials = lista;
        }
    }

    /// <summary>Arma la mariposa de una especie (alas en bisagras, MariposaCristal, estela) y la guarda como prefab.</summary>
    static GameObject PrefabEspecie(Especie e)
    {
        var modelo = ModeloMariposario(e.modelo);
        if (modelo == null) return null;
        if (!AssetDatabase.IsValidFolder("Assets/_Project/Shared/Prefabs")) AssetDatabase.CreateFolder("Assets/_Project/Shared", "Prefabs");
        if (!AssetDatabase.IsValidFolder(CarpetaPrefabsMariposas)) AssetDatabase.CreateFolder("Assets/_Project/Shared/Prefabs", "Mariposas");
        float giro = GiroFrente(modelo, go => CentroHorizontal(go, "Cabeza") - CentroHorizontal(go, "Cuerpo"));
        var tmp = new GameObject("tmp_mariposa");
        try
        {
            var m = Mariposa(tmp.transform, modelo, giro, e.modelo, Vector3.zero, 0f, 1f, e.material, Vector3.zero);
            var vuelo = m.GetComponent<MariposaCristal>();
            vuelo.especie = e.nombre; vuelo.color = e.estela[0];
            AgregarEstela(m, e.estilo, e.estela);
            if (e.estilo == EstiloEstela.Dorada) AplicarGemas(m.gameObject, modelo, Cristal("Mariposa_Dorada_Gema", new Color(0.92f, 0.98f, 1f), 0.85f, 0.7f));
            m.SetParent(null, false);
            var prefab = PrefabUtility.SaveAsPrefabAsset(m.gameObject, $"{CarpetaPrefabsMariposas}/{e.modelo}.prefab");
            Object.DestroyImmediate(m.gameObject);
            return prefab;
        }
        finally { Object.DestroyImmediate(tmp); }
    }

    static int MariposasEspeciales(Transform raiz, Vector3 centro, int porEspecie)
    {
        var g = HP.Group("Mariposas_Especiales", raiz, Vector3.zero);
        var azar = new System.Random(23);
        float Az(float a, float b) => a + (float)azar.NextDouble() * (b - a);
        int n = 0;
        foreach (var e in Especies())
        {
            if (!e.especial) continue;
            if (!prefabsEspecies.TryGetValue(e.nombre, out var prefab) || prefab == null) prefab = PrefabEspecie(e);
            if (prefab == null) continue;
            for (int i = 0; i < (e.cantidad > 0 ? e.cantidad : porEspecie); i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, g);
                go.name = $"{e.modelo}_{i}";
                go.transform.localPosition = HP.Ring(Az(0f, 360f), Az(4f, 15f), Az(1.5f, 4.5f));
                go.transform.localRotation = Quaternion.Euler(0f, Az(0f, 360f), 0f);
                go.transform.localScale = Vector3.one * Az(e.escala.x, e.escala.y);
                var vuelo = go.GetComponent<MariposaCristal>();
                vuelo.centro = centro; vuelo.radio = 16f; vuelo.altura = new Vector2(1.2f, 5.5f);
                n++;
            }
        }
        return n;
    }
}

// HU-46 (épica E11 · Cámara fotográfica): tomar fotografías dentro del juego.
// Va en el HUD junto a ModoCamaraHUD (lo arma CrearHUDJugador.Camara) y escucha su evento TomarFoto.
//
// Al disparar:
//   1. se captura lo que ve la cámara en ese momento: mismo encuadre, mismo zoom (campo de visión)
//      y, cuando exista (HU-48), el filtro y el marco elegidos. La interfaz de la cámara y el resto del HUD
//      NO salen en la foto: son un Canvas "Screen Space - Overlay", que no se dibuja al renderizar la cámara.
//   2. se guarda como JPG en el almacenamiento local (ver AlbumFotos)
//   3. efecto de cámara digital: sonido de obturador (Player/Audio/Camara/Obturador.wav), el visor se cierra
//      un instante (negro), destello blanco, y la camarita del personaje "patea" hacia atrás mientras él parpadea
//   4. confirmación: la foto aparece en el centro en una tarjeta con marco perla, vuela a la esquina y
//      se apila con las anteriores (al tomar varias seguidas se ve el montoncito, cada una un poco ladeada).
//      Debajo: "¡Foto guardada!" o "¡3 fotos guardadas!". Unos segundos después de la última, el montón se va.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class DisparoCamara : MonoBehaviour
{
    [Header("Interfaz (la arma CrearHUDJugador)")]
    public Image destello;                       // blanco a pantalla completa
    public RectTransform contenedor;             // donde se crean las tarjetas
    public RectTransform plantillaTarjeta;       // tarjeta apagada que se copia por cada foto (con un RawImage "Foto")
    public RectTransform etiqueta;               // pastilla "¡Foto guardada!" (debajo del montón)
    public Text texto;

    [Header("Foto")]
    [Tooltip("Ancho máximo de la foto en píxeles (si la pantalla es más grande se reduce, manteniendo la proporción)")]
    public int anchoMaximo = 2560;
    public float esperaEntreFotos = 0.3f;

    [Header("Sonido")]
    [Tooltip("Obturador (Player/Audio/Camara/Obturador.wav). Si falta, se usa uno generado por código.")]
    public AudioClip sonidoDisparo;
    [Range(0f, 1f)] public float volumen = 0.8f;

    [Header("Montón de fotos")]
    public int maximoEnMonton = 4;
    public float anchoEnMonton = 300f;
    [Tooltip("Segundos que se queda el montón después de la última foto")]
    public float duracionMonton = 3.2f;

    /// <summary>Marco elegido (HU-48): se pinta encima de la foto, con su transparencia. null = sin marco.</summary>
    public Texture Marco { get; set; }
    /// <summary>Filtro elegido (HU-48): material que se aplica a toda la foto. null = sin filtro.</summary>
    public Material Filtro { get; set; }

    /// <summary>La última foto tomada (para mostrarla en otros lados, p. ej. la Aeropedia).</summary>
    public Texture2D UltimaFoto { get; private set; }

    class Tarjeta
    {
        public RectTransform rt;
        public CanvasGroup grupo;
        public Texture2D tex;
        public float edad, angulo, lugar = -1f;  // lugar: posición en el montón (0 = arriba), suavizada
        public float alfa = 1f;
        public bool saliendo;
    }

    ModoCamaraHUD modo;
    AudioSource fuente;
    AudioClip sonidoGenerado;
    float ultimoDisparo = -99f, tDestello = 99f, tEtiqueta = 99f;
    readonly List<Tarjeta> tarjetas = new List<Tarjeta>();
    int enRafaga, guardadas, fallidas, pendientes;   // de las fotos del montón actual
    CanvasGroup grupoEtiqueta;
    float alfaMonton;

    // tiempos de cada tarjeta (segundos desde su foto)
    const float Aparece = 0.1f, Vuela = 0.8f, DuracionVuelo = 0.45f;

    void Awake()
    {
        modo = GetComponent<ModoCamaraHUD>();
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false; fuente.spatialBlend = 0f; fuente.ignoreListenerPause = true;
        if (sonidoDisparo == null) sonidoGenerado = CrearSonidoObturador();
        if (destello != null) destello.color = new Color(1f, 1f, 1f, 0f);
        if (plantillaTarjeta != null) plantillaTarjeta.gameObject.SetActive(false);
        if (etiqueta != null)
        {
            grupoEtiqueta = etiqueta.GetComponent<CanvasGroup>();
            if (grupoEtiqueta == null) grupoEtiqueta = etiqueta.gameObject.AddComponent<CanvasGroup>();
            grupoEtiqueta.alpha = 0f; grupoEtiqueta.blocksRaycasts = false;
        }
    }

    void OnEnable() { if (modo != null) modo.TomarFoto += Disparar; }
    void OnDisable() { if (modo != null) modo.TomarFoto -= Disparar; }

    void OnDestroy()
    {
        foreach (var t in tarjetas) if (t.tex != null && t.tex != UltimaFoto) Destroy(t.tex);
        if (UltimaFoto != null) Destroy(UltimaFoto);
        if (sonidoGenerado != null) Destroy(sonidoGenerado);
    }

    // ================================================================== disparo
    public void Disparar()
    {
        if (Time.unscaledTime - ultimoDisparo < esperaEntreFotos) return;
        ultimoDisparo = Time.unscaledTime;

        // 1) primero la foto (antes de cualquier efecto). Aeropedia (HU-53): ¿sale un momento para fotografiar?
        var momento = MomentoFoto.Evaluar(Camera.main);
        var nueva = Capturar();
        if (nueva == null) { modo.MostrarAviso("No se pudo tomar la foto"); return; }
        var anterior = UltimaFoto;
        UltimaFoto = nueva;
        if (anterior != null && !tarjetas.Exists(t => t.tex == anterior)) Destroy(anterior);

        // 2) guardar en el disco (en segundo plano)
        if (tarjetas.Count == 0) { enRafaga = guardadas = fallidas = 0; }
        enRafaga++; pendientes++;
        if (momento != null) { AeropediaHUD.SonarMomento(); momento.Registrar(nueva); }
        string idMomento = momento != null && momento.entrada != null ? momento.entrada.id : null;
        AlbumFotos.Guardar(nueva, ruta =>
        {
            if (ruta != null) RegistroAeropedia.AnotarFoto(ruta, idMomento);
            pendientes = Mathf.Max(0, pendientes - 1);
            if (ruta != null) guardadas++; else fallidas++;
            ActualizarTexto(true);
        });

        // 3) efectos: sonido, obturador, destello, la camarita y el personaje reaccionan
        var clip = sonidoDisparo != null ? sonidoDisparo : sonidoGenerado;
        if (clip != null) { fuente.pitch = Random.Range(0.97f, 1.03f); fuente.PlayOneShot(clip, volumen); }
        modo.Obturar();
        tDestello = 0f;
        if (modo.EnManos != null && modo.EnManos.Bot != null) modo.EnManos.Bot.Rafaga(0.5f);
        if (modo.AnimJugador != null) modo.AnimJugador.DispararCamara();

        // 4) confirmación: nueva tarjeta; las que seguían grandes en el centro se van ya al montón
        foreach (var t in tarjetas) t.edad = Mathf.Max(t.edad, Vuela);
        NuevaTarjeta(nueva);
        ActualizarTexto(false);
    }

    void NuevaTarjeta(Texture2D tex)
    {
        if (plantillaTarjeta == null || contenedor == null) return;
        var rt = Instantiate(plantillaTarjeta, contenedor);
        rt.name = "Tarjeta";
        rt.gameObject.SetActive(true);
        var foto = rt.GetComponentInChildren<RawImage>(true);
        if (foto != null) foto.texture = tex;
        var grupo = rt.GetComponent<CanvasGroup>();
        if (grupo == null) grupo = rt.gameObject.AddComponent<CanvasGroup>();
        grupo.blocksRaycasts = false;
        // ángulos alternados para que el montón se vea "desordenado" pero bonito
        float[] angulos = { -4f, 5f, -7f, 3f, 7f, -2f };
        var t = new Tarjeta { rt = rt, grupo = grupo, tex = tex, angulo = angulos[enRafaga % angulos.Length] };
        tarjetas.Add(t);
        if (etiqueta != null) etiqueta.SetAsLastSibling();
    }

    // Renderiza la cámara principal a una textura (sin el HUD) y la lee
    Texture2D Capturar()
    {
        var cam = Camera.main;
        if (cam == null) return null;
        int w = Screen.width, h = Screen.height;
        if (w > anchoMaximo) { h = Mathf.RoundToInt(h * (anchoMaximo / (float)w)); w = anchoMaximo; }
        if (w < 16 || h < 16) return null;

        var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        MomentoFoto.Ocultar(true);                          // los íconos de los momentos no salen en la foto (HU-52)
        var pedido = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, pedido)) RenderPipeline.SubmitRenderRequest(cam, pedido);
        else
        {
            var antes = cam.targetTexture;
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = antes;
        }
        MomentoFoto.Ocultar(false);

        if (Filtro != null)
        {
            var conFiltro = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(rt, conFiltro, Filtro);
            RenderTexture.ReleaseTemporary(rt);
            rt = conFiltro;
        }

        var activa = RenderTexture.active;
        RenderTexture.active = rt;
        if (Marco != null)
        {
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, w, h, 0);
            Graphics.DrawTexture(new Rect(0, 0, w, h), Marco);
            GL.PopMatrix();
        }
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false) { name = "Foto", wrapMode = TextureWrapMode.Clamp };
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
        tex.Apply(false);
        RenderTexture.active = activa;
        RenderTexture.ReleaseTemporary(rt);
        return tex;
    }

    void ActualizarTexto(bool golpecito)
    {
        if (texto == null) return;
        if (fallidas > 0) { texto.text = AlbumFotos.UltimoError ?? "No se pudo guardar"; texto.color = new Color(1f, 0.6f, 0.6f); }
        else
        {
            texto.color = Color.white;
            texto.text = guardadas == 0 ? "Guardando..."
                       : guardadas == 1 ? "¡Foto guardada!"
                       : "¡" + guardadas + " fotos guardadas!";
        }
        if (golpecito) tEtiqueta = 0f;
    }

    // ================================================================== efectos
    void Update()
    {
        float dt = Time.unscaledDeltaTime;

        // destello blanco justo después de que el visor se cierra
        tDestello += dt;
        if (destello != null)
        {
            float d = tDestello < 0.06f ? 0f : Mathf.Exp(-(tDestello - 0.06f) * 9f) * 0.8f;
            destello.color = new Color(1f, 1f, 1f, d);
        }

        if (tarjetas.Count == 0)
        {
            if (grupoEtiqueta != null && grupoEtiqueta.alpha > 0f) grupoEtiqueta.alpha = 0f;
            return;
        }

        var padre = contenedor;
        Vector2 lienzo = padre.rect.size;
        float aspecto = UltimaFoto != null ? UltimaFoto.width / (float)UltimaFoto.height : 16f / 9f;
        Vector2 tamGrande = new Vector2(lienzo.x * 0.46f, lienzo.x * 0.46f / aspecto);
        Vector2 tamChico = new Vector2(anchoEnMonton, anchoEnMonton / aspecto);
        Vector2 posGrande = new Vector2(0f, 30f);
        Vector2 monton = new Vector2(-lienzo.x / 2f + 110f + tamChico.x / 2f, -lienzo.y / 2f + 300f + tamChico.y / 2f);

        // el montón se va unos segundos después de la última foto (o enseguida al salir del modo cámara)
        float desdeUltima = Time.unscaledTime - ultimoDisparo;
        bool irse = desdeUltima > duracionMonton || (modo != null && !modo.Activo);
        alfaMonton = Mathf.MoveTowards(alfaMonton, irse ? 0f : 1f, dt / (irse ? 0.4f : 0.15f));

        int n = tarjetas.Count;
        bool algunaEnMonton = false;
        for (int i = n - 1; i >= 0; i--)
        {
            var t = tarjetas[i];
            t.edad += dt;
            int lugar = n - 1 - i;                                         // 0 = la más nueva
            if (t.lugar < 0f) t.lugar = lugar;
            t.lugar = Mathf.MoveTowards(t.lugar, lugar, dt * 6f);
            if (lugar >= maximoEnMonton) t.saliendo = true;                // las más viejas se desvanecen

            float aparece = Mathf.Clamp01((t.edad - Aparece) / 0.18f);
            float vuela = Mathf.Clamp01((t.edad - Vuela) / DuracionVuelo);
            float v = vuela * vuela * (3f - 2f * vuela);
            if (vuela >= 1f) algunaEnMonton = true;
            float pop = 1f + 0.08f * Mathf.Exp(-(t.edad - Aparece) * 8f) * Mathf.Sin(Mathf.Max(0f, t.edad - Aparece) * 20f);
            float hundir = 1f - 0.05f * t.lugar;                           // las de abajo un poquito más chicas

            Vector2 enMonton = monton + new Vector2(-16f, 12f) * t.lugar;
            t.rt.sizeDelta = Vector2.Lerp(tamGrande, tamChico, v);
            t.rt.anchoredPosition = Vector2.Lerp(posGrande, enMonton, v);
            t.rt.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, aparece) * pop * Mathf.Lerp(1f, hundir, v);
            t.rt.localRotation = Quaternion.Euler(0f, 0f, t.angulo * v);

            t.alfa = Mathf.MoveTowards(t.alfa, t.saliendo ? 0f : 1f, dt / 0.25f);
            t.grupo.alpha = aparece * t.alfa * alfaMonton;

            if ((t.saliendo && t.alfa <= 0f) || (irse && alfaMonton <= 0f)) Quitar(i);
        }

        // la pastilla va debajo del montón y aparece cuando llega la primera tarjeta
        if (etiqueta != null)
        {
            tEtiqueta += dt;
            etiqueta.anchoredPosition = monton + new Vector2(0f, -tamChico.y / 2f - 38f);
            float golpe = 1f + 0.12f * Mathf.Exp(-tEtiqueta * 7f) * Mathf.Cos(tEtiqueta * 18f);
            etiqueta.localScale = Vector3.one * golpe;
            if (grupoEtiqueta != null)
                grupoEtiqueta.alpha = Mathf.MoveTowards(grupoEtiqueta.alpha, algunaEnMonton ? alfaMonton : 0f, dt / 0.2f);
        }
    }

    void Quitar(int i)
    {
        var t = tarjetas[i];
        if (t.tex != null && t.tex != UltimaFoto) Destroy(t.tex);
        if (t.rt != null) Destroy(t.rt.gameObject);
        tarjetas.RemoveAt(i);
    }

    // Respaldo por si falta Obturador.wav: "clic" del espejo + "clac" de vuelta, generado por código
    static AudioClip CrearSonidoObturador()
    {
        const int Frecuencia = 44100;
        int n = (int)(Frecuencia * 0.22f);
        var datos = new float[n];
        var azar = new System.Random(46);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Frecuencia;
            float ruido = (float)(azar.NextDouble() * 2.0 - 1.0);
            float s = 0f;
            s += Golpe(t, 0.000f, 0.010f, 0.9f) * (ruido * 0.7f + Mathf.Sin(t * 2f * Mathf.PI * 2400f) * 0.3f);
            s += Golpe(t, 0.000f, 0.025f, 0.5f) * Mathf.Sin(t * 2f * Mathf.PI * 180f);
            s += Golpe(t, 0.085f, 0.012f, 0.7f) * (ruido * 0.6f + Mathf.Sin(t * 2f * Mathf.PI * 1700f) * 0.4f);
            s += Golpe(t, 0.085f, 0.030f, 0.35f) * Mathf.Sin(t * 2f * Mathf.PI * 140f);
            datos[i] = Mathf.Clamp(s, -1f, 1f) * 0.8f;
        }
        var clip = AudioClip.Create("Obturador", n, 1, Frecuencia, false);
        clip.SetData(datos, 0);
        return clip;
    }

    // envolvente: sube en 1 ms y cae exponencialmente
    static float Golpe(float t, float inicio, float caida, float fuerza)
    {
        float d = t - inicio;
        if (d < 0f) return 0f;
        float ataque = Mathf.Clamp01(d / 0.001f);
        return ataque * Mathf.Exp(-d / caida) * fuerza;
    }
}

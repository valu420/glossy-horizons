// Música de fondo del juego (solo el audio; la ventana es PanelMusicaHUD, en el HUD del jugador).
//   - Reproduce las canciones de ListaMusica (Resources) una tras otra.
//   - Anterior / reproducir-pausa / siguiente / detener, saltar a cualquier punto de la canción, volumen,
//     aleatorio y repetir (todas / una / no).
//   - Sigue sonando al cambiar de escena (Hub <-> zonas). Recuerda volumen, aleatorio y repetir (PlayerPrefs).
// Lo crea CargarHUD (en el jugador) la primera vez.
using System;
using System.Collections.Generic;
using UnityEngine;

public class ReproductorMusica : MonoBehaviour
{
    public static ReproductorMusica Instancia { get; private set; }
    public enum ModoRepetir { Todas, Una, No }

    /// <summary>Se avisa cuando cambia la canción o el estado (para refrescar la interfaz).</summary>
    public event Action Cambio;

    ListaMusica lista;
    AudioSource fuente;
    readonly List<int> historial = new List<int>();

    public int Indice { get; private set; } = -1;
    public bool Pausado { get; private set; }
    public bool Detenido { get; private set; } = true;
    public bool Aleatorio { get; private set; }
    public ModoRepetir Repetir { get; private set; } = ModoRepetir.Todas;

    public int Canciones => lista != null ? lista.canciones.Count : 0;
    public ListaMusica.Cancion Cancion(int i) => i >= 0 && i < Canciones ? lista.canciones[i] : null;
    public ListaMusica.Cancion Actual => Cancion(Indice);
    public bool Sonando => !Detenido && !Pausado;
    public float Duracion => fuente.clip != null ? fuente.clip.length : 0f;
    public float Tiempo => Detenido ? 0f : fuente.time;
    public float Volumen
    {
        get => fuente.volume;
        set { fuente.volume = Mathf.Clamp01(value); PlayerPrefs.SetFloat("Musica_Volumen", fuente.volume); }
    }

    public static ReproductorMusica Crear()
    {
        if (Instancia != null) return Instancia;
        var go = new GameObject("ReproductorMusica");
        DontDestroyOnLoad(go);
        return go.AddComponent<ReproductorMusica>();
    }

    void Awake()
    {
        if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
        Instancia = this;
        lista = Resources.Load<ListaMusica>("ListaMusica");
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false; fuente.loop = false; fuente.spatialBlend = 0f; fuente.priority = 0;
        fuente.volume = PlayerPrefs.GetFloat("Musica_Volumen", lista != null ? lista.volumenInicial : 0.45f);
        Aleatorio = PlayerPrefs.GetInt("Musica_Aleatorio", 0) == 1;
        Repetir = (ModoRepetir)PlayerPrefs.GetInt("Musica_Repetir", 0);
        if (Canciones > 0 && (lista == null || lista.reproducirAlEmpezar))
            Reproducir(Aleatorio ? UnityEngine.Random.Range(0, Canciones) : 0);
    }

    void Update()
    {
        // terminó la canción -> la siguiente (no cuando el juego pierde el foco y el audio se pausa solo)
        if (!Detenido && !Pausado && fuente.clip != null && !fuente.isPlaying && Application.isFocused)
            Avanzar(false);
    }

    // ================================================================== control
    public void Reproducir(int i)
    {
        if (Canciones == 0) return;
        i = (i % Canciones + Canciones) % Canciones;
        var c = lista.canciones[i];
        if (c.clip == null) return;
        if (Indice >= 0 && Indice != i) historial.Add(Indice);
        Indice = i;
        fuente.clip = c.clip;
        fuente.time = 0f;
        fuente.Play();
        Pausado = false; Detenido = false;
        Cambio?.Invoke();
    }

    public void PlayPausa()
    {
        if (Canciones == 0) return;
        if (Detenido || Indice < 0) { Reproducir(Indice < 0 ? 0 : Indice); return; }
        if (Pausado) { fuente.UnPause(); Pausado = false; }
        else { fuente.Pause(); Pausado = true; }
        Cambio?.Invoke();
    }

    public void Detener()
    {
        fuente.Stop();
        fuente.time = 0f;
        Detenido = true; Pausado = false;
        Cambio?.Invoke();
    }

    public void Siguiente() => Avanzar(true);

    public void Anterior()
    {
        if (Canciones == 0) return;
        if (!Detenido && fuente.time > 3f) { fuente.time = 0f; Cambio?.Invoke(); return; }   // como iTunes: primero al inicio
        if (Aleatorio && historial.Count > 0)
        {
            int p = historial[historial.Count - 1];
            historial.RemoveAt(historial.Count - 1);
            Indice = -1;                                   // para no volver a guardarla en el historial
            Reproducir(p);
            return;
        }
        Reproducir(Indice - 1);
    }

    /// <summary>Salta a un punto de la canción (0..1).</summary>
    public void IrA(float fraccion)
    {
        if (fuente.clip == null && Canciones > 0) Reproducir(Math.Max(0, Indice));
        if (fuente.clip == null) return;
        if (Detenido) { fuente.Play(); Detenido = false; Pausado = false; }
        fuente.time = Mathf.Clamp(fraccion * fuente.clip.length, 0f, fuente.clip.length - 0.05f);
        Cambio?.Invoke();
    }

    public void AlternarAleatorio()
    {
        Aleatorio = !Aleatorio;
        PlayerPrefs.SetInt("Musica_Aleatorio", Aleatorio ? 1 : 0);
        Cambio?.Invoke();
    }

    public void AlternarRepetir()
    {
        Repetir = (ModoRepetir)(((int)Repetir + 1) % 3);
        PlayerPrefs.SetInt("Musica_Repetir", (int)Repetir);
        Cambio?.Invoke();
    }

    void Avanzar(bool manual)
    {
        if (Canciones == 0) return;
        if (!manual && Repetir == ModoRepetir.Una) { Reproducir(Indice); return; }
        int siguiente;
        if (Aleatorio && Canciones > 1) { do siguiente = UnityEngine.Random.Range(0, Canciones); while (siguiente == Indice); }
        else siguiente = Indice + 1;
        if (!manual && !Aleatorio && Repetir == ModoRepetir.No && siguiente >= Canciones) { Detener(); return; }
        Reproducir(siguiente);
    }

    public static string FormatoTiempo(float s)
    {
        int seg = Mathf.Max(0, Mathf.FloorToInt(s));
        return $"{seg / 60}:{seg % 60:00}";
    }
}

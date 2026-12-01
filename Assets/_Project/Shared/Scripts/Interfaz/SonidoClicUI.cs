// Sonido de clic para TODOS los botones de la interfaz: orbes del HUD, botones de las ventanas (Emotes, Colores,
// Música), las "x" de cerrar, las flechas ‹ › de las pantallas de los kioscos, las filas de canciones, etc.
// Se crea solo al cargar cualquier escena y sigue entre escenas. No hay que agregarlo a cada botón:
// al presionar el mouse mira qué hay debajo del puntero y, si es un botón (Button o Toggle) activo, suena.
// Barras, desplazadores y campos de texto no suenan (se arrastran o se escribe en ellos).
// El sonido es Shared/Audio/Resources/SFX_BotonClic.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SonidoClicUI : MonoBehaviour
{
    const string RutaSonido = "SFX_BotonClic";
    [Range(0f, 1f)] public float volumen = 0.6f;

    static SonidoClicUI instancia;
    AudioSource fuente;
    AudioClip clic;
    readonly List<RaycastResult> resultados = new List<RaycastResult>();
    PointerEventData datos;
    EventSystem ultimoSistema;                   // cada escena trae su EventSystem: se rehace el dato al cambiar

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        if (instancia != null) return;
        var go = new GameObject("SonidoClicUI");
        DontDestroyOnLoad(go);
        instancia = go.AddComponent<SonidoClicUI>();
    }

    void Awake()
    {
        clic = Resources.Load<AudioClip>(RutaSonido);
        if (clic == null) Debug.LogWarning("[Sonidos] Falta el sonido de clic: Resources/" + RutaSonido);
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false; fuente.spatialBlend = 0f; fuente.priority = 10;
        fuente.ignoreListenerPause = true;       // también suena con el juego en pausa (menús)
    }

    void Update()
    {
        var mouse = Mouse.current;
        if (clic == null || mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
        var es = EventSystem.current;
        if (es == null) return;

        if (datos == null || es != ultimoSistema) { datos = new PointerEventData(es); ultimoSistema = es; }
        datos.position = mouse.position.ReadValue();
        resultados.Clear();
        es.RaycastAll(datos, resultados);
        if (resultados.Count == 0) return;

        // solo lo que está más arriba bajo el puntero (lo que de verdad recibe el clic)
        var sel = resultados[0].gameObject.GetComponentInParent<Selectable>();
        if (sel == null || !sel.IsInteractable()) return;
        if (!(sel is Button) && !(sel is Toggle)) return;          // barras, desplazadores y campos: sin sonido
        fuente.PlayOneShot(clic, volumen);
    }
}

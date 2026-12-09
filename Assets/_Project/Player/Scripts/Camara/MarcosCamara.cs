// HU-48 (épica E11 · Cámara fotográfica): marcos fotográficos.
// Va en el HUD junto a ModoCamaraHUD (lo arma CrearHUDJugador.Camara) y escucha su evento AbrirMarcos.
//
//   - el botón Marcos (R / Y) abre un panel de vidrio abajo con miniaturas de cada marco (CA1)
//   - marcos Frutiger Aero y primos: Vidrio Aero, Burbujas, Aurora, Primavera, Vector Y2K, Dark Aero y
//     Frutiger Evil (CA2). Los arman ArteFuente/UI/marcos_camara.py y marco_dark_aero_blender.py
//   - al elegir uno se ve encima de la vista de la cámara, con un aparecer suave (CA3)
//   - se cambia de marco con clic o con ← → / cruceta, sin salir del modo cámara (CA4)
//   - "Sin marco" lo quita y la foto vuelve a ser la original (CA5)
//   - el marco elegido se pinta también en la foto que se guarda (CA6, lo hace DisparoCamara.Marco)
// Con el panel abierto el cursor queda libre para hacer clic; Esc / X / B cierran primero el panel.
// El marco elegido se conserva al salir y volver a entrar al modo cámara.
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MarcosCamara : MonoBehaviour
{
    [Header("Interfaz (la arma CrearHUDJugador)")]
    public RawImage superposicion;               // el marco encima de la vista, a pantalla completa
    public RectTransform panel;
    public CanvasGroup grupoPanel;
    public Text textoNombre, textoAyuda;
    public Button[] opciones;                    // una tarjeta por marco (0 = sin marco)
    public RectTransform[] anillos;              // aro lima de la tarjeta elegida

    [Header("Marcos (0 = sin marco)")]
    public Texture2D[] marcos;
    public string[] nombres;

    public bool PanelAbierto { get; private set; }
    public int Seleccionado { get; private set; }
    /// <summary>El marco elegido (null = sin marco).</summary>
    public Texture2D MarcoActual => Seleccionado > 0 && Seleccionado < marcos.Length ? marcos[Seleccionado] : null;

    ModoCamaraHUD modo;
    DisparoCamara disparo;
    float pesoPanel, tCambio = 99f, alfaMarco;
    Vector2 posPanel;
    InputAction izquierda, derecha;

    void Awake()
    {
        modo = GetComponent<ModoCamaraHUD>();
        disparo = GetComponent<DisparoCamara>();
        izquierda = new InputAction("MarcoIzquierda", binding: "<Keyboard>/leftArrow");
        izquierda.AddBinding("<Gamepad>/dpad/left");
        derecha = new InputAction("MarcoDerecha", binding: "<Keyboard>/rightArrow");
        derecha.AddBinding("<Gamepad>/dpad/right");
        if (panel != null) posPanel = panel.anchoredPosition;
        if (grupoPanel != null) { grupoPanel.alpha = 0f; grupoPanel.interactable = false; grupoPanel.blocksRaycasts = false; }
        if (superposicion != null) { superposicion.raycastTarget = false; superposicion.color = new Color(1f, 1f, 1f, 0f); }
        for (int i = 0; i < opciones.Length; i++)
        {
            int indice = i;
            if (opciones[i] != null) opciones[i].onClick.AddListener(() => Elegir(indice));
        }
    }

    void OnEnable()
    {
        if (modo != null) modo.AbrirMarcos += AlternarPanel;
        izquierda.Enable(); derecha.Enable();
    }

    void OnDisable()
    {
        if (modo != null) modo.AbrirMarcos -= AlternarPanel;
        izquierda.Disable(); derecha.Disable();
    }

    // ================================================================== panel
    public void AlternarPanel() { if (PanelAbierto) CerrarPanel(); else AbrirPanel(); }

    public void AbrirPanel()
    {
        if (!modo.Activo) return;
        PanelAbierto = true;
        if (modo.CamaraJugador != null) modo.CamaraJugador.CursorLibre = true;   // para poder hacer clic en las tarjetas
        ActualizarNombre();
    }

    public void CerrarPanel()
    {
        PanelAbierto = false;
        if (modo.CamaraJugador != null) modo.CamaraJugador.CursorLibre = false;
    }

    /// <summary>Elige un marco (0 = sin marco).</summary>
    public void Elegir(int indice)
    {
        indice = Mathf.Clamp(indice, 0, Mathf.Max(0, marcos.Length - 1));
        bool cambio = indice != Seleccionado;
        Seleccionado = indice;
        if (cambio) tCambio = 0f;
        if (superposicion != null && MarcoActual != null) superposicion.texture = MarcoActual;
        if (disparo != null) disparo.Marco = MarcoActual;
        if (cambio && modo.EnManos != null && modo.EnManos.Bot != null)
            modo.EnManos.Bot.Expresar(indice == 0 ? ExpresionBot.Guino : ExpresionBot.Amor, 1.2f);
        ActualizarNombre();
    }

    void ActualizarNombre()
    {
        if (textoNombre != null && nombres != null && Seleccionado < nombres.Length)
            textoNombre.text = "Marco:  " + nombres[Seleccionado];
    }

    // ================================================================== bucle
    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (!modo.Activo && PanelAbierto) CerrarPanel();

        if (PanelAbierto)
        {
            int n = marcos.Length;
            if (izquierda.WasPressedThisFrame()) Elegir((Seleccionado - 1 + n) % n);
            else if (derecha.WasPressedThisFrame()) Elegir((Seleccionado + 1) % n);
        }

        // panel: sube desde abajo
        pesoPanel = Mathf.MoveTowards(pesoPanel, PanelAbierto ? 1f : 0f, dt / 0.22f);
        float p = pesoPanel * pesoPanel * (3f - 2f * pesoPanel);
        if (panel != null)
        {
            panel.anchoredPosition = posPanel + new Vector2(0f, -280f * (1f - p));
            panel.gameObject.SetActive(pesoPanel > 0.001f);
        }
        if (grupoPanel != null)
        {
            grupoPanel.alpha = p;
            grupoPanel.interactable = PanelAbierto;
            grupoPanel.blocksRaycasts = PanelAbierto && p > 0.5f;
        }
        if (textoAyuda != null && PanelAbierto)
            textoAyuda.text = modo.UsandoMando ? "Cruceta  elegir      Y  cerrar" : "Clic o flechas  elegir      R  cerrar";

        // tarjetas: la elegida crece un poquito y se le ve el aro lima
        for (int i = 0; i < opciones.Length; i++)
        {
            if (opciones[i] == null) continue;
            bool elegida = i == Seleccionado;
            var t = opciones[i].transform;
            float meta = elegida ? 1.1f : 1f;
            t.localScale = Vector3.one * Mathf.MoveTowards(t.localScale.x, meta, dt * 1.5f);
            if (anillos != null && i < anillos.Length && anillos[i] != null)
            {
                var img = anillos[i].GetComponent<Graphic>();
                if (img != null) { var c = img.color; c.a = Mathf.MoveTowards(c.a, elegida ? 1f : 0f, dt * 6f); img.color = c; }
            }
        }

        // marco sobre la vista (CA3): aparece con un "pop" suave al cambiar
        tCambio += dt;
        if (superposicion != null)
        {
            float meta = MarcoActual != null ? 1f : 0f;
            if (tCambio < 0.08f && MarcoActual != null) alfaMarco = Mathf.Min(alfaMarco, 0.2f);
            alfaMarco = Mathf.MoveTowards(alfaMarco, meta, dt / 0.25f);
            superposicion.color = new Color(1f, 1f, 1f, alfaMarco);
            float pop = 1f + 0.035f * Mathf.Exp(-tCambio * 7f);
            superposicion.rectTransform.localScale = Vector3.one * (MarcoActual != null ? pop : 1f);
            superposicion.enabled = alfaMarco > 0.001f;
        }
    }
}

// Barra arrastrable del HUD (progreso de la canción, volumen), al estilo de Spotify:
//   - carril fino; la parte recorrida en azul brillante avanza con la canción
//   - al pasar el mouse el carril se engrosa un poco, el azul se aviva y aparece la perilla blanca
//   - clic en cualquier punto o arrastre para elegir el valor; mientras se arrastra la perilla queda grande
// Va en su propio archivo: Unity solo guarda en prefabs los componentes cuyo archivo se llama igual que la clase.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BarraAero : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
{
    public RectTransform relleno, perilla;
    [Tooltip("El carril visible (hijo): se engrosa al pasar el mouse")]
    public RectTransform carril;
    public Image imagenRelleno;
    public float altoNormal = 6f, altoEncima = 9f;
    public Color colorRelleno = new Color(0.45f, 0.75f, 1f), colorEncima = new Color(0.25f, 0.65f, 1f);
    [Tooltip("La perilla se ve siempre (true) o solo al pasar el mouse, como en Spotify (false)")]
    public bool perillaSiempre = false;

    public float valor;                          // 0..1
    public bool arrastrando;
    public System.Action<float> alCambiar;       // mientras se arrastra
    public System.Action<float> alSoltar;        // al soltar (para saltar en la canción)

    bool encima;
    float animacion;                             // 0 reposo .. 1 encima / arrastrando

    public void OnPointerEnter(PointerEventData e) { encima = true; }
    public void OnPointerExit(PointerEventData e) { encima = false; }
    public void OnPointerDown(PointerEventData e) { arrastrando = true; Mover(e); }
    public void OnDrag(PointerEventData e) { Mover(e); }
    public void OnPointerUp(PointerEventData e) { Mover(e); arrastrando = false; alSoltar?.Invoke(valor); }

    void Mover(PointerEventData e)
    {
        var rt = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var local)) return;
        Fijar(Mathf.Clamp01((local.x - rt.rect.xMin) / Mathf.Max(1f, rt.rect.width)));
        alCambiar?.Invoke(valor);
    }

    public void Fijar(float v)
    {
        valor = Mathf.Clamp01(v);
        if (relleno != null) relleno.anchorMax = new Vector2(valor, 1f);
        if (perilla != null) perilla.anchorMin = perilla.anchorMax = new Vector2(valor, 0.5f);
    }

    void Update()
    {
        float objetivo = (encima || arrastrando) ? 1f : 0f;
        animacion = Mathf.MoveTowards(animacion, objetivo, Time.unscaledDeltaTime * 8f);
        float a = Mathf.SmoothStep(0f, 1f, animacion);
        if (carril != null) carril.sizeDelta = new Vector2(carril.sizeDelta.x, Mathf.Lerp(altoNormal, altoEncima, a));
        if (imagenRelleno != null) imagenRelleno.color = Color.Lerp(colorRelleno, colorEncima, a);
        if (perilla != null)
        {
            float escala = perillaSiempre ? Mathf.Lerp(0.8f, 1f, a) : a;
            if (arrastrando) escala = 1.15f;
            perilla.localScale = Vector3.one * Mathf.Lerp(perilla.localScale.x, escala, 1f - Mathf.Exp(-20f * Time.unscaledDeltaTime));
        }
    }
}

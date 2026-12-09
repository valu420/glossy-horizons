// Épica E12 · Aeropedia: una miniatura de la cuadrícula (foto o registro). La copia AeropediaHUD desde la plantilla.
//   clic           -> elegir (con Ctrl suma o quita, con Shift elige desde la anterior hasta esta, como en Picasa)
//   doble clic     -> abrir en grande
//   mouse encima   -> luz azul y la casilla de selección
//   teclado / mando -> la celda enfocada se ilumina igual que con el mouse (HU-49, CA5)
// Va en su propio archivo: Unity solo guarda en prefabs los componentes cuyo archivo se llama igual que la clase.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CeldaAeropedia : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Piezas (las asigna CrearHUDJugador.Aeropedia)")]
    public Image resalte;          // halo azul detrás (encima / elegida)
    public RawImage foto;
    public RectTransform ventanaFoto;
    public Image casilla;          // orbe de la casilla (arriba a la izquierda)
    public Image palomita;
    public GameObject nuevo;       // etiqueta "Nuevo" (registros sin abrir)
    public GameObject iconoNota;   // la foto tiene nota
    public Text titulo;

    [HideInInspector] public int indice;
    [HideInInspector] public AeropediaHUD dueño;

    bool encima, elegida, enfocada;

    /// <summary>La celda que se mueve con las flechas o el mando.</summary>
    public void Enfocar(bool si) { enfocada = si; }
    float luz;

    public void Marcar(bool marcada, bool modoSeleccion)
    {
        elegida = marcada;
        if (casilla != null) casilla.gameObject.SetActive(marcada || encima || modoSeleccion);
        if (casilla != null) casilla.color = marcada ? new Color(0.3f, 0.75f, 1f) : new Color(1f, 1f, 1f, 0.85f);
        if (palomita != null) palomita.gameObject.SetActive(marcada);
    }

    public void OnPointerEnter(PointerEventData e) { encima = true; if (dueño != null) dueño.AlPasarCelda(this, true); }
    public void OnPointerExit(PointerEventData e) { encima = false; if (dueño != null) dueño.AlPasarCelda(this, false); }

    public void OnPointerClick(PointerEventData e)
    {
        if (dueño == null || e.button != PointerEventData.InputButton.Left) return;
        if (e.clickCount >= 2) dueño.AbrirVisor(indice);
        else dueño.AlHacerClic(indice);
    }

    void Update()
    {
        float objetivo = elegida ? 1f : (encima || enfocada) ? 0.65f : 0f;
        luz = Mathf.MoveTowards(luz, objetivo, Time.unscaledDeltaTime * 8f);
        if (resalte != null) { var c = resalte.color; c.a = luz; resalte.color = c; }
        float s = 1f + (encima || enfocada ? 0.03f : 0f);
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * s, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
    }
}

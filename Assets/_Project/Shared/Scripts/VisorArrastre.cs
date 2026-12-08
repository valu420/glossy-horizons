// Recibe arrastre y rueda del ratón sobre la imagen del visor 3D de la Mariposapedia y se los pasa al visor.
using UnityEngine;
using UnityEngine.EventSystems;

public class VisorArrastre : MonoBehaviour, IDragHandler, IScrollHandler, IPointerDownHandler
{
    public System.Action<Vector2> alArrastrar;
    public System.Action<float> alRueda;
    public System.Action alTocar;

    public void OnDrag(PointerEventData e) => alArrastrar?.Invoke(e.delta);
    public void OnScroll(PointerEventData e) => alRueda?.Invoke(e.scrollDelta.y);
    public void OnPointerDown(PointerEventData e) => alTocar?.Invoke();
}

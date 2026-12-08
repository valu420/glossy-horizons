// HU-47 (épica E11 · Cámara fotográfica): dice si un botón de la interfaz se está manteniendo presionado
// (para el zoom continuo de los botones Acercar / Alejar). Lo agrega ZoomCamara a esos botones.
using UnityEngine;
using UnityEngine.EventSystems;

public class BotonMantenido : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public bool Presionado { get; private set; }

    public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) Presionado = true; }
    public void OnPointerUp(PointerEventData e) { Presionado = false; }
    public void OnPointerExit(PointerEventData e) { Presionado = false; }
    void OnDisable() { Presionado = false; }
}

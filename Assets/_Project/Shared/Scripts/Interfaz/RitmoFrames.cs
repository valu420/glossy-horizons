// Ritmo de frames parejo: VSync activado (un frame por cada refresco de la pantalla) y, si la tarjeta o el
// controlador lo ignoran, un tope de 60 FPS. Sin esto el juego corre "lo más rápido que puede" y los frames salen
// desparejos (8 ms, 25 ms, 10 ms...), lo que se siente como trabas aunque el promedio de FPS sea alto.
// Se aplica solo al arrancar el juego (cualquier escena), sin agregarlo a nada.
using UnityEngine;

public static class RitmoFrames
{
    public const int FpsObjetivo = 60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Aplicar()
    {
        QualitySettings.vSyncCount = 1;
        Application.targetFrameRate = FpsObjetivo;   // solo se usa si el VSync no está disponible
    }
}

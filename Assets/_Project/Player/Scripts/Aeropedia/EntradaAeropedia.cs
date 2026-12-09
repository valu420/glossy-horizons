// Épica E12 · Aeropedia (HU-55, CA3): una entrada de la Aeropedia definida por el equipo.
// Cada integrante agrega las de su zona sin programar: clic derecho en Project > Create > Glossy Horizons > Entrada de Aeropedia,
// y guardar el archivo en Core/Resources/Aeropedia (la Aeropedia lee todas las que haya ahí).
//
//   tipo "info"      punto de información con E (kioscos, vitrinas): se registra la primera vez que se usa (HU-50)
//   tipo "mariposa"  ficha de una especie del mariposario (HU-51)
//   tipo "momento"   evento para fotografiar: muestra el ícono de cámara con "!" sobre "objetoEnEscena" (HU-52, HU-53)
// Mientras no se descubre, la entrada sale como silueta "???" con su pista.
using UnityEngine;

[CreateAssetMenu(menuName = "Glossy Horizons/Entrada de Aeropedia", fileName = "Entrada_")]
public class EntradaAeropedia : ScriptableObject
{
    [Tooltip("Único. Kioscos: kiosco_<nombre de la imagen>; mariposas: mariposa_<nombre>; momentos: momento_<nombre>")]
    public string id;
    [Tooltip("Hub, Mariposario, Aqua, DarkAero o Evil")]
    public string zona = "Hub";
    [Tooltip("info, mariposa o momento")]
    public string tipo = "info";
    public string titulo;
    [Tooltip("Imagen del equipo (opcional): si no hay, se usa la que se guarda al registrar la entrada")]
    public Texture2D imagen;
    [TextArea(3, 8)] public string descripcion;
    [Tooltip("Mariposas: los colores de la especie")]
    public string colores;
    [Tooltip("Mariposas: un dato curioso")]
    [TextArea(2, 5)] public string datoCurioso;
    [Tooltip("Lo que se lee mientras la entrada es \"???\"")]
    [TextArea(2, 4)] public string pista;
    [Tooltip("Orden dentro de su zona (menor primero)")]
    public int orden;
    [Tooltip("Versión del texto que escribió CrearEntradasAeropedia (si el código trae una más nueva, la reescribe)")]
    public int versionTexto = 1;

    [Header("Solo momentos (tipo momento)")]
    [Tooltip("Nombre del objeto de la escena que se fotografía (ej. Mascota_Burbuja). Varios separados por coma: cualquiera cuenta")]
    public string objetoEnEscena;
    [Tooltip("El objeto se mueve (ej. delfines): el ícono lo sigue")]
    public bool seguirObjetivo;
    [Tooltip("Altura del ícono sobre el objeto (metros)")]
    public float alturaIcono = 1.2f;
    [Tooltip("A qué distancia aparece \"¡Buen momento para tomar una foto!\"")]
    public float distanciaAviso = 9f;
    [Tooltip("Distancia máxima a la que la foto cuenta")]
    public float distanciaFoto = 14f;

    /// <summary>Texto completo de la ficha (descripción + colores + dato curioso).</summary>
    public string Ficha
    {
        get
        {
            string t = descripcion ?? "";
            if (!string.IsNullOrEmpty(colores)) t += "\n\nColores: " + colores;
            if (!string.IsNullOrEmpty(datoCurioso)) t += "\n\nDato curioso: " + datoCurioso;
            return t;
        }
    }
}

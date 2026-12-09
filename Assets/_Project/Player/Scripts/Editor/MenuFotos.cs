// HU-46 (épica E11 · Cámara fotográfica): atajo para revisar las fotos que se toman en el juego.
using UnityEditor;
using UnityEngine;

static class MenuFotos
{
    [MenuItem("Glossy Horizons/Cámara/Abrir carpeta de fotos")]
    static void Abrir()
    {
        string carpeta = AlbumFotos.Carpeta;
        Debug.Log("[Cámara] Fotos en: " + carpeta + "  (" + AlbumFotos.Fotos().Count + " fotos)");
        EditorUtility.RevealInFinder(carpeta);
    }
}

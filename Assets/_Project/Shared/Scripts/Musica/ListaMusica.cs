// Lista de canciones del reproductor de música de fondo (ReproductorMusica).
// El asset vive en Shared/Audio/Resources/ListaMusica.asset y se llena solo con las canciones que haya en
// Shared/Audio/Musica (ver ListaMusicaEditor). Nombre de archivo "Artista - Título.mp3" -> artista y título.
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Glossy Horizons/Lista de música", fileName = "ListaMusica")]
public class ListaMusica : ScriptableObject
{
    [System.Serializable]
    public class Cancion
    {
        public string titulo;
        public string artista;
        public AudioClip clip;
    }

    public List<Cancion> canciones = new List<Cancion>();
    [Tooltip("Fuente de los textos del reproductor (vacía = la de Unity)")]
    public Font fuente;
    [Range(0f, 1f)] public float volumenInicial = 0.45f;
    public bool reproducirAlEmpezar = true;
}

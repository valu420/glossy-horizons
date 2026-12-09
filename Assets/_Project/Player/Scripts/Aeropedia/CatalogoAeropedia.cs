// Épica E12 · Aeropedia: registra lo que se descubre en los puntos de información (HU-50, HU-51).
//   - Kioscos del lobby (PantallaGaleria, "E  Ver"): cada imagen que se ve queda registrada.
//   - Mariposario (Mariposapedia): al usar la placa se registran todas las especies con su ficha y una foto del estudio.
// Los textos son del equipo y están en las entradas (EntradaAeropedia, Core/Resources/Aeropedia). Si una imagen no tiene
// entrada todavía, se registra igual con un texto general.
using UnityEngine;

public static class CatalogoAeropedia
{
    /// <summary>HU-50: registra la imagen de un kiosco. Devuelve true si es nueva.</summary>
    public static bool RegistrarImagenKiosco(Texture2D imagen)
    {
        if (imagen == null) return false;
        string id = "kiosco_" + imagen.name;
        var e = RegistroAeropedia.Entrada(id);
        return RegistroAeropedia.Registrar(id, e != null ? e.zona : "Hub",
            e != null ? e.titulo : "Imagen del kiosco",
            e != null ? e.Ficha : "Una de las imágenes de los puntos de información del lobby: un ejemplo de la estética Frutiger Aero.",
            imagen);
    }

    /// <summary>HU-51: registra una especie del mariposario con su ficha y la imagen del estudio de la Mariposapedia.</summary>
    public static bool RegistrarMariposa(DatosMariposapedia.Especie esp, Texture imagen)
    {
        if (esp == null) return false;
        string id = "mariposa_" + esp.nombre;
        return RegistroAeropedia.Tiene(id) ? false
            : RegistroAeropedia.Registrar(id, "Mariposario", esp.nombre, Ficha(esp, RegistroAeropedia.Entrada(id)), imagen, "mariposa", true);
    }

    /// <summary>Ficha de la especie: nombre científico, descripción, colores, rareza, origen y un dato curioso (HU-51, CA2).</summary>
    static string Ficha(DatosMariposapedia.Especie esp, EntradaAeropedia e)
    {
        string t = "";
        if (!string.IsNullOrEmpty(esp.cientifico)) t += esp.cientifico + "\n";
        t += !string.IsNullOrEmpty(esp.descripcion) ? esp.descripcion : (e != null ? e.descripcion : "");
        string colores = e != null && !string.IsNullOrEmpty(e.colores) ? e.colores : esp.alas;
        if (!string.IsNullOrEmpty(colores)) t += "\n\nColores: " + colores;
        if (!string.IsNullOrEmpty(esp.rareza)) t += "\nRareza: " + esp.rareza;
        if (!string.IsNullOrEmpty(esp.habitat)) t += "  ·  Origen: " + esp.habitat;
        if (e != null && !string.IsNullOrEmpty(e.datoCurioso)) t += "\n\nDato curioso: " + e.datoCurioso;
        return t;
    }
}

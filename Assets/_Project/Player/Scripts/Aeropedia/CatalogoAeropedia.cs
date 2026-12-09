// Épica E12 · Aeropedia: registra lo que se descubre en los puntos de información (HU-50, HU-51).
//   - Kioscos del lobby (PantallaGaleria, "E  Ver"): cada imagen que se ve queda registrada.
//   - Mariposario (Mariposapedia): al usar la placa se registran todas las especies con su ficha y una foto del estudio.
// Los textos son del equipo y están en las entradas (EntradaAeropedia, Core/Resources/Aeropedia). Si una imagen no tiene
// entrada todavía, se registra igual con un texto general.
using UnityEngine;

public static class CatalogoAeropedia
{
    /// <summary>HU-50: registra la imagen de un kiosco (zona vacía = Glossy Hub). Devuelve true si es nueva.</summary>
    public static bool RegistrarImagenKiosco(Texture2D imagen, string zona = null, string prefijo = "kiosco_")
    {
        if (imagen == null) return false;
        string id = (string.IsNullOrEmpty(prefijo) ? "kiosco_" : prefijo) + imagen.name;
        var e = RegistroAeropedia.Entrada(id);
        bool hub = string.IsNullOrEmpty(zona) || zona == "Hub";
        return RegistroAeropedia.Registrar(id, e != null ? e.zona : (hub ? "Hub" : zona),
            e != null ? e.titulo : (hub ? "Imagen del kiosco" : "Imagen de la pantalla"),
            e != null ? e.Ficha : (hub ? "Una de las imágenes de los puntos de información del lobby: un ejemplo de la estética Frutiger Aero."
                                       : "Una de las imágenes de la pantalla de información de esta zona."),
            imagen);
    }

    /// <summary>
    /// Frutiger Evil: registra una página del terminal, un tipo de ventana emergente o el logro del minijuego.
    /// Si el equipo tiene una entrada con ese id, se usan su título y su ficha. Devuelve true si es nuevo.
    /// </summary>
    public static bool RegistrarEvil(string id, string titulo, string texto, Texture imagen) => RegistrarEn("Evil", id, titulo, texto, imagen);

    /// <summary>Registra algo de una zona (logros, páginas...). Si hay una entrada del equipo con ese id, usa su título y su ficha.</summary>
    public static bool RegistrarEn(string zona, string id, string titulo, string texto, Texture imagen)
    {
        if (string.IsNullOrEmpty(id) || RegistroAeropedia.Tiene(id)) return false;
        var e = RegistroAeropedia.Entrada(id);
        return RegistroAeropedia.Registrar(id, zona, e != null ? e.titulo : titulo, e != null ? e.Ficha : texto, imagen);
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

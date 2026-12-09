// Épica E12 · Aeropedia (HU-49, CA2): la sección "Recompensas". Son logros que se ganan llenando la Aeropedia
// (registros, fichas, momentos y fotos). Mientras no se ganan, salen como silueta "???" con una pista.
using System;
using System.Collections.Generic;

public static class RecompensasAeropedia
{
    public class Recompensa
    {
        public string id, titulo, descripcion, pista;
        public Func<bool> lograda;
    }

    static int Fotos => RegistroAeropedia.TotalFotos;

    static bool Completa(string zona)
    {
        var (hechas, total) = RegistroAeropedia.Progreso(zona);
        return total > 0 && hechas >= total;
    }

    static int Momentos(bool soloHechos)
    {
        int n = 0;
        foreach (var e in RegistroAeropedia.Entradas)
            if (e.tipo == "momento" && (!soloHechos || RegistroAeropedia.Tiene(e.id))) n++;
        return n;
    }

    static bool AlgunaNota()
    {
        foreach (var r in RegistroAeropedia.Fotos(null)) if (!string.IsNullOrEmpty(RegistroAeropedia.Foto(r).nota)) return true;
        return false;
    }

    public static readonly List<Recompensa> Todas = new List<Recompensa>
    {
        new Recompensa { id = "primer_registro", titulo = "Primera página",
            descripcion = "Guardaste tu primer registro en la Aeropedia. ¡Esto recién empieza!",
            pista = "Usa un punto de información con E.", lograda = () => RegistroAeropedia.TotalRegistros >= 1 },
        new Recompensa { id = "primera_foto", titulo = "Clic brillante",
            descripcion = "Tomaste tu primera foto con la Glossy Cam.",
            pista = "Saca la cámara con F y toma una foto.", lograda = () => Fotos >= 1 },
        new Recompensa { id = "guia_hub", titulo = "Guía del Glossy Hub",
            descripcion = "Completaste todas las entradas del Glossy Hub.",
            pista = "Descubre todas las entradas del Hub: los kioscos y sus momentos para fotografiar.", lograda = () => Completa("Hub") },
        new Recompensa { id = "amigo_mariposas", titulo = "Amigo de las mariposas",
            descripcion = "Tienes la ficha de todas las especies del mariposario.",
            pista = "Completa la sección Mariposario.", lograda = () => Completa("Mariposario") },
        new Recompensa { id = "cazador_momentos", titulo = "Cazador de momentos",
            descripcion = "Fotografiaste todos los momentos especiales que marca la cámara con \"!\".",
            pista = "Busca los íconos de cámara con \"!\" y fotografía cada momento.",
            lograda = () => Momentos(false) > 0 && Momentos(true) >= Momentos(false) },
        new Recompensa { id = "sistema_limpio", titulo = "Antivirus humano",
            descripcion = "Limpiaste el sistema de Frutiger Evil: cerraste todas sus ventanas emergentes sin caer en los premios falsos.",
            pista = "En Frutiger Evil, cierra todas las ventanas emergentes de las oficinas.",
            lograda = () => RegistroAeropedia.Tiene("evil_sistema_limpio") },
        new Recompensa { id = "orbes_dark_aero", titulo = "Luces de la ciudad",
            descripcion = "Encontraste los 10 orbes verdes de Dark Aero, a pie de calle y en las alturas.",
            pista = "En Dark Aero, encuentra los 10 orbes verdes.",
            lograda = () => RegistroAeropedia.Tiene("darkaero_orbes") },
        new Recompensa { id = "fotografo", titulo = "Fotógrafo aficionado",
            descripcion = "Ya tienes 10 fotos en tu álbum.", pista = "Toma 10 fotos.", lograda = () => Fotos >= 10 },
        new Recompensa { id = "album_lleno", titulo = "Álbum de recuerdos",
            descripcion = "¡50 fotos! Tu álbum está lleno de momentos.", pista = "Toma 50 fotos.", lograda = () => Fotos >= 50 },
        new Recompensa { id = "notas", titulo = "Diario de viaje",
            descripcion = "Escribiste una nota en una de tus fotos.", pista = "Agrega una nota a una foto en Mis fotos.", lograda = AlgunaNota },
    };

    public static int Logradas
    {
        get { int n = 0; foreach (var r in Todas) if (r.lograda()) n++; return n; }
    }
}

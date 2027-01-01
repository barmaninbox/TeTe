namespace CommIA;

/// <summary>
/// Un picto existe una sola vez, aunque esté colocado en varias pantallas. En la lista hay una entrada por sitio;
/// las del mismo picto comparten el valor de Comun y tienen el mismo contenido.
/// </summary>
internal static class PictogramLinker
{
    /// <summary>
    /// Da identidad a los que no la tienen: los importados y los guardados hasta la versión 6.4.
    /// Los que son iguales en todo pasan a ser el mismo; los que se diferencian en algo se dejan como están.
    /// </summary>
    public static void Unir(List<Pictogram> tarjetas)
    {
        var porPalabra = tarjetas.Where(t => t.Comun is not null && Palabra(t) != "")
            .GroupBy(Palabra).ToDictionary(g => g.Key, g => g.DistinctBy(t => t.Comun).ToList());
        var usados = tarjetas.Select(t => t.Comun).ToHashSet();
        foreach (var tarjeta in tarjetas.Where(t => t.Comun is null))
        {
            // Al volver a importar, un picto propio puede conservar la identidad del importado antes.
            tarjeta.Comun = tarjeta.Id;
            while (!usados.Add(tarjeta.Comun))
                tarjeta.Comun += "_";
            var palabra = Palabra(tarjeta);
            if (palabra == "")
                continue;
            if (!porPalabra.TryGetValue(palabra, out var conocidos))
                porPalabra[palabra] = conocidos = new();

            if (conocidos.FirstOrDefault(c => SonIguales(c, tarjeta)) is { } igual)
                CopiarContenido(igual, tarjeta);
            else
                conocidos.Add(tarjeta);
        }
    }

    /// <summary>Convierte una entrada en otro sitio del mismo picto. Conserva su pantalla, su posición y si se ve.</summary>
    public static void CopiarContenido(Pictogram de, Pictogram a)
    {
        a.Comun = de.Comun;
        a.Emoji = de.Emoji;
        a.Palabra = de.Palabra;
        a.TextoVoz = de.TextoVoz;
        a.Color = de.Color;
        a.Foto = de.Foto;
        a.FotoUrl = de.FotoUrl;
        a.FotoOriginal = de.FotoOriginal;
        a.Grabacion = de.Grabacion;
        a.FotoAnterior = de.FotoAnterior;
        a.FotoAnteriorOriginal = de.FotoAnteriorOriginal;
        a.GrabacionAnterior = de.GrabacionAnterior;
        a.Destino = de.Destino;
    }

    /// <summary>Para comparar: da igual en mayúsculas o minúsculas, pero no las tildes.</summary>
    public static string Palabra(Pictogram tarjeta) => tarjeta.Palabra.Trim().ToUpperInvariant();

    private static bool SonIguales(Pictogram a, Pictogram b) =>
        a.Destino == b.Destino && a.Emoji == b.Emoji && a.FotoUrl == b.FotoUrl &&
        Palette.Clave(a.Color) == Palette.Clave(b.Color) &&
        Voz(a).Equals(Voz(b), StringComparison.CurrentCultureIgnoreCase) &&
        MismoArchivo(a.Foto, b.Foto) && MismoArchivo(a.Grabacion, b.Grabacion);

    // Al guardar, los que hablan y no tienen voz escrita se quedan con su palabra.
    private static string Voz(Pictogram tarjeta) =>
        (tarjeta.Destino is null && string.IsNullOrWhiteSpace(tarjeta.TextoVoz) ? tarjeta.Palabra : tarjeta.TextoVoz).Trim();

    private static bool MismoArchivo(string? uno, string? otro)
    {
        if (uno == otro)
            return true;
        if (uno is null || otro is null)
            return false;
        try
        {
            var (a, b) = (new FileInfo(PictogramStore.RutaFoto(uno)), new FileInfo(PictogramStore.RutaFoto(otro)));
            return a.Exists && b.Exists && a.Length == b.Length &&
                File.ReadAllBytes(a.FullName).AsSpan().SequenceEqual(File.ReadAllBytes(b.FullName));
        }
        catch (IOException)
        {
            return false;
        }
    }
}

using SkiaSharp;

namespace CommIA;

/// <summary>Quita el borde vacío (transparente o blanco) de los dibujos, para que llenen más la tarjeta.</summary>
public static class MarginTrimmer
{
    /// <summary>Revisa todas las imágenes y devuelve cuántas se han ampliado.</summary>
    public static Task<int> AjustarAsync(List<Pictogram> tarjetas, IProgress<string> progreso) => Task.Run(() =>
    {
        // Una misma imagen puede estar en varias tarjetas.
        var grupos = tarjetas.Where(t => t.Foto is not null).GroupBy(t => t.Foto!).ToList();
        var ampliadas = 0;
        for (var i = 0; i < grupos.Count; i++)
        {
            if (i % 10 == 0)
                progreso.Report(TF($"Ampliando dibujos: {i} de {grupos.Count}"));
            try
            {
                if (Ajustar(PictogramStore.RutaFoto(grupos[i].Key)) is not { } nueva)
                    continue;
                foreach (var tarjeta in grupos[i])
                    tarjeta.Foto = nueva;
                ampliadas++;
            }
            catch (Exception ex)
            {
                // Si una imagen no se puede leer, se queda como estaba.
                System.Diagnostics.Debug.WriteLine($"Margen sin ajustar: {ex.Message}");
            }
        }
        return ampliadas;
    });

    private static string? Ajustar(string ruta)
    {
        // Las fotos de cámara no tienen márgenes vacíos y ocuparían mucha memoria.
        using (var codec = SKCodec.Create(ruta))
        {
            if (codec is null || (long)codec.Info.Width * codec.Info.Height > 5_000_000 ||
                codec.EncodedOrigin != SKEncodedOrigin.TopLeft)
                return null;
        }

        using var imagen = SKBitmap.Decode(ruta);
        if (imagen is null)
            return null;

        int ancho = imagen.Width, alto = imagen.Height;
        var pixeles = imagen.Pixels;
        if (Contenido(pixeles, ancho, alto) is not { } zona)
            return null;

        var recorte = new SKColor[zona.Ancho * zona.Alto];
        for (var y = 0; y < zona.Alto; y++)
            Array.Copy(pixeles, (zona.Y + y) * ancho + zona.X, recorte, y * zona.Ancho, zona.Ancho);

        using var salida = new SKBitmap(
            new SKImageInfo(zona.Ancho, zona.Alto, SKColorType.Rgba8888, SKAlphaType.Unpremul));
        salida.Pixels = recorte;

        var nombre = $"foto_{Guid.NewGuid():N}.png";
        using var datos = salida.Encode(SKEncodedImageFormat.Png, 100);
        using var archivo = File.Create(PictogramStore.RutaFoto(nombre));
        datos.SaveTo(archivo);
        return nombre;
    }

    /// <summary>La zona con dibujo, o null si no hay borde vacío que merezca la pena quitar.</summary>
    internal static (int X, int Y, int Ancho, int Alto)? Contenido(SKColor[] pixeles, int ancho, int alto)
    {
        static bool Vacio(SKColor c) => c.Alpha < 16 || (c.Red > 243 && c.Green > 243 && c.Blue > 243);

        // Si alguna esquina tiene color, es una foto completa y no se toca.
        if (!Vacio(pixeles[0]) || !Vacio(pixeles[ancho - 1]) ||
            !Vacio(pixeles[(alto - 1) * ancho]) || !Vacio(pixeles[alto * ancho - 1]))
            return null;

        int x0 = ancho, y0 = alto, x1 = -1, y1 = -1;
        for (var y = 0; y < alto; y++)
        {
            for (var x = 0; x < ancho; x++)
            {
                if (Vacio(pixeles[y * ancho + x]))
                    continue;
                if (x < x0) x0 = x;
                if (x > x1) x1 = x;
                if (y < y0) y0 = y;
                if (y > y1) y1 = y;
            }
        }
        if (x1 < 0)
            return null;

        var margen = Math.Max(1, Math.Max(x1 - x0, y1 - y0) / 50);
        x0 = Math.Max(0, x0 - margen);
        y0 = Math.Max(0, y0 - margen);
        x1 = Math.Min(ancho - 1, x1 + margen);
        y1 = Math.Min(alto - 1, y1 + margen);
        int w = x1 - x0 + 1, h = y1 - y0 + 1;
        return w > ancho * 0.96 && h > alto * 0.96 ? null : (x0, y0, w, h);
    }
}

using Microsoft.Maui.Storage;
using SkiaSharp;

namespace CommIA;

/// <summary>Dibuja la frase en una sola imagen, para enviarla por WhatsApp u otra app.</summary>
public static class SentenceImage
{
    private const int Lado = 320;
    private const int Hueco = 20;
    private const int AltoPalabra = 64;

    /// <summary>Crea la imagen en una carpeta temporal y devuelve su ruta.</summary>
    public static Task<string> CrearAsync(List<Pictogram> pictos, int intensidad, bool conAutoria) => Task.Run(() =>
    {
        foreach (var anterior in Directory.GetFiles(FileSystem.CacheDirectory, "frase_*.png"))
            File.Delete(anterior);

        // Como mucho cuatro por fila, para que en el móvil se vean grandes.
        var columnas = pictos.Count <= 4 ? pictos.Count : (pictos.Count + 1) / 2;
        var filas = (pictos.Count + columnas - 1) / columnas;
        var pie = conAutoria ? 34 : 0;
        using var imagen = new SKBitmap(
            columnas * (Lado + Hueco) + Hueco,
            filas * (Lado + Hueco) + Hueco + pie);
        using (var lienzo = new SKCanvas(imagen))
        {
            lienzo.Clear(SKColors.White);
            for (var i = 0; i < pictos.Count; i++)
            {
                var zona = SKRect.Create(
                    Hueco + i % columnas * (Lado + Hueco), Hueco + i / columnas * (Lado + Hueco), Lado, Lado);
                DibujarPicto(lienzo, pictos[i], zona, Palette.Aplicar(pictos[i].Color, intensidad));
            }

            if (conAutoria)
            {
                using var letra = new SKFont(SKTypeface.Default, 16);
                using var gris = new SKPaint { Color = new SKColor(0x66, 0x66, 0x66), IsAntialias = true };
                lienzo.DrawText("Pictogramas: Sergio Palao / ARASAAC, CC BY-NC-SA", Hueco, imagen.Height - 18, SKTextAlign.Left, letra, gris);
            }
        }

        var ruta = Path.Combine(FileSystem.CacheDirectory, $"frase_{DateTime.Now:yyyyMMddHHmmss}.png");
        using var datos = imagen.Encode(SKEncodedImageFormat.Png, 100);
        using var archivo = File.Create(ruta);
        datos.SaveTo(archivo);
        return ruta;
    });

    private static void DibujarPicto(SKCanvas lienzo, Pictogram picto, SKRect zona, string color)
    {
        var fondo = SKColor.Parse(color);
        using var relleno = new SKPaint { Color = fondo, IsAntialias = true };
        using var blanco = new SKPaint { Color = SKColors.White, IsAntialias = true };
        using var borde = new SKPaint
        {
            Color = new SKColor(0x33, 0x33, 0x33), IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4
        };
        lienzo.DrawRoundRect(zona, 24, 24, relleno);
        lienzo.DrawRoundRect(zona, 24, 24, borde);

        var palabra = picto.Palabra.ToUpperInvariant();
        var hayPalabra = palabra != "";
        var marco = new SKRect(zona.Left + 14, zona.Top + 14, zona.Right - 14, zona.Bottom - (hayPalabra ? AltoPalabra : 14));
        var hayDibujo = DibujarImagen(lienzo, picto, marco, blanco) || DibujarEmoji(lienzo, picto, marco);

        if (!hayPalabra)
            return;
        using var negrita = new SKFont(SKTypeface.FromFamilyName(null, SKFontStyle.Bold), 38);
        var ancho = negrita.MeasureText(palabra);
        if (ancho > zona.Width - 24)
            negrita.Size *= (zona.Width - 24) / ancho;
        var claridad = 0.299 * fondo.Red + 0.587 * fondo.Green + 0.114 * fondo.Blue;
        using var tinta = new SKPaint { Color = claridad < 128 ? SKColors.White : new SKColor(0x1A, 0x1A, 0x1A), IsAntialias = true };
        var y = hayDibujo ? zona.Bottom - 20 : zona.MidY + negrita.Size / 3;
        lienzo.DrawText(palabra, zona.MidX, y, SKTextAlign.Center, negrita, tinta);
    }

    private static bool DibujarImagen(SKCanvas lienzo, Pictogram picto, SKRect marco, SKPaint blanco)
    {
        if (picto.Foto is null || !File.Exists(PictogramStore.RutaFoto(picto.Foto)))
            return false;
        try
        {
            using var foto = BackgroundRemover.Abrir(PictogramStore.RutaFoto(picto.Foto));
            lienzo.DrawRoundRect(marco, 14, 14, blanco);
            var util = new SKRect(marco.Left + 8, marco.Top + 8, marco.Right - 8, marco.Bottom - 8);
            var destino = util.AspectFit(new SKSize(foto.Width, foto.Height));
            lienzo.DrawBitmap(foto, destino, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
            return true;
        }
        catch (InvalidOperationException ex)
        {
            // Si una imagen no se puede leer, se envía la palabra.
            System.Diagnostics.Debug.WriteLine($"Sin imagen en la frase: {ex.Message}");
            return false;
        }
    }

    private static bool DibujarEmoji(SKCanvas lienzo, Pictogram picto, SKRect marco)
    {
        if (picto.Emoji == "")
            return false;
        // Se quita la marca invisible que llevan algunos emojis.
        var emoji = picto.Emoji.Replace("\uFE0F", "");
        using var tipo = SKFontManager.Default.MatchCharacter(char.ConvertToUtf32(emoji, 0));
        if (tipo is null)
            return false;
        using var letra = new SKFont(tipo, 150);
        using var tinta = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        lienzo.DrawText(emoji, marco.MidX, marco.MidY + 52, SKTextAlign.Center, letra, tinta);
        return true;
    }
}

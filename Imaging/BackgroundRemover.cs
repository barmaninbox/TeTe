using Microsoft.Maui.Storage;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using SkiaSharp;

namespace CommIA;

/// <summary>
/// Recorta el objeto principal de una foto dentro del dispositivo, sin internet.
/// Solo elimina el fondo: nunca redibuja el objeto. Modelo: U²-Net-p (licencia Apache 2.0).
/// </summary>
public static class BackgroundRemover
{
    private const string Modelo = "u2netp.onnx";
    private const int Lado = 320;       // Tamaño de entrada que pide el modelo.
    private const int LadoMaximo = 1280; // Tamaño máximo de la foto recortada.

    /// <summary>Devuelve el nombre del PNG recortado, o null si no se distingue ningún objeto.</summary>
    public static async Task<string?> RecortarAsync(string nombreFoto)
    {
        using var memoria = new MemoryStream();
        using (var recurso = await FileSystem.OpenAppPackageFileAsync(Modelo))
            await recurso.CopyToAsync(memoria);
        var modelo = memoria.ToArray();

        return await Task.Run(() => Recortar(modelo, PictogramStore.RutaFoto(nombreFoto)));
    }

    private static string? Recortar(byte[] modelo, string ruta)
    {
        using var foto = Abrir(ruta);
        var mascara = CalcularMascara(modelo, foto);

        int ancho = foto.Width, alto = foto.Height;
        var pixeles = foto.Pixels;
        int izquierda = ancho, arriba = alto, derecha = -1, abajo = -1;
        long visibles = 0;

        for (var y = 0; y < alto; y++)
        {
            for (var x = 0; x < ancho; x++)
            {
                // Bordes suaves, eliminando los restos casi transparentes del fondo.
                var t = Math.Clamp((Interpolar(mascara, x, y, ancho, alto) - 0.2f) / 0.6f, 0f, 1f);
                var opacidad = t * t * (3 - 2 * t);
                var i = y * ancho + x;
                pixeles[i] = pixeles[i].WithAlpha((byte)(opacidad * 255));

                if (opacidad < 0.5f)
                    continue;
                visibles++;
                if (x < izquierda) izquierda = x;
                if (x > derecha) derecha = x;
                if (y < arriba) arriba = y;
                if (y > abajo) abajo = y;
            }
        }

        // Menos del 1 % de la foto: no se ha encontrado un objeto claro.
        if (visibles < (long)ancho * alto / 100)
            return null;

        // Se ajusta al objeto dejando un pequeño margen.
        var margen = (int)(Math.Max(derecha - izquierda, abajo - arriba) * 0.05);
        izquierda = Math.Max(0, izquierda - margen);
        arriba = Math.Max(0, arriba - margen);
        derecha = Math.Min(ancho - 1, derecha + margen);
        abajo = Math.Min(alto - 1, abajo + margen);

        int anchoFinal = derecha - izquierda + 1, altoFinal = abajo - arriba + 1;
        var recorte = new SKColor[anchoFinal * altoFinal];
        for (var y = 0; y < altoFinal; y++)
            Array.Copy(pixeles, (arriba + y) * ancho + izquierda, recorte, y * anchoFinal, anchoFinal);

        using var salida = new SKBitmap(
            new SKImageInfo(anchoFinal, altoFinal, SKColorType.Rgba8888, SKAlphaType.Unpremul));
        salida.Pixels = recorte;

        var nombre = $"foto_{Guid.NewGuid():N}.png";
        using var datos = salida.Encode(SKEncodedImageFormat.Png, 100);
        using var archivo = File.Create(PictogramStore.RutaFoto(nombre));
        datos.SaveTo(archivo);
        return nombre;
    }

    private static float[] CalcularMascara(byte[] modelo, SKBitmap foto)
    {
        using var pequeña = Redimensionar(foto, Lado, Lado);
        var pixeles = pequeña.Pixels;

        var maximo = 1f;
        foreach (var p in pixeles)
            maximo = Math.Max(maximo, Math.Max(p.Red, Math.Max(p.Green, p.Blue)));

        var entrada = new float[3 * Lado * Lado];
        for (var i = 0; i < pixeles.Length; i++)
        {
            entrada[i] = (pixeles[i].Red / maximo - 0.485f) / 0.229f;
            entrada[i + Lado * Lado] = (pixeles[i].Green / maximo - 0.456f) / 0.224f;
            entrada[i + 2 * Lado * Lado] = (pixeles[i].Blue / maximo - 0.406f) / 0.225f;
        }

        using var sesion = new InferenceSession(modelo);
        var tensor = new DenseTensor<float>(entrada, new[] { 1, 3, Lado, Lado });
        using var resultados = sesion.Run(new[]
        {
            NamedOnnxValue.CreateFromTensor(sesion.InputNames[0], tensor)
        });

        var primera = sesion.OutputNames[0];
        var mascara = resultados.First(r => r.Name == primera).AsEnumerable<float>().ToArray();

        float menor = mascara.Min(), mayor = mascara.Max();
        if (mayor < 0.3f)
            return new float[mascara.Length]; // El modelo no ve nada destacado.
        for (var i = 0; i < mascara.Length; i++)
            mascara[i] = (mascara[i] - menor) / (mayor - menor);
        return mascara;
    }

    private static float Interpolar(float[] mascara, int x, int y, int ancho, int alto)
    {
        var mx = Math.Clamp((x + 0.5f) * Lado / ancho - 0.5f, 0, Lado - 1);
        var my = Math.Clamp((y + 0.5f) * Lado / alto - 0.5f, 0, Lado - 1);
        int x0 = (int)mx, y0 = (int)my;
        int x1 = Math.Min(x0 + 1, Lado - 1), y1 = Math.Min(y0 + 1, Lado - 1);
        float fx = mx - x0, fy = my - y0;
        var superior = mascara[y0 * Lado + x0] * (1 - fx) + mascara[y0 * Lado + x1] * fx;
        var inferior = mascara[y1 * Lado + x0] * (1 - fx) + mascara[y1 * Lado + x1] * fx;
        return superior * (1 - fy) + inferior * fy;
    }

    internal static SKBitmap Abrir(string ruta)
    {
        using var codec = SKCodec.Create(ruta)
            ?? throw new InvalidOperationException(T("este formato de foto no es compatible. Prueba con un JPG."));

        // Las fotos muy grandes se leen ya reducidas, para no agotar la memoria.
        var mayor = Math.Max(codec.Info.Width, codec.Info.Height);
        var tamaño = codec.GetScaledDimensions(Math.Min(1f, (float)LadoMaximo / mayor));
        var info = new SKImageInfo(tamaño.Width, tamaño.Height, SKColorType.Rgba8888, SKAlphaType.Premul);

        using var leida = new SKBitmap(info);
        var resultado = codec.GetPixels(info, leida.GetPixels());
        if (resultado != SKCodecResult.Success && resultado != SKCodecResult.IncompleteInput)
            throw new InvalidOperationException(T("no se pudo leer la foto."));

        var escala = Math.Min(1f, (float)LadoMaximo / Math.Max(leida.Width, leida.Height));
        using var ajustada = Redimensionar(leida,
            Math.Max(1, (int)(leida.Width * escala)), Math.Max(1, (int)(leida.Height * escala)));
        return Enderezar(ajustada, codec.EncodedOrigin);
    }

    internal static SKBitmap Redimensionar(SKBitmap foto, int ancho, int alto)
    {
        var info = new SKImageInfo(ancho, alto, SKColorType.Rgba8888, SKAlphaType.Premul);
        return foto.Resize(info, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
            ?? throw new InvalidOperationException(T("no se pudo ajustar la foto."));
    }

    /// <summary>Los móviles guardan muchas fotos giradas, con una nota que indica cómo enderezarlas.</summary>
    private static SKBitmap Enderezar(SKBitmap foto, SKEncodedOrigin origen)
    {
        var grados = origen switch
        {
            SKEncodedOrigin.RightTop => 90,
            SKEncodedOrigin.BottomRight => 180,
            SKEncodedOrigin.LeftBottom => 270,
            _ => 0
        };
        var tumbada = grados is 90 or 270;

        var recta = new SKBitmap(new SKImageInfo(
            tumbada ? foto.Height : foto.Width, tumbada ? foto.Width : foto.Height,
            SKColorType.Rgba8888, SKAlphaType.Premul));
        using var lienzo = new SKCanvas(recta);
        lienzo.Clear(SKColors.White);
        lienzo.Translate(recta.Width / 2f, recta.Height / 2f);
        lienzo.RotateDegrees(grados);
        lienzo.Translate(-foto.Width / 2f, -foto.Height / 2f);
        lienzo.DrawBitmap(foto, 0, 0, new SKSamplingOptions(SKFilterMode.Linear));
        return recta;
    }
}

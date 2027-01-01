using System.Text.Json;
using Microsoft.Maui.Storage;
using SkiaSharp;

namespace CommIA;

/// <summary>Escribe los tableros de TeTe en el formato de AsTeRICS Grid (.grd).</summary>
public static class AstericsExporter
{
    private const string Version = "{\"major\": 7, \"minor\": 0, \"patch\": 0}";
    private const string Corta = "commia-corta";
    private const int LadoMaximo = 500;
    private const int PesoMaximo = 200_000;

    private record Casilla(Pictogram Picto, int X, int Y, int Ancho, int Alto, bool Oculta);

    /// <summary>Crea el archivo en una carpeta temporal y devuelve su ruta y cuántos tableros lleva.</summary>
    public static Task<(string Ruta, int Tableros)> CrearAsync(List<Pictogram> tarjetas, BoardSettings tableros) => Task.Run(() =>
    {
        foreach (var anterior in Directory.GetFiles(FileSystem.CacheDirectory, "TeTe-*.grd"))
            File.Delete(anterior);
        var ruta = Path.Combine(FileSystem.CacheDirectory, $"TeTe-{DateTime.Now:yyyy-MM-dd-HHmm}.grd");

        var total = 0;
        using (var archivo = File.Create(ruta))
        using (var json = new Utf8JsonWriter(archivo))
        {
            void Agregar(string id, string nombre, int columnas, int filas, List<Casilla> casillas)
            {
                EscribirTablero(json, id, nombre, columnas, filas, casillas, tarjetas, tableros);
                total++;
                json.Flush(); // Con muchas fotos, no conviene tenerlo todo en memoria.
            }

            json.WriteStartObject();
            json.WriteStartArray("grids");

            // El que se abre al empezar va el primero.
            foreach (var tablero in tableros.Lista.OrderByDescending(t => t.Id == tableros.Inicio))
            {
                Agregar(IdTablero(tablero.Id), tablero.Nombre, tablero.Columnas, tablero.Filas,
                    tarjetas.Where(t => t.Categoria == tablero.Id)
                        .Select(t => new Casilla(t, t.X ?? 0, t.Y ?? 0, t.Ancho, t.Alto, !t.Visible)).ToList());
            }

            var porId = tarjetas.ToDictionary(t => t.Id);
            var corta = tableros.Corta.Where(porId.ContainsKey).Select(id => porId[id]).ToList();
            if (corta.Count > 0)
                AgregarOrdenados(Corta, T("Versión corta"), corta);

            json.WriteEndArray();
            json.WriteEndObject();

            // En TeTe estos pictos se colocan solos; aquí hay que darles una casilla. Los ocultos van al final.
            void AgregarOrdenados(string id, string nombre, List<Pictogram> pictos)
            {
                var orden = pictos.OrderBy(t => id != Corta && !t.Visible).ToList();
                var (columnas, _) = MainPage.Cuadricula(orden.Count, horizontal: true);
                Agregar(id, nombre, columnas, (orden.Count + columnas - 1) / columnas,
                    orden.Select((t, i) => new Casilla(t, i % columnas, i / columnas, 1, 1, id != Corta && !t.Visible)).ToList());
            }
        }
        return (ruta, total);
    });

    private static void EscribirTablero(Utf8JsonWriter json, string id, string nombre, int columnas, int filas,
        List<Casilla> casillas, List<Pictogram> tarjetas, BoardSettings tableros)
    {
        json.WriteStartObject();
        json.WriteString("id", id);
        json.WriteString("modelName", "GridData");
        json.WriteString("modelVersion", Version);
        json.WriteBoolean("isShortVersion", false);
        EscribirTexto(json, "label", nombre);
        json.WriteNumber("rowCount", filas);
        json.WriteNumber("minColumnCount", columnas);
        json.WriteBoolean("showGlobalGrid", true);
        json.WriteStartArray("additionalFiles");
        json.WriteEndArray();
        json.WriteStartArray("webRadios");
        json.WriteEndArray();

        json.WriteStartArray("gridElements");
        foreach (var casilla in casillas)
            EscribirPicto(json, casilla, tarjetas, tableros);
        json.WriteEndArray();
        json.WriteEndObject();
    }

    private static void EscribirPicto(Utf8JsonWriter json, Casilla casilla, List<Pictogram> tarjetas, BoardSettings tableros)
    {
        var picto = casilla.Picto;
        json.WriteStartObject();
        json.WriteString("id", $"grid-element-{Guid.NewGuid():N}");
        json.WriteString("modelName", "GridElement");
        json.WriteString("modelVersion", Version);
        json.WriteString("type", "ELEMENT_TYPE_NORMAL");
        json.WriteNumber("x", casilla.X);
        json.WriteNumber("y", casilla.Y);
        json.WriteNumber("width", casilla.Ancho);
        json.WriteNumber("height", casilla.Alto);
        json.WriteBoolean("hidden", casilla.Oculta);

        // Un picto con emoji y sin foto lo lleva delante de la palabra.
        var hayFoto = picto.Foto is not null && File.Exists(PictogramStore.RutaFoto(picto.Foto));
        EscribirTexto(json, "label", hayFoto || picto.FotoUrl is not null || picto.Emoji is "" or "🖼️"
            ? picto.Palabra : $"{picto.Emoji} {picto.Palabra}".Trim());
        json.WriteStartObject("pronunciation");
        json.WriteEndObject();
        json.WriteStartArray("wordForms");
        json.WriteEndArray();
        json.WriteStartObject("additionalProps");
        json.WriteEndObject();

        if (AstericsImporter.CategoriaDe(picto.Color) is { } categoria)
            json.WriteString("colorCategory", categoria);
        else
            json.WriteString("backgroundColor", picto.Color);

        EscribirImagen(json, picto, hayFoto);

        json.WriteStartArray("actions");
        EscribirAcciones(json, picto, tarjetas, tableros);
        json.WriteEndArray();
        json.WriteEndObject();
    }

    private static void EscribirAcciones(Utf8JsonWriter json, Pictogram picto, List<Pictogram> tarjetas, BoardSettings tableros)
    {
        void Accion(string modelo, Action contenido)
        {
            json.WriteStartObject();
            json.WriteString("id", $"grid-action-{Guid.NewGuid():N}");
            json.WriteString("modelName", modelo);
            json.WriteString("modelVersion", Version);
            contenido();
            json.WriteEndObject();
        }

        // Igual que en TeTe: si hay grabación, suena ella y no la voz del dispositivo.
        var grabacion = picto.Grabacion is null ? null : PictogramStore.RutaFoto(picto.Grabacion);
        if (grabacion is not null && File.Exists(grabacion))
        {
            var datos = File.ReadAllBytes(grabacion);
            Accion("GridActionAudio", () =>
            {
                json.WriteBase64String("dataBase64", datos);
                json.WriteString("mimeType", TipoAudio(grabacion));
                json.WriteString("filename", $"{picto.Palabra}{Path.GetExtension(grabacion)}");
                if (DuracionWav(datos) is { } duracion)
                    json.WriteNumber("durationMs", duracion);
            });
        }
        else if (!string.IsNullOrWhiteSpace(picto.TextoVoz))
        {
            var esLaPalabra = picto.TextoVoz == picto.Palabra && (picto.Foto is not null || picto.Emoji is "" or "🖼️");
            if (esLaPalabra)
                Accion("GridActionSpeak", () => json.WriteString("speakLanguage", Localization.Habla));
            else
                Accion("GridActionSpeakCustom", () =>
                {
                    json.WriteString("speakLanguage", Localization.Habla);
                    EscribirTexto(json, "speakText", picto.TextoVoz);
                });
        }

        if (picto.Destino is Pictogram.IrACasa or Pictogram.IrAtras)
        {
            Accion("GridActionNavigate", () => json.WriteString("navType",
                picto.Destino == Pictogram.IrACasa ? "navigateToHomeGrid" : "navigateToLastOpenedGrid"));
        }
        else if (tableros.Buscar(picto.Destino) is { } tablero)
        {
            IrA(IdTablero(tablero.Id));
        }

        void IrA(string destino) => Accion("GridActionNavigate", () =>
        {
            json.WriteString("navType", "navigateToGrid");
            json.WriteString("toGridId", destino);
        });
    }

    private static void EscribirImagen(Utf8JsonWriter json, Pictogram picto, bool hayFoto)
    {
        var datos = hayFoto ? LeerImagen(PictogramStore.RutaFoto(picto.Foto!)) : null;
        if (datos is null && picto.FotoUrl is null)
        {
            json.WriteNull("image");
            return;
        }

        json.WriteStartObject("image");
        if (datos is { } imagen)
            json.WriteString("data", $"data:{imagen.Tipo};base64,{Convert.ToBase64String(imagen.Datos)}");
        else
            json.WriteString("url", picto.FotoUrl);
        json.WriteEndObject();
    }

    /// <summary>AsTeRICS Grid usa PNG y JPEG. Las fotos grandes se reducen, para que el archivo no pese demasiado.</summary>
    private static (string Tipo, byte[] Datos)? LeerImagen(string ruta)
    {
        var datos = File.ReadAllBytes(ruta);
        var esJpeg = datos is [0xFF, 0xD8, 0xFF, ..];
        var tipo = datos switch
        {
            [0x89, 0x50, 0x4E, 0x47, ..] => "image/png",
            [0xFF, 0xD8, 0xFF, ..] => "image/jpeg",
            [0x47, 0x49, 0x46, ..] => "image/gif",
            [0x52, 0x49, 0x46, 0x46, ..] => "image/webp",
            _ => null
        };
        if (tipo is "image/png" or "image/jpeg" && datos.Length <= PesoMaximo)
            return (tipo, datos);

        try
        {
            using var original = BackgroundRemover.Abrir(ruta);
            var escala = Math.Min(1f, (float)LadoMaximo / Math.Max(original.Width, original.Height));
            using var ajustada = BackgroundRemover.Redimensionar(original,
                Math.Max(1, (int)(original.Width * escala)), Math.Max(1, (int)(original.Height * escala)));
            // Solo el PNG conserva el fondo transparente.
            using var salida = ajustada.Encode(esJpeg ? SKEncodedImageFormat.Jpeg : SKEncodedImageFormat.Png, 88);
            if (salida is not null)
                return (esJpeg ? "image/jpeg" : "image/png", salida.ToArray());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Imagen sin reducir: {ex.Message}");
        }
        // Mejor una foto pesada que un picto sin foto.
        return tipo is null ? null : (tipo, datos);
    }

    private static string TipoAudio(string ruta) => Path.GetExtension(ruta).ToLowerInvariant() switch
    {
        ".wav" => "audio/wav",
        ".mp3" => "audio/mpeg",
        ".m4a" => "audio/mp4",
        ".ogg" => "audio/ogg",
        _ => "audio/webm"
    };

    private static int? DuracionWav(byte[] datos)
    {
        if (datos.Length < 44 || datos is not [0x52, 0x49, 0x46, 0x46, ..])
            return null;
        var porSegundo = BitConverter.ToInt32(datos, 28);
        return porSegundo > 0 ? (int)((datos.Length - 44) * 1000L / porSegundo) : null;
    }

    private static void EscribirTexto(Utf8JsonWriter json, string nombre, string texto)
    {
        json.WriteStartObject(nombre);
        json.WriteString(Localization.Habla, texto);
        json.WriteEndObject();
    }

    private static string IdTablero(string id) => id.StartsWith("ag_") ? id[3..] : id;
}

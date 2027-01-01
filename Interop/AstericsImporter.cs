using System.Text.Json;

namespace CommIA;

public record ImportResult(List<Pictogram> Tarjetas, BoardSettings Tableros);

/// <summary>Lee una copia de seguridad (.grd) de AsTeRICS Grid.</summary>
public static class AstericsImporter
{
    // Los nombres de los tipos de palabra son los del formato .grd; los colores, los de TeTe.
    private static readonly Dictionary<string, Palette.Tono> Tipos = new()
    {
        ["CC_PRONOUN_PERSON_NAME"] = Palette.Personas,
        ["CC_NOUN"] = Palette.Cosas,
        ["CC_VERB"] = Palette.Acciones,
        ["CC_DESCRIPTOR"] = Palette.Descripciones,
        ["CC_ADJECTIVE"] = Palette.Descripciones,
        ["CC_ADVERB"] = Palette.Descripciones,
        ["CC_SOCIAL_EXPRESSIONS"] = Palette.Expresiones,
        ["CC_INTERJECTION"] = Palette.Expresiones,
        ["CC_PLACE"] = Palette.Lugares,
        ["CC_CATEGORY"] = Palette.Carpetas,
        ["CC_IMPORTANT"] = Palette.Importantes,
        ["CC_OTHERS"] = Palette.Otros
    };

    /// <summary>El tipo de palabra al que corresponde un color; null si se eligió a mano.</summary>
    internal static string? CategoriaDe(string color) =>
        Palette.Buscar(color) is { } tono ? Tipos.First(t => t.Value == tono).Key : null;

    public static async Task<ImportResult> LeerAsync(Stream archivo)
    {
        JsonDocument documento;
        try
        {
            documento = await JsonDocument.ParseAsync(archivo);
        }
        catch (JsonException)
        {
            throw new InvalidDataException(T("no es una copia de AsTeRICS Grid (.grd)."));
        }

        using (documento)
            return await Task.Run(() => Convertir(documento.RootElement));
    }

    private static ImportResult Convertir(JsonElement raiz)
    {
        var tableros = BuscarTableros(raiz);
        if (tableros.Count == 0)
            throw new InvalidDataException(T("el archivo no contiene ningún tablero de AsTeRICS Grid."));

        var ids = tableros.Select(t => Texto(t, "id")).ToHashSet();
        var tarjetas = new List<Pictogram>();
        var configuracion = new BoardSettings();

        foreach (var origen in tableros)
        {
            var tablero = new Board
            {
                Id = IdTablero(Texto(origen, "id")),
                Nombre = Traducido(origen, "label").Trim(),
                Filas = Math.Max(1, Entero(origen, "rowCount") ?? 1),
                Columnas = Math.Max(1, Entero(origen, "minColumnCount") ?? 1)
            };
            if (tablero.Nombre == "")
                tablero.Nombre = T("Sin nombre");
            configuracion.Lista.Add(tablero);

            var pictos = new List<Pictogram>();
            foreach (var elemento in origen.GetProperty("gridElements").EnumerateArray())
            {
                // Los elementos especiales, como la predicción de palabras, no existen en TeTe.
                var tipo = Texto(elemento, "type");
                if (tipo is "" or "ELEMENT_TYPE_NORMAL")
                    pictos.Add(ConvertirPicto(elemento, tablero.Id, ids));
            }

            // Los que no tenían sitio se colocan debajo.
            var siguiente = pictos.Where(p => p.X is not null).Select(p => p.Y!.Value + p.Alto).DefaultIfEmpty(0).Max();
            var sueltos = 0;
            foreach (var picto in pictos.Where(p => p.X is null))
            {
                picto.X = sueltos % tablero.Columnas;
                picto.Y = siguiente + sueltos / tablero.Columnas;
                sueltos++;
            }

            foreach (var picto in pictos)
            {
                tablero.Filas = Math.Max(tablero.Filas, picto.Y!.Value + picto.Alto);
                tablero.Columnas = Math.Max(tablero.Columnas, picto.X!.Value + picto.Ancho);
            }
            tarjetas.AddRange(pictos);
        }

        configuracion.Inicio = BuscarPrincipal(configuracion.Lista, tarjetas);
        return new ImportResult(tarjetas, configuracion);
    }

    private static List<JsonElement> BuscarTableros(JsonElement raiz)
    {
        if (raiz.ValueKind == JsonValueKind.Object &&
            raiz.TryGetProperty("grids", out var lista) && lista.ValueKind == JsonValueKind.Array)
            raiz = lista;

        var candidatos = raiz.ValueKind == JsonValueKind.Array
            ? raiz.EnumerateArray().ToList()
            : new List<JsonElement> { raiz };

        return candidatos.Where(c => c.ValueKind == JsonValueKind.Object &&
            c.TryGetProperty("gridElements", out var e) && e.ValueKind == JsonValueKind.Array).ToList();
    }

    private static Pictogram ConvertirPicto(JsonElement elemento, string tablero, HashSet<string> ids)
    {
        var palabra = Traducido(elemento, "label").Trim();
        var tarjeta = new Pictogram
        {
            Id = $"picto_{Guid.NewGuid():N}",
            Palabra = palabra,
            Categoria = tablero,
            Creada = true,
            Visible = !(elemento.TryGetProperty("hidden", out var oculto) && oculto.ValueKind == JsonValueKind.True),
            Ancho = Math.Max(1, Entero(elemento, "width") ?? 1),
            Alto = Math.Max(1, Entero(elemento, "height") ?? 1),
            Color = ColorDe(elemento)
        };
        if (Entero(elemento, "x") is >= 0 and var x && Entero(elemento, "y") is >= 0 and var y)
        {
            tarjeta.X = x;
            tarjeta.Y = y;
        }

        if (elemento.TryGetProperty("actions", out var acciones) && acciones.ValueKind == JsonValueKind.Array)
        {
            foreach (var accion in acciones.EnumerateArray())
                AplicarAccion(tarjeta, accion, ids);
        }

        if (elemento.TryGetProperty("image", out var imagen) && imagen.ValueKind == JsonValueKind.Object)
        {
            tarjeta.Foto = GuardarImagen(Texto(imagen, "data"));
            var url = Texto(imagen, "url");
            if (tarjeta.Foto is null && url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                tarjeta.FotoUrl = url;
        }
        return tarjeta;
    }

    private static void AplicarAccion(Pictogram tarjeta, JsonElement accion, HashSet<string> ids)
    {
        switch (Texto(accion, "modelName"))
        {
            case "GridActionSpeak":
                if (tarjeta.TextoVoz == "")
                    tarjeta.TextoVoz = tarjeta.Palabra;
                break;

            case "GridActionSpeakCustom":
                var texto = Traducido(accion, "speakText").Trim();
                if (texto != "")
                    tarjeta.TextoVoz = texto;
                break;

            case "GridActionAudio":
                tarjeta.Grabacion = GuardarAudio(Texto(accion, "dataBase64"), Texto(accion, "mimeType"));
                if (tarjeta.TextoVoz == "")
                    tarjeta.TextoVoz = tarjeta.Palabra; // Por si algún día se quita la grabación.
                break;

            case "GridActionNavigate":
                var tipo = Texto(accion, "navType");
                var destino = Texto(accion, "toGridId");
                if (tipo == "navigateToHomeGrid")
                    tarjeta.Destino = Pictogram.IrACasa;
                else if (tipo == "navigateToLastOpenedGrid")
                    tarjeta.Destino = Pictogram.IrAtras;
                else if (tipo is "" or "navigateToGrid" && ids.Contains(destino))
                    tarjeta.Destino = IdTablero(destino);
                break;
        }
    }

    /// <summary>El principal es el tablero desde el que se llega a más tableros.</summary>
    internal static string? BuscarPrincipal(List<Board> tableros, List<Pictogram> tarjetas)
    {
        var enlaces = tarjetas.Where(t => t.Destino is not null && t.Visible).ToLookup(t => t.Categoria!, t => t.Destino!);

        int Alcance(string inicio)
        {
            var vistos = new HashSet<string> { inicio };
            var cola = new Queue<string>(vistos);
            while (cola.TryDequeue(out var actual))
                foreach (var destino in enlaces[actual])
                    if (!destino.StartsWith('#') && vistos.Add(destino))
                        cola.Enqueue(destino);
            return vistos.Count;
        }

        return tableros.MaxBy(t => Alcance(t.Id))?.Id;
    }

    /// <summary>Descarga las imágenes que venían como enlace. Devuelve cuántas tarjetas siguen sin la suya.</summary>
    public static async Task<int> DescargarImagenesAsync(List<Pictogram> tarjetas, IProgress<string> progreso)
    {
        var pendientes = tarjetas.Where(t => t.Foto is null && t.FotoUrl is not null).GroupBy(t => t.FotoUrl!).ToList();
        using var cliente = CrearCliente();
        using var turnos = new SemaphoreSlim(6);
        var hechas = 0;

        await Task.WhenAll(pendientes.Select(async grupo =>
        {
            await turnos.WaitAsync();
            try
            {
                var nombre = await DescargarAsync(cliente, grupo.Key);
                if (nombre is not null)
                {
                    // El mismo dibujo puede estar en varios tableros: se guarda una sola vez.
                    foreach (var tarjeta in grupo)
                    {
                        tarjeta.Foto = nombre;
                        tarjeta.FotoUrl = null;
                    }
                }
                progreso.Report(TF($"Descargando imágenes: {Interlocked.Increment(ref hechas)} de {pendientes.Count}"));
            }
            finally
            {
                turnos.Release();
            }
        }));

        return tarjetas.Count(t => t.Foto is null && t.FotoUrl is not null);
    }

    internal static HttpClient CrearCliente()
    {
        var cliente = new HttpClient { Timeout = TimeSpan.FromSeconds(30), MaxResponseContentBufferSize = 10_000_000 };
        cliente.DefaultRequestHeaders.UserAgent.ParseAdd("TeTe");
        return cliente;
    }

    internal static async Task<string?> DescargarAsync(HttpClient cliente, string url)
    {
        for (var intento = 0; intento < 2; intento++)
        {
            try
            {
                return Guardar(await cliente.GetByteArrayAsync(url));
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                System.Diagnostics.Debug.WriteLine($"Descarga fallida: {ex.Message}");
            }
        }
        return null;
    }

    private static string? GuardarImagen(string datos)
    {
        var coma = datos.IndexOf(',');
        if (!datos.StartsWith("data:image/") || coma < 0)
            return null;
        try { return Guardar(Convert.FromBase64String(datos[(coma + 1)..])); }
        catch (FormatException) { return null; }
    }

    // El tipo se decide por el contenido real, no por lo que diga el archivo.
    private static string? Guardar(byte[] datos)
    {
        string? extension = datos switch
        {
            [0x89, 0x50, 0x4E, 0x47, ..] => ".png",
            [0xFF, 0xD8, 0xFF, ..] => ".jpg",
            [0x47, 0x49, 0x46, 0x38, ..] => ".gif",
            [0x52, 0x49, 0x46, 0x46, _, _, _, _, 0x57, 0x45, 0x42, 0x50, ..] => ".webp",
            _ => null
        };
        return extension is null ? null : Escribir("foto", extension, datos);
    }

    private static string? GuardarAudio(string base64, string tipo)
    {
        if (base64 == "")
            return null;
        var extension = tipo.Contains("mp4") || tipo.Contains("aac") ? ".m4a"
            : tipo.Contains("mpeg") || tipo.Contains("mp3") ? ".mp3"
            : tipo.Contains("ogg") ? ".ogg"
            : tipo.Contains("wav") ? ".wav" : ".webm";
        try { return Escribir("voz", extension, Convert.FromBase64String(base64)); }
        catch (FormatException) { return null; }
    }

    private static string Escribir(string tipo, string extension, byte[] datos)
    {
        var nombre = $"{tipo}_{Guid.NewGuid():N}{extension}";
        File.WriteAllBytes(PictogramStore.RutaFoto(nombre), datos);
        return nombre;
    }

    private static string ColorDe(JsonElement elemento)
    {
        // El tipo de palabra manda sobre el color propio.
        if (Tipos.TryGetValue(Texto(elemento, "colorCategory"), out var tono))
            return tono.Suave;
        var propio = Texto(elemento, "backgroundColor");
        return propio.Length == 7 && propio[0] == '#' && propio.Skip(1).All(Uri.IsHexDigit)
            ? propio.ToUpperInvariant() : "#FFFFFF";
    }

    private static string IdTablero(string id) => $"ag_{id}";

    private static string Texto(JsonElement e, string nombre) =>
        e.TryGetProperty(nombre, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    private static int? Entero(JsonElement e, string nombre) =>
        e.TryGetProperty(nombre, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out var n) ? (int)n : null;

    /// <summary>Los textos vienen por idioma: se prefiere el español y, si falta, el primero que haya.</summary>
    private static string Traducido(JsonElement e, string nombre)
    {
        if (!e.TryGetProperty(nombre, out var v))
            return "";
        if (v.ValueKind == JsonValueKind.String)
            return v.GetString() ?? "";
        if (v.ValueKind != JsonValueKind.Object)
            return "";

        foreach (var idioma in new[] { Localization.Habla, "es" })
            if (Texto(v, idioma) is var propio && !string.IsNullOrWhiteSpace(propio))
                return propio;
        return v.EnumerateObject().Where(p => p.Value.ValueKind == JsonValueKind.String)
            .Select(p => p.Value.GetString() ?? "").FirstOrDefault(t => !string.IsNullOrWhiteSpace(t)) ?? "";
    }
}

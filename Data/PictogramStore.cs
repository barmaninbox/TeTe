using System.Text.Json;
using Microsoft.Maui.Storage;

namespace CommIA;

/// <summary>Guarda las tarjetas y sus archivos en la carpeta privada de la app.</summary>
public static class PictogramStore
{
    private static string Carpeta => FileSystem.AppDataDirectory;
    private static string Archivo => Path.Combine(Carpeta, "tarjetas.json");
    private static string ArchivoTableros => Path.Combine(Carpeta, "tableros.json");

    public static string RutaFoto(string nombre) => Path.Combine(Carpeta, nombre);

    public static List<Pictogram> Cargar()
    {
        if (!HayDatos)
            return StarterBoards.Crear().Tarjetas;
        var tableros = LeerTableros();
        var tarjetas = LeerTarjetas(tableros.Unificado);
        LegacyConverter.Convertir(tarjetas, tableros, CrearIniciales());
        return tarjetas;
    }

    private static List<Pictogram> LeerTarjetas(bool unificado)
    {
        var tarjetas = unificado ? new() : CrearIniciales();
        try
        {
            if (File.Exists(Archivo))
            {
                var guardadas = JsonSerializer.Deserialize(
                    File.ReadAllText(Archivo), PictogramJson.Default.ListPictogram) ?? new();

                if (unificado)
                    return guardadas;

                // Se conserva lo configurado; las tarjetas nuevas salen con sus valores iniciales.
                foreach (var tarjeta in tarjetas)
                {
                    var guardada = guardadas.FirstOrDefault(g => g.Id == tarjeta.Id);
                    if (guardada is null)
                        continue;
                    tarjeta.Palabra = guardada.Palabra;
                    tarjeta.TextoVoz = guardada.TextoVoz;
                    tarjeta.Foto = guardada.Foto;
                    tarjeta.FotoOriginal = guardada.FotoOriginal;
                    tarjeta.Grabacion = guardada.Grabacion;
                    tarjeta.FotoAnterior = guardada.FotoAnterior;
                    tarjeta.FotoAnteriorOriginal = guardada.FotoAnteriorOriginal;
                    tarjeta.GrabacionAnterior = guardada.GrabacionAnterior;
                    tarjeta.Color = guardada.Color;
                    tarjeta.Visible = guardada.Visible;
                    tarjeta.EsCategoria = guardada.EsCategoria;
                    tarjeta.Destacada = guardada.Destacada;
                }
                tarjetas.AddRange(guardadas.Where(g => g.Creada));

                // Se respeta el orden elegido; lo que aún no estaba guardado va al final.
                var orden = guardadas.Select((g, i) => (g.Id, i)).ToDictionary(p => p.Id, p => p.i);
                tarjetas = tarjetas
                    .OrderBy(t => orden.GetValueOrDefault(t.Id, int.MaxValue))
                    .ToList();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error al cargar: {ex}");
        }

        return tarjetas;
    }

    // Con los que empezaba TeTe hasta la versión 0.8. Solo sirven para leer lo guardado por las antiguas.
    private static List<Pictogram> CrearIniciales()
    {
        return new List<Pictogram>
        {
            new() { Id = "comer", Emoji = "🍎", Palabra = T("Comer"), TextoVoz = T("Comer"), Color = "#FFD6D6" },
            new() { Id = "beber", Emoji = "🥤", Palabra = T("Beber"), TextoVoz = T("Beber"), Color = "#CFE8FF" },
            new() { Id = "jugar", Emoji = "🧸", Palabra = T("Jugar"), TextoVoz = T("Jugar"), Color = "#FFF0B8" },
            new() { Id = "descansar", Emoji = "🛋️", Palabra = T("Descansar"), TextoVoz = T("Descansar"), Color = "#D5F0D5" },
            new() { Id = "bano", Emoji = "🚽", Palabra = T("Baño"), TextoVoz = T("Baño"), Color = "#CDEFEA", Visible = false },
            new() { Id = "calle", Emoji = "🌳", Palabra = T("Calle"), TextoVoz = T("Calle"), Color = "#FFE0C2", Visible = false },
            new() { Id = "musica", Emoji = "🎵", Palabra = T("Música"), TextoVoz = T("Música"), Color = "#E3D9F7", Visible = false },
            new() { Id = "abrazo", Emoji = "🤗", Palabra = T("Abrazo"), TextoVoz = T("Abrazo"), Color = "#E6E6E6", Visible = false },

            // Barra fija: al principio solo se ve NO.
            new() { Id = "no", Emoji = "❌", Palabra = T("No"), TextoVoz = T("No"), Color = "#FFFFFF", Rapida = true },
            new() { Id = "mas", Emoji = "➕", Palabra = T("Más"), TextoVoz = T("Más"), Color = "#FFFFFF", Rapida = true, Visible = false },
            new() { Id = "ayuda", Emoji = "🙋", Palabra = T("Ayuda"), TextoVoz = T("Ayuda"), Color = "#FFFFFF", Rapida = true, Visible = false },
            new() { Id = "duele", Emoji = "🤕", Palabra = T("Me duele"), TextoVoz = T("Me duele"), Color = "#FFFFFF", Rapida = true, Visible = false },
        };
    }

    public static Pictogram CrearNueva(string? categoria)
    {
        var id = $"picto_{Guid.NewGuid():N}";
        return new() { Id = id, Comun = id, Emoji = "🖼️", Categoria = categoria, Creada = true };
    }

    /// <summary>Ya se ha guardado algo alguna vez en este dispositivo.</summary>
    internal static bool HayDatos => File.Exists(Archivo) || File.Exists(ArchivoTableros);

    public static BoardSettings CargarTableros()
    {
        var tableros = HayDatos ? LeerTableros() : StarterBoards.Crear().Tableros;
        if (!tableros.Unificado)
            LegacyConverter.Convertir(LeerTarjetas(unificado: false), tableros, CrearIniciales());
        tableros.IdiomaVoz ??= "es"; // Hasta la 4.9 solo había español.
        Localization.Habla = tableros.IdiomaVoz;
        return tableros;
    }

    private static BoardSettings LeerTableros()
    {
        try
        {
            if (File.Exists(ArchivoTableros))
                return JsonSerializer.Deserialize(File.ReadAllText(ArchivoTableros),
                    BoardJson.Default.BoardSettings) ?? new();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error al cargar los tableros: {ex}");
        }
        return new BoardSettings();
    }

    public static void Guardar(List<Pictogram> tarjetas, BoardSettings tableros)
    {
        Escribir(Archivo, JsonSerializer.Serialize(tarjetas, PictogramJson.Default.ListPictogram));
        Escribir(ArchivoTableros, JsonSerializer.Serialize(tableros, BoardJson.Default.BoardSettings));
        BorrarArchivosSinUso(tarjetas);
        DriveSync.MarcarCambio();
    }

    // Se escribe aparte y luego se sustituye, para no dejar el archivo a medias.
    private static void Escribir(string ruta, string contenido)
    {
        File.WriteAllText(ruta + ".tmp", contenido);
        File.Move(ruta + ".tmp", ruta, overwrite: true);
    }

    public static async Task<string> CopiarFotoAsync(FileResult origen)
    {
        // Nombre nuevo cada vez, para que nunca se muestre una foto antigua en caché.
        var nombre = $"foto_{Guid.NewGuid():N}{Path.GetExtension(origen.FileName)}";
        using var entrada = await origen.OpenReadAsync();
        using var salida = File.Create(RutaFoto(nombre));
        await entrada.CopyToAsync(salida);
        return nombre;
    }

    private static void BorrarArchivosSinUso(List<Pictogram> tarjetas)
    {
        var enUso = tarjetas.SelectMany(t => new[]
        {
            t.Foto, t.FotoOriginal, t.Grabacion, t.FotoAnterior, t.FotoAnteriorOriginal, t.GrabacionAnterior
        }).ToHashSet();
        foreach (var ruta in Directory.GetFiles(Carpeta, "foto_*")
                     .Concat(Directory.GetFiles(Carpeta, "voz_*")))
        {
            if (enUso.Contains(Path.GetFileName(ruta)))
                continue;
            try { File.Delete(ruta); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"No se pudo borrar: {ex.Message}"); }
        }
    }
}

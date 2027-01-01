using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Maui.Storage;

namespace CommIA;

/// <summary>Guarda toda la configuración (pictos, tableros, fotos y voces) en un solo archivo y la recupera.</summary>
public static class Backup
{
    internal const string Pictos = "tarjetas.json";
    private const string Tableros = "tableros.json";
    private const long TamañoMaximo = 2_000_000_000;

    // Solo se aceptan nombres de archivo creados por TeTe.
    private static readonly Regex NombreValido = new("^(foto|voz)_[0-9a-f]{32}(\\.[A-Za-z0-9]{1,8})?$");

    /// <summary>Crea la copia en una carpeta temporal y devuelve su ruta.</summary>
    public static async Task<string> CrearAsync()
    {
        foreach (var anterior in Directory.GetFiles(FileSystem.CacheDirectory, "TeTe-copia-*.zip"))
            File.Delete(anterior);

        var destino = Path.Combine(FileSystem.CacheDirectory, $"TeTe-copia-{DateTime.Now:yyyy-MM-dd-HHmm}.zip");
        await CrearEnAsync(destino);
        return destino;
    }

    internal static Task CrearEnAsync(string destino) => Task.Run(() =>
    {
        File.Delete(destino);
        using var zip = ZipFile.Open(destino, ZipArchiveMode.Create);
        foreach (var ruta in Directory.GetFiles(FileSystem.AppDataDirectory))
        {
            var nombre = Path.GetFileName(ruta);
            if (nombre is Pictos or Tableros)
                zip.CreateEntryFromFile(ruta, nombre, CompressionLevel.Fastest);
            else if (NombreValido.IsMatch(nombre))
                zip.CreateEntryFromFile(ruta, nombre, CompressionLevel.NoCompression);
        }
    });

    // Copias que se guardan solas dentro del dispositivo.
    private static string CarpetaAutomaticas => Path.Combine(FileSystem.AppDataDirectory, "copias");

    /// <summary>«dia»: una por día, las cinco últimas. «antes»: previa a sustituirlo todo, las tres últimas. «importar»: igual, antes de importar.</summary>
    internal static string GuardarAutomatica(string origen, string tipo)
    {
        Directory.CreateDirectory(CarpetaAutomaticas);
        var fecha = tipo == "dia" ? $"{DateTime.Now:yyyy-MM-dd}" : $"{DateTime.Now:yyyy-MM-dd-HHmmss}";
        var destino = Path.Combine(CarpetaAutomaticas, $"{tipo}-{fecha}.zip");
        File.Copy(origen, destino, overwrite: true);
        foreach (var sobrante in Directory.GetFiles(CarpetaAutomaticas, $"{tipo}-*.zip")
                     .OrderByDescending(r => r).Skip(tipo == "dia" ? 5 : 3))
            File.Delete(sobrante);
        return destino;
    }

    /// <summary>Las copias automáticas, de la más nueva a la más antigua.</summary>
    public static List<(string Ruta, string Descripcion)> Automaticas()
    {
        if (!Directory.Exists(CarpetaAutomaticas))
            return new();
        return Directory.GetFiles(CarpetaAutomaticas, "*.zip").OrderByDescending(File.GetLastWriteTime)
            .Select(r => (r, $"{File.GetLastWriteTime(r):dd/MM/yyyy HH:mm}" +
                (Path.GetFileName(r).StartsWith("importar") ? T(" · antes de importar")
                    : Path.GetFileName(r).StartsWith("antes") ? T(" · antes de sustituir todo") : T(" · último cambio del día")))).ToList();
    }

    /// <summary>Copia el archivo a Descargas/TeTe. Devuelve false si el dispositivo no lo permite.</summary>
    public static Task<bool> LlevarADescargasAsync(string ruta, string tipo = "application/zip") => Task.Run(() =>
    {
#if ANDROID
        if (OperatingSystem.IsAndroidVersionAtLeast(29))
        {
            var almacen = global::Android.App.Application.Context.ContentResolver;
            var datos = new global::Android.Content.ContentValues();
            datos.Put("_display_name", Path.GetFileName(ruta));
            datos.Put("mime_type", tipo);
            datos.Put("relative_path", "Download/TeTe");
            var destino = almacen?.Insert(global::Android.Provider.MediaStore.Downloads.ExternalContentUri, datos);
            if (destino is null)
                return false;

            using var salida = almacen!.OpenOutputStream(destino);
            if (salida is null)
                return false;
            using var entrada = File.OpenRead(ruta);
            entrada.CopyTo(salida);
            return true;
        }
#endif
        return false;
    });

    /// <summary>Sustituye la configuración actual. Si el archivo no es válido, no cambia nada.</summary>
    public static async Task RestaurarAsync(Stream contenido, Action<BoardSettings>? ajustar = null)
    {
        var temporal = Path.Combine(FileSystem.CacheDirectory, $"restaurar_{Guid.NewGuid():N}");
        Directory.CreateDirectory(temporal);
        try
        {
            await Task.Run(() => Restaurar(contenido, temporal, ajustar));
        }
        catch (Exception ex) when (ex is InvalidDataException or JsonException)
        {
            throw new InvalidDataException(T("el archivo no es una copia de TeTe o está dañado. No se ha cambiado nada."));
        }
        finally
        {
            Directory.Delete(temporal, recursive: true);
        }
    }

    private static void Restaurar(Stream contenido, string temporal, Action<BoardSettings>? ajustar)
    {
        using var zip = new ZipArchive(contenido, ZipArchiveMode.Read);
        var entradas = zip.Entries
            .Where(e => e.FullName is Pictos or Tableros || NombreValido.IsMatch(e.FullName)).ToList();
        if (entradas.All(e => e.FullName != Pictos) || entradas.Sum(e => e.Length) > TamañoMaximo)
            throw new InvalidDataException();

        // Primero se comprueba todo en una carpeta aparte.
        foreach (var entrada in entradas)
            entrada.ExtractToFile(Path.Combine(temporal, entrada.FullName), overwrite: true);

        var tarjetas = JsonSerializer.Deserialize(
            File.ReadAllText(Path.Combine(temporal, Pictos)), PictogramJson.Default.ListPictogram);
        if (tarjetas is null || tarjetas.Count == 0)
            throw new InvalidDataException();

        var rutaTableros = Path.Combine(temporal, Tableros);
        var tableros = File.Exists(rutaTableros)
            ? JsonSerializer.Deserialize(File.ReadAllText(rutaTableros), BoardJson.Default.BoardSettings) ?? new()
            : new BoardSettings();

        foreach (var ruta in Directory.GetFiles(temporal).Where(r => NombreValido.IsMatch(Path.GetFileName(r))))
            File.Copy(ruta, PictogramStore.RutaFoto(Path.GetFileName(ruta)), overwrite: true);
        ajustar?.Invoke(tableros);
        PictogramStore.Guardar(tarjetas, tableros);
    }
}

using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Networking;
using Microsoft.Maui.Storage;

namespace CommIA;

/// <summary>Va dentro del archivo de Drive: quién lo subió y qué número de cambio es.</summary>
public class SyncStamp
{
    public int Version { get; set; }
    public string DeviceOptions { get; set; } = "";
    public string Nombre { get; set; } = "";
    public DateTime Fecha { get; set; }
}

[JsonSerializable(typeof(SyncStamp))]
internal partial class SyncStampJson : JsonSerializerContext
{
}

/// <summary>
/// Comparte la configuración por un archivo de Drive. Un dispositivo, el principal, sube los cambios;
/// los demás los reciben cuando un adulto lo acepta.
/// </summary>
public static class DriveSync
{
    public const string NombreArchivo = "TeTe-sincronizacion.zip";
    private const string Marca = "sync.json";

    private static readonly SemaphoreSlim Turno = new(1);
    private static int _cambios;

    private static string Direccion
    {
        get => Preferences.Default.Get("sync_direccion", "");
        set => Preferences.Default.Set("sync_direccion", value);
    }

    private static int UltimaVersion
    {
        get => Preferences.Default.Get("sync_version", 0);
        set => Preferences.Default.Set("sync_version", value);
    }

    private static string Id
    {
        get
        {
            var id = Preferences.Default.Get("sync_id", "");
            if (id == "")
            {
                id = Guid.NewGuid().ToString("N");
                Preferences.Default.Set("sync_id", id);
            }
            return id;
        }
    }

    public static bool Vinculado => Direccion != "";

    public static bool Principal
    {
        get => Preferences.Default.Get("sync_principal", false);
        private set => Preferences.Default.Set("sync_principal", value);
    }

    /// <summary>Hay cambios guardados aquí que todavía no están en Drive.</summary>
    public static bool Pendiente
    {
        get => Preferences.Default.Get("sync_pendiente", false);
        private set => Preferences.Default.Set("sync_pendiente", value);
    }

    /// <summary>Por qué no se han subido los últimos cambios; vacío si no ha habido problemas.</summary>
    public static string Problema
    {
        get => Preferences.Default.Get("sync_problema", "");
        private set => Preferences.Default.Set("sync_problema", value);
    }

    /// <summary>
    /// TeTe entrega el archivo a la app de Drive, que es quien lo envía. Si se entregó sin wifi
    /// y sigue sin haberla, puede que aún no haya salido de este dispositivo.
    /// </summary>
    public static bool EsperandoWifi =>
        Principal && !Pendiente && Preferences.Default.Get("sync_sin_wifi", false) && !HayWifi();

    private static bool HayWifi()
    {
        try
        {
            return Connectivity.Current.ConnectionProfiles.Any(p => p is ConnectionProfile.WiFi or ConnectionProfile.Ethernet);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Sin saber si hay wifi: {ex.Message}");
            return true; // Ante la duda, no se avisa.
        }
    }

    /// <summary>Qué archivo es y cuándo se pasó lo último.</summary>
    public static string Detalle()
    {
        var nombre = Preferences.Default.Get("sync_nombre", "");
        var fecha = Preferences.Default.Get("sync_fecha", "");
        return (nombre == "" ? T("Archivo de Drive") : TF($"Archivo: {nombre}")) +
            (fecha == "" ? "" : Principal ? TF($"\nÚltima entrega a Drive: {fecha}") : TF($"\nÚltima vez que se recibió: {fecha}"));
    }

    private static void AnotarFecha() => Preferences.Default.Set("sync_fecha", $"{DateTime.Now:dd/MM/yyyy HH:mm}");

    /// <summary>El selector deja elegir también carpetas del propio aparato, que no sirven para compartir.</summary>
    private static async Task<string?> ElegirEnDriveAsync(bool crear)
    {
        var direccion = await DriveDocument.ElegirAsync(crear, NombreArchivo);
        if (direccion is not null && !DriveDocument.EsDrive(direccion))
            throw new InvalidOperationException(T("ese archivo está en este aparato, no en Drive. En la ventana, toca ☰ y elige Drive."));
        return direccion;
    }

    public static void MarcarCambio()
    {
        if (!Vinculado)
            return;
        Interlocked.Increment(ref _cambios);
        Pendiente = true;
    }

    /// <summary>Crea el archivo en Drive y deja este dispositivo como principal. False si se cancela.</summary>
    public static async Task<bool> CrearAsync()
    {
        var direccion = await ElegirEnDriveAsync(crear: true);
        if (direccion is null)
            return false;

        Direccion = direccion;
        Preferences.Default.Set("sync_nombre", await DriveDocument.NombreAsync(direccion));
        UltimaVersion = 0;
        Principal = true;
        Pendiente = true;
        await SubirAsync(comprobarAntes: false);
        return true;
    }

    /// <summary>Se une a un archivo que ya existe y trae su contenido. False si se cancela.</summary>
    public static async Task<bool> UnirseAsync()
    {
        var direccion = await ElegirEnDriveAsync(crear: false);
        if (direccion is null)
            return false;

        await ConTurnoAsync(async temporal =>
        {
            // Solo se vincula si el archivo vale.
            var marca = await BajarAsync(direccion, temporal);
            await AplicarAsync(marca, temporal);
            Direccion = direccion;
            Preferences.Default.Set("sync_nombre", await DriveDocument.NombreAsync(direccion));
            Principal = false;
            Pendiente = false;
            Problema = "";
        });
        return true;
    }

    public static void Desvincular()
    {
        Direccion = "";
        Preferences.Default.Set("sync_nombre", "");
        Preferences.Default.Set("sync_fecha", "");
        UltimaVersion = 0;
        Principal = false;
        Pendiente = false;
        Problema = "";
    }

    /// <summary>Sube los cambios. False si mientras tanto ha pasado a mandar otro dispositivo.</summary>
    public static async Task<bool> SubirAsync(bool comprobarAntes = true, bool soloSiFalta = false)
    {
        try
        {
            return await SubirAhoraAsync(comprobarAntes, soloSiFalta);
        }
        catch (Exception ex)
        {
            Problema = TF($"No se pudo subir a Drive: {ex.Message}"); // Se enseña al entrar en el modo padres.
            throw;
        }
    }

    private static async Task<bool> SubirAhoraAsync(bool comprobarAntes, bool soloSiFalta)
    {
        var subido = false;
        await ConTurnoAsync(async temporal =>
        {
            if (soloSiFalta && !Pendiente)
                return;

            var version = UltimaVersion;
            if (comprobarAntes)
            {
                var remota = await BajarAsync(Direccion, temporal);
                if (EsNueva(remota))
                {
                    Principal = false;
                    Problema = TF($"Ahora el principal es {remota.Nombre}. Los últimos cambios hechos aquí no se han subido.");
                    return;
                }
                version = Math.Max(version, remota.Version);
            }

            var antes = Volatile.Read(ref _cambios);
            var marca = new SyncStamp
            {
                Version = version + 1,
                DeviceOptions = Id,
                Nombre = DeviceInfo.Current.Name,
                Fecha = DateTime.Now
            };
            await Backup.CrearEnAsync(temporal);
            AnotarMarca(temporal, marca);
            await DriveDocument.EscribirAsync(Direccion, temporal);

            UltimaVersion = marca.Version;
            AnotarFecha();
            Problema = "";
            Preferences.Default.Set("sync_sin_wifi", !HayWifi());
            if (antes == Volatile.Read(ref _cambios))
                Pendiente = false;
            Backup.GuardarAutomatica(temporal, "dia");
            subido = true;
        });
        return subido;
    }

    /// <summary>Devuelve los datos del cambio que hay en Drive si es más nuevo que lo de aquí.</summary>
    public static async Task<SyncStamp?> BuscarCambiosAsync()
    {
        SyncStamp? nueva = null;
        await ConTurnoAsync(async temporal =>
        {
            var remota = await BajarAsync(Direccion, temporal);
            if (EsNueva(remota))
                nueva = remota;
        });
        return nueva;
    }

    /// <summary>Trae lo que hay en Drive. Antes guarda una copia de lo que hubiera aquí.</summary>
    public static Task RecibirAsync() => ConTurnoAsync(async temporal =>
    {
        var marca = await BajarAsync(Direccion, temporal);
        await AplicarAsync(marca, temporal);
        Principal = false;
        Pendiente = false;
        Problema = "";
    });

    /// <summary>Este dispositivo pasa a ser el principal, si ya tiene lo último.</summary>
    public static async Task TomarMandoAsync()
    {
        if (await BuscarCambiosAsync() is not null)
            throw new InvalidOperationException(T("en Drive hay cambios más nuevos. Recíbelos antes."));
        await SubirAsync(comprobarAntes: false);
        Principal = true;
    }

    private static bool EsNueva(SyncStamp remota) =>
        remota.DeviceOptions != Id && remota.Version > UltimaVersion;

    private static async Task ConTurnoAsync(Func<string, Task> accion)
    {
        await Turno.WaitAsync();
        var temporal = Path.Combine(FileSystem.CacheDirectory, $"sync_{Guid.NewGuid():N}.zip");
        try
        {
            await accion(temporal);
        }
        finally
        {
            File.Delete(temporal);
            Turno.Release();
        }
    }

    private static async Task<SyncStamp> BajarAsync(string direccion, string ruta)
    {
        await DriveDocument.LeerAsync(direccion, ruta);
        try
        {
            using var zip = ZipFile.OpenRead(ruta);
            if (zip.GetEntry(Backup.Pictos) is null)
                throw new InvalidDataException();
            if (zip.GetEntry(Marca) is not { } entrada)
                return new SyncStamp(); // Una copia normal de TeTe también sirve.
            using var texto = entrada.Open();
            return JsonSerializer.Deserialize(texto, SyncStampJson.Default.SyncStamp) ?? new();
        }
        catch (Exception ex) when (ex is InvalidDataException or JsonException)
        {
            throw new InvalidDataException(T("el archivo de Drive no es de TeTe o aún no ha terminado de llegar. Prueba en unos minutos."));
        }
    }

    private static async Task AplicarAsync(SyncStamp marca, string ruta)
    {
        var previa = ruta + ".previa";
        await Backup.CrearEnAsync(previa);
        Backup.GuardarAutomatica(previa, "antes");
        File.Delete(previa);

        // La pantalla de inicio y las páginas son de cada aparato: no cambian al recibir.
        var local = PictogramStore.CargarTableros();
        var esPrimera = UltimaVersion == 0;
        using var contenido = File.OpenRead(ruta);
        await Backup.RestaurarAsync(contenido, nuevos =>
        {
            if (esPrimera)
                return;
            nuevos.SinPaginas = local.SinPaginas;
            if (!nuevos.Unificado && local.Inicio == LegacyConverter.Principal)
                nuevos.Inicio = null; // Lo ha subido una versión antigua: se convertirá al leerlo.
            else if (nuevos.Buscar(local.Inicio) is not null ||
                (local.Inicio == BoardSettings.InicioCorto && nuevos.Corta.Count > 0))
                nuevos.Inicio = local.Inicio;
        });
        UltimaVersion = marca.Version;
        AnotarFecha();
    }

    private static void AnotarMarca(string ruta, SyncStamp marca)
    {
        using var zip = ZipFile.Open(ruta, ZipArchiveMode.Update);
        using var salida = zip.CreateEntry(Marca).Open();
        JsonSerializer.Serialize(salida, marca, SyncStampJson.Default.SyncStamp);
    }
}

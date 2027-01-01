using System.Globalization;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices.Sensors;

namespace CommIA;

/// <summary>Llamar a la familia y mandarle un SMS con el sitio donde está. Hace falta una SIM.</summary>
public static class LostAlert
{
    internal static IPhone Telefono = CrearTelefono();

    // Un niño puede tocar el botón muchas veces seguidas: no se manda un SMS cada vez.
    private static readonly TimeSpan EntreAvisos = TimeSpan.FromMinutes(5);
    private static DateTime _ultimo = DateTime.MinValue;

    /// <summary>La versión de Google Play no manda SMS ni usa la ubicación.</summary>
#if TIENDA
    public static bool PuedeAvisar => false;
#else
    public static bool PuedeAvisar => true;
#endif

    /// <summary>Sin SIM, como en muchas tabletas, no se puede ni llamar ni mandar un SMS.</summary>
    public static bool TieneLinea
    {
        get
        {
            try
            {
                return Telefono.TieneLinea;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Sin saber si hay línea: {ex.Message}");
                return false;
            }
        }
    }

    public static bool AvisadoHacePoco => DateTime.UtcNow - _ultimo < EntreAvisos;

    /// <summary>Abre el teléfono con el número puesto. Quien ayuda solo tiene que pulsar llamar.</summary>
    public static async Task LlamarAsync(string numero)
    {
        ScreenPinning.Soltar(); // Con la app fijada, Android no deja abrir el teléfono.
        await Task.Delay(300);
        Telefono.Marcar(numero);
    }

    /// <summary>Los permisos se piden en el modo padres, nunca al niño. Devuelve qué falta, o null.</summary>
    public static async Task<string?> PedirPermisosAsync()
    {
        if (!await Telefono.PedirPermisoSmsAsync())
            return T("Falta el permiso de SMS. Si Android no te deja darlo: Ajustes de Android > Aplicaciones > TeTe > los tres puntos de arriba > Permitir ajustes restringidos. Después, vuelve a activarlo aquí.");
        return await Permissions.RequestAsync<Permissions.LocationWhenInUse>() == PermissionStatus.Granted ? null
            : T("Falta el permiso de ubicación. Dáselo a TeTe en los ajustes de Android.");
    }

    /// <summary>Busca dónde está y manda el SMS. Si no se sabe dónde está, avisa igualmente.</summary>
    public static async Task<string> AvisarAsync(LostSettings datos, Task<Location?> busqueda)
    {
        _ultimo = DateTime.UtcNow;
        var sitio = await busqueda;
        var texto = CrearTexto(datos, sitio);
        var avisados = new List<string>();
        foreach (var contacto in datos.ConTelefono)
        {
            try
            {
                Telefono.MandarSms(contacto.Numero, texto);
                avisados.Add(string.IsNullOrWhiteSpace(contacto.Nombre) ? contacto.Telefono : contacto.Nombre.Trim());
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SMS sin mandar: {ex.Message}");
            }
        }
        if (avisados.Count == 0)
        {
            _ultimo = DateTime.MinValue; // Se puede volver a intentar enseguida.
            return T("No se ha podido mandar el SMS. Llama, por favor.");
        }
        var nombres = string.Join(", ", avisados);
        return sitio is null ? TF($"SMS en camino a {nombres}, pero sin saber el sitio exacto.")
            : TF($"SMS en camino a {nombres} con el sitio donde está.");
    }

    internal static string CrearTexto(LostSettings datos, Location? sitio)
    {
        var quien = string.IsNullOrWhiteSpace(datos.Nombre) ? "" : datos.Nombre.Trim() + ": ";
        var texto = quien + T("se ha pulsado «Me he perdido» en TeTe.");
        if (sitio is null)
            return texto + " " + T("No se ha podido saber dónde está.");

        var donde = string.Create(CultureInfo.InvariantCulture,
            $"https://maps.google.com/?q={sitio.Latitude:0.######},{sitio.Longitude:0.######}");
        // La hora, porque puede ser el último sitio conocido y no el de ahora.
        var hora = sitio.Timestamp.ToLocalTime().ToString("dd/MM HH:mm", CultureInfo.InvariantCulture);
        return $"{texto} {donde} ({hora}{(sitio.Accuracy is { } margen ? $", ±{Math.Round(margen)} m" : "")})";
    }

    public static async Task<Location?> BuscarSitioAsync()
    {
        try
        {
            if (await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>() != PermissionStatus.Granted)
                return null;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Permiso sin comprobar: {ex.Message}");
            return null;
        }

        try
        {
            if (await Geolocation.Default.GetLocationAsync(
                    new GeolocationRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(25))) is { } ahora)
                return ahora;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Sin ubicación actual: {ex.Message}");
        }

        try
        {
            return await Geolocation.Default.GetLastKnownLocationAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Sin última ubicación: {ex.Message}");
            return null;
        }
    }

    internal interface IPhone
    {
        bool TieneLinea { get; }
        void Marcar(string numero);
        void MandarSms(string numero, string texto);
        Task<bool> PedirPermisoSmsAsync();
    }

#if ANDROID
    private static IPhone CrearTelefono() => new AndroidPhone();
#else
    private static IPhone CrearTelefono() => new NoPhone();

    private class NoPhone : IPhone
    {
        public bool TieneLinea => false;
        public void Marcar(string numero) { }
        public void MandarSms(string numero, string texto) { }
        public Task<bool> PedirPermisoSmsAsync() => Task.FromResult(false);
    }
#endif
}

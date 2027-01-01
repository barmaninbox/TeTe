using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;

namespace CommIA;

/// <summary>
/// Sube el volumen al hablar, siempre o según el ruido que haya. Al salir de la pantalla de pictos
/// lo deja como estaba. Con auriculares no lo toca, para no hacer daño en el oído.
/// </summary>
public static class SpeechVolume
{
    public const int DelDispositivo = 0, AlMaximo = 1, SegunRuido = 2;

    // De un sitio tranquilo, donde no hace falta subirlo, a uno en el que hace falta todo.
    private const double Tranquilo = 50, Ruidoso = 70;
    private static readonly TimeSpan Espera = TimeSpan.FromSeconds(8);

    internal static ISound Sonido = CrearSonido();

    private static CancellationTokenSource? _escucha;
    private static bool _activo;
    private static int _base;
    private static int? _puesto;
    private static double? _ruido;

    /// <summary>Es de cada dispositivo.</summary>
    public static int Modo
    {
        get => Preferences.Default.Get("volumen_modo", DelDispositivo);
        set => Preferences.Default.Set("volumen_modo", value);
    }

    /// <summary>Al mostrar la pantalla de pictos.</summary>
    public static void Empezar()
    {
        if (_activo || Modo == DelDispositivo)
            return;
        _activo = true;
        if (Modo == SegunRuido)
            _ = EscucharAsync((_escucha = new CancellationTokenSource()).Token);
    }

    /// <summary>Al salir de ella o de la app: el volumen vuelve al que había.</summary>
    public static void Terminar()
    {
        _escucha?.Cancel();
        _escucha = null;
        _activo = false;
        _ruido = null;
        Restaurar();
    }

    /// <summary>Se llama justo antes de que suene un picto.</summary>
    public static void Ajustar()
    {
        if (!_activo)
            return;
        try
        {
            if (Sonido.HayAuriculares)
            {
                _puesto = null; // Android guarda un volumen distinto para ellos.
                return;
            }

            var nivel = Sonido.Nivel;
            if (_puesto != nivel)
                _base = nivel; // Se ha cambiado con los botones: se parte de ahí.
            var parte = Modo == AlMaximo ? 1 : _ruido is { } ruido
                ? Math.Clamp((ruido - Tranquilo) / (Ruidoso - Tranquilo), 0, 1) : 0;
            var objetivo = _base + (int)Math.Round((Sonido.Maximo - _base) * parte);
            if (objetivo != nivel)
                Sonido.Nivel = objetivo;
            _puesto = Sonido.Nivel;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Volumen sin ajustar: {ex.Message}");
        }
    }

    /// <summary>Para Ajustes: mide, dice una frase y cuenta lo que ha hecho.</summary>
    public static async Task<string> ProbarAsync(string frase)
    {
        Terminar();
        _activo = Modo != DelDispositivo;
        try
        {
            if (Modo == SegunRuido)
                await MedirAsync();
            Ajustar();
            var volumen = TF($"Volumen: {Sonido.Nivel} de {Sonido.Maximo}.");
            var texto = Sonido.HayAuriculares ? T("Hay auriculares o un altavoz conectado: el volumen no se cambia.")
                : Modo != SegunRuido ? volumen
                : _ruido is { } ruido ? TF($"Ruido: unos {Math.Round(ruido)} dB.") + " " + volumen
                : T("No se ha podido medir el ruido.") + " " + volumen;
            await Speech.DecirAsync(frase);
            return texto;
        }
        finally
        {
            Terminar();
        }
    }

    private static int? _antesDelMaximo;

    /// <summary>Para pedir ayuda: a todo volumen, sea cual sea el ajuste, hasta llamar a QuitarMaximo.</summary>
    public static void PonerAlMaximo()
    {
        try
        {
            if (Sonido.HayAuriculares)
                return;
            _antesDelMaximo ??= Sonido.Nivel;
            Sonido.Nivel = Sonido.Maximo;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Volumen sin subir: {ex.Message}");
        }
    }

    public static void QuitarMaximo()
    {
        try
        {
            if (_antesDelMaximo is { } antes && !Sonido.HayAuriculares)
                Sonido.Nivel = antes;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Volumen sin restaurar: {ex.Message}");
        }
        _antesDelMaximo = null;
    }

    private static void Restaurar()
    {
        try
        {
            // Si se ha tocado con los botones después, se respeta.
            if (_puesto is { } puesto && !Sonido.HayAuriculares && Sonido.Nivel == puesto && puesto != _base)
                Sonido.Nivel = _base;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Volumen sin restaurar: {ex.Message}");
        }
        _puesto = null;
    }

    private static async Task EscucharAsync(CancellationToken corte)
    {
        try
        {
            for (var intento = 1; !corte.IsCancellationRequested; intento++)
            {
                await MedirAsync(corte);
                // Al abrir, la voz se está preparando y puede hacer falta repetir la primera medida.
                await Task.Delay(_ruido is null && intento < 5 ? TimeSpan.FromSeconds(1.5) : Espera, corte);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    // Solo se calcula cuánto ruido hay. El sonido no se guarda ni sale del dispositivo.
    private static async Task MedirAsync(CancellationToken corte = default)
    {
        try
        {
            if (Speech.Sonando || await Permissions.CheckStatusAsync<Permissions.Microphone>() != PermissionStatus.Granted)
                return;
            var medida = await Task.Run(Sonido.MedirRuido, CancellationToken.None);
            if (medida is not { } ruido || Speech.Sonando || corte.IsCancellationRequested)
                return; // Si mientras tanto ha hablado la app, se habría oído a sí misma.

            // Sube enseguida y baja poco a poco.
            _ruido = _ruido is { } antes && ruido < antes ? antes * 0.6 + ruido * 0.4 : ruido;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ruido sin medir: {ex.Message}");
        }
    }

    /// <summary>
    /// El ruido de fondo, en decibelios aproximados. Se toma uno de los trozos más bajos y no la media,
    /// para que un grito o un golpe no cuenten.
    /// </summary>
    internal static double? Calcular(short[] muestras, int cuantas)
    {
        const int trozo = 800; // 50 milésimas
        var niveles = new List<double>();
        for (var inicio = 0; inicio + trozo <= cuantas; inicio += trozo)
        {
            double suma = 0;
            for (var i = inicio; i < inicio + trozo; i++)
                suma += (double)muestras[i] * muestras[i];
            if (suma > 0)
                niveles.Add(10 * Math.Log10(suma / trozo / (32768.0 * 32768.0)));
        }
        if (niveles.Count == 0)
            return null; // Silencio absoluto: el micrófono está bloqueado o lo usa otra app.
        niveles.Sort();

        // Android pide a los fabricantes que 90 dB den un valor de 2500 en este modo de grabación.
        return niveles[niveles.Count * 3 / 10] + 90 - 20 * Math.Log10(2500 / 32768.0);
    }

    internal interface ISound
    {
        int Nivel { get; set; }
        int Maximo { get; }
        bool HayAuriculares { get; }
        double? MedirRuido();
    }

#if ANDROID
    private static ISound CrearSonido() => new AndroidSound();
#else
    private static ISound CrearSonido() => new NoSound();

    private class NoSound : ISound
    {
        public int Nivel { get; set; }
        public int Maximo => 0;
        public bool HayAuriculares => false;
        public double? MedirRuido() => null;
    }
#endif
}

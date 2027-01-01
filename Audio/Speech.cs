using System.Text.RegularExpressions;
using Microsoft.Maui.Media;
using Microsoft.Maui.Storage;
using Plugin.Maui.Audio;

namespace CommIA;

public static class Speech
{
    private static CancellationTokenSource? _actual;
    private static Locale? _voz;
    private static IAudioPlayer? _reproductor;

    private static DateTime _preparada = DateTime.MinValue;

    /// <summary>
    /// Pone en marcha la voz y el altavoz sin que se oiga nada. Si no, el primer toque
    /// después de abrir la app podría quedarse sin sonido.
    /// </summary>
    public static async Task PrepararAsync()
    {
        if (DateTime.UtcNow - _preparada < TimeSpan.FromMinutes(5))
            return;
        _preparada = DateTime.UtcNow;

        // Por separado: si falla uno, el otro se prepara igualmente.
        await Task.WhenAll(DespertarAltavozAsync(), DespertarVozAsync());
    }

    private static async Task DespertarAltavozAsync()
    {
        try
        {
            using var silencio = AudioManager.Current.CreatePlayer(new MemoryStream(CrearSilencio()));
            silencio.Volume = 0;
            silencio.Play();
            await Task.Delay(400); // Da tiempo a que termine antes de soltarlo.
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"El altavoz no se ha podido preparar: {ex.Message}");
        }
    }

    private static async Task DespertarVozAsync()
    {
        try
        {
            await BuscarVozAsync();
            if (_actual is { IsCancellationRequested: false })
                return; // Ya se ha tocado un picto, y él mismo pone en marcha la voz.

            var turno = new CancellationTokenSource();
            _actual = turno;
            await TextToSpeech.Default.SpeakAsync("a", new SpeechOptions { Locale = _voz, Volume = 0 }, turno.Token)
                .WaitAsync(TimeSpan.FromSeconds(10));
            if (_actual == turno)
                _actual = null;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"La voz no se ha podido preparar: {ex.Message}");
        }
    }

    /// <summary>La voz elegida en Ajustes; vacía = automática. Es de cada dispositivo.</summary>
    public static string Elegida
    {
        get => Preferences.Default.Get("voz_elegida", "");
        set
        {
            Preferences.Default.Set("voz_elegida", value);
            _voz = null; // Se vuelve a buscar al hablar.
        }
    }

    /// <summary>Velocidad al hablar: 1 es la normal.</summary>
    public static float Ritmo
    {
        get => Preferences.Default.Get("voz_ritmo", 1f);
        set => Preferences.Default.Set("voz_ritmo", value);
    }

    /// <summary>Tono de la voz: 1 es el normal; más alto, más aguda.</summary>
    public static float Tono
    {
        get => Preferences.Default.Get("voz_tono", 1f);
        set => Preferences.Default.Set("voz_tono", value);
    }

    public static string Clave(Locale voz) => $"{voz.Id}|{voz.Language}|{voz.Country}";

    public static bool EsDeRed(Locale voz) => voz.Id?.Contains("network", StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>Google llama al español «es»; Samsung, «spa». Con los demás idiomas pasa igual.</summary>
    private static bool EsDelIdioma(Locale voz) =>
        Localization.LenguaHablada.Codigos.Contains((voz.Language ?? "").Split('-', '_')[0].ToLowerInvariant());

    /// <summary>Al cambiar de idioma, la voz se vuelve a buscar.</summary>
    internal static void OlvidarVoz() => _voz = null;

    /// <summary>Los idiomas que ofrece el motor de voz, para saber qué pasa si falta el español.</summary>
    public static async Task<string> IdiomasAsync() =>
        string.Join(", ", (await TextToSpeech.Default.GetLocalesAsync()).Select(v => v.Language).Distinct().Order());

    /// <summary>
    /// Las voces del idioma en que se habla. Primero las que están en el dispositivo, porque las de red tardan
    /// y necesitan internet, y dentro de ellas las de España, si las hay.
    /// </summary>
    public static async Task<List<Locale>> VocesAsync() =>
        (await TextToSpeech.Default.GetLocalesAsync())
            .Where(EsDelIdioma)
            .DistinctBy(Clave)
            .OrderBy(EsDeRed)
            .ThenByDescending(v => string.Equals(v.Country, "ES", StringComparison.OrdinalIgnoreCase)
                || string.Equals(v.Country, "ESP", StringComparison.OrdinalIgnoreCase))
            .ThenBy(v => v.Country).ThenBy(v => v.Id).ToList();

    private static async Task BuscarVozAsync()
    {
        if (_voz is not null)
            return;
        var voces = await VocesAsync();
        var elegida = Elegida;
        // Si la elegida se ha desinstalado, se usa la automática.
        _voz = voces.FirstOrDefault(v => Clave(v) == elegida) ?? voces.FirstOrDefault();
    }

    /// <summary>Un WAV de una décima de segundo en silencio.</summary>
    private static byte[] CrearSilencio()
    {
        const int frecuencia = 16000, muestras = frecuencia / 10;
        using var memoria = new MemoryStream();
        using var escritor = new BinaryWriter(memoria);
        escritor.Write("RIFF"u8);
        escritor.Write(36 + muestras * 2);
        escritor.Write("WAVEfmt "u8);
        escritor.Write(16);
        escritor.Write((short)1);
        escritor.Write((short)1);
        escritor.Write(frecuencia);
        escritor.Write(frecuencia * 2);
        escritor.Write((short)2);
        escritor.Write((short)16);
        escritor.Write("data"u8);
        escritor.Write(muestras * 2);
        escritor.Write(new byte[muestras * 2]);
        escritor.Flush();
        return memoria.ToArray();
    }

    /// <summary>Usa la grabación de la tarjeta; si no tiene o falla, la voz del móvil.</summary>
    public static async Task DecirAsync(Pictogram tarjeta)
    {
        Callar();
        SpeechVolume.Ajustar();

        if (tarjeta.Grabacion is not null)
        {
            try
            {
                var ruta = Path.Combine(FileSystem.AppDataDirectory, tarjeta.Grabacion);
                if (File.Exists(ruta))
                {
                    _reproductor = AudioManager.Current.CreatePlayer(new MemoryStream(File.ReadAllBytes(ruta)));
                    _reproductor.Play();
                    return;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al reproducir: {ex}");
            }
        }

        await DecirAsync(tarjeta.TextoVoz);
    }

    /// <summary>Como DecirAsync, pero no termina hasta que acaba de sonar.</summary>
    public static async Task DecirYEsperarAsync(Pictogram tarjeta, CancellationToken corte)
    {
        using var aviso = corte.Register(Callar);
        try
        {
            await DecirAsync(tarjeta).WaitAsync(TimeSpan.FromSeconds(15), corte);
            if (_reproductor is { } grabacion)
            {
                var duracion = grabacion.Duration > 0 ? Math.Min(grabacion.Duration, 15) : 1.5;
                await Task.Delay(TimeSpan.FromSeconds(duracion + 0.15), corte);
            }
        }
        catch (TimeoutException)
        {
            // La voz del dispositivo no ha avisado de que terminó: se sigue con el siguiente.
        }
    }

    /// <summary>
    /// Las palabras cortas en mayúsculas, como «SI», las voces las toman por siglas y las deletrean.
    /// Se dicen en minúsculas. Lo que no tiene vocales, como «TV» o «DVD», sí son siglas.
    /// </summary>
    internal static string ParaDecir(string texto)
    {
        texto = Regex.Replace(texto.Trim(), @"(?<!\p{L})\p{Lu}{2,}(?!\p{L})", palabra =>
            palabra.Value.IndexOfAny("AEIOUYÁÉÍÓÚÜÀÈÌÒÙÏÂÊÎÔÛÃÕÄÖ".ToCharArray()) >= 0 ? palabra.Value.ToLowerInvariant() : palabra.Value);

        // Solo, es la respuesta: «sí».
        return Localization.Habla == "es" && texto.Equals("si", StringComparison.OrdinalIgnoreCase) ? "sí" : texto;
    }

    public static async Task DecirAsync(string? texto)
    {
        Callar();
        if (string.IsNullOrWhiteSpace(texto))
            return;
        SpeechVolume.Ajustar();

        var turno = new CancellationTokenSource();
        _actual = turno;

        try
        {
            await BuscarVozAsync();
            await TextToSpeech.Default.SpeakAsync(
                ParaDecir(texto), new SpeechOptions { Locale = _voz, Rate = Ritmo, Pitch = Tono }, turno.Token);
        }
        catch (OperationCanceledException)
        {
            // Normal: se ha pulsado otra tarjeta.
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error de voz: {ex}");
        }
        finally
        {
            if (_actual == turno)
                _actual = null; // Ya ha terminado de hablar.
        }
    }

    /// <summary>Está sonando una palabra o una grabación.</summary>
    internal static bool Sonando => _actual is not null || _reproductor?.IsPlaying == true;

    /// <summary>Corta lo que esté sonando.</summary>
    public static void Callar()
    {
        _actual?.Cancel();

        var anterior = _reproductor;
        _reproductor = null;
        try
        {
            anterior?.Stop();
            anterior?.Dispose();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error al parar el sonido: {ex.Message}");
        }
    }
}

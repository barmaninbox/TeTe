global using static CommIA.Localization;

using System.Globalization;
using System.Text.Json;
using Microsoft.Maui.Storage;

namespace CommIA;

/// <summary>
/// Hay dos idiomas: el de la app, para los adultos, y el que se habla, para quien se comunica.
/// Los textos se escriben en español en el código; las traducciones están en Resources/Raw/strings_xx.json.
/// Lo que falte por traducir se ve en español.
/// </summary>
public static class Localization
{
    /// <param name="Codigos">Cómo llaman al idioma los distintos motores de voz.</param>
    public record Lengua(string Codigo, string Nombre, string[] Codigos, string Prueba);

    // Para añadir un idioma a la app: crear su archivo strings_xx.json y ponerlo aquí.
    public static readonly string[] DeLaApp = { "es", "ca", "gl", "eu", "en" };

    // Idiomas en los que puede hablar. ARASAAC tiene pictos en todos ellos.
    public static readonly Lengua[] Lenguas =
    {
        new("es", "Español", new[] { "es", "spa" }, "Hola. Quiero agua, por favor."),
        new("ca", "Català", new[] { "ca", "cat" }, "Hola. Vull aigua, si us plau."),
        new("gl", "Galego", new[] { "gl", "glg" }, "Ola. Quero auga, por favor."),
        new("eu", "Euskara", new[] { "eu", "eus", "baq" }, "Kaixo. Ura nahi dut, mesedez."),
        new("en", "English", new[] { "en", "eng" }, "Hello. I want water, please."),
        new("fr", "Français", new[] { "fr", "fra", "fre" }, "Bonjour. Je veux de l'eau, s'il te plaît."),
        new("pt", "Português", new[] { "pt", "por" }, "Olá. Quero água, por favor."),
        new("it", "Italiano", new[] { "it", "ita" }, "Ciao. Voglio acqua, per favore."),
        new("de", "Deutsch", new[] { "de", "deu", "ger" }, "Hallo. Ich möchte Wasser, bitte.")
    };

    private const string Clave = "idioma_app";
    private static string? _app;
    private static string _habla = "es";
    private static Dictionary<string, string>? _textos;

    /// <summary>Idioma de los menús. Es de cada dispositivo.</summary>
    public static string App
    {
        get
        {
            if (_app is not null)
                return _app;
            var guardado = Preferences.Default.Get(Clave, "");
            if (!DeLaApp.Contains(guardado))
            {
                // Donde ya se usaba, sigue en español aunque el dispositivo esté en otro idioma.
                guardado = PictogramStore.HayDatos ? "es" : DelDispositivo();
                Preferences.Default.Set(Clave, guardado);
            }
            return _app = guardado;
        }
        set
        {
            Preferences.Default.Set(Clave, value);
            _app = value;
            _textos = null;
        }
    }

    /// <summary>Idioma en que se habla. Va con los tableros, así que se comparte entre dispositivos.</summary>
    public static string Habla
    {
        get => _habla;
        set
        {
            var nuevo = Lenguas.Any(l => l.Codigo == value) ? value : "es";
            if (nuevo == _habla)
                return;
            _habla = nuevo;
            Speech.OlvidarVoz();
        }
    }

    public static Lengua LenguaHablada => Lenguas.First(l => l.Codigo == Habla);

    private static string DelDispositivo()
    {
        var codigo = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return DeLaApp.Contains(codigo) ? codigo : "en";
    }

    /// <summary>El texto en el idioma de la app.</summary>
    public static string T(string español) => Textos.GetValueOrDefault(español, español);

    /// <summary>Lo mismo, para textos con datos dentro. En el archivo van como {0}, {1}…</summary>
    public static string TF(FormattableString español)
    {
        try
        {
            return string.Format(CultureInfo.CurrentCulture, T(español.Format), español.GetArguments());
        }
        catch (FormatException)
        {
            return español.ToString(); // La traducción tiene mal los huecos.
        }
    }

    private static Dictionary<string, string> Textos => _textos ??= Leer(App);

    private static Dictionary<string, string> Leer(string idioma)
    {
        var textos = new Dictionary<string, string>();
        if (idioma == "es")
            return textos;
        try
        {
            using var archivo = FileSystem.OpenAppPackageFileAsync($"strings_{idioma}.json").GetAwaiter().GetResult();
            using var documento = JsonDocument.Parse(archivo);
            foreach (var texto in documento.RootElement.EnumerateObject())
                if (texto.Value.GetString() is { Length: > 0 } traducido)
                    textos[texto.Name] = traducido;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Sin traducción: {ex.Message}");
        }
        return textos;
    }
}

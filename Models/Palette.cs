namespace CommIA;

/// <summary>
/// Colores según el tipo de palabra, siguiendo la costumbre de los tableros de comunicación
/// (la clave Fitzgerald). Hay tres intensidades, y cada tipo conserva siempre su tono.
/// </summary>
public static class Palette
{
    public static string[] Nombres => new[] { T("Suaves"), T("Vivos"), T("Muy vivos") };

    public record Tono(string Suave, string Vivo, string MuyVivo);

    public static readonly Tono Personas = new("#FFF9CC", "#FFF59D", "#FFF04D");
    public static readonly Tono Cosas = new("#FFF1E0", "#FFD180", "#FFB055");
    public static readonly Tono Acciones = new("#DCF3DC", "#BDEFBD", "#A8EF5C");
    public static readonly Tono Descripciones = new("#E6EEFF", "#90CAF9", "#5EB0FF");
    public static readonly Tono Expresiones = new("#FFEBF3", "#F8BBD9", "#FF77EE");
    public static readonly Tono Lugares = new("#F7EDFF", "#C5A3F0", "#C873FA");
    public static readonly Tono Carpetas = new("#E0CDBF", "#D4AE93", "#B98D6E");
    public static readonly Tono Importantes = new("#FFE5E5", "#FF8A80", "#FF6B4F");
    public static readonly Tono Otros = new("#E2E4E6", "#BDBDBD", "#A0A0A0");

    private static readonly Tono[] Todos =
        { Personas, Cosas, Acciones, Descripciones, Expresiones, Lugares, Carpetas, Importantes, Otros };

    // Los que se pueden elegir a mano en la ficha y se parecen a los de arriba.
    private static readonly HashSet<string> Propios = new() { "#E6E6E6", "#D5F0D5" };

    /// <summary>
    /// El tono al que pertenece un color suave; null si se eligió a mano. Se admiten diferencias
    /// que no se aprecian a simple vista: los tableros importados antes tienen matices algo distintos.
    /// </summary>
    public static Tono? Buscar(string color)
    {
        const int maximo = 8;
        if (Propios.Contains(color) || Componentes(color) is not { } c)
            return null;

        int Distancia(Tono tono)
        {
            var t = Componentes(tono.Suave)!.Value;
            var (r, g, b) = (c.R - t.R, c.G - t.G, c.B - t.B);
            return r * r + g * g + b * b;
        }

        var cercano = Todos.MinBy(Distancia)!;
        return Distancia(cercano) <= maximo * maximo ? cercano : null;
    }

    /// <summary>Los colores suaves de cada tipo de palabra, para ofrecerlos en la ficha.</summary>
    public static IEnumerable<string> Suaves => Todos.Select(t => t.Suave);

    /// <summary>Dos colores con la misma clave se ven iguales en los tableros.</summary>
    public static string Clave(string color) => Buscar(color)?.Suave ?? color.ToUpperInvariant();

    /// <summary>Un color a medida. Tono de 0 a 360; viveza y claridad, de 0 a 1.</summary>
    public static string Crear(double tono, double viveza, double claridad)
    {
        var a = viveza * Math.Min(claridad, 1 - claridad);
        int Canal(int n)
        {
            var k = (n + tono / 30) % 12;
            return (int)Math.Round(255 * (claridad - a * Math.Max(-1, Math.Min(Math.Min(k - 3, 9 - k), 1))));
        }

        var (r, g, b) = (Canal(0), Canal(8), Canal(4));
        string Texto() => $"#{r:X2}{g:X2}{b:X2}";

        // Si coincide con el de un tipo de palabra, cambiaría con la intensidad. Se oscurece lo justo para que no.
        while (Buscar(Texto()) is not null)
            (r, g, b) = (Math.Max(0, r - 2), Math.Max(0, g - 2), Math.Max(0, b - 2));
        return Texto();
    }

    /// <summary>Lo contrario: el tono, la viveza y la claridad de un color.</summary>
    public static (double Tono, double Viveza, double Claridad) Medir(string color)
    {
        if (Componentes(color) is not { } c)
            return (0, 0, 1);
        var (r, g, b) = (c.R / 255.0, c.G / 255.0, c.B / 255.0);
        var (max, min) = (Math.Max(r, Math.Max(g, b)), Math.Min(r, Math.Min(g, b)));
        var (claridad, d) = ((max + min) / 2, max - min);
        if (d == 0)
            return (0, 0, claridad);
        var tono = max == r ? (g - b) / d : max == g ? (b - r) / d + 2 : (r - g) / d + 4;
        return ((tono * 60 + 360) % 360, d / (1 - Math.Abs(2 * claridad - 1)), claridad);
    }

    /// <summary>Los colores elegidos a mano no cambian.</summary>
    public static string Aplicar(string color, int intensidad) =>
        intensidad > 0 && Buscar(color) is { } tono
            ? intensidad == 1 ? tono.Vivo : tono.MuyVivo
            : color;

    private static (int R, int G, int B)? Componentes(string color) =>
        color.Length == 7 && color[0] == '#' &&
        int.TryParse(color.AsSpan(1), System.Globalization.NumberStyles.HexNumber, null, out var n)
            ? (n >> 16, n >> 8 & 255, n & 255) : null;
}

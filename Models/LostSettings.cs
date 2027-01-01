using System.Text.Json.Serialization;

namespace CommIA;

/// <summary>Lo que enseña y dice el botón «Me he perdido».</summary>
public class LostSettings
{
    public const int MaximoContactos = 3;

    public string Nombre { get; set; } = "";

    // Vacía = la de siempre, con su nombre.
    public string Frase { get; set; } = "";

    public List<LostContact> Contactos { get; set; } = Enumerable.Range(0, MaximoContactos).Select(_ => new LostContact()).ToList();

    // Lo que tarda en cerrarse sola; 0 = no se cierra.
    public int Segundos { get; set; } = 30;

    [JsonIgnore]
    public List<LostContact> ConTelefono => Contactos.Where(c => c.Numero.Length >= 3).ToList();

    [JsonIgnore]
    public string FraseHabitual => string.IsNullOrWhiteSpace(Nombre)
        ? T("Me he perdido. ¿Me ayudas? Llama a mi familia, por favor.")
        : TF($"Soy {Nombre.Trim()} y me he perdido. ¿Me ayudas? Llama a mi familia, por favor.");

    [JsonIgnore]
    public string FraseCompleta => string.IsNullOrWhiteSpace(Frase) ? FraseHabitual : Frase.Trim();
}

public class LostContact
{
    public string Nombre { get; set; } = "";
    public string Telefono { get; set; } = "";

    /// <summary>El teléfono sin espacios ni guiones, para marcarlo.</summary>
    [JsonIgnore]
    public string Numero =>
        (Telefono.TrimStart().StartsWith('+') ? "+" : "") + string.Concat(Telefono.Where(char.IsAsciiDigit));
}

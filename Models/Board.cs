using System.Text.Json.Serialization;

namespace CommIA;

/// <summary>Una pantalla importada o creada en el modo padres: sus pictos tienen una posición fija.</summary>
public class Board
{
    // Así empieza el Id de las creadas aquí. Volver a importar no las toca.
    public const string Propio = "mia_";

    [JsonIgnore]
    public bool EsPropio => Id.StartsWith(Propio);

    public string Id { get; set; } = "";
    public string Nombre { get; set; } = "";
    public int Filas { get; set; } = 1;
    public int Columnas { get; set; } = 1;

    // Con VolverSolo, en las fijadas se puede seguir tocando pictos sin volver a la principal.
    public bool Fijada { get; set; }

    // En los teclados se tocan muchas teclas seguidas: están siempre fijados.
    [JsonIgnore]
    public bool EsTeclado => Columnas > 12;
}

public class BoardSettings
{
    // Falso en lo guardado hasta la versión 5.9, que hay que convertir. Ver LegacyConverter.
    public bool Unificado { get; set; }

    // Tablero que se abre al empezar, o la versión corta.
    public string? Inicio { get; set; }

    // Enseña el picto en grande un momento al tocarlo.
    public bool VerEnGrande { get; set; }

    // Colores de los tableros: 0 suaves, 1 vivos, 2 muy vivos.
    public int Intensidad { get; set; }

    // En pantallas de móvil, los tableros grandes se reparten en páginas salvo que se pida lo contrario.
    public bool SinPaginas { get; set; }

    // Al tocar un picto en otra pantalla, vuelve sola a la principal, salvo que esté fijada.
    public bool VolverSolo { get; set; }

    // Pictos elegidos para la barra de abajo, en orden. Vacía = la barra de siempre.
    public const int MaximoBarra = 8;
    public const int MaximoBarraMovil = 4;
    public const int MaximoBarraMovilAmpliada = 6;
    public List<string> Barra { get; set; } = new();

    public List<Board> Lista { get; set; } = new();

    // Versión corta: unos pocos pictos ya existentes, en orden. Pensada para el móvil.
    public const string InicioCorto = "#corta";
    public const int MaximoCorta = 12;
    public List<string> Corta { get; set; } = new();

    // Idioma en que se habla; null en lo guardado antes de que hubiera varios, que es español.
    public string? IdiomaVoz { get; set; }

    // Nombre, frase y teléfonos del botón «Me he perdido».
    public LostSettings Perdido { get; set; } = new();

    public Board? Buscar(string? id) => id is null ? null : Lista.FirstOrDefault(t => t.Id == id);
}

[JsonSerializable(typeof(BoardSettings))]
internal partial class BoardJson : JsonSerializerContext
{
}

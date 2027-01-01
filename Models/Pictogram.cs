using System.Text.Json.Serialization;

namespace CommIA;

public class Pictogram
{
    public string Id { get; set; } = "";

    // Lo comparten todos los sitios donde está el mismo picto. Ver PictogramLinker.
    public string? Comun { get; set; }

    public string Emoji { get; set; } = "";
    public string Palabra { get; set; } = "";
    public string TextoVoz { get; set; } = "";
    public string Color { get; set; } = "#FFFFFF";

    // Solo el nombre del archivo; null = se muestra el emoji.
    public string? Foto { get; set; }

    // Enlace de una imagen importada que aún no se ha podido descargar.
    public string? FotoUrl { get; set; }

    // La foto completa, si se ha quitado el fondo; permite volver a ella.
    public string? FotoOriginal { get; set; }

    // Solo el nombre del archivo; null = habla la voz del móvil.
    public string? Grabacion { get; set; }

    // Lo último que se quitó o sustituyó, para poder recuperarlo si ha sido un error.
    public string? FotoAnterior { get; set; }
    public string? FotoAnteriorOriginal { get; set; }
    public string? GrabacionAnterior { get; set; }

    // Solo en lo guardado hasta la versión 5.9: iban en la barra de abajo.
    public bool Rapida { get; set; }
    public bool Visible { get; set; } = true;

    // Solo en lo guardado hasta la versión 5.9: al tocarla se abren sus pictos.
    public bool EsCategoria { get; set; }

    // Id del tablero en el que está.
    public string? Categoria { get; set; }

    // Con un borde grueso, para que resalte entre los demás.
    public bool Destacada { get; set; }

    public const string IrACasa = "#casa";
    public const string IrAtras = "#atras";

    // En los pictos importados: tablero que abren, o una de las dos órdenes anteriores.
    public string? Destino { get; set; }

    // En los tableros importados: posición y tamaño, en celdas.
    public int? X { get; set; }
    public int? Y { get; set; }
    public int Ancho { get; set; } = 1;
    public int Alto { get; set; } = 1;

    // Solo en lo guardado hasta la versión 5.9: falso en los pictos de fábrica.
    public bool Creada { get; set; }
}

[JsonSerializable(typeof(List<Pictogram>))]
internal partial class PictogramJson : JsonSerializerContext
{
}

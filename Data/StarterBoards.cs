using Microsoft.Maui.Storage;

namespace CommIA;

/// <summary>
/// Las pantallas con las que empieza TeTe: un vocabulario básico con dibujos de ARASAAC incluidos en la app,
/// para que se pueda usar desde el primer momento y sin internet.
/// </summary>
public static class StarterBoards
{
    private const string Prefijo = "ejemplo_";

    private static string Tablero(string nombre) => Board.Propio + Prefijo + nombre;

    /// <summary>En el idioma de la app. No guarda nada, salvo los dibujos, que hacen falta para enseñarlos.</summary>
    public static (List<Pictogram> Tarjetas, BoardSettings Tableros) Crear()
    {
        var tarjetas = new List<Pictogram>();
        var tableros = new BoardSettings
        {
            Unificado = true,
            Inicio = Tablero("principal"),
            Intensidad = 1,
            IdiomaVoz = Localization.App
        };

        void Pantalla(string id, string nombre, int columnas, bool fijada, params (string Id, string Palabra, int Dibujo, Palette.Tono Tono, string? Abre)[] pictos)
        {
            tableros.Lista.Add(new Board
            {
                Id = Tablero(id), Nombre = nombre, Columnas = columnas,
                Filas = (pictos.Length + columnas - 1) / columnas, Fijada = fijada
            });
            for (var i = 0; i < pictos.Length; i++)
            {
                var picto = pictos[i];
                tarjetas.Add(new Pictogram
                {
                    Id = $"{Prefijo}{id}_{picto.Id}",
                    Comun = Prefijo + picto.Id,
                    Emoji = "🖼️",
                    Palabra = picto.Palabra,
                    TextoVoz = picto.Palabra,
                    Color = picto.Tono.Suave,
                    Foto = CopiarDibujo(picto.Id),
                    FotoUrl = $"https://api.arasaac.org/api/pictograms/{picto.Dibujo}?download=false&plural=false&color=true",
                    Categoria = Tablero(id),
                    Destino = picto.Abre is null ? null : Tablero(picto.Abre),
                    X = i % columnas,
                    Y = i / columnas,
                    Creada = true
                });
            }
        }

        var mas = ("mas", T("MÁS"), 3220, Palette.Importantes, (string?)null);

        // En el móvil se reparte en dos páginas de tres columnas: lo más usado va a la izquierda.
        Pantalla("principal", T("Pantalla principal"), 6, false,
            ("yo", T("YO"), 6632, Palette.Personas, null),
            ("quiero", T("QUIERO"), 5441, Palette.Acciones, null),
            mas,
            ("mama", T("MAMÁ"), 2458, Palette.Personas, null),
            ("papa", T("PAPÁ"), 31146, Palette.Personas, null),
            ("dormir", T("DORMIR"), 6479, Palette.Acciones, null),

            ("comida", T("COMIDA"), 4610, Palette.Carpetas, "comida"),
            ("bebidas", T("BEBIDAS"), 4575, Palette.Carpetas, "bebidas"),
            ("juguetes", T("JUGUETES"), 32568, Palette.Carpetas, "juguetes"),
            ("contento", T("CONTENTO"), 3245, Palette.Descripciones, null),
            ("triste", T("TRISTE"), 35545, Palette.Descripciones, null),
            ("bano", T("BAÑO"), 2430, Palette.Importantes, null),

            ("comer", T("COMER"), 6456, Palette.Acciones, null),
            ("beber", T("BEBER"), 6061, Palette.Acciones, null),
            ("jugar", T("JUGAR"), 23392, Palette.Acciones, null),
            ("hola", T("HOLA"), 6009, Palette.Expresiones, null),
            ("adios", T("ADIÓS"), 6028, Palette.Expresiones, null),
            ("ayuda", T("AYUDA"), 4570, Palette.Importantes, null),

            ("casa", T("CASA"), 6964, Palette.Lugares, null),
            ("parque", T("PARQUE"), 2859, Palette.Lugares, null),
            ("colegio", T("COLEGIO"), 3082, Palette.Lugares, null),
            ("si", T("SÍ"), 5584, Palette.Expresiones, null),
            ("no", T("NO"), 5526, Palette.Expresiones, null),
            ("acabo", T("SE ACABÓ"), 28429, Palette.Importantes, null));

        Pantalla("comida", T("Comida"), 3, true,
            ("manzana", T("MANZANA"), 2462, Palette.Cosas, null),
            ("platano", T("PLÁTANO"), 2530, Palette.Cosas, null),
            ("pan", T("PAN"), 2494, Palette.Cosas, null),
            ("queso", T("QUESO"), 2541, Palette.Cosas, null),
            ("yogur", T("YOGUR"), 2618, Palette.Cosas, null),
            ("galleta", T("GALLETA"), 8312, Palette.Cosas, null),
            ("pollo", T("POLLO"), 4952, Palette.Cosas, null),
            ("helado", T("HELADO"), 35209, Palette.Cosas, null),
            mas);

        Pantalla("bebidas", T("Bebidas"), 2, false,
            ("agua", T("AGUA"), 2248, Palette.Cosas, null),
            ("zumo", T("ZUMO"), 11461, Palette.Cosas, null),
            ("leche", T("LECHE"), 2445, Palette.Cosas, null),
            mas);

        Pantalla("juguetes", T("Juguetes"), 3, false,
            ("pelota", T("PELOTA"), 3241, Palette.Cosas, null),
            ("coche", T("COCHE"), 6981, Palette.Cosas, null),
            ("puzle", T("PUZLE"), 2540, Palette.Cosas, null),
            ("muneca", T("MUÑECA"), 26238, Palette.Cosas, null),
            ("tren", T("TREN"), 2603, Palette.Cosas, null),
            mas);

        tableros.Barra.AddRange(new[] { "si", "no", "mas", "ayuda", "bano", "acabo" }
            .Select(id => $"{Prefijo}principal_{id}"));
        return (tarjetas, tableros);
    }

    /// <summary>Saca el dibujo de la app a la carpeta de las fotos. Null si no se puede: se descargará de ARASAAC.</summary>
    private static string? CopiarDibujo(string id)
    {
        var nombre = $"foto_{Prefijo}{id}.png";
        var ruta = PictogramStore.RutaFoto(nombre);
        try
        {
            if (File.Exists(ruta))
                return nombre;
            using (var origen = FileSystem.OpenAppPackageFileAsync($"starter_{id}.png").GetAwaiter().GetResult())
            using (var copia = File.Create(ruta + ".tmp"))
                origen.CopyTo(copia);
            File.Move(ruta + ".tmp", ruta, overwrite: true);
            return nombre;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Dibujo sin copiar: {ex.Message}");
            return null;
        }
    }
}

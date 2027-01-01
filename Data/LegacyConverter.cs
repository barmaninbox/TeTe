namespace CommIA;

/// <summary>
/// Hasta la versión 5.9 había dos clases de pantallas: los tableros y «Mis pictos», con sus categorías.
/// Aquí lo antiguo se convierte en tableros. Se hace al leer, siempre con el mismo resultado,
/// y queda escrito la próxima vez que se guarda.
/// </summary>
internal static class LegacyConverter
{
    public const string Principal = Board.Propio + "principal";

    /// <param name="deFabrica">Los pictos iniciales, para saber cuáles no se han tocado.</param>
    public static void Convertir(List<Pictogram> tarjetas, BoardSettings tableros, List<Pictogram> deFabrica)
    {
        if (tableros.Unificado)
            return;
        tableros.Unificado = true;

        // Las categorías pasan a ser tableros, y su picto, una carpeta como las demás.
        foreach (var categoria in tarjetas.Where(t => t.Categoria is null).ToList())
        {
            var dentro = tarjetas.Where(t => t.Categoria == categoria.Id).ToList();
            if (dentro.Count > 0)
            {
                var tablero = Colocar(tableros, Board.Propio + categoria.Id, categoria.Palabra, dentro);
                foreach (var enlace in tarjetas.Where(t => t.Destino == categoria.Id))
                    enlace.Destino = tablero.Id;
                if (categoria.EsCategoria)
                    categoria.Destino = tablero.Id;
            }
        }

        var sueltos = tarjetas.Where(t => t.Categoria is null).ToList();
        // Los de fábrica que no se han tocado ni se ven en ningún sitio no aportan nada.
        var enUso = tableros.Barra.Concat(tableros.Corta).ToHashSet();
        var seVen = tableros.Inicio is null;
        var sobran = sueltos.Where(t => !enUso.Contains(t.Id) && !(seVen && t.Visible) &&
            deFabrica.Any(f => EstaIgual(t, f))).ToHashSet();
        sueltos.RemoveAll(sobran.Contains);
        tarjetas.RemoveAll(sobran.Contains);

        // La barra inicial solo se veía con estos pictos.
        if (tableros.Inicio is null && tableros.Barra.Count == 0)
            tableros.Barra.AddRange(sueltos.Where(t => t.Rapida && t.Visible).Select(t => t.Id));

        if (sueltos.Count > 0 || tableros.Lista.Count == 0)
        {
            // Los visibles delante y los de la antigua barra después; los ocultos, al final.
            var orden = sueltos.OrderBy(t => !t.Visible).ThenBy(t => t.Rapida).ToList();
            Colocar(tableros, Principal, tableros.Inicio is null ? T("Pantalla principal") : T("Mis pictos de TeTe"), orden);
        }
        tableros.Inicio ??= tableros.Buscar(Principal)?.Id ?? AstericsImporter.BuscarPrincipal(tableros.Lista, tarjetas);

        foreach (var tarjeta in tarjetas)
        {
            tarjeta.EsCategoria = false;
            tarjeta.Rapida = false;
            tarjeta.Creada = true;
        }
    }

    private static Board Colocar(BoardSettings tableros, string id, string nombre, List<Pictogram> pictos)
    {
        var (columnas, _) = MainPage.Cuadricula(Math.Max(4, pictos.Count), horizontal: true);
        var tablero = new Board
        {
            Id = id,
            Nombre = string.IsNullOrWhiteSpace(nombre) ? T("Sin nombre") : nombre.Trim(),
            Columnas = columnas,
            Filas = Math.Max(1, (pictos.Count + columnas - 1) / columnas)
        };
        tableros.Lista.Add(tablero);
        for (var i = 0; i < pictos.Count; i++)
        {
            pictos[i].Categoria = id;
            (pictos[i].X, pictos[i].Y) = (i % columnas, i / columnas);
            pictos[i].Ancho = pictos[i].Alto = 1;
        }
        return tablero;
    }

    private static bool EstaIgual(Pictogram picto, Pictogram fabrica) =>
        picto.Id == fabrica.Id && !picto.Creada && !picto.EsCategoria && !picto.Destacada && picto.Foto is null && picto.Grabacion is null &&
        picto.Palabra == fabrica.Palabra && picto.TextoVoz == fabrica.TextoVoz && picto.Color == fabrica.Color;
}

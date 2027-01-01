using Microsoft.Maui.Controls.Shapes;

namespace CommIA;

// Colocar y dibujar los pictos.
public partial class MainPage
{
    /// <summary>Los pictos de la barra, en orden. Un null es un hueco que se deja vacío.</summary>
    private List<Pictogram?> PictosDeBarra(List<Pictogram> todas)
    {
        var elegidos = _tableros.Barra
            .Select(id => todas.FirstOrDefault(t => t.Id == id)).Where(t => t is not null)
            .Take(EsPequeña ? DeviceOptions.MaximoBarraMovil : BoardSettings.MaximoBarra).ToList();
        if (elegidos.Count > 0)
            return elegidos;

        // Sin elegir nada: en el móvil y en la versión corta, NO y AYUDA.
        var esCorta = _tableros.Inicio == BoardSettings.InicioCorto;
        if (!EsMovil && !esCorta)
            return new List<Pictogram?>();
        var principal = esCorta ? AstericsImporter.BuscarPrincipal(_tableros.Lista, todas) : _tableros.Inicio;
        var principales = PictosDe(todas, principal);
        return PalabrasFijas.Select(palabras => principales.FirstOrDefault(p =>
            palabras.Contains(p.Palabra.Trim(), StringComparer.CurrentCultureIgnoreCase))).ToList();
    }

    private void LlenarBarra(Grid grid, List<Pictogram> todas, List<Pictogram?> pictos, int columnas, double anchoTotal, double alto, int filas = 1)
    {
        grid.Children.Clear();
        grid.ColumnDefinitions.Clear();
        if (columnas == 0)
            return;
        for (var i = 0; i < columnas; i++)
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        grid.RowDefinitions.Clear();
        for (var i = 0; i < filas; i++)
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Star));

        var ancho = (anchoTotal - 8 * (columnas - 1)) / columnas;
        alto = (alto - 6 * (filas - 1)) / filas;
        for (var i = 0; i < pictos.Count; i++)
        {
            if (pictos[i] is not { } picto)
                continue;
            var vista = CrearTarjeta(picto, ancho, alto, DestinoDe(todas, picto), deBarra: true);
            if (grid == Fijos)
                AnadirDeslizar(vista); // En el móvil, también se pasa de página desde aquí.
            grid.Add(vista, column: i % columnas, row: i / columnas);
        }
    }

    /// <summary>Los tableros grandes aprovechan casi toda la pantalla.</summary>
    private void AjustarMargenes(bool compacto)
    {
        Raiz.Padding = compacto ? new Thickness(8, 2, 8, 6) : new Thickness(16, 4, 16, 16);
        Raiz.RowSpacing = compacto ? 4 : 12;
        Raiz.RowDefinitions[0].Height = new GridLength(compacto ? 56 : 72);
        Casa.HeightRequest = Volver.HeightRequest = compacto ? 54 : 68;
    }

    /// <summary>Enseña el picto en grande mientras suena y lo quita solo.</summary>
    private async Task MostrarEnGrandeAsync(Pictogram tarjeta)
    {
        QuitarEnGrande();
        var turno = new CancellationTokenSource();
        _finEnGrande = turno;

        var lado = Math.Min(_ancho, _alto) * 0.8;
        var vista = CrearTarjeta(tarjeta, lado, lado, destino: null);
        vista.WidthRequest = lado;
        vista.HeightRequest = lado;
        vista.HorizontalOptions = LayoutOptions.Center;
        vista.VerticalOptions = LayoutOptions.Center;
        EnGrande.Children.Clear();
        EnGrande.Children.Add(vista);
        EnGrande.IsVisible = true;

        try
        {
            await Task.Delay(1500, turno.Token);
            QuitarEnGrande();
        }
        catch (OperationCanceledException)
        {
            // Se ha tocado otro picto: ya se está enseñando ese.
        }
    }

    private void QuitarEnGrande()
    {
        _finEnGrande?.Cancel();
        _finEnGrande = null;
        EnGrande.IsVisible = false;
        EnGrande.Children.Clear();
    }

    /// <summary>Versión corta: la cuadrícula se adapta a cuántos hay y a la posición de la pantalla.</summary>
    private void ColocarCorta(List<Pictogram> todas, List<Pictogram> pictos, double altoTotal)
    {
        var (columnas, filas) = Cuadricula(pictos.Count, horizontal: _ancho > _alto);
        PrepararCuadricula(BoardGrid, columnas, filas, separacion: 16);

        var ancho = (_ancho - 32 - 16 * (columnas - 1)) / columnas;
        var alto = (altoTotal - 16 * (filas - 1)) / filas;
        for (var i = 0; i < pictos.Count; i++)
        {
            var destino = DestinoDe(todas, pictos[i]);
            BoardGrid.Add(CrearTarjeta(pictos[i], ancho, alto, destino, carpeta: destino is not null),
                column: i % columnas, row: i / columnas);
        }
    }

    /// <summary>Tableros importados: cada picto va en su celda, y los ocultos dejan el hueco.</summary>
    private void ColocarImportados(List<Pictogram> todas, List<Pictogram> pictos, Board tablero, double altoTotal)
    {
        if (EsMovil)
        {
            MostrarBarraMovil(todas);
            altoTotal -= AltoBarraMovil(_tableros, _ancho, _alto);
            if (Repartir(tablero, _ancho, altoTotal) is { } reparto)
            {
                ColocarPagina(todas, pictos, tablero, altoTotal, reparto);
                return;
            }
        }

        var separacion = tablero.Columnas > 12 ? 2 : 4;
        PrepararCuadricula(BoardGrid, tablero.Columnas, tablero.Filas, separacion);

        var celdaAncho = (_ancho - 16 - separacion * (tablero.Columnas - 1)) / tablero.Columnas;
        var celdaAlto = (altoTotal - separacion * (tablero.Filas - 1)) / tablero.Filas;
        foreach (var picto in pictos)
        {
            var ancho = celdaAncho * picto.Ancho + separacion * (picto.Ancho - 1);
            var alto = celdaAlto * picto.Alto + separacion * (picto.Alto - 1);
            var vista = CrearTarjeta(picto, ancho, alto, DestinoDe(todas, picto));
            int x = picto.X ?? 0, y = picto.Y ?? 0;
            BoardGrid.AddWithSpan(vista, y, x, Math.Max(1, Math.Min(picto.Alto, tablero.Filas - y)),
                Math.Max(1, Math.Min(picto.Ancho, tablero.Columnas - x)));
        }
    }

    /// <summary>Pone los pictos fijos; las flechas solo aparecen si hay páginas.</summary>
    private void MostrarBarraMovil(List<Pictogram> todas)
    {
        BarraMovil.IsVisible = true;
        PaginaAnterior.IsVisible = false;
        PaginaSiguiente.IsVisible = false;
        _hayAnterior = _haySiguiente = false;
        NumeroPagina.Text = "";

        var pictos = PictosDeBarra(todas);
        var enDosFilas = BarraEnDosFilas(_tableros, _ancho, _alto);
        var altoFijos = enDosFilas ? AltoDosFilas : 84;
        BarraMovil.HeightRequest = altoFijos + 24;
        BarraMovil.RowDefinitions[1].Height = new GridLength(altoFijos);
        var sinFlechas = BarraSinFlechas(_tableros);
        BarraMovil.ColumnDefinitions[0].Width = BarraMovil.ColumnDefinitions[2].Width = new GridLength(sinFlechas ? 0 : 64);
        BarraMovil.ColumnSpacing = sinFlechas ? 0 : 8;
        LlenarBarra(Fijos, todas, pictos, enDosFilas ? 3 : pictos.Count,
            _ancho - 16 - (sinFlechas ? 0 : 144), altoFijos, enDosFilas ? 2 : 1);
    }

    /// <summary>Las columnas y filas de cada página, si las celdas quedarían demasiado pequeñas; null si cabe entero.</summary>
    private static (int Columnas, int Filas)? Repartir(Board tablero, double ancho, double altoTotal) =>
        tablero.Columnas <= 12 && ((ancho - 16) / tablero.Columnas < 100 || altoTotal / tablero.Filas < 85)
            ? (CeldasPorPagina(tablero.Columnas, ancho - 16, minimo: 110), CeldasPorPagina(tablero.Filas, altoTotal, minimo: 85))
            : null;

    /// <summary>Las páginas que tienen algún picto visible, en el orden en que se pasan.</summary>
    private static List<IGrouping<(int Fila, int Columna), Pictogram>> Paginas(
        IEnumerable<Pictogram> visibles, (int Columnas, int Filas) reparto) =>
        visibles.GroupBy(p => (Fila: (p.Y ?? 0) / reparto.Filas, Columna: (p.X ?? 0) / reparto.Columnas))
            .OrderBy(g => g.Key.Fila).ThenBy(g => g.Key.Columna).ToList();

    // El último tamaño con que se ha dibujado el comunicador, para enseñar las páginas en el modo padres.
    private static (double Ancho, double Alto) _tamano;

    /// <summary>
    /// La celda de arriba a la izquierda y el tamaño de cada página, tal como se ven en este móvil.
    /// Vacía si el tablero sale entero, como en la tableta.
    /// </summary>
    internal static List<(int X, int Y, int Columnas, int Filas)> PaginasDelMovil(
        Board tablero, IEnumerable<Pictogram> pictos, BoardSettings tableros)
    {
        var (ancho, alto) = _tamano;
        if (ancho <= 0 || tableros.SinPaginas || Math.Min(ancho, alto) >= 600 ||
            Repartir(tablero, ancho, AltoDelTableroMovil(tableros, ancho, alto)) is not { } reparto)
            return new();
        var paginas = Paginas(pictos.Where(p => p.Visible), reparto).Select(g =>
        {
            int x = g.Key.Columna * reparto.Columnas, y = g.Key.Fila * reparto.Filas;
            return (x, y, Math.Min(reparto.Columnas, tablero.Columnas - x), Math.Min(reparto.Filas, tablero.Filas - y));
        }).Where(p => p.Item3 > 0 && p.Item4 > 0).ToList();
        return paginas.Count > 1 ? paginas : new();
    }

    // Lo que queda sin la fila de arriba, la barra de frase ni la barra del móvil.
    private static double AltoDelTableroMovil(BoardSettings tableros, double ancho, double alto) =>
        alto - 76 - (DeviceOptions.VerFrase ? 76 : 0) - AltoBarraMovil(tableros, ancho, alto);

    // Más de cuatro ocupan el sitio de las flechas: la página se pasa arrastrando el dedo.
    private static bool BarraSinFlechas(BoardSettings tableros) =>
        DeviceOptions.Deslizar && HayMasDeCuatro(tableros);

    private static bool HayMasDeCuatro(BoardSettings tableros) =>
        Math.Min(tableros.Barra.Count, DeviceOptions.MaximoBarraMovil) > BoardSettings.MaximoBarraMovil;

    // Si no se puede arrastrar, las flechas hacen falta. En vertical, los pictos van entonces en dos filas de tres.
    private const double AltoDosFilas = 130;

    private static bool BarraEnDosFilas(BoardSettings tableros, double ancho, double alto) =>
        ancho <= alto && !DeviceOptions.Deslizar && HayMasDeCuatro(tableros);

    private static double AltoBarraMovil(BoardSettings tableros, double ancho, double alto) =>
        BarraEnDosFilas(tableros, ancho, alto) ? 112 - 84 + AltoDosFilas : 112;

    /// <summary>
    /// Enseña un trozo del tablero. Cada página es una ventana del original:
    /// los pictos conservan su fila, su columna y sus vecinos.
    /// </summary>
    private void ColocarPagina(List<Pictogram> todas, List<Pictogram> pictos, Board tablero, double altoTotal,
        (int Columnas, int Filas) reparto)
    {
        var (columnas, filas) = reparto;

        // Las páginas sin ningún picto visible se saltan.
        var paginas = Paginas(pictos, reparto);
        PrepararCuadricula(BoardGrid, columnas, filas, separacion: 4);
        if (paginas.Count == 0)
            return;

        var actual = Math.Clamp(_paginas.GetValueOrDefault(tablero.Id), 0, paginas.Count - 1);
        _paginas[tablero.Id] = actual;

        var ancho = (_ancho - 16 - 4 * (columnas - 1)) / columnas;
        var alto = (altoTotal - 4 * (filas - 1)) / filas;
        foreach (var picto in paginas[actual])
        {
            int x = (picto.X ?? 0) % columnas, y = (picto.Y ?? 0) % filas;
            var vista = CrearTarjeta(picto, ancho, alto, DestinoDe(todas, picto));
            AnadirDeslizar(vista);
            BoardGrid.AddWithSpan(vista, y, x, Math.Min(picto.Alto, filas - y), Math.Min(picto.Ancho, columnas - x));
        }

        if (paginas.Count == 1)
            return;
        _hayAnterior = actual > 0;
        _haySiguiente = actual < paginas.Count - 1;
        var sinFlechas = BarraSinFlechas(_tableros);
        PaginaAnterior.IsVisible = _hayAnterior && !sinFlechas;
        PaginaSiguiente.IsVisible = _haySiguiente && !sinFlechas;
        NumeroPagina.Text = string.Join(" ", Enumerable.Range(0, paginas.Count).Select(i => i == actual ? "●" : "○"));
        SemanticProperties.SetDescription(NumeroPagina, TF($"Página {actual + 1} de {paginas.Count}"));
    }

    /// <summary>Cuántas celdas caben con un tamaño cómodo, repartidas por igual entre las páginas.</summary>
    internal static int CeldasPorPagina(int total, double espacio, double minimo)
    {
        var caben = Math.Clamp((int)(espacio / minimo), 1, total);
        var paginas = (total + caben - 1) / caben;
        return (total + paginas - 1) / paginas;
    }

    internal static void PrepararCuadricula(Grid grid, int columnas, int filas, double separacion)
    {
        grid.ColumnSpacing = separacion;
        grid.RowSpacing = separacion;
        grid.ColumnDefinitions.Clear();
        for (var i = 0; i < columnas; i++)
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        grid.RowDefinitions.Clear();
        for (var i = 0; i < filas; i++)
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
    }

    internal static (int Columnas, int Filas) Cuadricula(int tarjetas, bool horizontal)
    {
        var n = Math.Max(1, tarjetas);
        int columnas;
        if (horizontal)
            columnas = n <= 3 ? n : n <= 8 ? (n + 1) / 2 : 4;
        else
            columnas = n <= 3 ? 1 : n <= 8 ? 2 : 3;
        return (columnas, (n + columnas - 1) / columnas);
    }

    private Border CrearTarjeta(Pictogram tarjeta, double ancho, double alto, string? destino, bool carpeta = false, bool deBarra = false,
        bool interactiva = true)
    {
        var compacta = ancho < 190 || alto < 190;
        var texto = tarjeta.Palabra.ToUpperInvariant();
        var color = Palette.Aplicar(tarjeta.Color, _tableros.Intensidad);
        var letraDibujo = Math.Max(28, Math.Min(alto * 0.45, ancho * 0.42));
        var letraPalabra = alto < 151
            ? Math.Clamp(Math.Min(alto * 0.15, ancho * 0.145), 12, 26)
            : Math.Clamp(Math.Min(alto * (compacta ? 0.105 : 0.13), ancho * 0.13), 12, 44);

        // La palabra más larga tiene que caber entera en una línea.
        var masLarga = texto.Split(' ').Max(p => p.Length);
        if (masLarga > 0)
            letraPalabra = Math.Max(8, Math.Min(letraPalabra, (ancho - (compacta ? 10 : 26)) / (masLarga * 0.74)));

        View? dibujo = null;
        if (tarjeta.Foto is not null && File.Exists(PictogramStore.RutaFoto(tarjeta.Foto)))
        {
            dibujo = new Image
            {
                Source = ImageSource.FromFile(PictogramStore.RutaFoto(tarjeta.Foto)),
                Aspect = Aspect.AspectFit
            };

            // Sobre un color vivo, el dibujo se distingue mejor con el fondo blanco.
            if (color != tarjeta.Color)
            {
                dibujo = new Border
                {
                    StrokeShape = new RoundRectangle { CornerRadius = compacta ? 8 : 18 },
                    StrokeThickness = 0,
                    BackgroundColor = Colors.White,
                    Padding = 2,
                    Content = dibujo
                };
            }
        }
        else if (tarjeta.Emoji != "")
        {
            dibujo = new Label
            {
                Text = tarjeta.Emoji,
                FontSize = letraDibujo,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
        }

        var palabra = new Label
        {
            Text = texto,
            FontSize = letraPalabra,
            FontAttributes = FontAttributes.Bold,
            TextColor = ColorDeLetra(color),
            HorizontalTextAlignment = TextAlignment.Center
        };

        var contenido = new Grid
        {
            Padding = compacta ? 3 : 10,
            RowSpacing = compacta ? 0 : 8,
            RowDefinitions = { new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) }
        };
        if (dibujo is not null)
        {
            contenido.Add(dibujo, column: 0, row: 0);
            contenido.Add(palabra, column: 0, row: 1);
        }
        else
        {
            // Sin imagen, la palabra ocupa el centro.
            palabra.VerticalOptions = LayoutOptions.Center;
            contenido.Add(palabra, column: 0, row: 0);
        }

        // Una carpeta pequeña en la esquina distingue las categorías.
        if (carpeta)
        {
            contenido.Add(new Label
            {
                Text = "📂",
                FontSize = Math.Clamp(letraDibujo * 0.3, 18, 40),
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.Start
            }, column: 0, row: 0);
        }

        var borde = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = compacta ? 10 : 28 },
            StrokeThickness = tarjeta.Destacada ? 7 : compacta ? 2 : 3,
            Stroke = new SolidColorBrush(Color.FromArgb(tarjeta.Destacada ? "#D50000" : "#333333")),
            BackgroundColor = Color.FromArgb(color),
            Content = contenido
        };
        SemanticProperties.SetDescription(borde, tarjeta.Palabra);

        if (!interactiva)
            return borde;

        var toque = new TapGestureRecognizer();
        toque.Tapped += async (_, _) =>
        {
            // Un doble toque no debe pulsar también lo que aparece debajo.
            if (Environment.TickCount64 - _ultimoCambio < 600)
                return;
            if (destino is not null)
            {
                Abrir(destino);
            }
            else
            {
                AnadirAFrase(tarjeta);
                if (_tableros.VerEnGrande)
                    _ = MostrarEnGrandeAsync(tarjeta);
            }
            if (destino is not null)
                await Speech.DecirAsync(tarjeta);
            else
                await DecirYVolverAsync(tarjeta, deBarra);
        };
        borde.GestureRecognizers.Add(toque);
        return borde;
    }

    /// <summary>Letra blanca sobre los fondos oscuros, para que siempre se lea.</summary>
    internal static Color ColorDeLetra(string fondo)
    {
        var c = Color.FromArgb(fondo);
        var claridad = 0.299 * c.Red + 0.587 * c.Green + 0.114 * c.Blue;
        return claridad < 0.5 ? Colors.White : Color.FromArgb("#1A1A1A");
    }
}

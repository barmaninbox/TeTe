namespace CommIA;

public partial class MainPage : ContentPage
{
    private CancellationTokenSource? _pulsacion;
    private BoardSettings _tableros = new();
    private List<Pictogram>? _todas; // Se leen una vez, para que cambiar de página sea inmediato.
    private string? _nivel; // El tablero que se está viendo, o la versión corta.
    private readonly Stack<string?> _camino = new(); // Pantallas anteriores, para volver.
    private long _ultimoCambio;
    // Lo que sale en la barra del móvil mientras no se elija otra cosa.
    // Dos botones fijos, con su palabra en cada idioma.
    private static readonly string[][] PalabrasFijas =
    {
        new[] { "NO", "NON", "EZ", "NÃO", "NEIN" },
        new[] { "AYUDA", "HELP", "AJUDA", "AXUDA", "LAGUNTZA", "AIDE", "AIUTO", "HILFE" }
    };

    private readonly Dictionary<string, int> _paginas = new(); // Última página vista de cada tablero.
    private CancellationTokenSource? _finEnGrande;
    private double _ancho;
    private double _alto;

    public MainPage()
    {
        InitializeComponent();
        AnadirDeslizar(BoardGrid);
        AnadirDeslizar(BarraMovil);

        // Los colores son claros a propósito: con el modo oscuro del móvil se mezclarían.
        if (Application.Current is { } app)
            app.UserAppTheme = AppTheme.Light;

        // Al volver a la app después de un rato, la voz puede haberse dormido.
        Loaded += (_, _) =>
        {
            if (Window is { } ventana)
            {
                ventana.Activated += (_, _) => _ = Speech.PrepararAsync();
                ventana.Stopped += (_, _) => SpeechVolume.Terminar();
                ventana.Resumed += (_, _) =>
                {
                    if (_aLaVista)
                        SpeechVolume.Empezar();
                };
            }
        };
    }

    // Aquí y no en el XAML, porque dependen del idioma de la app.
    private void PonerTextos()
    {
        SemanticProperties.SetDescription(Casa, T("Volver a la pantalla principal"));
        SemanticProperties.SetDescription(Volver, T("Volver a la pantalla anterior"));
        SemanticProperties.SetDescription(Engranaje, T("Modo padres. Mantener pulsado tres segundos"));
        SemanticProperties.SetDescription(Perdido, T("Me he perdido"));
        SemanticProperties.SetDescription(FraseEnviar, T("Enviar la frase como imagen"));
        SemanticProperties.SetDescription(FrasePlay, T("Decir la frase"));
        SemanticProperties.SetDescription(FraseBorrar, T("Borrar el último picto o el marcado. Mantener pulsado para borrar todos"));
        SemanticProperties.SetDescription(PaginaAnterior, T("Página anterior"));
        SemanticProperties.SetDescription(PaginaSiguiente, T("Página siguiente"));
    }

    private bool _aLaVista;

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _aLaVista = false;
        CancelarPadres();
        StatusBar.PonerIconos(oscuros: false);
        SpeechVolume.Terminar();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _aLaVista = true;
        SpeechVolume.Empezar();
        CancelarPadres();
        StatusBar.PonerIconos(oscuros: true);
        PonerTextos();
        _tableros = PictogramStore.CargarTableros();
        _todas = null; // Pueden haber cambiado en el modo padres.
        _camino.Clear();
        _paginas.Clear();
        _nivel = _tableros.Inicio;
        PararFrase();
        VaciarFrase();
        MostrarTarjetas();
        _ = Speech.PrepararAsync();
        await ScreenPinning.FijarAsync();
        await SubirPendienteAsync();
    }

    /// <summary>Si quedaron cambios sin subir a Drive, por ejemplo por falta de internet, lo intenta otra vez.</summary>
    private static async Task SubirPendienteAsync()
    {
        if (!DriveSync.Vinculado || !DriveSync.Principal || !DriveSync.Pendiente)
            return;
        try
        {
            await DriveSync.SubirAsync(soloSiFalta: true);
        }
        catch (Exception ex)
        {
            // No se molesta al niño con avisos: en el modo padres se ve que falta por subir.
            System.Diagnostics.Debug.WriteLine($"Sin subir: {ex.Message}");
        }
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (width <= 0 || height <= 0 || (width == _ancho && height == _alto))
            return;

        // Al conocer el tamaño, o al girar la pantalla, se recalculan dibujos y letras.
        _ancho = width;
        _alto = height;
        Dispatcher.Dispatch(MostrarTarjetas);
    }

    private void MostrarTarjetas()
    {
        if (_ancho <= 0 || _alto <= 0)
            return;

        _tamano = (_ancho, _alto);
        var todas = _todas ??= PictogramStore.Cargar();
        var tablero = _tableros.Buscar(_nivel);

        var enCasa = _nivel == _tableros.Inicio;
        Casa.IsVisible = !enCasa;
        Volver.IsVisible = !enCasa && _camino.Count > 1; // Con un solo paso ya basta la casa.
        NombreCategoria.Text = enCasa ? ""
            : (tablero?.Nombre ?? todas.FirstOrDefault(t => t.Id == _nivel)?.Palabra ?? "").ToUpperInvariant();

        // En el móvil, los tableros usan otra barra, que lleva también las flechas de página.
        var barra = tablero is not null && EsMovil ? new List<Pictogram?>() : PictosDeBarra(todas);
        var hayBarra = barra.Any(p => p is not null);
        var altoBarra = tablero is not null ? Math.Clamp(_alto * 0.15, 90, 120) : Math.Clamp(_alto * 0.17, 104, 150);
        AjustarMargenes(compacto: tablero is not null);
        PintarFrase();
        var altoTablero = _alto - (tablero is not null ? 76 : 116)
            - (DeviceOptions.VerFrase ? AltoFrase : 0) - (hayBarra ? altoBarra + 6 + (tablero is not null ? 4 : 12) : 0);

        // En el móvil el nombre deja sitio a los botones.
        NombreCategoria.FontSize = _ancho < 600 ? 16 : 26;
        PintarBotonPerdido();
        var sitioNombre = _ancho - (Volver.IsVisible ? 330 : 220) - (Perdido.IsVisible ? AnchoPerdido + 8 : 0);
        NombreCategoria.MaximumWidthRequest = Math.Max(40, sitioNombre);
        NombreCategoria.IsVisible = !Perdido.IsVisible || sitioNombre >= 40; // Que no quede debajo del botón.

        BarraMovil.IsVisible = false;
        BoardGrid.Children.Clear();
        var grandes = _nivel == BoardSettings.InicioCorto
            ? _tableros.Corta.Select(id => todas.FirstOrDefault(t => t.Id == id)).OfType<Pictogram>().ToList()
            : PictosDe(todas, _nivel);
        if (tablero is null)
            ColocarCorta(todas, grandes, altoTablero);
        else
            ColocarImportados(todas, grandes, tablero, altoTablero);

        Barra.IsVisible = hayBarra;
        Barra.HeightRequest = altoBarra;
        // Con pocos pictos se dejan huecos, para que no salgan exageradamente anchos.
        LlenarBarra(Barra, todas, barra, Math.Max(barra.Count, EsPequeña ? 4 : 6), _ancho - 44, altoBarra - 12);
    }

    private static List<Pictogram> PictosDe(List<Pictogram> todas, string? categoria) =>
        todas.Where(t => t.Visible && t.Categoria == categoria).ToList();

    /// <summary>Un móvil tiene menos de 600 puntos en el lado corto; una tableta, más.</summary>
    private bool EsPequeña => Math.Min(_ancho, _alto) < 600;

    private bool EsMovil => !_tableros.SinPaginas && EsPequeña;

    // Lo que hay que mantener pulsado el engranaje, con la cuenta atrás a la vista. Al soltar se corta.
    internal static int EsperaPadres = 3;

    private async void OnPadresPulsado(object? sender, EventArgs e)
    {
        CancelarPadres();
        var actual = _pulsacion = new CancellationTokenSource();
        try
        {
            AvisoPadres.IsVisible = true;
            Engranaje.BackgroundColor = Color.FromArgb("#1F4E79");
            Engranaje.TextColor = Colors.White;
            for (var quedan = EsperaPadres; quedan > 0; quedan--)
            {
                // Al lado del botón, porque el dedo lo tapa. En el móvil solo cabe el número.
                AvisoPadres.Text = EsPequeña ? $"{quedan}" : $"{T("Mantén pulsado…")} {quedan}";
                await Task.Delay(1000, actual.Token);
            }
            CancelarPadres();
            await Navigation.PushAsync(new ParentsPage());
        }
        catch (OperationCanceledException)
        {
            // Se ha soltado antes de tiempo: no se abre.
        }
    }

    private void OnPadresSoltado(object? sender, EventArgs e) => CancelarPadres();

    private void CancelarPadres()
    {
        _pulsacion?.Cancel();
        _pulsacion = null;
        AvisoPadres.IsVisible = false;
        Engranaje.BackgroundColor = Colors.Transparent;
        Engranaje.TextColor = Color.FromArgb("#777777");
    }
}

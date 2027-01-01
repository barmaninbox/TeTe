using Microsoft.Maui.Controls.Shapes;

namespace CommIA;

// La barra de frase: junta los pictos tocados y los enseña y dice seguidos.
public partial class MainPage
{
    private const int MaximoFrase = 8;
    private const string ColorCursor = "#1565C0";

    private readonly List<Pictogram> _frase = new();
    private int? _cursor; // Cuántos pictos quedan delante del cursor; null si está al final.
    private CancellationTokenSource? _finFrase; // Tiene valor mientras suena la frase.
    private CancellationTokenSource? _borrando;

    private double AltoFrase => EsPequeña ? 76 : 88;

    private void AnadirAFrase(Pictogram tarjeta)
    {
        if (!DeviceOptions.VerFrase || _frase.Count >= MaximoFrase)
            return;

        // Tocarlo varias veces seguidas lo dice cada vez, pero en la frase entra solo una.
        var sitio = _cursor ?? _frase.Count;
        if ((sitio > 0 && EsElMismo(_frase[sitio - 1], tarjeta)) || (sitio < _frase.Count && EsElMismo(_frase[sitio], tarjeta)))
            return;
        _frase.Insert(sitio, tarjeta);
        _cursor = null; // Los siguientes, al final como siempre.
        PintarFrase();
    }

    // La misma palabra puede estar en varios tableros.
    private static bool EsElMismo(Pictogram uno, Pictogram otro) =>
        uno.Id == otro.Id || (!string.IsNullOrWhiteSpace(uno.Palabra) &&
            uno.Palabra.Trim().Equals(otro.Palabra.Trim(), StringComparison.CurrentCultureIgnoreCase));

    /// <summary>El picto que quitará ⌫: el que está delante del cursor o, si no hay ninguno, el primero.</summary>
    private int PictoABorrar => Math.Max(0, (_cursor ?? _frase.Count) - 1);

    // Tocar un picto de la barra pone el cursor detrás; tocarlo otra vez, o tocar el último, lo quita.
    private void MoverCursor(int indice)
    {
        var yaMarcado = _cursor is not null && PictoABorrar == indice;
        _cursor = yaMarcado || indice >= _frase.Count - 1 ? null : indice + 1;
        PintarFrase();
    }

    private void VaciarFrase()
    {
        _frase.Clear();
        _cursor = null;
    }

    /// <summary>En el móvil se estrechan un poco para que quepan tres enteros, que es una frase corriente.</summary>
    private double AnchoEnFrase(double alto)
    {
        if (!EsPequeña)
            return alto;
        var botones = 2 * (64 + 6) + (DeviceOptions.EnviarFrase ? 56 + 6 : 0);
        var sitio = _ancho - 16 - botones - 12; // Sin los márgenes de la pantalla ni los del recuadro.
        return Math.Clamp((sitio - 2 * 4) / 3, 40, alto);
    }

    private void PintarFrase()
    {
        FraseBarra.IsVisible = DeviceOptions.VerFrase;
        FraseBarra.HeightRequest = AltoFrase;
        FrasePictos.Children.Clear();
        if (!DeviceOptions.VerFrase)
            return;

        var alto = AltoFrase - 10;
        var ancho = AnchoEnFrase(alto);
        View? marcado = null;
        if (_cursor == 0)
            FrasePictos.Children.Add(CrearCursor(alto));
        for (var i = 0; i < _frase.Count; i++)
        {
            var indice = i;
            var vista = CrearTarjeta(_frase[i], ancho, alto, destino: null, interactiva: false);
            vista.WidthRequest = ancho;
            vista.HeightRequest = alto;
            var toque = new TapGestureRecognizer();
            toque.Tapped += (_, _) => Dispatcher.Dispatch(() => MoverCursor(indice));
            vista.GestureRecognizers.Add(toque);
            FrasePictos.Children.Add(vista);

            if (_cursor is null)
                continue;
            if (i == PictoABorrar)
            {
                vista.Stroke = new SolidColorBrush(Color.FromArgb(ColorCursor));
                vista.StrokeThickness = 5;
                marcado = vista;
            }
            if (i == _cursor - 1)
                FrasePictos.Children.Add(CrearCursor(alto));
        }
        FraseEnviar.IsVisible = DeviceOptions.EnviarFrase;
        FrasePlay.Opacity = FraseBorrar.Opacity = FraseEnviar.Opacity = _frase.Count > 0 ? 1 : 0.35;

        // Queda a la vista el picto marcado o, si no hay cursor, el último añadido.
        if (marcado is not null)
            Dispatcher.Dispatch(async () => await FraseScroll.ScrollToAsync(marcado, ScrollToPosition.MakeVisible, false));
        else if (_frase.Count > 0)
            Dispatcher.Dispatch(async () => await FraseScroll.ScrollToAsync(FrasePictos, ScrollToPosition.End, false));
    }

    private static Border CrearCursor(double alto) => new()
    {
        WidthRequest = 6,
        HeightRequest = alto,
        StrokeThickness = 0,
        StrokeShape = new RoundRectangle { CornerRadius = 3 },
        BackgroundColor = Color.FromArgb(ColorCursor)
    };

    private async void OnFrasePlay(object? sender, EventArgs e)
    {
        if (_frase.Count == 0)
            return;

        PararFrase();
        CancelarVuelta();
        QuitarEnGrande();
        if (_cursor is not null)
        {
            _cursor = null;
            PintarFrase();
        }
        var turno = new CancellationTokenSource();
        _finFrase = turno;
        var pictos = _frase.ToList();

        // Cada picto tiene su hueco desde el principio, para que nada se mueva al ir apareciendo.
        var columnas = ColumnasFrase(pictos.Count, horizontal: _ancho > _alto);
        var filas = (pictos.Count + columnas - 1) / columnas;
        var lado = Math.Min(340, Math.Min(
            (_ancho - 40 - 12 * (columnas - 1)) / columnas,
            (_alto - 40 - 12 * (filas - 1)) / filas));
        FraseGrid.Children.Clear();
        PrepararCuadricula(FraseGrid, columnas, filas, separacion: 12);
        FraseGrid.WidthRequest = lado * columnas + 12 * (columnas - 1);
        FraseGrid.HeightRequest = lado * filas + 12 * (filas - 1);
        FraseVisual.IsVisible = true;

        try
        {
            for (var i = 0; i < pictos.Count; i++)
            {
                var vista = CrearTarjeta(pictos[i], lado, lado, destino: null, interactiva: false);
                var (borde, grosor) = (vista.Stroke, vista.StrokeThickness);
                vista.Stroke = new SolidColorBrush(Color.FromArgb("#1B5E20")); // El que suena ahora.
                vista.StrokeThickness = 8;
                FraseGrid.Add(vista, column: i % columnas, row: i / columnas);

                await Task.WhenAll(Speech.DecirYEsperarAsync(pictos[i], turno.Token), Task.Delay(800, turno.Token));
                vista.Stroke = borde;
                vista.StrokeThickness = grosor;
            }
            await Task.Delay(1800, turno.Token); // La frase completa se queda un momento.
        }
        catch (OperationCanceledException)
        {
            // Se ha tocado la pantalla para quitarla.
        }

        if (_finFrase == turno)
            PararFrase();
    }

    /// <summary>Convierte la frase en una imagen y abre el menú de compartir de Android.</summary>
    private async void OnFraseEnviar(object? sender, TappedEventArgs e)
    {
        if (_frase.Count == 0 || !FraseEnviar.IsEnabled)
            return;

        FraseEnviar.IsEnabled = false;
        try
        {
            var ruta = await SentenceImage.CrearAsync(_frase.ToList(), _tableros.Intensidad, conAutoria: _tableros.Lista.Count > 0);

            // Fijada, Android no deja abrir otra app. Se vuelve a fijar al regresar.
            ScreenPinning.Soltar();
            if (Window is { } ventana)
            {
                void AlVolver(object? s, EventArgs a)
                {
                    ventana.Activated -= AlVolver;
                    _ = ScreenPinning.FijarAsync();
                }
                ventana.Activated += AlVolver;
            }

            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = T("Enviar la frase"),
                File = new ShareFile(ruta)
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"No se pudo enviar la frase: {ex}");
        }
        finally
        {
            FraseEnviar.IsEnabled = true;
        }
    }

    internal static int ColumnasFrase(int pictos, bool horizontal) =>
        horizontal ? pictos <= 5 ? Math.Max(1, pictos) : (pictos + 1) / 2
        : pictos <= 1 ? 1 : 2;

    private void PararFrase()
    {
        var actual = _finFrase;
        _finFrase = null;
        actual?.Cancel();
        FraseVisual.IsVisible = false;
        FraseGrid.Children.Clear();
    }

    private void OnFraseTocada(object? sender, TappedEventArgs e) => PararFrase();

    // Un toque quita el último picto, o el marcado con el cursor; mantener pulsado un segundo los quita todos.
    private async void OnFraseBorrarPulsado(object? sender, EventArgs e)
    {
        var turno = new CancellationTokenSource();
        _borrando = turno;
        try
        {
            await Task.Delay(1000, turno.Token);
            _borrando = null;
            VaciarFrase();
            PintarFrase();
        }
        catch (OperationCanceledException)
        {
            // Se ha soltado antes: solo se quita uno.
        }
    }

    private void OnFraseBorrarSoltado(object? sender, EventArgs e)
    {
        if (_borrando is null)
            return;
        _borrando.Cancel();
        _borrando = null;
        if (_frase.Count == 0)
            return;

        // El cursor se queda en el hueco, para poder poner ahí otro picto.
        var quitado = PictoABorrar;
        _frase.RemoveAt(quitado);
        if (_cursor is not null)
            _cursor = quitado < _frase.Count ? quitado : null;
        PintarFrase();
    }
}

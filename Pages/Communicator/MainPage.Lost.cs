namespace CommIA;

// «Me he perdido»: pide ayuda en voz alta, enseña los teléfonos y avisa a la familia.
public partial class MainPage
{
    // Da tiempo a cerrar si se ha tocado sin querer, antes de mandar el SMS.
    internal static int EsperaAviso = 10;

    private Grid? _perdido;
    private CancellationTokenSource? _finPerdido;

    private bool HayBotonPerdido => DeviceOptions.BotonPerdido && _tableros.Perdido.ConTelefono.Count > 0;

    private void PintarBotonPerdido()
    {
        Perdido.IsVisible = HayBotonPerdido;
        Perdido.Text = EsPequeña ? "🆘" : "🆘 " + T("Me he perdido");
        Perdido.WidthRequest = AnchoPerdido;
    }

    private double AnchoPerdido => EsPequeña ? 52 : 190;

    private void OnPerdido(object? sender, EventArgs e)
    {
        if (_perdido is not null)
            return;
        CancelarVuelta();
        PararFrase();
        QuitarEnGrande();

        var datos = _tableros.Perdido;
        var frase = datos.FraseCompleta;
        var hayLinea = LostAlert.TieneLinea;

        var lista = new VerticalStackLayout { Spacing = 14, Padding = 12, VerticalOptions = LayoutOptions.Center };
        lista.Add(CrearTextoPerdido(frase, EsPequeña ? 26 : 38, negrita: true));
        if (!hayLinea)
            lista.Add(CrearTextoPerdido(T("Este aparato no puede llamar. Llama desde tu teléfono, por favor:"), EsPequeña ? 18 : 24, negrita: false));

        foreach (var contacto in datos.ConTelefono)
        {
            var nombre = contacto.Nombre.Trim();
            if (hayLinea)
            {
                var llamar = new Button
                {
                    Text = $"📞 {TF($"Llamar a {(nombre == "" ? contacto.Telefono.Trim() : nombre)}")}\n{contacto.Telefono.Trim()}",
                    FontSize = EsPequeña ? 24 : 32,
                    FontAttributes = FontAttributes.Bold,
                    LineBreakMode = LineBreakMode.WordWrap,
                    CornerRadius = 20,
                    Padding = new Thickness(12, 14),
                    BackgroundColor = Color.FromArgb("#1B5E20"),
                    TextColor = Colors.White
                };
                llamar.Clicked += async (_, _) =>
                {
                    Speech.Callar();
                    ContarCierrePerdido();
                    try
                    {
                        await LostAlert.LlamarAsync(contacto.Numero);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"No se pudo abrir el teléfono: {ex.Message}");
                    }
                };
                lista.Add(llamar);
            }
            else
            {
                lista.Add(CrearTextoPerdido(nombre == "" ? $"📞 {contacto.Telefono.Trim()}" : $"📞 {nombre}\n{contacto.Telefono.Trim()}",
                    EsPequeña ? 32 : 48, negrita: true));
            }
        }

        var estado = CrearTextoPerdido("", 18, negrita: false);
        estado.IsVisible = false;
        lista.Add(estado);

        var repetir = CrearBotonPerdido("🔊 " + T("Repetir"), "#1F4E79");
        repetir.Clicked += (_, _) =>
        {
            ContarCierrePerdido();
            _ = Speech.DecirAsync(frase);
        };
        var cerrar = CrearBotonPerdido("✕ " + T("Cerrar"), "#5F5F5F");
        cerrar.Clicked += (_, _) => CerrarPerdido();
        var botones = new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) }
        };
        botones.Add(repetir, column: 0, row: 0);
        botones.Add(cerrar, column: 1, row: 0);
        lista.Add(botones);

        _perdido = new Grid { BackgroundColor = Color.FromArgb("#F7F7F7") }; // Como la página, para que no se vea el borde.
        _perdido.Add(new ScrollView { Content = lista }, column: 0, row: 0);
        Raiz.AddWithSpan(_perdido, row: 0, column: 0, rowSpan: 4); // Toda la pantalla.

        DeviceDisplay.Current.KeepScreenOn = true;
        SpeechVolume.PonerAlMaximo();
        _ = Speech.DecirAsync(frase);
        ContarCierrePerdido();
        if (hayLinea && LostAlert.PuedeAvisar && DeviceOptions.AvisarPerdido)
            _ = AvisarPerdidoAsync(datos, estado, _perdido);
    }

    private async Task AvisarPerdidoAsync(LostSettings datos, Label estado, Grid pantalla)
    {
        estado.IsVisible = true;
        if (LostAlert.AvisadoHacePoco)
        {
            estado.Text = T("Su familia ya ha recibido un aviso hace menos de 5 minutos.");
            return;
        }

        try
        {
            var busqueda = LostAlert.BuscarSitioAsync(); // Mientras tanto, se va buscando.
            for (var quedan = EsperaAviso; quedan > 0; quedan--)
            {
                estado.Text = TF($"Se avisará a su familia en {quedan}. Si ha sido sin querer, pulsa Cerrar.");
                await Task.Delay(1000);
                if (_perdido != pantalla)
                    return;
            }

            // Desde aquí se manda aunque la pantalla se cierre.
            estado.Text = T("Buscando dónde está para avisar a su familia…");
            estado.Text = await LostAlert.AvisarAsync(datos, busqueda);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Aviso sin mandar: {ex.Message}");
            estado.Text = T("No se ha podido mandar el SMS. Llama, por favor.");
        }
    }

    /// <summary>Empieza a contar otra vez cada vez que se toca algo, para no cerrarse mientras alguien ayuda.</summary>
    private async void ContarCierrePerdido()
    {
        _finPerdido?.Cancel();
        if (_tableros.Perdido.Segundos <= 0)
            return;
        var turno = _finPerdido = new CancellationTokenSource();
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(_tableros.Perdido.Segundos), turno.Token);
            CerrarPerdido();
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void CerrarPerdido()
    {
        if (_perdido is null)
            return;
        _finPerdido?.Cancel();
        Raiz.Remove(_perdido);
        _perdido = null;
        Speech.Callar();
        SpeechVolume.QuitarMaximo();
        DeviceDisplay.Current.KeepScreenOn = false;
        _ = ScreenPinning.FijarAsync(); // Para llamar se había soltado.
    }

    private static Label CrearTextoPerdido(string texto, double tamaño, bool negrita) => new()
    {
        Text = texto,
        FontSize = tamaño,
        FontAttributes = negrita ? FontAttributes.Bold : FontAttributes.None,
        TextColor = Color.FromArgb("#1A1A1A"),
        HorizontalTextAlignment = TextAlignment.Center
    };

    private static Button CrearBotonPerdido(string texto, string color) => new()
    {
        Text = texto,
        FontSize = 20,
        CornerRadius = 16,
        BackgroundColor = Color.FromArgb(color),
        TextColor = Colors.White
    };
}

using System.Text.Json;

namespace CommIA;

/// <summary>Modo padres. Esta parte lleva el menú, la navegación y el guardado.</summary>
public partial class ParentsPage : ContentPage
{
    private static string VersionCorta => T("Versión corta");

    private readonly List<Pictogram> _tarjetas = PictogramStore.Cargar();
    private BoardSettings _tableros = PictogramStore.CargarTableros();
    private Label _estado = new();
    private bool _importando;

    // Lo que hace el botón Volver en la pantalla actual; null = salir al comunicador.
    private Action? _atras;

    // Para avisar si se intenta salir con cambios sin guardar.
    private string _guardado;
    private bool _avisadoAlSalir;

    public ParentsPage()
    {
        PictogramLinker.Unir(_tarjetas);
        _guardado = Firma();
        BackgroundColor = Color.FromArgb("#F7F7F7");
        Shell.SetBackButtonBehavior(this, new BackButtonBehavior { Command = new Command(Atras) });
        MostrarCuenta();
    }

    /// <summary>Una multiplicación al azar: nada que recordar, y evita que se entre sin querer.</summary>
    private void MostrarCuenta(string? mensaje = null)
    {
        int a = Random.Shared.Next(3, 10), b = Random.Shared.Next(3, 10);
        Title = T("Solo para adultos");
        _atras = null;
        _estado = new Label
        {
            Text = mensaje ?? "",
            IsVisible = mensaje is not null,
            FontSize = 18,
            TextColor = Color.FromArgb("#B00020"),
            HorizontalTextAlignment = TextAlignment.Center
        };

        var pregunta = CrearTitulo(TF($"¿Cuánto es {a} × {b}?"));
        pregunta.FontSize = 32;
        pregunta.HorizontalTextAlignment = TextAlignment.Center;
        var respuesta = CrearCampo("");
        respuesta.Keyboard = Keyboard.Numeric;
        respuesta.FontSize = 32;
        respuesta.HorizontalTextAlignment = TextAlignment.Center;

        void Comprobar()
        {
            if ((respuesta.Text ?? "").Trim() == (a * b).ToString())
                Entrar();
            else
                MostrarCuenta(T("No es correcto. Prueba con esta otra."));
        }

        var entrar = CrearBoton(T("Entrar"), "#1B5E20");
        entrar.Clicked += (_, _) => Comprobar();
        respuesta.Completed += (_, _) => Comprobar();
        var salir = CrearBoton(T("Volver al comunicador"), "#5F5F5F");
        salir.Clicked += (_, _) => Atras();

        respuesta.TextChanged += (_, _) => ContarSalida();
        ContarSalida();
        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 24,
                Spacing = 16,
                MaximumWidthRequest = 480,
                Children = { pregunta, respuesta, _estado, entrar, salir }
            }
        };
    }

    // Si llega aquí el niño y nadie escribe, se vuelve solo al comunicador.
    internal static int EsperaSalida = 20;
    private CancellationTokenSource? _salida;

    private async void ContarSalida()
    {
        _salida?.Cancel();
        var turno = _salida = new CancellationTokenSource();
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(EsperaSalida), turno.Token);
            Atras();
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async void Entrar()
    {
        _salida?.Cancel();
        ScreenPinning.Soltar(); // Fijada no dejaría abrir la cámara ni Drive.
        MostrarMenu();
        await BuscarCambiosAlEntrarAsync();
    }

    private string Firma()
    {
        PasarCambios();
        return JsonSerializer.Serialize(_tarjetas, PictogramJson.Default.ListPictogram) +
            JsonSerializer.Serialize(_tableros, BoardJson.Default.BoardSettings);
    }

    private async void Atras()
    {
        if (HayTareaEnMarcha())
            return;

        if (_atras is not null)
        {
            _atras();
            return;
        }

        if (!_avisadoAlSalir && Firma() != _guardado)
        {
            _avisadoAlSalir = true;
            MostrarEstado(T("Tienes cambios sin guardar. Pulsa Guardar, o pulsa Salir otra vez para descartarlos."), error: true);
            return;
        }
        await Navigation.PopAsync();
    }

    protected override bool OnBackButtonPressed()
    {
        Atras();
        return true;
    }

    private bool HayTareaEnMarcha()
    {
        if (_finGrabacion is not null)
            MostrarEstado(T("Termina antes la grabación."), error: true);
        else if (_importando)
            MostrarEstado(T("Espera a que termine la tarea en marcha."), error: true);
        else
            return false;
        return true;
    }

    private List<Pictogram> PictosDe(string? nivel) =>
        _tarjetas.Where(t => t.Categoria == nivel).ToList();

    private string NombreDe(string? nivel) =>
        nivel == BoardSettings.InicioCorto ? VersionCorta : _tableros.Buscar(nivel)?.Nombre ?? "";

    /// <summary>Todas las pantallas llevan abajo, siempre a la vista, Volver y Guardar.</summary>
    private void Mostrar(string titulo, Action? atras, View contenido)
    {
        Speech.Callar();
        PasarCambios();
        _editando = null;
        Title = titulo;
        _atras = atras;
        _avisadoAlSalir = false;
        _estado = new Label { IsVisible = false, HorizontalTextAlignment = TextAlignment.Center };

        var volver = CrearBoton(atras is null ? T("Salir") : T("⬅ Volver"), "#5F5F5F");
        volver.Clicked += (_, _) => Atras();
        var guardar = CrearBoton(T("Guardar"), "#1B5E20");
        guardar.Clicked += (_, _) => GuardarCambios();

        var botones = new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) }
        };
        botones.Add(volver, column: 0, row: 0);
        botones.Add(guardar, column: 1, row: 0);

        var pie = new VerticalStackLayout
        {
            Padding = 12,
            Spacing = 8,
            BackgroundColor = Color.FromArgb("#E3E8ED"),
            Children = { _estado }
        };
        if (_quitados.Count > 0)
            pie.Add(CrearBotonRecuperar());
        pie.Add(botones);

        var raiz = new Grid
        {
            RowDefinitions = { new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) }
        };
        raiz.Add(new ScrollView { Content = contenido }, column: 0, row: 0);
        raiz.Add(pie, column: 0, row: 1);
        Content = raiz;
    }

    private void MostrarMenu()
    {
        var lista = NuevaLista();
        var inicio = _tableros.Inicio;

        lista.Add(CrearOpcion("✏️", T("Editar la pantalla principal"), NombreDe(inicio),
            () => MostrarNivel(inicio, MostrarMenu)));
        lista.Add(CrearOpcion("🔎", T("Buscar un picto"), T("Por su palabra, en todas las pantallas"),
            () => MostrarBuscador("", MostrarMenu)));
        lista.Add(CrearOpcion("📌", T("Barra de abajo"), T("Los pictos que están siempre a la vista"), () => MostrarBarra(null)));
        lista.Add(CrearOpcion("📱", VersionCorta, T("Para el móvil: solo lo imprescindible"), () => MostrarCorta(null)));
        lista.Add(CrearOpcion("📂", T("Todas las pantallas"), T("Verlas, cambiarlas y crear otras"), MostrarPantallas));
        lista.Add(CrearOpcion("🆘", T("Me he perdido"), T("Un botón que pide ayuda y enseña vuestros teléfonos"), MostrarPerdido));
        lista.Add(CrearOpcion("⚙️", T("Ajustes"), T("Pantalla de inicio, colores, tamaño e importar"), MostrarAjustes));
        lista.Add(CrearOpcion("☁️", T("Sincronizar con Drive"), ResumenSincronizacion(), MostrarSincronizar));
        lista.Add(CrearOpcion("💾", T("Copia de seguridad"), T("Guardar o restaurar toda la configuración"), MostrarCopias));
        lista.Add(CrearOpcion("❓", T("Manual"), T("Cómo se usa y cómo se cambia cada cosa"), MostrarManual));
        Mostrar(T("Modo padres"), null, lista);
    }

    /// <summary>Hace una tarea larga y, si ha cambiado algo, vuelve a pintar la pantalla.</summary>
    private async Task EjecutarAsync(Func<Action<string>, Task<bool>> tarea, Action<string> avisar, Action alCambiar)
    {
        if (HayTareaEnMarcha())
            return;

        _importando = true;
        _estado.IsVisible = false;
        DeviceDisplay.Current.KeepScreenOn = true;
        var cambiado = false;
        try
        {
            cambiado = await tarea(avisar);
            _guardado = Firma();
        }
        catch (Exception ex)
        {
            avisar(TF($"No se pudo completar: {ex.Message}"));
        }
        finally
        {
            _importando = false;
            DeviceDisplay.Current.KeepScreenOn = false;
        }

        if (!cambiado)
            return;
        alCambiar();
        var faltan = ImagenesQueFaltan();
        if (faltan > 0)
            MostrarEstado(TF($"Hecho, pero faltan {faltan} imágenes. Comprueba internet y descárgalas desde «Ajustes»."), error: true);
        else
            MostrarEstado(T("Hecho y guardado ✓"), error: false);
    }

    /// <summary>Vuelve a leer lo guardado, después de que se haya sustituido.</summary>
    private void Recargar()
    {
        _editando = _nueva = null; // Son de la lista anterior.
        _quitados.Clear();
        _tarjetas.Clear();
        _tarjetas.AddRange(PictogramStore.Cargar());
        PictogramLinker.Unir(_tarjetas);
        _tableros = PictogramStore.CargarTableros();
        _guardado = Firma();
    }

    /// <summary>Guarda y se queda en la misma pantalla. Devuelve false si hay algo que corregir.</summary>
    private bool GuardarCambios()
    {
        if (HayTareaEnMarcha())
            return false;

        if (_tableros.Inicio != BoardSettings.InicioCorto && !PictosDe(_tableros.Inicio).Any(t => t.Visible))
            return Fallo(T("Deja visible al menos un picto en la pantalla principal."));
        if (_tableros.Inicio == BoardSettings.InicioCorto && !_tarjetas.Any(t => _tableros.Corta.Contains(t.Id)))
            return Fallo(T("La versión corta está vacía. Añade algún picto, o elige otra pantalla de inicio en Ajustes."));

        PasarCambios();
        // Los que solo abren un tablero pueden no hablar.
        foreach (var tarjeta in _tarjetas.Where(t => t.Destino is null && string.IsNullOrWhiteSpace(t.TextoVoz)))
            tarjeta.TextoVoz = tarjeta.Palabra;

        try
        {
            PictogramStore.Guardar(_tarjetas, _tableros);
        }
        catch (Exception ex)
        {
            return Fallo(TF($"No se pudo guardar: {ex.Message}"));
        }

        _guardado = Firma();
        _avisadoAlSalir = false;
        _nueva = null;
        _quitados.Clear(); // Al guardar se borran sus fotos: ya no se podría recuperar entero.
        if (!DriveSync.Vinculado)
            MostrarEstado(T("Guardado ✓"), error: false);
        else if (DriveSync.Principal)
            MostrarEstado(T("Guardado ✓ Se subirá a Drive al salir del modo padres."), error: false);
        else
            MostrarEstado(T("Guardado solo aquí. Se sustituirá cuando recibas cambios de Drive."), error: false);
        return true;
    }

    private bool Fallo(string mensaje)
    {
        MostrarEstado(mensaje, error: true);
        return false;
    }

    private void MostrarEstado(string mensaje, bool error)
    {
        _estado.Text = mensaje;
        _estado.TextColor = Color.FromArgb(error ? "#B00020" : "#1B5E20");
        _estado.IsVisible = true;
    }
}

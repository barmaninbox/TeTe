using Microsoft.Maui.Controls.Shapes;

namespace CommIA;

// La ficha de un picto: foto, palabra, voz, color y pantalla que abre.
public partial class ParentsPage
{
    private static readonly TimeSpan DuracionMaxima = TimeSpan.FromSeconds(10);
    private readonly VoiceRecorder _grabadora = new();

    // Tiene valor solo mientras se graba; al completarla, la grabación termina.
    private TaskCompletionSource? _finGrabacion;

    private void MostrarPicto(Pictogram tarjeta, Action atras)
    {
        if (HayTareaEnMarcha())
            return;
        _atras = atras; // El botón de abrir su tablero necesita saber adónde se vuelve.
        var lista = NuevaLista();
        PasarCambios(); // Lo que se estuviera editando, antes de pintar esta ficha.
        lista.Add(CrearEditor(tarjeta));
        Mostrar(T("Editar picto"), atras, lista);
        _editando = tarjeta;
    }

    private Border CrearEditor(Pictogram tarjeta)
    {
        var foto = new Image { HeightRequest = 140, Aspect = Aspect.AspectFit };
        var emoji = new Label { Text = tarjeta.Emoji, FontSize = 64, HorizontalOptions = LayoutOptions.Center };
        var hacer = CrearBoton(T("📷 Hacer foto"), "#1F4E79");
        var elegir = CrearBoton(T("Elegir foto"), "#1F4E79");
        var deArasaac = CrearBoton(T("Buscar en ARASAAC"), "#1F4E79");
        var fondo = CrearBoton(T("Quitar fondo"), "#1F4E79");
        var avisoFoto = new Label { TextColor = Color.FromArgb("#1A1A1A"), IsVisible = false };
        var recuperar = CrearBoton(T("↩ Recuperar la foto anterior"), "#1F4E79");
        var (repetido, actualizarRepetido) = CrearAvisoRepetido(tarjeta);

        void Actualizar()
        {
            var hayFoto = tarjeta.Foto is not null;
            foto.Source = hayFoto ? ImageSource.FromFile(PictogramStore.RutaFoto(tarjeta.Foto!)) : null;
            foto.IsVisible = hayFoto;
            fondo.IsVisible = hayFoto;
            fondo.Text = tarjeta.FotoOriginal is null ? T("Quitar fondo") : T("Volver a la foto completa");
            emoji.IsVisible = !hayFoto;
            recuperar.IsVisible = tarjeta.FotoAnterior is not null &&
                File.Exists(PictogramStore.RutaFoto(tarjeta.FotoAnterior));
        }

        void Ocupado(bool ocupado) =>
            hacer.IsEnabled = elegir.IsEnabled = deArasaac.IsEnabled = fondo.IsEnabled = recuperar.IsEnabled = !ocupado;

        void Recordar() => RecordarFoto(tarjeta);

        void Avisar(string? texto)
        {
            avisoFoto.Text = texto ?? "";
            avisoFoto.IsVisible = texto is not null;
        }

        async Task RecortarAsync()
        {
            if (tarjeta.Foto is null)
                return;

            Avisar(T("Quitando el fondo…"));
            try
            {
                var original = tarjeta.Foto;
                var recortada = await BackgroundRemover.RecortarAsync(original);
                if (recortada is null)
                {
                    Avisar(T("No distingo bien el objeto. Se queda la foto completa."));
                    return;
                }
                tarjeta.FotoOriginal = original;
                tarjeta.Foto = recortada;
                Avisar(null);
                Actualizar();
            }
            catch (Exception ex)
            {
                Avisar(TF($"No se pudo quitar el fondo: {ex.Message}"));
            }
        }

        async Task PonerFotoAsync(Func<Task<FileResult?>> obtener, bool deCamara)
        {
            Avisar(null);
            Ocupado(true);
            try
            {
                var archivo = await obtener();
                if (archivo is null)
                    return;

                var nueva = await PictogramStore.CopiarFotoAsync(archivo);
                Recordar();
                tarjeta.Foto = nueva;
                tarjeta.FotoOriginal = null;
                Actualizar();

                if (deCamara)
                {
                    BorrarTemporal(archivo.FullPath);
                    await RecortarAsync();
                }
            }
            catch (PermissionException)
            {
                Avisar(T("TeTe necesita permiso para usar la cámara. Puedes darlo en los ajustes de Android."));
            }
            catch (FeatureNotSupportedException)
            {
                Avisar(T("No se encuentra ninguna cámara en este dispositivo."));
            }
            catch (Exception ex)
            {
                Avisar(TF($"No se pudo usar la foto: {ex.Message}"));
            }
            finally
            {
                Ocupado(false);
            }
        }

        hacer.Clicked += async (_, _) =>
        {
            if (_finGrabacion is null)
                await PonerFotoAsync(() => MediaPicker.Default.CapturePhotoAsync(), deCamara: true);
        };
#pragma warning disable CS0618 // Funciona en todas las versiones actuales de MAUI.
        elegir.Clicked += async (_, _) =>
            await PonerFotoAsync(() => MediaPicker.Default.PickPhotoAsync(), deCamara: false);
#pragma warning restore CS0618

        deArasaac.Clicked += (_, _) =>
        {
            if (HayTareaEnMarcha())
                return;
            var volver = _atras ?? MostrarMenu;
            void Ficha() => MostrarPicto(tarjeta, volver);
            MostrarArasaac(tarjeta.Palabra, Ficha, (archivo, picto) =>
            {
                Recordar();
                tarjeta.Foto = archivo;
                tarjeta.FotoOriginal = null;
                if (string.IsNullOrWhiteSpace(tarjeta.Palabra))
                    tarjeta.Palabra = tarjeta.TextoVoz = picto.Palabra; // Un picto nuevo ya sale con nombre.
                Ficha();
                MostrarEstado(T("Dibujo puesto. Pulsa Guardar."), error: false);
            });
        };

        // Se intercambian, así que también se puede deshacer la recuperación.
        recuperar.Clicked += (_, _) =>
        {
            (tarjeta.Foto, tarjeta.FotoAnterior) = (tarjeta.FotoAnterior, tarjeta.Foto);
            (tarjeta.FotoOriginal, tarjeta.FotoAnteriorOriginal) = (tarjeta.FotoAnteriorOriginal, tarjeta.FotoOriginal);
            Avisar(null);
            Actualizar();
        };

        fondo.Clicked += async (_, _) =>
        {
            if (tarjeta.FotoOriginal is not null)
            {
                tarjeta.Foto = tarjeta.FotoOriginal;
                tarjeta.FotoOriginal = null;
                Avisar(null);
                Actualizar();
                return;
            }

            Ocupado(true);
            await RecortarAsync();
            Ocupado(false);
        };

        var palabra = CrearCampo(tarjeta.Palabra);
        var voz = CrearCampo(tarjeta.TextoVoz);
        var titulo = CrearTitulo("");
        void PonerTitulo() => titulo.Text = TF($"{tarjeta.Emoji}  Mostrar ") +
            (string.IsNullOrWhiteSpace(tarjeta.Palabra) ? T("(sin palabra)") : tarjeta.Palabra.ToUpperInvariant());

        palabra.TextChanged += (_, e) =>
        {
            // Si la voz decía lo mismo que la palabra, cambia con ella.
            var anterior = tarjeta.Palabra;
            tarjeta.Palabra = e.NewTextValue ?? "";
            if (tarjeta.TextoVoz == anterior)
                voz.Text = tarjeta.Palabra;
            PonerTitulo();
            actualizarRepetido();
        };
        voz.TextChanged += (_, e) => tarjeta.TextoVoz = e.NewTextValue ?? "";

        var probar = CrearBoton(T("Escuchar"), "#1F4E79");
        probar.Clicked += async (_, _) =>
        {
            if (_finGrabacion is null)
                await Speech.DecirAsync(tarjeta);
        };

        var grabar = CrearBoton(T("Grabar mi voz"), "#B00020");
        var borrar = CrearBoton(T("Borrar grabación"), "#5F5F5F");
        var recuperarVoz = CrearBoton(T("↩ Recuperar la grabación anterior"), "#1F4E79");
        void ActualizarVoz()
        {
            borrar.IsVisible = tarjeta.Grabacion is not null;
            recuperarVoz.IsVisible = tarjeta.GrabacionAnterior is not null &&
                File.Exists(PictogramStore.RutaFoto(tarjeta.GrabacionAnterior));
        }

        ActualizarVoz();
        var avisoVoz = new Label { TextColor = Color.FromArgb("#1A1A1A"), IsVisible = false };

        grabar.Clicked += async (_, _) => await GrabarAsync(tarjeta, grabar, ActualizarVoz, avisoVoz);
        ConConfirmacion(borrar, T("Pulsa otra vez para borrarla"), () =>
        {
            Speech.Callar();
            tarjeta.GrabacionAnterior = tarjeta.Grabacion;
            tarjeta.Grabacion = null;
            avisoVoz.IsVisible = false;
            ActualizarVoz();
            return Task.CompletedTask;
        });
        recuperarVoz.Clicked += (_, _) =>
        {
            if (_finGrabacion is not null)
                return;
            Speech.Callar();
            (tarjeta.Grabacion, tarjeta.GrabacionAnterior) = (tarjeta.GrabacionAnterior, tarjeta.Grabacion);
            avisoVoz.IsVisible = false;
            ActualizarVoz();
        };

        // Con el ancho fijo: si una traducción no cabe en una línea, usa dos.
        var origenes = new Grid
        {
            ColumnSpacing = 8,
            RowSpacing = 8,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto) }
        };
        origenes.Add(hacer, column: 0, row: 0);
        origenes.Add(elegir, column: 1, row: 0);
        origenes.Add(deArasaac, column: 0, row: 1);
        Grid.SetColumnSpan(deArasaac, 2);
        foreach (var boton in new[] { hacer, elegir, deArasaac })
        {
            boton.FontSize = 13;
            boton.Padding = new Thickness(6, 10);
            boton.LineBreakMode = LineBreakMode.WordWrap;
        }

        var contenido = new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                emoji, foto, origenes, fondo, recuperar, avisoFoto, CrearBotonQuitar(tarjeta),
                CrearTitulo(T("Lo que dice la voz")), voz,
                CrearFila(probar, grabar, borrar, recuperarVoz), avisoVoz
            }
        };

        // En uno nuevo la palabra va lo primero, para saber cuanto antes si ya existe.
        var zonaPalabra = new VerticalStackLayout
        {
            Spacing = 8,
            Children = { CrearTitulo(T("Palabra que se ve")), palabra, repetido }
        };
        contenido.Insert(tarjeta == _nueva ? 0 : contenido.IndexOf(foto) + 6, zonaPalabra);
        actualizarRepetido();
        if (CrearAvisoCompartido(tarjeta) is { } compartido)
            contenido.Insert(0, compartido);

        var mostrar = new Switch { IsToggled = tarjeta.Visible, VerticalOptions = LayoutOptions.Center };
        SemanticProperties.SetDescription(mostrar, T("Mostrar este picto"));
        mostrar.Toggled += (_, e) => tarjeta.Visible = e.Value;

        PonerTitulo();
        titulo.FontSize = 18;
        titulo.VerticalOptions = LayoutOptions.Center;

        var editor = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 20 },
            Stroke = new SolidColorBrush(Color.FromArgb("#BBBBBB")),
            BackgroundColor = Color.FromArgb(Palette.Aplicar(tarjeta.Color, _tableros.Intensidad)),
            Padding = 16,
            Content = new VerticalStackLayout
            {
                Spacing = 8,
                Children =
                {
                    CrearFilaInterruptor(mostrar, titulo),
                    contenido
                }
            }
        };

        contenido.Add(CrearTitulo(T("Color de la tarjeta")));
        contenido.Add(CrearPaleta(tarjeta, editor));
        contenido.Add(CrearInterruptor(T("Poner en la barra de abajo"), _tarjetas.Any(t => t.Comun == tarjeta.Comun && _tableros.Barra.Contains(t.Id)), activo =>
        {
            _tableros.Barra.RemoveAll(id => _tarjetas.Any(t => t.Id == id && t.Comun == tarjeta.Comun));
            if (!activo)
                return;
            if (_tableros.Barra.Count >= BoardSettings.MaximoBarra)
                MostrarEstado(TF($"La barra ya tiene {BoardSettings.MaximoBarra} pictos. Quita alguno antes, desde «Barra de abajo»."), error: true);
            else
                _tableros.Barra.Add(tarjeta.Id);
        }));
        contenido.Add(CrearInterruptor(T("Destacar con un borde rojo grueso"), tarjeta.Destacada,
            activo => tarjeta.Destacada = activo));

        if (_tableros.Buscar(tarjeta.Categoria) is not null && tarjeta.Destino is not (Pictogram.IrACasa or Pictogram.IrAtras))
            AgregarSelectorDestino(tarjeta, contenido);

        Actualizar();
        return editor;
    }

    /// <summary>Se recuerda la foto que se va a cambiar.</summary>
    private static void RecordarFoto(Pictogram tarjeta)
    {
        if (tarjeta.Foto is null)
            return;
        tarjeta.FotoAnterior = tarjeta.Foto;
        tarjeta.FotoAnteriorOriginal = tarjeta.FotoOriginal;
    }

    // La copia que deja la cámara ya no hace falta: la foto está guardada en TeTe.
    private static void BorrarTemporal(string ruta)
    {
        try { File.Delete(ruta); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"No se pudo borrar: {ex.Message}"); }
    }

    private Button CrearBotonAbrir(Board tablero)
    {
        var abrir = CrearBoton(TF($"📂 Abrir y editar el tablero {tablero.Nombre.ToUpperInvariant()}"), "#1F4E79");
        // Al volver se pasa por la pantalla desde la que se abrió este picto.
        abrir.Clicked += (_, _) => MostrarNivel(tablero.Id, _atras ?? MostrarMenu);
        return abrir;
    }

    private async Task GrabarAsync(Pictogram tarjeta, Button grabar, Action actualizar, Label aviso)
    {
        void Avisar(string texto)
        {
            aviso.Text = texto;
            aviso.IsVisible = true;
        }

        // Segundo toque: termina la grabación en marcha.
        if (_finGrabacion is not null)
        {
            _finGrabacion.TrySetResult();
            return;
        }

        var fin = new TaskCompletionSource();
        _finGrabacion = fin;
        grabar.IsEnabled = false;
        try
        {
            Speech.Callar();
            if (await Permissions.RequestAsync<Permissions.Microphone>() != PermissionStatus.Granted)
            {
                Avisar(T("TeTe necesita permiso para usar el micrófono. Puedes darlo en los ajustes de Android."));
                return;
            }

            await _grabadora.EmpezarAsync();
            grabar.Text = T("■ Parar");
            grabar.IsEnabled = true;
            Avisar(T("Grabando… Habla ahora (máximo 10 segundos)."));

            await Task.WhenAny(fin.Task, Task.Delay(DuracionMaxima));
            grabar.IsEnabled = false;

            var nombre = await _grabadora.PararAsync();
            if (nombre is null)
            {
                Avisar(T("No se ha grabado nada. Inténtalo otra vez."));
                return;
            }

            if (tarjeta.Grabacion is not null)
                tarjeta.GrabacionAnterior = tarjeta.Grabacion;
            tarjeta.Grabacion = nombre;
            actualizar();
            Avisar(T("Grabado. Pulsa Escuchar para comprobarlo."));
        }
        catch (Exception ex)
        {
            Avisar(TF($"No se pudo grabar: {ex.Message}"));
        }
        finally
        {
            _finGrabacion = null;
            grabar.Text = T("Grabar mi voz");
            grabar.IsEnabled = true;
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _salida?.Cancel();
        _finGrabacion?.TrySetResult(); // Nunca se sigue grabando fuera de esta pantalla.
        Speech.Callar();
    }
}

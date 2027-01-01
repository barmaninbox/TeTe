namespace CommIA;

// Los ajustes, e importar y exportar tableros.
public partial class ParentsPage
{
    /// <summary>Qué pantalla se abre al empezar, e importar de AsTeRICS Grid.</summary>
    private void MostrarAjustes()
    {
        var lista = NuevaLista();
        var aviso = new Label { TextColor = Color.FromArgb("#1A1A1A"), IsVisible = false };
        void Avisar(string texto)
        {
            aviso.Text = texto;
            aviso.IsVisible = true;
        }

        var hayTableros = _tableros.Lista.Count > 0;
        var opciones = new List<string?> { BoardSettings.InicioCorto };
        opciones.AddRange(_tableros.Lista.OrderBy(t => t.Nombre, StringComparer.CurrentCultureIgnoreCase).Select(t => (string?)t.Id));
        var selector = new Picker { TextColor = Color.FromArgb("#1A1A1A"), BackgroundColor = Colors.White, FontSize = 18 };
        foreach (var opcion in opciones)
            selector.Items.Add(NombreDe(opcion));
        selector.SelectedIndex = Math.Max(0, opciones.IndexOf(_tableros.Inicio));
        selector.SelectedIndexChanged += (_, _) =>
        {
            var pierden = CambiarInicio(opciones[Math.Max(0, selector.SelectedIndex)]);
            if (pierden != "")
                MostrarEstado(pierden, error: true);
        };
        lista.Add(CrearTitulo(T("Pantalla que se abre al empezar")));
        lista.Add(selector);

        var ampliar = CrearBoton(T("Ampliar los dibujos"), "#1F4E79");
        ampliar.Clicked += async (_, _) =>
        {
            Avisar(T("Quitando los márgenes vacíos… Puede tardar un poco."));
            await EjecutarAsync(AmpliarAsync, Avisar, MostrarAjustes);
        };
        if (hayTableros)
        {
            var colores = new Picker { TextColor = Color.FromArgb("#1A1A1A"), BackgroundColor = Colors.White, FontSize = 18 };
            foreach (var nombre in Palette.Nombres)
                colores.Items.Add(nombre);
            colores.SelectedIndex = Math.Clamp(_tableros.Intensidad, 0, Palette.Nombres.Length - 1);
            colores.SelectedIndexChanged += (_, _) => _tableros.Intensidad = Math.Max(0, colores.SelectedIndex);
            lista.Add(CrearTitulo(T("Colores de los tableros")));
            lista.Add(colores);
        }

        lista.Add(CrearTitulo(T("Tamaño de los pictos")));
        lista.Add(ampliar);
        if (hayTableros)
        {
            lista.Add(CrearInterruptor(T("En el móvil, repartir los tableros en páginas"), !_tableros.SinPaginas,
                activo => _tableros.SinPaginas = !activo));
        }
        lista.Add(CrearInterruptor(T("Al tocar un picto en otra pantalla, volver sola a la principal"), _tableros.VolverSolo,
            activo => _tableros.VolverSolo = activo));
        lista.Add(CrearInterruptor(T("Ver el picto en grande al tocarlo"), _tableros.VerEnGrande,
            activo => _tableros.VerEnGrande = activo));

        // En los dos idiomas, para poder volver si se cambia sin querer.
        lista.Add(CrearTitulo("🌐 Idioma de la app · App language"));
        lista.Add(CrearSelectorIdioma(Localization.DeLaApp, Localization.App, codigo =>
        {
            Localization.App = codigo;
            Dispatcher.Dispatch(MostrarAjustes);
        }));
        lista.Add(CrearTitulo(T("Idioma en que habla")));
        lista.Add(CrearSelectorIdioma(Localization.Lenguas.Select(l => l.Codigo).ToArray(), Localization.Habla, codigo =>
        {
            _tableros.IdiomaVoz = codigo;
            Localization.Habla = codigo; // Ya se puede probar; si se sale sin guardar, vuelve al de antes.
        }));
        lista.Add(new Label
        {
            Text = T("Cambia la voz y el idioma en que se busca en ARASAAC. Las palabras de los pictos no se traducen."),
            TextColor = Color.FromArgb("#555555")
        });

        lista.Add(CrearTitulo(T("Este dispositivo")));
        var voz = CrearBoton(T("🗣️ Elegir la voz, la velocidad y el tono"), "#1F4E79");
        voz.Clicked += (_, _) => MostrarVoces();
        lista.Add(voz);
        lista.Add(CrearTitulo(T("Volumen al hablar")));
        lista.Add(CrearSelectorVolumen());
        lista.Add(CrearInterruptor(T("Barra de frase: juntar pictos y oírlos seguidos"), DeviceOptions.VerFrase,
            activo => DeviceOptions.VerFrase = activo));
        lista.Add(CrearInterruptor(T("En la barra de frase, botón para enviarla por WhatsApp u otra app"), DeviceOptions.EnviarFrase,
            activo => DeviceOptions.EnviarFrase = activo));
        lista.Add(CrearInterruptor(T("En el móvil, pasar de página arrastrando a los lados"), DeviceOptions.Deslizar,
            activo => DeviceOptions.Deslizar = activo));
        lista.Add(CrearInterruptor(T("Fijar TeTe para que no se salga de ella"), ScreenPinning.Activada,
            activo => ScreenPinning.Activada = activo));

        var importar = CrearBoton(T("Importar pantallas"), "#1F4E79");
        importar.Clicked += (_, _) => MostrarImportar();
        lista.Add(CrearTitulo(T("Tableros de AsTeRICS Grid")));
        lista.Add(importar);

        var exportar = CrearBoton(T("Exportar a Descargas"), "#1F4E79");
        exportar.Clicked += async (_, _) => await EjecutarAsync(avisar => ExportarAsync(avisar, enviar: false), Avisar, MostrarAjustes);
        var enviar = CrearBoton(T("Exportar y enviar"), "#1F4E79");
        enviar.Clicked += async (_, _) => await EjecutarAsync(avisar => ExportarAsync(avisar, enviar: true), Avisar, MostrarAjustes);
        lista.Add(CrearFila(exportar, enviar));

        var faltan = ImagenesQueFaltan();
        if (faltan > 0)
        {
            var descargar = CrearBoton(TF($"Descargar las imágenes que faltan ({faltan})"), "#1F4E79");
            descargar.Clicked += async (_, _) => await EjecutarAsync(DescargarAsync, Avisar, MostrarAjustes);
            lista.Add(descargar);
        }
        lista.Add(aviso);

        lista.Add(new Label
        {
            Text = T("TeTe es gratuita para usos no comerciales. Pueden usarla familias, logopedas, asociaciones, colegios y hospitales. No se permite venderla.\n\n") +
                T("Pictogramas de ARASAAC (arasaac.org). Autor: Sergio Palao. Propiedad del Gobierno de Aragón. Licencia CC BY-NC-SA.\n\n") +
                T("Quitar el fondo de las fotos: U²-Net, de Xuebin Qin y otros. Licencia Apache 2.0."),
            FontSize = 12,
            TextColor = Color.FromArgb("#555555")
        });
        Mostrar(T("Ajustes"), MostrarMenu, lista);
    }

    private View CrearSelectorVolumen()
    {
        var selector = new Picker { TextColor = Color.FromArgb("#1A1A1A"), BackgroundColor = Colors.White, FontSize = 18 };
        foreach (var nombre in new[] { T("El que tenga el dispositivo"), T("Siempre al máximo"), T("Según el ruido que haya") })
            selector.Items.Add(nombre);
        selector.SelectedIndex = Math.Clamp(SpeechVolume.Modo, 0, 2);
        selector.SelectedIndexChanged += async (_, _) =>
        {
            var modo = selector.SelectedIndex;
            if (modo < 0 || modo == SpeechVolume.Modo)
                return;
            if (modo == SpeechVolume.SegunRuido &&
                await Permissions.RequestAsync<Permissions.Microphone>() != PermissionStatus.Granted)
            {
                selector.SelectedIndex = SpeechVolume.Modo;
                MostrarEstado(T("TeTe necesita permiso para usar el micrófono. Puedes darlo en los ajustes de Android."), error: true);
                return;
            }
            SpeechVolume.Modo = modo;
        };

        var probar = CrearBoton(T("Probar el volumen"), "#1F4E79");
        probar.Clicked += async (_, _) =>
        {
            if (HayTareaEnMarcha())
                return;
            probar.IsEnabled = false;
            try
            {
                MostrarEstado(await SpeechVolume.ProbarAsync(FraseDePrueba), error: false);
            }
            finally
            {
                probar.IsEnabled = true;
            }
        };

        return new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                selector,
                probar,
                new Label
                {
                    Text = T("Para el ruido se usa el micrófono unos instantes cada pocos segundos. No se graba nada. Al salir, el volumen vuelve al que había, y con auriculares no se cambia."),
                    TextColor = Color.FromArgb("#555555")
                }
            }
        };
    }

    private static Picker CrearSelectorIdioma(string[] codigos, string actual, Action<string> alElegir)
    {
        var selector = new Picker { TextColor = Color.FromArgb("#1A1A1A"), BackgroundColor = Colors.White, FontSize = 18 };
        foreach (var codigo in codigos)
            selector.Items.Add(Localization.Lenguas.First(l => l.Codigo == codigo).Nombre);
        selector.SelectedIndex = Array.IndexOf(codigos, actual);
        selector.SelectedIndexChanged += (_, _) =>
        {
            if (selector.SelectedIndex >= 0)
                alElegir(codigos[selector.SelectedIndex]);
        };
        return selector;
    }

    private int ImagenesQueFaltan() => _tarjetas.Count(t => t.Foto is null && t.FotoUrl is not null);

    private async Task<bool> ExportarAsync(Action<string> avisar, bool enviar)
    {
        avisar(T("Preparando el archivo para AsTeRICS Grid…"));
        PictogramStore.Guardar(_tarjetas, _tableros); // Incluye los últimos cambios.
        var (ruta, tableros) = await AstericsExporter.CrearAsync(_tarjetas, _tableros);
        if (enviar)
        {
            await Share.Default.RequestAsync(new ShareFileRequest { Title = T("Tableros para AsTeRICS Grid"), File = new ShareFile(ruta) });
            avisar(TF($"Archivo preparado, con {tableros} tableros."));
        }
        else
        {
            avisar(await Backup.LlevarADescargasAsync(ruta, "application/octet-stream")
                ? TF($"Guardado en Descargas, carpeta TeTe: {Path.GetFileName(ruta)}, con {tableros} tableros.")
                : T("Este dispositivo no permite guardar en Descargas. Usa «Exportar y enviar»."));
        }
        return false;
    }

    private async Task<bool> AmpliarAsync(Action<string> avisar)
    {
        var ampliados = await MarginTrimmer.AjustarAsync(_tarjetas, new Progress<string>(_ => { }));
        PictogramStore.Guardar(_tarjetas, _tableros);
        avisar(ampliados == 0 ? T("Los dibujos ya estaban ajustados.") : TF($"Dibujos ampliados: {ampliados}."));
        return false;
    }

    private async Task<bool> DescargarAsync(Action<string> avisar)
    {
        await AstericsImporter.DescargarImagenesAsync(_tarjetas, new Progress<string>(avisar));
        await MarginTrimmer.AjustarAsync(_tarjetas, new Progress<string>(avisar));
        PictogramStore.Guardar(_tarjetas, _tableros);
        return true;
    }
}

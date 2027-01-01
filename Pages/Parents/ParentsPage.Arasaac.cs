using Microsoft.Maui.Controls.Shapes;

namespace CommIA;

// Buscar un dibujo en el catálogo de ARASAAC, en internet.
public partial class ParentsPage
{
    private void MostrarArasaac(string palabra, Action atras, Action<string, ArasaacClient.Picto> alElegir)
    {
        var campo = CrearCampo(palabra);
        campo.Placeholder = T("Escribe una palabra");
        var buscar = CrearBoton(T("🔎 Buscar"), "#1F4E79");
        var aviso = CrearTitulo("");
        var resultados = new Grid { ColumnSpacing = 8, RowSpacing = 8 };
        CancellationTokenSource? enCurso = null;

        async Task BuscarAsync()
        {
            var texto = (campo.Text ?? "").Trim();
            if (texto == "" || _importando)
                return;

            enCurso?.Cancel(); // Solo cuenta la última búsqueda.
            var turno = enCurso = new CancellationTokenSource();
            resultados.Children.Clear();
            aviso.Text = T("Buscando…");
            try
            {
                var pictos = await ArasaacClient.BuscarAsync(texto, turno.Token);
                if (turno.IsCancellationRequested)
                    return;
                aviso.Text = pictos.Count == 0
                    ? T("No hay ninguno. Prueba con una palabra más sencilla, como «perro» en vez de «perro marrón».")
                    : T("Toca el dibujo que quieras.");
                Pintar(pictos);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                if (!turno.IsCancellationRequested)
                    aviso.Text = TF($"No se pudo buscar: {ex.Message}");
            }
        }

        void Pintar(List<ArasaacClient.Picto> pictos)
        {
            var columnas = Math.Clamp((int)((Width - 32) / 130), 2, 7);
            resultados.ColumnDefinitions.Clear();
            resultados.RowDefinitions.Clear();
            for (var i = 0; i < columnas; i++)
                resultados.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            for (var i = 0; i < pictos.Count; i += columnas)
                resultados.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            for (var i = 0; i < pictos.Count; i++)
            {
                var picto = pictos[i];
                var vista = CrearResultado(picto);
                AlTocar(vista, async () => await ElegirAsync(picto));
                resultados.Add(vista, column: i % columnas, row: i / columnas);
            }
        }

        async Task ElegirAsync(ArasaacClient.Picto picto)
        {
            if (HayTareaEnMarcha())
                return;
            string archivo;
            _importando = true; // Mientras se descarga no se puede cambiar de pantalla.
            aviso.Text = T("Descargando el dibujo…");
            try
            {
                // Se le quitan los márgenes vacíos, como a los dibujos importados.
                var temporal = new Pictogram { Foto = await ArasaacClient.DescargarAsync(picto) };
                await MarginTrimmer.AjustarAsync(new List<Pictogram> { temporal }, new Progress<string>(_ => { }));
                archivo = temporal.Foto;
            }
            catch (Exception ex)
            {
                aviso.Text = TF($"No se pudo usar: {ex.Message}");
                return;
            }
            finally
            {
                _importando = false;
            }
            alElegir(archivo, picto);
        }

        buscar.Clicked += async (_, _) => await BuscarAsync();
        campo.Completed += async (_, _) => await BuscarAsync();

        var lista = NuevaLista();
        lista.Add(campo);
        lista.Add(buscar);
        lista.Add(aviso);
        lista.Add(resultados);
        lista.Add(new Label
        {
            Text = T("Pictogramas de ARASAAC (arasaac.org). Autor: Sergio Palao. Propiedad del Gobierno de Aragón. Licencia CC BY-NC-SA."),
            FontSize = 12,
            TextColor = Color.FromArgb("#555555")
        });
        Mostrar(T("Buscar en ARASAAC"), atras, lista);
        _ = BuscarAsync();
    }

    private static Border CrearResultado(ArasaacClient.Picto picto)
    {
        var vista = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            StrokeThickness = 1,
            Stroke = new SolidColorBrush(Color.FromArgb("#333333")),
            BackgroundColor = Colors.White,
            Padding = 6,
            Content = new VerticalStackLayout
            {
                Children =
                {
                    new Image { Source = ImageSource.FromUri(new Uri(picto.Imagen)), HeightRequest = 100, Aspect = Aspect.AspectFit },
                    new Label { Text = picto.Palabra, FontSize = 13, TextColor = Color.FromArgb("#1A1A1A"), HorizontalTextAlignment = TextAlignment.Center }
                }
            }
        };
        SemanticProperties.SetDescription(vista, picto.Palabra);
        return vista;
    }
}

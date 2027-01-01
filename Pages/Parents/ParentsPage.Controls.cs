using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;

namespace CommIA;

// Botones, títulos y demás piezas con las que se montan las pantallas del modo padres.
public partial class ParentsPage
{
    private static VerticalStackLayout NuevaLista() => new() { Padding = 16, Spacing = 16 };

    private static Border CrearOpcion(string icono, string titulo, string detalle, Action accion)
    {
        var texto = CrearTitulo(titulo);
        texto.FontSize = 20;
        var fila = new Grid
        {
            ColumnSpacing = 16,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
        };
        fila.Add(new Label { Text = icono, FontSize = 32, VerticalOptions = LayoutOptions.Center }, column: 0, row: 0);
        fila.Add(new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            Children = { texto, new Label { Text = detalle, FontSize = 14, TextColor = Color.FromArgb("#555555") } }
        }, column: 1, row: 0);

        var borde = new Border
        {
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 16 },
            Stroke = new SolidColorBrush(Color.FromArgb("#BBBBBB")),
            BackgroundColor = Colors.White,
            Padding = 16,
            Content = fila
        };
        SemanticProperties.SetDescription(borde, $"{titulo}. {detalle}");
        AlTocar(borde, accion);
        return borde;
    }

    /// <summary>Con pregunta, hacen falta dos toques; sin ella, basta uno.</summary>
    private void ConConfirmacion(Button boton, string? pregunta, Func<Task> accion)
    {
        var confirmado = pregunta is null;
        var (texto, color) = (boton.Text, boton.BackgroundColor);

        void Restablecer()
        {
            confirmado = false;
            boton.Text = texto;
            boton.BackgroundColor = color;
        }

        boton.Clicked += async (_, _) =>
        {
            if (HayTareaEnMarcha())
                return;
            if (!confirmado)
            {
                confirmado = true;
                boton.Text = pregunta ?? "";
                boton.BackgroundColor = Color.FromArgb("#B00020");

                // Si no se confirma pronto, vuelve a como estaba: un toque posterior no debe borrar nada.
                await Task.Delay(6000);
                if (confirmado)
                    Restablecer();
                return;
            }
            if (pregunta is not null)
                Restablecer();
            await accion();
        };
    }

    private static Button CrearBoton(string texto, string color) => new()
    {
        Text = texto,
        BackgroundColor = Color.FromArgb(color),
        TextColor = Colors.White
    };

    private static Label CrearTitulo(string texto) => new()
    {
        Text = texto,
        FontAttributes = FontAttributes.Bold,
        TextColor = Color.FromArgb("#1A1A1A")
    };

    private static Entry CrearCampo(string texto) => new()
    {
        Text = texto,
        FontSize = 18,
        TextColor = Color.FromArgb("#1A1A1A"),
        BackgroundColor = Colors.White
    };

    private static string Enumerar(List<string> nombres)
    {
        const int maximo = 4;
        return nombres.Count > maximo
            ? TF($"{string.Join(", ", nombres.Take(maximo))} y {nombres.Count - maximo} más")
            : string.Join(" y ", new[] { string.Join(", ", nombres.SkipLast(1)), nombres.LastOrDefault() ?? "" }.Where(n => n != ""));
    }

    /// <summary>Botones en fila; si no caben, pasan a la línea siguiente.</summary>
    private static FlexLayout CrearFila(params Button[] botones)
    {
        var fila = new FlexLayout { Wrap = FlexWrap.Wrap };
        foreach (var boton in botones)
        {
            boton.Margin = 4;
            FlexLayout.SetGrow(boton, 1); // Con el ancho justo, Android a veces corta el texto.
            fila.Add(boton);
        }
        return fila;
    }

    private int ColumnasComodas() => Math.Clamp((int)((Width - 32) / 150), 2, 8);

    private static Grid CrearInterruptor(string texto, bool activo, Action<bool> alCambiar)
    {
        var interruptor = new Switch { IsToggled = activo, VerticalOptions = LayoutOptions.Center };
        SemanticProperties.SetDescription(interruptor, texto);
        interruptor.Toggled += (_, e) => alCambiar(e.Value);
        var titulo = CrearTitulo(texto);
        titulo.VerticalOptions = LayoutOptions.Center;
        return CrearFilaInterruptor(interruptor, titulo);
    }

    /// <summary>El texto pasa a otra línea si no cabe al lado del interruptor.</summary>
    private static Grid CrearFilaInterruptor(Switch interruptor, Label titulo)
    {
        var fila = new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
        };
        fila.Add(interruptor, column: 0, row: 0);
        fila.Add(titulo, column: 1, row: 0);
        return fila;
    }

    private void PintarMiniaturas(Grid grid, List<Pictogram> pictos, int columnas, double alto,
        Pictogram? elegida, Action<Pictogram> alTocar, Func<Pictogram, string>? detalle = null)
    {
        grid.Children.Clear();
        grid.ColumnSpacing = 10;
        grid.RowSpacing = 10;
        grid.ColumnDefinitions.Clear();
        grid.RowDefinitions.Clear();
        for (var i = 0; i < columnas; i++)
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (var i = 0; i < pictos.Count; i += columnas)
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        for (var i = 0; i < pictos.Count; i++)
        {
            var picto = pictos[i];
            View vista = CrearMiniatura(picto, alto, picto == elegida);
            if (detalle is not null)
            {
                vista = new VerticalStackLayout
                {
                    Children =
                    {
                        vista,
                        new Label
                        {
                            Text = detalle(picto),
                            FontSize = 12,
                            TextColor = Color.FromArgb("#555555"),
                            HorizontalTextAlignment = TextAlignment.Center
                        }
                    }
                };
            }
            AlTocar(vista, () => alTocar(picto));
            grid.Add(vista, column: i % columnas, row: i / columnas);
        }
    }

    private static void AlTocar(View vista, Action accion)
    {
        var toque = new TapGestureRecognizer();
        toque.Tapped += (_, _) => accion();
        vista.GestureRecognizers.Add(toque);
    }

    private static Border CrearHueco()
    {
        var borde = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            StrokeThickness = 1,
            Stroke = new SolidColorBrush(Color.FromArgb("#BBBBBB")),
            BackgroundColor = Colors.White,
            Content = new Label
            {
                Text = "＋",
                FontSize = 20,
                TextColor = Color.FromArgb("#777777"),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };
        SemanticProperties.SetDescription(borde, T("Añadir picto aquí"));
        return borde;
    }

    private Border CrearMiniatura(Pictogram tarjeta, double alto, bool elegida, bool llenarCelda = false, double ancho = 0)
    {
        var color = Palette.Aplicar(tarjeta.Color, _tableros.Intensidad);
        View dibujo = tarjeta.Foto is not null
            ? new Image
            {
                Source = ImageSource.FromFile(PictogramStore.RutaFoto(tarjeta.Foto)),
                Aspect = Aspect.AspectFit
            }
            : new Label
            {
                Text = tarjeta.Emoji,
                FontSize = alto * 0.35,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };

        var palabra = CrearTitulo(tarjeta.Palabra.ToUpperInvariant());
        palabra.FontSize = llenarCelda ? Math.Clamp(alto * 0.12, 8, 14) : 16;
        palabra.TextColor = MainPage.ColorDeLetra(color);
        palabra.HorizontalTextAlignment = TextAlignment.Center;

        // La palabra más larga tiene que caber sin partirse.
        var masLarga = palabra.Text.Split(' ').Max(p => p.Length);
        if (ancho > 0 && masLarga > 0)
        {
            palabra.FontSize = Math.Max(4, Math.Min(palabra.FontSize, (ancho - 10) / (masLarga * 0.74)));
            palabra.FontAutoScalingEnabled = false; // Con la letra grande de Android se partiría.
        }

        var contenido = new Grid
        {
            RowSpacing = 4,
            RowDefinitions = { new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) }
        };
        contenido.Add(dibujo, column: 0, row: 0);
        contenido.Add(palabra, column: 0, row: 1);

        var borde = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = llenarCelda ? 10 : 16 },
            StrokeThickness = elegida ? 7 : llenarCelda ? 1 : 2,
            Stroke = new SolidColorBrush(Color.FromArgb(elegida ? "#1F4E79" : "#333333")),
            BackgroundColor = Color.FromArgb(color),
            Padding = llenarCelda ? 2 : 6,
            Opacity = tarjeta.Visible ? 1 : 0.4,
            Content = contenido
        };
        if (!llenarCelda)
            borde.HeightRequest = alto;
        SemanticProperties.SetDescription(borde, tarjeta.Palabra);
        return borde;
    }
}

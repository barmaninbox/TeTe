using Microsoft.Maui.Layouts;

namespace CommIA;

// El color de un picto: los de su pantalla, los fijos y los hechos a medida.
public partial class ParentsPage
{
    // Tonos suaves e intensos; en todos se lee bien la palabra en negro.
    private static readonly (string Nombre, string Color)[] Colores =
    {
        ("rosa suave", "#FFD6D6"), ("naranja suave", "#FFE0C2"), ("amarillo suave", "#FFF0B8"),
        ("verde suave", "#D5F0D5"), ("turquesa suave", "#CDEFEA"), ("azul suave", "#CFE8FF"),
        ("morado suave", "#E3D9F7"), ("gris", "#E6E6E6"), ("blanco", "#FFFFFF"),
        ("rojo", "#FF8A80"), ("naranja", "#FFB74D"), ("amarillo", "#FFE14D"),
        ("verde", "#81C784"), ("azul", "#64B5F6"), ("morado", "#B39DDB")
    };

    /// <summary>Los colores de los demás pictos de la misma pantalla, del más usado al menos.</summary>
    private List<string> ColoresDe(string? nivel, Pictogram? menos) =>
        _tarjetas.Where(t => t != menos && t.Categoria == nivel)
            .GroupBy(t => Palette.Clave(t.Color))
            .OrderByDescending(g => g.Count())
            .Select(g => g.First().Color).ToList();

    /// <summary>Un picto nuevo sale con el color más usado en su pantalla.</summary>
    private Pictogram NuevaDelNivel(string? nivel)
    {
        var nueva = PictogramStore.CrearNueva(nivel);
        if (ColoresDe(nivel, null).FirstOrDefault() is { } color)
            nueva.Color = color;
        return nueva;
    }

    private View CrearPaleta(Pictogram tarjeta, Border editor)
    {
        // Se enseñan como se ven en los tableros, con la intensidad de Ajustes.
        Color Visto(string color) => Color.FromArgb(Palette.Aplicar(color, _tableros.Intensidad));

        var muestras = new List<(Button Boton, string Color)>();
        void Elegir(string color)
        {
            tarjeta.Color = color;
            editor.BackgroundColor = Visto(color);
            foreach (var (boton, suyo) in muestras)
            {
                var elegido = Palette.Clave(suyo) == Palette.Clave(color);
                boton.Text = elegido ? "✓" : "";
                boton.BorderWidth = elegido ? 4 : 1;
            }
        }

        FlexLayout Fila(IEnumerable<string> colores)
        {
            var fila = new FlexLayout { Wrap = FlexWrap.Wrap };
            foreach (var color in colores)
            {
                var boton = new Button
                {
                    WidthRequest = 52,
                    HeightRequest = 52,
                    CornerRadius = 26,
                    Margin = 4,
                    Padding = 0,
                    FontSize = 20,
                    TextColor = Color.FromArgb("#1A1A1A"),
                    BorderColor = Color.FromArgb("#333333"),
                    BackgroundColor = Visto(color)
                };
                var nombre = Colores.FirstOrDefault(c => c.Color == color).Nombre;
                SemanticProperties.SetDescription(boton, TF($"Color {(nombre is null ? color : T(nombre))}"));
                boton.Clicked += (_, _) => Elegir(color);
                muestras.Add((boton, color));
                fila.Add(boton);
            }
            return fila;
        }

        var deAqui = ColoresDe(tarjeta.Categoria, tarjeta).Take(10).ToList();
        // Primero los de los tipos de palabra; luego los propios de otras pantallas, y al final los fijos.
        var fijos = Palette.Suaves.Concat(Colores.Select(c => c.Color)).ToList();
        var propios = _tarjetas.Where(t => t != tarjeta).Select(t => t.Color).Append(tarjeta.Color)
            .Where(c => fijos.All(f => Palette.Clave(f) != Palette.Clave(c))).DistinctBy(Palette.Clave).Take(12);
        var otros = Palette.Suaves.Concat(propios).Concat(Colores.Select(c => c.Color)).DistinctBy(Palette.Clave)
            .Where(c => deAqui.All(d => Palette.Clave(d) != Palette.Clave(c)));

        var paleta = new VerticalStackLayout { Spacing = 8 };
        Label Rotulo(string texto) => new() { Text = texto, TextColor = Color.FromArgb("#1A1A1A") };
        if (deAqui.Count > 0)
        {
            paleta.Add(Rotulo(T("Los que ya hay en esta pantalla:")));
            paleta.Add(Fila(deAqui));
            paleta.Add(Rotulo(T("Más colores:")));
        }
        paleta.Add(Fila(otros));

        // Un color a medida. El panel se crea al abrirlo, con el color que tenga el picto en ese momento.
        var crear = CrearBoton(T("🎨 Crear un color"), "#1F4E79");
        var panel = new VerticalStackLayout { Spacing = 4, IsVisible = false };
        crear.Clicked += (_, _) =>
        {
            panel.IsVisible = !panel.IsVisible;
            panel.Children.Clear();
            if (!panel.IsVisible)
                return;

            var (h, s, l) = Palette.Medir(Palette.Aplicar(tarjeta.Color, _tableros.Intensidad));
            if (s < 0.15 || l > 0.95)
                (s, l) = (0.8, 0.8); // Desde el blanco o el gris, mover el tono no haría nada.
            Slider Barra(double maximo, double minimo, double valor)
            {
                var barra = new Slider { Maximum = maximo, Minimum = minimo, HeightRequest = 44 };
                barra.Value = Math.Clamp(valor, minimo, maximo);
                return barra;
            }
            var tono = Barra(359, 0, h);
            var viveza = Barra(1, 0, s);
            var claridad = Barra(0.97, 0.4, l); // Más oscuro no dejaría ver el dibujo.
            void Cambiar(object? sender, ValueChangedEventArgs e) =>
                Elegir(Palette.Crear(tono.Value, viveza.Value, claridad.Value));

            foreach (var (nombre, barra) in new[] { (T("Color"), tono), (T("Viveza"), viveza), (T("Claridad"), claridad) })
            {
                barra.ValueChanged += Cambiar;
                SemanticProperties.SetDescription(barra, nombre);
                panel.Add(Rotulo(nombre));
                panel.Add(barra);
            }
            panel.Add(Rotulo(T("Mueve las barras: el fondo de esta ficha cambia a la vez. El color quedará en «Más colores» para otros pictos.")));
        };
        paleta.Add(crear);
        paleta.Add(panel);

        Elegir(tarjeta.Color);
        return paleta;
    }
}

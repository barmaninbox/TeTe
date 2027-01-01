using Microsoft.Maui.Layouts;

namespace CommIA;

// Elegir pictos recorriendo los tableros, sin tener que saber cómo se llaman.
public partial class ParentsPage
{
    /// <summary>Enseña una pantalla para marcar sus pictos. Las carpetas se abren, y dentro se pueden añadir enteras.</summary>
    private void MostrarSelector(Seleccion seleccion, string? nivel, Pictogram? carpeta, Action atras)
    {
        void Aqui() => MostrarSelector(seleccion, nivel, carpeta, atras);
        var ids = seleccion.Ids;
        var contador = CrearTitulo("");
        void Contar() => contador.Text = TF($"Elegidos: {ids.Count} de {seleccion.Maximo}");

        // Devuelve si queda elegido.
        bool Alternar(Pictogram picto)
        {
            // Es el mismo aunque se marcara en otra pantalla.
            if (ids.RemoveAll(id => EsElMismo(id, picto)) == 0)
            {
                if (ids.Count >= seleccion.Maximo)
                    MostrarEstado(TF($"Ya hay {seleccion.Maximo}. Quita alguno antes de añadir otro."), error: true);
                else
                    ids.Add(picto.Id);
            }
            Contar();
            return Esta(ids, picto);
        }

        var lista = NuevaLista();
        lista.Add(contador);
        lista.Add(CrearTitulo(T("Toca los que quieras añadir. Toca otra vez para quitarlos.")));

        if (carpeta is not null)
        {
            var entera = CrearBoton("", "#1F4E79");
            void Pintar(bool elegida)
            {
                entera.Text = elegida ? TF($"✓ Carpeta {NombreDe(nivel)} añadida") : TF($"＋ Añadir la carpeta {NombreDe(nivel)} entera");
                entera.BackgroundColor = Color.FromArgb(elegida ? "#1B5E20" : "#1F4E79");
            }
            entera.Clicked += (_, _) => Pintar(Alternar(carpeta));
            Pintar(Esta(ids, carpeta));
            lista.Add(entera);
        }

        lista.Add(CrearRejillaElegible(nivel, ids, (picto, abre) =>
        {
            if (abre is null)
                return Alternar(picto);
            MostrarSelector(seleccion, abre, picto, Aqui);
            return null;
        }));

        var buscar = CrearBoton(T("🔎 Buscar por palabra"), "#1F4E79");
        buscar.Clicked += (_, _) => MostrarBuscador("", Aqui, picto =>
        {
            if (!Esta(ids, picto) && ids.Count < seleccion.Maximo)
                ids.Add(picto.Id);
            Aqui();
        });
        var otras = CrearBoton(T("📂 Ver otra pantalla"), "#1F4E79");
        otras.Clicked += (_, _) => MostrarPantallasElegir(Aqui, (id, volver) => MostrarSelector(seleccion, id, carpeta: null, volver));
        lista.Add(CrearFila(buscar, otras));

        Contar();
        Mostrar(NombreDe(nivel), atras, lista);
    }

    private bool EsElMismo(string id, Pictogram picto) =>
        id == picto.Id || _tarjetas.Any(t => t.Id == id && t.Comun == picto.Comun);

    private bool Esta(List<string> ids, Pictogram picto) => ids.Any(id => EsElMismo(id, picto));

    /// <summary>Recorre los tableros para elegir un solo picto. Aquí un toque ya elige.</summary>
    private void MostrarSelectorUno(string? nivel, Pictogram? carpeta, Action atras, Action<Pictogram> alElegir)
    {
        void Aqui() => MostrarSelectorUno(nivel, carpeta, atras, alElegir);
        var lista = NuevaLista();
        lista.Add(CrearTitulo(T("Toca el picto que quieras usar.")));
        if (carpeta is not null)
        {
            var usar = CrearBoton(TF($"Usar la carpeta {NombreDe(nivel)}"), "#1F4E79");
            usar.Clicked += (_, _) => alElegir(carpeta);
            lista.Add(usar);
        }
        lista.Add(CrearRejillaElegible(nivel, new List<string>(), (picto, abre) =>
        {
            if (abre is null)
                alElegir(picto);
            else
                MostrarSelectorUno(abre, picto, Aqui, alElegir);
            return null;
        }));

        var buscar = CrearBoton(T("🔎 Buscar por palabra"), "#1F4E79");
        buscar.Clicked += (_, _) => MostrarBuscador("", Aqui, alElegir);
        var otras = CrearBoton(T("📂 Ver otra pantalla"), "#1F4E79");
        otras.Clicked += (_, _) => MostrarPantallasElegir(Aqui, (id, volver) => MostrarSelectorUno(id, carpeta: null, volver, alElegir));
        lista.Add(CrearFila(buscar, otras));
        Mostrar(NombreDe(nivel), atras, lista);
    }

    /// <summary>Las miniaturas de una pantalla. La acción recibe el picto y, si es una carpeta, lo que abre.</summary>
    private Grid CrearRejillaElegible(string? nivel, List<string> ids, Func<Pictogram, string?, bool?> alTocar)
    {
        var pictos = PictosDe(nivel).OrderBy(t => t.Y ?? 0).ThenBy(t => t.X ?? 0).ToList();

        var columnas = Math.Clamp((int)((Width - 32) / 115), 3, 9);
        var grid = new Grid { ColumnSpacing = 8, RowSpacing = 8 };
        for (var i = 0; i < columnas; i++)
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (var i = 0; i < pictos.Count; i += columnas)
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        for (var i = 0; i < pictos.Count; i++)
        {
            var picto = pictos[i];
            var abre = NivelQueAbre(picto);
            grid.Add(CrearElegible(picto, (Width - 32) / columnas, abre is not null, Esta(ids, picto),
                () => alTocar(picto, abre)),
                column: i % columnas, row: i / columnas);
        }
        return grid;
    }

    /// <summary>El tablero que abre un picto; null si solo habla.</summary>
    private string? NivelQueAbre(Pictogram picto) =>
        picto.Destino is not null && _tableros.Buscar(picto.Destino) is not null ? picto.Destino
        : null;

    /// <summary>Una miniatura que se marca al tocarla. La acción devuelve si queda elegida, o null si abre otra pantalla.</summary>
    private View CrearElegible(Pictogram picto, double ancho, bool esCarpeta, bool elegido, Func<bool?> alTocar)
    {
        var miniatura = CrearMiniatura(picto, 110, elegida: false, ancho: ancho);
        var (borde, grosor) = (miniatura.Stroke, miniatura.StrokeThickness);
        var pie = new Label { FontSize = 12, HorizontalTextAlignment = TextAlignment.Center };

        void Pintar(bool marcado)
        {
            miniatura.Stroke = marcado ? new SolidColorBrush(Color.FromArgb("#1B5E20")) : borde;
            miniatura.StrokeThickness = marcado ? 7 : grosor;
            pie.Text = (marcado ? T("✓ Elegido") : "") + (esCarpeta ? marcado ? " · 📂" : T("📂 Abrir") : marcado ? "" : " ");
            pie.TextColor = Color.FromArgb(marcado ? "#1B5E20" : "#555555");
        }

        Pintar(elegido);
        var vista = new VerticalStackLayout { Children = { miniatura, pie } };
        AlTocar(vista, () =>
        {
            if (alTocar() is { } marcado)
                Pintar(marcado);
        });
        return vista;
    }

    private void MostrarPantallasElegir(Action atras, Action<string?, Action> abrir)
    {
        var ids = _tableros.Lista.OrderBy(t => t.Nombre, StringComparer.CurrentCultureIgnoreCase).Select(t => t.Id);

        var fichas = new FlexLayout { Wrap = FlexWrap.Wrap };
        foreach (var id in ids)
        {
            var ficha = CrearBoton($"{NombreDe(id)} ({PictosDe(id).Count})", "#1F4E79");
            ficha.Margin = 6;
            ficha.Clicked += (_, _) => abrir(id, () => MostrarPantallasElegir(atras, abrir));
            fichas.Add(ficha);
        }
        var lista = NuevaLista();
        lista.Add(CrearTitulo(T("¿De qué pantalla quieres elegir?")));
        lista.Add(fichas);
        Mostrar(T("Ver otra pantalla"), atras, lista);
    }
}

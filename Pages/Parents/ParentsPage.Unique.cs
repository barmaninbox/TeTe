using Microsoft.Maui.Layouts;

namespace CommIA;

// Un picto es único aunque esté en varias pantallas: añadir uno que ya existe, unir repetidos y separarlos.
public partial class ParentsPage
{
    // El que se está editando. Al cambiar de pantalla o guardar, sus cambios pasan a los demás sitios.
    private Pictogram? _editando;

    // El que se acaba de crear en un hueco, mientras no se sale de su ficha.
    private Pictogram? _nueva;

    /// <summary>Los demás sitios donde está el mismo picto.</summary>
    private List<Pictogram> Hermanos(Pictogram tarjeta) =>
        _tarjetas.Where(t => t != tarjeta && t.Comun == tarjeta.Comun).ToList();

    private void PasarCambios()
    {
        if (_editando is null)
            return;
        foreach (var otro in Hermanos(_editando))
            PictogramLinker.CopiarContenido(_editando, otro);
    }

    /// <summary>
    /// Otros pictos que se llaman igual, uno por cada picto distinto. Uno que ya existía solo se compara con los
    /// que hacen lo mismo: hablar o abrir la misma pantalla. SEDE puede ser un picto y también una carpeta.
    /// </summary>
    private List<Pictogram> MismaPalabra(Pictogram tarjeta)
    {
        var palabra = PictogramLinker.Palabra(tarjeta);
        return palabra == "" ? new()
            : _tarjetas.Where(t => t.Comun != tarjeta.Comun && PictogramLinker.Palabra(t) == palabra &&
                    (tarjeta == _nueva || t.Destino == tarjeta.Destino))
                .DistinctBy(t => t.Comun).ToList();
    }

    /// <summary>Las pantallas donde está, como «Casa, Almuerzo y 3 más».</summary>
    private string SitiosDe(Pictogram tarjeta) =>
        Enumerar(_tarjetas.Where(t => t.Comun == tarjeta.Comun).Select(t => NombreDe(t.Categoria)).Distinct().ToList());

    /// <summary>Al tocar un hueco: uno nuevo o uno que ya existe.</summary>
    private void MostrarAnadir(Board tablero, int x, int y, Action volver)
    {
        void Aqui() => MostrarAnadir(tablero, x, y, volver);
        void Poner(Pictogram picto)
        {
            if (NoCabeEn(tablero, picto) is { } motivo)
            {
                MostrarEstado(motivo, error: true);
                return;
            }
            var sitio = PictogramStore.CrearNueva(tablero.Id);
            PictogramLinker.CopiarContenido(picto, sitio);
            (sitio.X, sitio.Y) = (x, y);
            _tarjetas.Add(sitio);
            volver();
            MostrarEstado(TF($"{NombreVisible(sitio)} añadido. Pulsa Guardar."), error: false);
        }

        var lista = NuevaLista();
        lista.Add(CrearOpcion("✏️", T("Crear un picto nuevo"), T("Con su palabra, su foto y su voz"), () =>
        {
            var nueva = NuevaDelNivel(tablero.Id);
            (nueva.X, nueva.Y) = (x, y);
            AnadirPicto(nueva, volver);
        }));
        lista.Add(CrearOpcion("🔎", T("Buscar uno que ya existe"), T("Escribiendo su palabra"),
            () => MostrarBuscador("", Aqui, Poner)));
        lista.Add(CrearOpcion("📂", T("Elegir uno en las pantallas"), T("Recorriendo los tableros"),
            () => MostrarSelectorUno(_tableros.Buscar(_tableros.Inicio)?.Id ??
                AstericsImporter.BuscarPrincipal(_tableros.Lista, _tarjetas), carpeta: null, Aqui, Poner)));
        Mostrar(T("Añadir picto aquí"), volver, lista);
    }

    /// <summary>Por qué no se puede poner un picto en una pantalla; null si se puede.</summary>
    private string? NoCabeEn(Board tablero, Pictogram picto) =>
        picto.Destino == tablero.Id ? T("Ese picto abre esta misma pantalla.")
        : _tarjetas.Any(t => t.Categoria == tablero.Id && t.Comun == picto.Comun) ? T("Ese picto ya está en esta pantalla.")
        : null;

    /// <summary>Dónde más está el picto, y el botón para que en este sitio sea otro.</summary>
    private View? CrearAvisoCompartido(Pictogram tarjeta)
    {
        if (Hermanos(tarjeta).Count == 0)
            return null;
        var separar = CrearBoton(T("Hacerlo distinto solo aquí"), "#5F5F5F");
        ConConfirmacion(separar, T("Pulsa otra vez para separarlo"), () =>
        {
            tarjeta.Comun = $"comun_{Guid.NewGuid():N}";
            MostrarPicto(tarjeta, _atras ?? MostrarMenu);
            MostrarEstado(T("Separado: lo que cambies aquí ya no cambia en los demás sitios."), error: false);
            return Task.CompletedTask;
        });
        return new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                new Label
                {
                    Text = TF($"Este picto está en: {SitiosDe(tarjeta)}. Lo que cambies aquí cambia en todos."),
                    TextColor = Color.FromArgb("#1A1A1A")
                },
                separar
            }
        };
    }

    /// <summary>Avisa, mientras se escribe, de que ya hay otro picto con esa palabra, y deja usarlo.</summary>
    private (View Zona, Action Actualizar) CrearAvisoRepetido(Pictogram tarjeta)
    {
        var esNueva = tarjeta == _nueva;
        var zona = new VerticalStackLayout { Spacing = 8 };
        var pintado = "";

        void Actualizar()
        {
            var otros = MismaPalabra(tarjeta);
            var clave = string.Join("|", otros.Select(t => t.Comun));
            if (clave == pintado)
                return;
            pintado = clave;
            zona.Children.Clear();
            if (otros.Count == 0)
                return;

            zona.Add(CrearTitulo(esNueva
                ? TF($"⚠️ {NombreVisible(tarjeta)} ya existe. Toca el que quieras usar aquí:")
                : TF($"⚠️ Hay otro {NombreVisible(tarjeta)}. Si prefieres usar ese, tócalo dos veces:")));
            var fila = new FlexLayout { Wrap = FlexWrap.Wrap };
            foreach (var otro in otros.Take(6))
            {
                var vista = new VerticalStackLayout
                {
                    WidthRequest = 120,
                    Margin = 4,
                    Children =
                    {
                        CrearMiniatura(otro, 110, elegida: false, ancho: 120),
                        new Label
                        {
                            Text = SitiosDe(otro), FontSize = 12, HorizontalTextAlignment = TextAlignment.Center,
                            TextColor = Color.FromArgb("#1A1A1A")
                        }
                    }
                };
                var tocado = esNueva; // Uno que ya tenía su foto no se cambia por un toque sin querer.
                AlTocar(vista, () =>
                {
                    if (tocado)
                        UsarOtro(tarjeta, otro);
                    else
                        MostrarEstado(T("Tócalo otra vez para cambiarlo por ese."), error: false);
                    tocado = true;
                });
                fila.Add(vista);
            }
            zona.Add(fila);

            if (esNueva)
            {
                zona.Add(new Label
                {
                    Text = T("Si es otra cosa con el mismo nombre, sigue rellenando la ficha."),
                    TextColor = Color.FromArgb("#1A1A1A")
                });
                return;
            }

            var enTodos = CrearBoton(T("Usar este en todos sus sitios"), "#1F4E79");
            ConConfirmacion(enTodos, T("Pulsa otra vez: los demás serán como este"), () =>
            {
                foreach (var otro in MismaPalabra(tarjeta))
                    foreach (var sitio in _tarjetas.Where(t => t.Comun == otro.Comun).ToList())
                        PictogramLinker.CopiarContenido(tarjeta, sitio);
                MostrarPicto(tarjeta, _atras ?? MostrarMenu);
                MostrarEstado(T("Ahora es el mismo en todos. Pulsa Guardar."), error: false);
                return Task.CompletedTask;
            });
            zona.Add(enTodos);
        }

        return (zona, Actualizar);
    }

    /// <summary>El picto pasa a ser otro que ya existe, en este sitio y en los demás donde esté.</summary>
    private void UsarOtro(Pictogram tarjeta, Pictogram otro)
    {
        if (HayTareaEnMarcha())
            return;
        var esNueva = tarjeta == _nueva;
        if (esNueva && _tableros.Buscar(tarjeta.Categoria) is { } tablero && NoCabeEn(tablero, otro) is { } motivo)
        {
            MostrarEstado(motivo, error: true);
            return;
        }

        foreach (var sitio in Hermanos(tarjeta).Append(tarjeta).ToList())
            PictogramLinker.CopiarContenido(otro, sitio);
        var volver = _atras ?? MostrarMenu;
        if (esNueva)
            volver();
        else
            MostrarPicto(tarjeta, volver);
        MostrarEstado(esNueva ? TF($"{NombreVisible(tarjeta)} añadido. Pulsa Guardar.") : T("Cambiado. Pulsa Guardar."), error: false);
    }

    /// <summary>Pictos distintos que se llaman igual y hacen lo mismo.</summary>
    private List<Pictogram> Repetidos() =>
        _tarjetas.Where(t => PictogramLinker.Palabra(t) != "")
            .GroupBy(t => (PictogramLinker.Palabra(t), t.Destino))
            .Where(g => g.Select(t => t.Comun).Distinct().Count() > 1)
            .Select(g => g.First())
            .OrderBy(t => t.Palabra, StringComparer.CurrentCultureIgnoreCase).ToList();

    private void MostrarRepetidos(Action atras)
    {
        var repetidos = Repetidos();
        var lista = NuevaLista();
        lista.Add(CrearTitulo(repetidos.Count == 0 ? T("No queda ninguno repetido.")
            : T("Estos tienen la misma palabra, pero distinta foto, color o voz. Toca uno para elegir cuál se queda.")));
        var grid = new Grid();
        PintarMiniaturas(grid, repetidos, ColumnasComodas(), 150, null,
            picto => MostrarPicto(picto, () => MostrarRepetidos(atras)),
            picto => TF($"{MismaPalabra(picto).Count + 1} distintos"));
        lista.Add(grid);
        Mostrar(T("Pictos repetidos"), atras, lista);
    }
}

using Microsoft.Maui.Layouts;

namespace CommIA;

// Crear pantallas nuevas, llenarlas con pictos que ya existen y enlazarlas.
public partial class ParentsPage
{
    private void CrearPantalla()
    {
        if (HayTareaEnMarcha())
            return;
        MostrarTablero(NuevoTablero(T("Pantalla nueva")), MostrarPantallas);
    }

    private Board NuevoTablero(string deseado)
    {
        var nombre = deseado;
        for (var n = 2; _tableros.Lista.Any(t => t.Nombre.Equals(nombre, StringComparison.CurrentCultureIgnoreCase)); n++)
            nombre = $"{deseado} {n}";

        var tablero = new Board { Id = $"{Board.Propio}{Guid.NewGuid():N}", Nombre = nombre, Filas = 3, Columnas = 4 };
        _tableros.Lista.Add(tablero);
        return tablero;
    }

    /// <summary>Los botones que van debajo de los pictos de un tablero.</summary>
    private void AgregarOpcionesPantalla(Board tablero, Layout lista, Action aqui)
    {
        var huecos = HuecosDe(tablero).Count;
        if (tablero.Columnas <= 12 && huecos > 0)
        {
            var varios = CrearBoton(T("＋ Añadir varios que ya existen"), "#1F4E79");
            varios.Clicked += (_, _) =>
            {
                var elegidos = new List<string>();
                var otros = _tableros.Lista.Where(t => t.Id != tablero.Id).ToList();
                void Terminar()
                {
                    var puestos = PonerExistentes(elegidos, tablero);
                    aqui();
                    if (puestos > 0)
                        MostrarEstado(TF($"Pictos añadidos: {puestos}. Pulsa Guardar."), error: false);
                }
                MostrarSelector(new Seleccion("", elegidos, huecos, "", "", "", _ => aqui()),
                    AstericsImporter.BuscarPrincipal(otros, _tarjetas), carpeta: null, Terminar);
                MostrarEstado(T("Elige los pictos y pulsa Volver para añadirlos."), error: false);
            };
            lista.Add(varios);
        }

        if (_tableros.Inicio == tablero.Id)
        {
            lista.Add(CrearTitulo(T("🏠 Es la pantalla principal")));
        }
        else
        {
            var principal = CrearBoton(T("🏠 Hacerla la pantalla principal"), "#1B5E20");
            principal.Clicked += (_, _) =>
            {
                if (!PictosDe(tablero.Id).Any(t => t.Visible))
                {
                    MostrarEstado(T("Añade antes algún picto."), error: true);
                    return;
                }
                var pierden = CambiarInicio(tablero.Id);
                aqui();
                if (pierden != "")
                    MostrarEstado(pierden, error: true);
                else
                    MostrarEstado(T("TeTe se abrirá con esta pantalla. Pulsa Guardar."), error: false);
            };
            lista.Add(principal);
        }
    }

    /// <summary>Pantallas a las que no se puede llegar tocando pictos desde la principal o desde la barra de abajo.</summary>
    private List<Board> SinAcceso()
    {
        var porId = _tarjetas.ToLookup(t => t.Id);
        var fijos = _tableros.Inicio == BoardSettings.InicioCorto ? _tableros.Barra.Concat(_tableros.Corta) : _tableros.Barra;
        var vistas = new HashSet<string>();
        var cola = new Queue<string>();
        void Ver(string? id)
        {
            if (_tableros.Buscar(id) is { } tablero && vistas.Add(tablero.Id))
                cola.Enqueue(tablero.Id);
        }

        Ver(_tableros.Inicio);
        foreach (var picto in fijos.SelectMany(id => porId[id]))
            Ver(picto.Destino);
        while (cola.TryDequeue(out var actual))
            foreach (var picto in PictosDe(actual).Where(t => t.Visible))
                Ver(picto.Destino);
        return _tableros.Lista.Where(t => !vistas.Contains(t.Id)).ToList();
    }

    /// <summary>Cambia la pantalla principal. Devuelve un aviso si otras se quedan sin camino para llegar.</summary>
    private string CambiarInicio(string? nuevo)
    {
        var antes = SinAcceso();
        _tableros.Inicio = nuevo;
        var pierden = SinAcceso().Except(antes).Select(t => t.Nombre).ToList();
        return pierden.Count == 0 ? ""
            : TF($"Ya no se podrá llegar a: {Enumerar(pierden)}. Pon en la principal, o en la barra de abajo, un picto que las abra. Si te vale así, pulsa Guardar.");
    }

    // Solo las creadas aquí: las importadas se cambian volviendo a importar.
    private Button CrearBotonEliminarPantalla(Board tablero, Action atras)
    {
        var eliminar = CrearBoton(T("Eliminar esta pantalla"), "#B00020");
        ConConfirmacion(eliminar, TF($"Pulsa otra vez: se eliminará con sus {PictosDe(tablero.Id).Count} pictos"), () =>
        {
            foreach (var picto in PictosDe(tablero.Id).ToList())
                Soltar(picto);
            _tarjetas.RemoveAll(t => t.Categoria == tablero.Id);
            foreach (var picto in _tarjetas.Where(t => t.Destino == tablero.Id))
                picto.Destino = null;
            _tableros.Lista.Remove(tablero);
            _quitados.Clear(); // Podría ser de esta pantalla.
            if (_tableros.Inicio == tablero.Id)
                _tableros.Inicio = AstericsImporter.BuscarPrincipal(_tableros.Lista, _tarjetas);
            atras();
            MostrarEstado(T("Pantalla eliminada. Pulsa Guardar. Si ha sido un error, sal sin guardar."), error: false);
            return Task.CompletedTask;
        });
        return eliminar;
    }

    private List<(int X, int Y)> HuecosDe(Board tablero)
    {
        var pictos = PictosDe(tablero.Id);
        var huecos = new List<(int, int)>();
        for (var y = 0; y < tablero.Filas; y++)
            for (var x = 0; x < tablero.Columnas; x++)
                if (!pictos.Any(p => x >= (p.X ?? 0) && x < (p.X ?? 0) + p.Ancho && y >= (p.Y ?? 0) && y < (p.Y ?? 0) + p.Alto))
                    huecos.Add((x, y));
        return huecos;
    }

    /// <summary>Coloca en los huecos pictos que ya están en otras pantallas. Son los mismos, no copias.</summary>
    private int PonerExistentes(List<string> ids, Board tablero)
    {
        var huecos = HuecosDe(tablero);
        var puestos = 0;
        foreach (var id in ids)
        {
            if (puestos >= huecos.Count || _tarjetas.FirstOrDefault(t => t.Id == id) is not { } picto || NoCabeEn(tablero, picto) is not null)
                continue;
            var sitio = PictogramStore.CrearNueva(tablero.Id);
            PictogramLinker.CopiarContenido(picto, sitio);
            (sitio.X, sitio.Y) = huecos[puestos++];
            _tarjetas.Add(sitio);
        }
        return puestos;
    }

    /// <summary>Elegir qué pantalla abre un picto al tocarlo. En uno nuevo va lo primero y rellena lo demás.</summary>
    private void AgregarSelectorDestino(Pictogram tarjeta, Layout contenido)
    {
        const string crear = "#crear";
        var esNuevo = string.IsNullOrWhiteSpace(tarjeta.Palabra);
        var destinos = new List<string?> { null, crear };
        // Ninguna de las pantallas donde está: se abriría a sí misma.
        var sitios = Hermanos(tarjeta).Append(tarjeta).Select(t => t.Categoria).ToHashSet();
        destinos.AddRange(_tableros.Lista.Where(t => !sitios.Contains(t.Id) || t.Id == tarjeta.Destino)
            .OrderBy(t => t.Nombre, StringComparer.CurrentCultureIgnoreCase).Select(t => (string?)t.Id));

        var selector = new Picker { TextColor = Color.FromArgb("#1A1A1A"), BackgroundColor = Colors.White, FontSize = 18 };
        foreach (var destino in destinos)
            selector.Items.Add(destino is null ? T("Ninguna: solo habla")
                : destino == crear ? T("＋ Crear una pantalla nueva") : NombreDe(destino));
        selector.SelectedIndex = Math.Max(0, destinos.IndexOf(tarjeta.Destino));
        selector.SelectedIndexChanged += (_, _) =>
        {
            if (selector.SelectedIndex < 0 || HayTareaEnMarcha())
                return;
            var elegido = destinos[selector.SelectedIndex];
            if (elegido == tarjeta.Destino)
                return;
            var anterior = tarjeta.Destino;
            var creada = elegido == crear;
            if (creada)
                elegido = NuevoTablero(string.IsNullOrWhiteSpace(tarjeta.Palabra) ? T("Pantalla nueva") : tarjeta.Palabra.Trim()).Id;
            Enlazar(tarjeta, elegido);

            // Si se acababa de crear una y se cambia de idea, no se deja vacía y suelta.
            if (anterior is not null && anterior == _recienCreada && PictosDe(anterior).Count == 0 &&
                _tarjetas.All(t => t.Destino != anterior))
                _tableros.Lista.RemoveAll(t => t.Id == anterior);
            _recienCreada = creada ? elegido : null;

            // La ficha se vuelve a pintar con la palabra, la foto y el color que haya puesto.
            var volver = _atras ?? MostrarMenu;
            Dispatcher.Dispatch(() => MostrarPicto(tarjeta, volver));
        };

        var zona = new VerticalStackLayout
        {
            Spacing = 8,
            Children = { CrearTitulo(esNuevo ? T("¿Quieres que abra una pantalla? Elígela aquí:") : T("Pantalla que abre al tocarlo")), selector }
        };
        if (_tableros.Buscar(tarjeta.Destino) is { } abre)
        {
            if (!PictosDe(abre.Id).Any(t => t.Visible))
                zona.Add(new Label
                {
                    Text = T("Esa pantalla está vacía. Ábrela y ponle algún picto: hasta entonces, este solo hablará."),
                    TextColor = Color.FromArgb("#B00020")
                });
            zona.Add(CrearBotonAbrir(abre));
        }

        if (esNuevo)
            contenido.Insert(0, zona);
        else
            contenido.Add(zona);
    }

    private string? _recienCreada;

    private void Enlazar(Pictogram tarjeta, string? destino)
    {
        // En uno nuevo se había elegido una carpeta que ya existe y ahora otra cosa: la que existe no se toca.
        if (tarjeta == _nueva && Hermanos(tarjeta).Count > 0)
            PictogramLinker.CopiarContenido(NuevaDelNivel(tarjeta.Categoria), tarjeta);
        var esNuevo = string.IsNullOrWhiteSpace(tarjeta.Palabra);
        tarjeta.Destino = destino;
        if (_tableros.Buscar(destino) is not { } tablero)
            return;

        if (!esNuevo)
            return;

        // Si ya hay un picto que abre esa pantalla, es ese mismo.
        if (_tarjetas.FirstOrDefault(t => t != tarjeta && t.Destino == destino && !string.IsNullOrWhiteSpace(t.Palabra)) is { } igual)
        {
            PictogramLinker.CopiarContenido(igual, tarjeta);
            return;
        }

        tarjeta.Palabra = tablero.Nombre;
        if (string.IsNullOrWhiteSpace(tarjeta.TextoVoz))
            tarjeta.TextoVoz = tarjeta.Palabra;
        // Del mismo color que las demás carpetas de la pantalla.
        tarjeta.Color = _tarjetas.Where(t => t != tarjeta && t.Categoria == tarjeta.Categoria && _tableros.Buscar(t.Destino) is not null)
            .GroupBy(t => Palette.Clave(t.Color)).OrderByDescending(g => g.Count())
            .FirstOrDefault()?.First().Color ?? Palette.Carpetas.Suave;
    }

    /// <summary>Lista corta de todo lo que se puede abrir.</summary>
    private void MostrarPantallas()
    {
        var lista = NuevaLista();
        var ids = _tableros.Lista.OrderByDescending(t => t.Id == _tableros.Inicio)
            .ThenBy(t => t.Nombre, StringComparer.CurrentCultureIgnoreCase).Select(t => t.Id);

        var fichas = new FlexLayout { Wrap = FlexWrap.Wrap };
        var sinAcceso = SinAcceso().Select(t => t.Id).ToHashSet();
        foreach (var id in ids)
        {
            var esInicio = id == _tableros.Inicio;
            var ficha = CrearBoton($"{(esInicio ? "🏠 " : sinAcceso.Contains(id) ? "⚠️ " : "")}{(_tableros.VolverSolo && !esInicio && _tableros.Buscar(id)?.Fijada == true ? "📌 " : "")}{NombreDe(id)} ({PictosDe(id).Count})", esInicio ? "#1B5E20" : "#1F4E79");
            ficha.Margin = 6;
            ficha.Clicked += (_, _) => MostrarNivel(id, MostrarPantallas);
            fichas.Add(ficha);
        }
        lista.Add(CrearTitulo(T("Toca una para ver y cambiar sus pictos. La casa marca la que se abre al empezar.")));
        if (sinAcceso.Count > 0)
            lista.Add(new Label
            {
                Text = T("A las que tienen ⚠️ no se puede llegar desde la principal: ningún picto a la vista las abre."),
                TextColor = Color.FromArgb("#1A1A1A")
            });
        lista.Add(fichas);
        var crear = CrearBoton(T("＋ Crear una pantalla"), "#1B5E20");
        crear.Clicked += (_, _) => CrearPantalla();
        lista.Add(crear);
        Mostrar(T("Todas las pantallas"), MostrarMenu, lista);
    }
}

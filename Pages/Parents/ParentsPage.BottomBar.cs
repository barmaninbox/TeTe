namespace CommIA;

// Los pictos de la barra de abajo y de la versión corta.
public partial class ParentsPage
{
    private void MostrarBarra(string? elegido) => MostrarSeleccion(new Seleccion(
        T("Barra de abajo"), _tableros.Barra, BoardSettings.MaximoBarra, T("a la barra"),
        T("Aún no has elegido ninguno. Mientras tanto, en el móvil salen NO y AYUDA, y en la tableta no hay barra en los tableros."),
        TF($"Caben {BoardSettings.MaximoBarra} en la tableta. En el móvil se ven los {DeviceOptions.MaximoBarraMovil} primeros. El picto sigue también en su sitio de siempre."),
        MostrarBarra), elegido);

    private void MostrarCorta(string? elegido) => MostrarSeleccion(new Seleccion(
        VersionCorta, _tableros.Corta, BoardSettings.MaximoCorta, T("a la versión corta"),
        T("Elige aquí los pocos pictos que necesita fuera de casa. Son los mismos de sus tableros: si cambias uno allí, cambia también aquí."),
        T("Si añades una carpeta, como BEBIDAS, al tocarla se abre entera."),
        MostrarCorta), elegido);

    private record Seleccion(string Titulo, List<string> Ids, int Maximo, string Destino, string Vacia, string Nota, Action<string?> Volver);

    /// <summary>Elegir, ordenar y quitar pictos ya existentes de una lista: la barra o la versión corta.</summary>
    private void MostrarSeleccion(Seleccion seleccion, string? elegido)
    {
        // Se olvidan los que ya no existen.
        var ids = seleccion.Ids;
        ids.RemoveAll(id => _tarjetas.All(t => t.Id != id));
        var pictos = ids.Select(id => _tarjetas.First(t => t.Id == id)).ToList();
        var actual = pictos.FirstOrDefault(t => t.Id == elegido);

        var lista = NuevaLista();
        if (ids == _tableros.Corta)
        {
            lista.Add(CrearInterruptor(T("Abrir TeTe con la versión corta en este dispositivo"),
                _tableros.Inicio == BoardSettings.InicioCorto,
                activo => _tableros.Inicio = activo
                    ? BoardSettings.InicioCorto
                    : AstericsImporter.BuscarPrincipal(_tableros.Lista, _tarjetas)));
        }
        if (ids == _tableros.Barra && Math.Min(Width, Height) < 600)
        {
            lista.Add(CrearInterruptor(TF($"En este móvil, mostrar {BoardSettings.MaximoBarraMovilAmpliada} pictos en vez de {BoardSettings.MaximoBarraMovil}"),
                DeviceOptions.BarraAmpliada, activo =>
                {
                    DeviceOptions.BarraAmpliada = activo;
                    seleccion.Volver(elegido);
                }));
            if (DeviceOptions.BarraAmpliada)
            {
                lista.Add(new Label
                {
                    Text = DeviceOptions.Deslizar
                        ? T("Con más de 4, las flechas se quitan para dejar sitio: la página se pasa arrastrando el dedo sobre los pictos.")
                        : T("Con más de 4, van en dos filas. Si activas en Ajustes pasar de página arrastrando, caben en una sola, sin las flechas."),
                    TextColor = Color.FromArgb("#1A1A1A")
                });
            }
        }
        lista.Add(CrearTitulo(pictos.Count == 0 ? seleccion.Vacia
            : actual is null ? T("Toca un picto para moverlo, editarlo o quitarlo.")
            : TF($"¿Qué quieres hacer con {actual.Palabra.ToUpperInvariant()}?")));

        // La versión corta se ve con el mismo reparto que tendrá en la pantalla.
        var columnas = ids == _tableros.Corta
            ? MainPage.Cuadricula(pictos.Count, horizontal: Width > Height).Columnas : 4;
        var grid = new Grid();
        PintarMiniaturas(grid, pictos, columnas, 120, actual,
            picto => seleccion.Volver(picto.Id == elegido ? null : picto.Id));
        lista.Add(grid);

        if (actual is not null)
        {
            var posicion = pictos.IndexOf(actual);
            void Mover(int salto)
            {
                ids.RemoveAt(posicion);
                ids.Insert(posicion + salto, actual.Id);
                seleccion.Volver(actual.Id);
            }

            var antes = CrearBoton(T("◀ Mover"), "#1F4E79");
            antes.IsEnabled = posicion > 0;
            antes.Clicked += (_, _) => Mover(-1);
            var despues = CrearBoton(T("Mover ▶"), "#1F4E79");
            despues.IsEnabled = posicion < pictos.Count - 1;
            despues.Clicked += (_, _) => Mover(1);
            var editar = CrearBoton(T("Editar"), "#1F4E79");
            editar.Clicked += (_, _) => MostrarPicto(actual, () => seleccion.Volver(actual.Id));
            var quitar = CrearBoton(T("Quitar de aquí"), "#B00020");
            quitar.Clicked += (_, _) =>
            {
                ids.Remove(actual.Id);
                seleccion.Volver(null);
            };
            lista.Add(CrearFila(antes, despues, editar, quitar));
        }

        if (pictos.Count < seleccion.Maximo)
        {
            var anadir = CrearBoton(TF($"＋ Añadir pictos {seleccion.Destino}"), "#1F4E79");
            anadir.Clicked += (_, _) => MostrarSelector(seleccion,
                AstericsImporter.BuscarPrincipal(_tableros.Lista, _tarjetas), carpeta: null, () => seleccion.Volver(null));
            lista.Add(anadir);
        }

        lista.Add(new Label { Text = seleccion.Nota, TextColor = Color.FromArgb("#555555") });
        Mostrar(seleccion.Titulo, MostrarMenu, lista);
    }
}

namespace CommIA;

// Importar tableros de AsTeRICS Grid: sumarlos a los que hay o sustituir los importados antes.
public partial class ParentsPage
{
    // Lo que ha hecho la última importación y la copia para deshacerla.
    private string _resultadoImportar = "";
    private string? _copiaImportar;

    private void MostrarImportar()
    {
        var lista = NuevaLista();
        var aviso = new Label { TextColor = Color.FromArgb("#1A1A1A"), IsVisible = false };
        void Avisar(string texto)
        {
            aviso.Text = texto;
            aviso.IsVisible = true;
        }
        void Explicar(string texto) => lista.Add(new Label { Text = texto, TextColor = Color.FromArgb("#1A1A1A") });

        var importados = _tableros.Lista.Count(t => !t.EsPropio);
        lista.Add(CrearTitulo(T("Antes de importar se guarda una copia de todo. Si no te gusta el resultado, podrás deshacerlo.")));
        lista.Add(aviso);
        if (importados == 0)
        {
            var elegir = CrearBoton(T("Elegir el archivo .grd"), "#1F4E79");
            elegir.Clicked += async (_, _) => await EjecutarAsync(SustituirAsync, Avisar, MostrarImportado);
            lista.Add(elegir);
        }
        else
        {
            lista.Add(CrearTitulo(T("Añadir a lo que tengo")));
            Explicar(T("Tus pantallas, la principal y las barras no se tocan. Las del archivo se suman, y las que ya tengas no se repiten."));
            var anadir = CrearBoton(T("➕ Añadir"), "#1F4E79");
            anadir.Clicked += async (_, _) => await EjecutarAsync(AnadirArchivoAsync, Avisar, MostrarImportado);
            lista.Add(anadir);

            lista.Add(CrearTitulo(T("Sustituir lo importado")));
            Explicar(TF($"Se quitan las {importados} pantallas importadas, con las fotos, voces y cambios que hayas hecho en ellas, y se ponen las del archivo. Las que has creado o añadido en TeTe se quedan."));
            var sustituir = CrearBoton(T("🔄 Sustituir"), "#1F4E79");
            ConConfirmacion(sustituir, TF($"Pulsa otra vez: quitará {importados} pantallas"),
                () => EjecutarAsync(SustituirAsync, Avisar, MostrarImportado));
            lista.Add(sustituir);
        }
        lista.Add(CrearTitulo(T("Pantallas de ejemplo de TeTe")));
        Explicar(T("Un vocabulario básico con dibujos de ARASAAC: lo principal, comida, bebidas y juguetes. Se suma a lo que tengas, en el idioma de la app."));
        var ejemplo = CrearBoton(T("➕ Añadir las de ejemplo"), "#1F4E79");
        ejemplo.Clicked += async (_, _) => await EjecutarAsync(AnadirEjemploAsync, Avisar, MostrarImportado);
        lista.Add(ejemplo);
        Mostrar(T("Importar pantallas"), MostrarAjustes, lista);
    }

    private void MostrarImportado()
    {
        var lista = NuevaLista();
        lista.Add(CrearTitulo(_resultadoImportar));
        var ver = CrearBoton(T("Ver todas las pantallas"), "#1F4E79");
        ver.Clicked += (_, _) => MostrarPantallas();
        lista.Add(ver);

        if (_copiaImportar is { } copia)
        {
            var aviso = new Label { TextColor = Color.FromArgb("#1A1A1A"), IsVisible = false };
            var deshacer = CrearBoton(T("↩️ Deshacer la importación"), "#5F5F5F");
            ConConfirmacion(deshacer, T("Pulsa otra vez: volverá a como estaba antes"),
                () => EjecutarAsync(avisar => RestaurarRutaAsync(copia, avisar), texto =>
                {
                    aviso.Text = texto;
                    aviso.IsVisible = true;
                }, MostrarMenu));
            lista.Add(deshacer);
            lista.Add(aviso);
            lista.Add(new Label
            {
                Text = T("También puedes deshacerlo más tarde, en Copia de seguridad: es la que pone «antes de importar». Se perderá lo que cambies desde ahora."),
                TextColor = Color.FromArgb("#555555")
            });
        }
        Mostrar(T("Importación terminada"), MostrarAjustes, lista);
    }

    /// <summary>Lee el archivo elegido. Null si no se elige ninguno. Aquí aún no se cambia nada.</summary>
    private async Task<ImportResult?> LeerArchivoAsync(Action<string> avisar)
    {
        var archivo = await FilePicker.Default.PickAsync();
        if (archivo is null)
            return null;
        avisar(T("Leyendo los tableros…"));
        using var contenido = await archivo.OpenReadAsync();
        return await AstericsImporter.LeerAsync(contenido);
    }

    // Si la copia falla, salta el error y no se importa.
    private async Task CopiarAntesDeImportarAsync(Action<string> avisar)
    {
        var temporal = await CrearCopiaAsync(avisar);
        _copiaImportar = await Task.Run(() => Backup.GuardarAutomatica(temporal, "importar"));
        File.Delete(temporal);
    }

    private static async Task PrepararImagenesAsync(List<Pictogram> tarjetas, Action<string> avisar)
    {
        await AstericsImporter.DescargarImagenesAsync(tarjetas, new Progress<string>(avisar));
        await MarginTrimmer.AjustarAsync(tarjetas, new Progress<string>(avisar));
    }

    private async Task<bool> AnadirArchivoAsync(Action<string> avisar)
    {
        return await LeerArchivoAsync(avisar) is { } resultado &&
            await AnadirAsync(resultado.Tarjetas, resultado.Tableros, avisar);
    }

    private async Task<bool> AnadirEjemploAsync(Action<string> avisar)
    {
        var (tarjetas, tableros) = StarterBoards.Crear();
        foreach (var picto in tarjetas)
        {
            // Si ya los tenía y los ha cambiado, no son el mismo picto. Los que sigan iguales se unen solos.
            picto.Id = $"picto_{Guid.NewGuid():N}";
            picto.Comun = null;
        }
        return await AnadirAsync(tarjetas, tableros, avisar);
    }

    private async Task<bool> AnadirAsync(List<Pictogram> tarjetas, BoardSettings tableros, Action<string> avisar)
    {
        // Las añadidas pasan a ser propias: se pueden eliminar y no se van al sustituir lo importado.
        var destinos = new Dictionary<string, string>();
        var nuevas = new List<Board>();
        foreach (var tablero in tableros.Lista)
        {
            // Uno exportado antes desde TeTe vuelve con «ag_» delante.
            var id = tablero.EsPropio ? tablero.Id : Board.Propio + tablero.Id;
            if ((_tableros.Buscar(tablero.Id) ?? _tableros.Buscar(id) ??
                    (tablero.EsPropio ? null : _tableros.Buscar(tablero.Id["ag_".Length..]))) is { } yaEsta)
            {
                destinos[tablero.Id] = yaEsta.Id;
                continue;
            }
            destinos[tablero.Id] = id;
            nuevas.Add(tablero);
        }
        var repetidas = tableros.Lista.Count - nuevas.Count;
        if (nuevas.Count == 0)
        {
            avisar(T("Ya tienes todas esas pantallas. No se ha cambiado nada."));
            return false;
        }

        var principal = tableros.Buscar(tableros.Inicio);
        var idsNuevas = nuevas.Select(t => t.Id).ToHashSet();
        var pictos = tarjetas.Where(t => t.Categoria is not null && idsNuevas.Contains(t.Categoria)).ToList();
        await CopiarAntesDeImportarAsync(avisar);
        await PrepararImagenesAsync(pictos, avisar);

        foreach (var picto in pictos)
        {
            picto.Categoria = destinos[picto.Categoria!];
            if (picto.Destino is not null && destinos.TryGetValue(picto.Destino, out var destino))
                picto.Destino = destino;
        }
        var nombres = _tableros.Lista.Select(t => t.Nombre).ToHashSet(StringComparer.CurrentCultureIgnoreCase);
        foreach (var tablero in nuevas)
        {
            tablero.Id = destinos[tablero.Id];
            var nombre = tablero.Nombre;
            for (var n = 2; !nombres.Add(tablero.Nombre); n++)
                tablero.Nombre = $"{nombre} ({n})";
        }

        _tarjetas.AddRange(pictos);
        _tableros.Lista.AddRange(nuevas);
        PictogramLinker.Unir(_tarjetas);
        PictogramStore.Guardar(_tarjetas, _tableros);

        _resultadoImportar = TF($"Pantallas añadidas: {nuevas.Count}.");
        if (repetidas > 0)
            _resultadoImportar += " " + TF($"Ya tenías {repetidas}, y no se han tocado.");
        if (principal is not null && nuevas.Contains(principal))
            _resultadoImportar += "\n\n" + TF($"Para llegar a ellas, abre tu pantalla principal, toca un hueco ＋, pulsa Crear un picto nuevo y elige que abra {principal.Nombre}.");
        return true;
    }

    private async Task<bool> SustituirAsync(Action<string> avisar)
    {
        if (await LeerArchivoAsync(avisar) is not { } resultado)
            return false;
        var sinEstrenar = !PictogramStore.HayDatos; // Antes de la copia, que ya guarda.
        await CopiarAntesDeImportarAsync(avisar);
        await PrepararImagenesAsync(resultado.Tarjetas, avisar);
        if (sinEstrenar)
        {
            // Recién instalada, trae su propio vocabulario: las pantallas de ejemplo solo estorbarían.
            _tarjetas.Clear();
            _tableros = new BoardSettings { IdiomaVoz = _tableros.IdiomaVoz, Perdido = _tableros.Perdido };
        }

        resultado.Tableros.VerEnGrande = _tableros.VerEnGrande;
        resultado.Tableros.Intensidad = _tableros.Intensidad;
        resultado.Tableros.SinPaginas = _tableros.SinPaginas;
        resultado.Tableros.IdiomaVoz = _tableros.IdiomaVoz;
        resultado.Tableros.Unificado = true;
        resultado.Tableros.Perdido = _tableros.Perdido;
        resultado.Tableros.VolverSolo = _tableros.VolverSolo;
        foreach (var tablero in resultado.Tableros.Lista)
            tablero.Fijada = _tableros.Buscar(tablero.Id)?.Fijada == true;

        // Solo se sustituye lo importado antes; los pictos y las pantallas propias no se tocan.
        var propias = _tableros.Lista.Where(t => t.EsPropio).ToList();
        var anteriores = _tableros.Lista.Where(t => !t.EsPropio).Select(t => t.Id).ToHashSet();
        var importadas = resultado.Tableros.Lista.Count;
        resultado.Tableros.Lista.AddRange(propias);
        if (propias.Any(t => t.Id == _tableros.Inicio))
            resultado.Tableros.Inicio = _tableros.Inicio;

        // La barra y la versión corta se mantienen: cada picto se cambia por el nuevo de igual palabra y tablero.
        IEnumerable<string> Actualizar(List<string> ids)
        {
            foreach (var id in ids)
            {
                var viejo = _tarjetas.FirstOrDefault(t => t.Id == id);
                var nuevo = viejo?.Categoria is not null && anteriores.Contains(viejo.Categoria)
                    ? resultado.Tarjetas.FirstOrDefault(t => t.Categoria == viejo.Categoria && t.Palabra == viejo.Palabra)
                    : viejo;
                if (nuevo is not null)
                    yield return nuevo.Id;
            }
        }
        resultado.Tableros.Barra.AddRange(Actualizar(_tableros.Barra));
        resultado.Tableros.Corta.AddRange(Actualizar(_tableros.Corta));
        if (_tableros.Inicio == BoardSettings.InicioCorto && resultado.Tableros.Corta.Count > 0)
            resultado.Tableros.Inicio = BoardSettings.InicioCorto;

        _tarjetas.RemoveAll(t => t.Categoria is not null && anteriores.Contains(t.Categoria));
        _tarjetas.AddRange(resultado.Tarjetas);
        PictogramLinker.Unir(_tarjetas);
        _tableros = resultado.Tableros;
        PictogramStore.Guardar(_tarjetas, _tableros);
        _resultadoImportar = TF($"Pantallas importadas: {importadas}. Se empieza por {NombreDe(_tableros.Inicio)}.");
        return true;
    }
}

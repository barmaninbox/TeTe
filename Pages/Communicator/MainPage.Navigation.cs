namespace CommIA;

// Pasar de una pantalla a otra, y de página.
public partial class MainPage
{
    private void OnPaginaAnterior(object? sender, EventArgs e) => CambiarPagina(-1);

    private void OnPaginaSiguiente(object? sender, EventArgs e) => CambiarPagina(1);

    private void CambiarPagina(int salto)
    {
        if (_nivel is null)
            return;
        CancelarVuelta();
        QuitarEnGrande();
        _paginas[_nivel] = _paginas.GetValueOrDefault(_nivel) + salto;
        _ultimoCambio = Environment.TickCount64;
        MostrarTarjetas();
    }

    /// <summary>Lo que abre un picto; null si solo habla o si está vacío lo que abriría.</summary>
    private string? DestinoDe(List<Pictogram> todas, Pictogram tarjeta)
    {
        if (tarjeta.Destino is Pictogram.IrACasa or Pictogram.IrAtras)
            return tarjeta.Destino;
        var destino = tarjeta.Destino;
        return destino is not null && PictosDe(todas, destino).Count > 0 ? destino : null;
    }

    private void Abrir(string destino)
    {
        if (destino == Pictogram.IrACasa)
        {
            IrACasa();
        }
        else if (destino == Pictogram.IrAtras)
        {
            IrAtras();
        }
        else if (destino != _nivel)
        {
            // Si ya se ha pasado por ella, se vuelve a ese punto: así ⬅ no repite las idas y venidas.
            if (_camino.Contains(destino))
                while (_camino.Pop() != destino) { }
            else
                _camino.Push(_nivel);
            _paginas.Remove(destino); // Un tablero se abre siempre por el principio.
            Cambiar(destino);
        }
    }

    private void IrACasa()
    {
        _paginas.Clear(); // La casa lleva siempre a la primera página.
        _camino.Clear();
        Cambiar(_tableros.Inicio);
    }

    private void IrAtras()
    {
        if (_camino.TryPop(out var anterior))
            Cambiar(anterior);
    }

    private void Cambiar(string? nivel)
    {
        CancelarVuelta();
        QuitarEnGrande();
        _nivel = nivel;
        if (_nivel == _tableros.Inicio)
            _camino.Clear();
        _ultimoCambio = Environment.TickCount64;
        MostrarTarjetas();
    }

    private void OnCasa(object? sender, EventArgs e) => IrACasa();

    private void OnVolver(object? sender, EventArgs e) => IrAtras();

    // El botón Atrás de Android vuelve a la pantalla anterior.
    protected override bool OnBackButtonPressed()
    {
        if (_camino.Count == 0)
            return base.OnBackButtonPressed();
        IrAtras();
        return true;
    }
}

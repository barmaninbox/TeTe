namespace CommIA;

// En el móvil, pasar de página arrastrando el dedo a los lados.
public partial class MainPage
{
    // Con muy poco basta: a un niño le cuesta hacer un gesto largo y recto.
    private const double MinimoArrastre = 24;

    // Si hay más páginas a cada lado, aunque no se vean las flechas.
    private bool _hayAnterior;
    private bool _haySiguiente;

    private double _arrastreX;
    private double _arrastreY;

    /// <summary>
    /// Hay que ponerlo en cada picto y también en el tablero: el dedo lo recibe lo que tenga debajo,
    /// y puede empezar en un hueco. Con dos dedos, o la mano apoyada, también vale.
    /// </summary>
    private void AnadirDeslizar(View vista)
    {
        for (var dedos = 1; dedos <= 2; dedos++)
        {
            var gesto = new PanGestureRecognizer { TouchPoints = dedos };
            gesto.PanUpdated += (_, e) => Arrastrar(e.StatusType, e.TotalX, e.TotalY);
            vista.GestureRecognizers.Add(gesto);
        }
    }

    private void Arrastrar(GestureStatus estado, double x, double y)
    {
        switch (estado)
        {
            case GestureStatus.Running:
                (_arrastreX, _arrastreY) = (x, y);
                break;
            case GestureStatus.Completed:
                // Al soltar llega un aviso por cada gesto puesto: solo cuenta el primero.
                (x, y) = (_arrastreX, _arrastreY);
                _arrastreX = _arrastreY = 0;
                // Puede ir algo torcido, pero no de arriba abajo.
                if (Math.Abs(x) >= MinimoArrastre && Math.Abs(x) > Math.Abs(y) * 0.8)
                    PasarPagina(x < 0 ? 1 : -1);
                break;
            default:
                _arrastreX = _arrastreY = 0;
                break;
        }
    }

    private void PasarPagina(int salto)
    {
        var hayMas = DeviceOptions.Deslizar && BarraMovil.IsVisible &&
            (salto > 0 ? _haySiguiente : _hayAnterior);
        if (!hayMas)
            return;
        CambiarPagina(salto);
        // Aquí el dedo ya se ha levantado: se puede tocar un picto antes que al abrir una carpeta.
        _ultimoCambio -= 400;

        // La página entra por el lado del que se tira, para que se note que ha cambiado.
        BoardGrid.TranslationX = salto * _ancho * 0.3;
        _ = BoardGrid.TranslateToAsync(0, 0, 130, Easing.CubicOut);
    }
}

namespace CommIA;

// Volver sola a la principal después de tocar un picto en una pantalla que no está fijada.
public partial class MainPage
{
    // Cambia con cada toque: si llega otro mientras se espera, manda el último.
    private int _turnoVuelta;
    private bool _vueltaPendiente;

    private bool PuedeVolverSola =>
        _tableros.VolverSolo && _nivel != _tableros.Inicio &&
        _tableros.Buscar(_nivel) is { Fijada: false, EsTeclado: false };

    /// <summary>Dice el picto y, si toca, vuelve a la principal cuando ha terminado de sonar.</summary>
    private async Task DecirYVolverAsync(Pictogram tarjeta, bool deBarra)
    {
        // Los de la barra de abajo están en todas las pantallas: tocarlos no hace volver, ni lo impide.
        if (!PuedeVolverSola || (deBarra && !_vueltaPendiente))
        {
            CancelarVuelta();
            await Speech.DecirAsync(tarjeta);
            return;
        }

        var turno = ++_turnoVuelta;
        _vueltaPendiente = true;
        // Un mínimo, para que se vea lo que se ha tocado aunque no tenga voz.
        await Task.WhenAll(Speech.DecirYEsperarAsync(tarjeta, CancellationToken.None),
            Task.Delay(_tableros.VerEnGrande ? 1500 : 700));
        if (turno != _turnoVuelta)
            return;
        _vueltaPendiente = false;
        if (_aLaVista && _perdido is null)
            IrACasa();
    }

    private void CancelarVuelta()
    {
        _turnoVuelta++;
        _vueltaPendiente = false;
    }
}

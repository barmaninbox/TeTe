namespace CommIA;

// Copias de seguridad.
public partial class ParentsPage
{
    private void MostrarCopias()
    {
        var lista = NuevaLista();
        var aviso = new Label { TextColor = Color.FromArgb("#1A1A1A"), IsVisible = false };
        void Avisar(string texto)
        {
            aviso.Text = texto;
            aviso.IsVisible = true;
        }

        var guardar = CrearBoton(T("Guardar una copia en Descargas"), "#1F4E79");
        guardar.Clicked += async (_, _) => await EjecutarAsync(GuardarCopiaAsync, Avisar, MostrarCopias);
        var enviar = CrearBoton(T("Enviar una copia a Drive u otra app"), "#1F4E79");
        enviar.Clicked += async (_, _) => await EjecutarAsync(EnviarCopiaAsync, Avisar, MostrarCopias);
        var restaurar = CrearBoton(T("Restaurar una copia"), "#1F4E79");
        ConConfirmacion(restaurar, T("Pulsa otra vez: sustituirá todo lo que hay ahora"),
            () => EjecutarAsync(RestaurarCopiaAsync, Avisar, MostrarMenu));

        lista.Add(CrearTitulo(T("La copia lleva los pictos, los tableros, las fotos y las voces.")));
        lista.Add(guardar);
        lista.Add(enviar);
        lista.Add(restaurar);
        lista.Add(aviso);

        var automaticas = Backup.Automaticas();
        if (automaticas.Count > 0)
            lista.Add(CrearTitulo(T("Copias automáticas de este dispositivo. Toca una para volver a ella.")));
        foreach (var (ruta, descripcion) in automaticas)
        {
            var volver = CrearBoton(descripcion, "#1F4E79");
            ConConfirmacion(volver, T("Pulsa otra vez: sustituirá todo lo que hay ahora"),
                () => EjecutarAsync(avisar => RestaurarRutaAsync(ruta, avisar), Avisar, MostrarMenu));
            lista.Add(volver);
        }
        Mostrar(T("Copia de seguridad"), MostrarMenu, lista);
    }

    private async Task<string> CrearCopiaAsync(Action<string> avisar)
    {
        avisar(T("Preparando la copia…"));
        PictogramStore.Guardar(_tarjetas, _tableros); // La copia incluye los últimos cambios.
        return await Backup.CrearAsync();
    }

    private async Task<bool> GuardarCopiaAsync(Action<string> avisar)
    {
        var ruta = await CrearCopiaAsync(avisar);
        avisar(await Backup.LlevarADescargasAsync(ruta)
            ? TF($"Copia guardada en Descargas, carpeta TeTe: {Path.GetFileName(ruta)}")
            : T("Este dispositivo no permite guardar en Descargas. Usa el botón de enviar."));
        return false;
    }

    private async Task<bool> EnviarCopiaAsync(Action<string> avisar)
    {
        var ruta = await CrearCopiaAsync(avisar);
        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = T("Copia de TeTe"),
            File = new ShareFile(ruta)
        });
        avisar(T("Copia preparada. Comprueba que ha llegado a donde la has enviado."));
        return false;
    }

    private async Task<bool> RestaurarCopiaAsync(Action<string> avisar)
    {
        var archivo = await FilePicker.Default.PickAsync();
        if (archivo is null)
            return false;

        avisar(T("Restaurando la copia…"));
        using var contenido = await archivo.OpenReadAsync();
        await Backup.RestaurarAsync(contenido);
        Recargar();
        return true;
    }

    private async Task<bool> RestaurarRutaAsync(string ruta, Action<string> avisar)
    {
        avisar(T("Restaurando la copia…"));
        using var contenido = File.OpenRead(ruta);
        await Backup.RestaurarAsync(contenido);
        Recargar();
        return true;
    }
}

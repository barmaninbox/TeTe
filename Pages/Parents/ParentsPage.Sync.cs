namespace CommIA;

// Compartir la configuración entre dispositivos por Google Drive.
public partial class ParentsPage
{
    private static string ResumenSincronizacion() =>
        !DriveSync.Vinculado ? T("Compartir los pictos entre la tableta y el móvil")
        : DriveSync.Problema != "" ? "⚠️ " + DriveSync.Problema
        : !DriveSync.Principal ? T("Este dispositivo recibe los cambios")
        : DriveSync.Pendiente ? T("⚠️ Hay cambios sin subir")
        : DriveSync.EsperandoWifi ? T("⚠️ Sin wifi: Drive puede estar esperando para subirlo")
        : T("Este es el principal. Entregado a Drive ✓");

    private void MostrarSincronizar()
    {
        var lista = NuevaLista();
        var aviso = new Label { FontSize = 16, TextColor = Color.FromArgb("#1A1A1A"), IsVisible = false };
        void Avisar(string texto)
        {
            aviso.Text = texto;
            aviso.IsVisible = true;
        }

        Button Accion(string texto, string color, string? pregunta, Func<Action<string>, Task<bool>> tarea)
        {
            var boton = CrearBoton(texto, color);
            ConConfirmacion(boton, pregunta, () => EjecutarAsync(tarea, Avisar, MostrarSincronizar));
            lista.Add(boton);
            return boton;
        }

        if (!DriveSync.Vinculado)
        {
            lista.Add(CrearTitulo(T("Los pictos se comparten por un archivo de tu Google Drive. Al elegirlo, usa la misma cuenta en todos los dispositivos.")));
            lista.Add(CrearTitulo(T("1. En el dispositivo donde editas los pictos:")));
            Accion(T("Crear el archivo en Drive"), "#1F4E79", null, async avisar =>
            {
                avisar(T("Toca ☰, elige Drive y pulsa Guardar. Después se subirá todo…"));
                PictogramStore.Guardar(_tarjetas, _tableros);
                return await DriveSync.CrearAsync();
            });
            lista.Add(CrearTitulo(T("2. Después, en los demás:")));
            Accion(T("Unirse a un archivo que ya existe"), "#1F4E79", T("Pulsa otra vez: sustituirá lo que hay en este dispositivo"), async avisar =>
            {
                avisar(T("Toca ☰, elige Drive y después el archivo de TeTe…"));
                if (!await DriveSync.UnirseAsync())
                    return false;
                Recargar();
                return true;
            });
        }
        else
        {
            lista.Add(CrearTitulo(ResumenSincronizacion()));
            lista.Add(new Label { Text = DriveSync.Detalle(), TextColor = Color.FromArgb("#555555") });
            if (DriveSync.EsperandoWifi)
                lista.Add(new Label
                {
                    Text = T("Conéctate a una wifi y se subirá solo. Para usar los datos del móvil: app de Drive, ☰, Ajustes, y desactiva «Transferir archivos solo por Wi-Fi»."),
                    TextColor = Color.FromArgb("#1A1A1A")
                });
            if (DriveSync.Principal)
            {
                lista.Add(new Label { Text = T("Los cambios guardados se suben solos al salir del modo padres. Drive puede tardar unos minutos en enseñarlos."), TextColor = Color.FromArgb("#555555") });
                Accion(T("Subir ahora"), "#1F4E79", null, async avisar =>
                {
                    avisar(T("Subiendo a Drive…"));
                    PictogramStore.Guardar(_tarjetas, _tableros);
                    if (!await DriveSync.SubirAsync())
                        throw new InvalidOperationException(T("ahora el principal es otro dispositivo. Este pasa a recibir los cambios."));
                    return true;
                });
            }
            else
            {
                Accion(T("Buscar cambios"), "#1F4E79", null, async avisar =>
                {
                    avisar(T("Mirando en Drive…"));
                    var nueva = await DriveSync.BuscarCambiosAsync();
                    avisar(nueva is null
                        ? T("Ya tienes lo último. Si acabas de cambiar algo en el otro dispositivo, espera unos minutos.")
                        : TF($"Hay cambios de {nueva.Nombre}, del {nueva.Fecha:dd/MM HH:mm}. Pulsa Recibir."));
                    return false;
                });
                Accion(T("Recibir los cambios"), "#1B5E20", T("Pulsa otra vez: sustituirá los pictos de este dispositivo"), async avisar =>
                {
                    avisar(T("Recibiendo de Drive…"));
                    await DriveSync.RecibirAsync();
                    Recargar();
                    return true;
                });
                lista.Add(new Label
                {
                    Text = T("Si el otro dispositivo se pierde o se rompe, puedes seguir editando desde este:"),
                    TextColor = Color.FromArgb("#555555")
                });
                Accion(T("Convertir este en el principal"), "#5F5F5F", T("Pulsa otra vez: el otro dejará de poder subir cambios"), async avisar =>
                {
                    avisar(T("Un momento…"));
                    await DriveSync.TomarMandoAsync();
                    return true;
                });
            }

            Accion(T("Dejar de sincronizar"), "#5F5F5F", T("Pulsa otra vez: los pictos se quedan aquí, pero sin compartir"), _ =>
            {
                DriveSync.Desvincular();
                return Task.FromResult(true);
            });
        }

        lista.Add(aviso);
        Mostrar(T("Sincronizar con Drive"), MostrarMenu, lista);
    }

    private async Task BuscarCambiosAlEntrarAsync()
    {
        if (!DriveSync.Vinculado)
            return;
        if (DriveSync.Problema != "" || DriveSync.EsperandoWifi)
        {
            MostrarEstado(ResumenSincronizacion(), error: true);
            return;
        }
        if (DriveSync.Principal)
            return;
        try
        {
            if (await DriveSync.BuscarCambiosAsync() is { } nueva)
                MostrarEstado(TF($"Hay cambios nuevos de {nueva.Nombre}. Entra en «Sincronizar con Drive» para recibirlos."), error: false);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Sin comprobar Drive: {ex.Message}");
        }
    }
}

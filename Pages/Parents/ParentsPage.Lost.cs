namespace CommIA;

// Los datos del botón «Me he perdido».
public partial class ParentsPage
{
    private void MostrarPerdido()
    {
        var datos = _tableros.Perdido;
        var lista = NuevaLista();
        lista.Add(new Label
        {
            Text = T("Pone un botón 🆘 arriba en el comunicador. Al tocarlo, pide ayuda en voz alta y enseña vuestros teléfonos a quien esté cerca."),
            TextColor = Color.FromArgb("#1A1A1A")
        });
        lista.Add(CrearInterruptor(T("Poner el botón en este dispositivo"), DeviceOptions.BotonPerdido, activo =>
        {
            DeviceOptions.BotonPerdido = activo;
            if (activo && datos.ConTelefono.Count == 0)
                MostrarEstado(T("Escribe algún teléfono y pulsa Guardar: sin él, el botón no sale."), error: true);
        }));

        var nombre = CrearCampo(datos.Nombre);
        var frase = CrearCampo(datos.Frase);
        frase.Placeholder = datos.FraseHabitual;
        nombre.TextChanged += (_, _) =>
        {
            datos.Nombre = nombre.Text ?? "";
            frase.Placeholder = datos.FraseHabitual;
        };
        frase.TextChanged += (_, _) => datos.Frase = frase.Text ?? "";
        lista.Add(CrearTitulo(T("Su nombre")));
        lista.Add(nombre);
        lista.Add(CrearTitulo(T("Lo que dice y se lee")));
        lista.Add(frase);
        lista.Add(new Label
        {
            Text = T("Si lo dejas vacío, dice la frase en gris. Puedes añadir algo que ayude, como «No hablo, pero te entiendo»."),
            TextColor = Color.FromArgb("#555555")
        });
        var escuchar = CrearBoton(T("Escuchar"), "#1F4E79");
        escuchar.Clicked += async (_, _) => await Speech.DecirAsync(datos.FraseCompleta);
        lista.Add(escuchar);

        // Los que están vacíos no estorban: no salen en la pantalla.
        while (datos.Contactos.Count < LostSettings.MaximoContactos)
            datos.Contactos.Add(new LostContact());
        lista.Add(CrearTitulo(T("A quién llamar")));
        var ejemplos = new[] { T("papá"), T("mamá"), T("otra persona") };
        for (var i = 0; i < LostSettings.MaximoContactos; i++)
        {
            var contacto = datos.Contactos[i];
            var quien = CrearCampo(contacto.Nombre);
            quien.Placeholder = ejemplos[i];
            quien.TextChanged += (_, _) => contacto.Nombre = quien.Text ?? "";
            var telefono = CrearCampo(contacto.Telefono);
            telefono.Placeholder = T("Teléfono");
            telefono.Keyboard = Keyboard.Telephone;
            telefono.TextChanged += (_, _) => contacto.Telefono = telefono.Text ?? "";
            var fila = new Grid
            {
                ColumnSpacing = 8,
                ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) }
            };
            fila.Add(quien, column: 0, row: 0);
            fila.Add(telefono, column: 1, row: 0);
            lista.Add(fila);
        }

        var tiempos = new[] { 15, 30, 60, 120, 0 };
        var cierre = new Picker { TextColor = Color.FromArgb("#1A1A1A"), BackgroundColor = Colors.White, FontSize = 18 };
        foreach (var segundos in tiempos)
            cierre.Items.Add(segundos == 0 ? T("Cuando se pulse Cerrar") : TF($"A los {segundos} segundos"));
        cierre.SelectedIndex = Math.Max(0, Array.IndexOf(tiempos, datos.Segundos));
        cierre.SelectedIndexChanged += (_, _) => datos.Segundos = tiempos[Math.Max(0, cierre.SelectedIndex)];
        lista.Add(CrearTitulo(T("Cuándo se cierra sola")));
        lista.Add(cierre);

        if (LostAlert.TieneLinea && LostAlert.PuedeAvisar)
        {
            lista.Add(CrearTitulo(T("Avisaros de dónde está")));
            lista.Add(CrearInterruptorAviso());
            lista.Add(new Label
            {
                Text = T("Manda un SMS a esos teléfonos con un enlace al mapa. Espera 10 segundos, por si se ha tocado sin querer, y no manda otro hasta pasados 5 minutos. Cada SMS cuesta lo que cobre tu compañía. Hacen falta cobertura y la ubicación activada."),
                TextColor = Color.FromArgb("#555555")
            });
        }
        else if (!LostAlert.TieneLinea)
        {
            lista.Add(new Label
            {
                Text = T("Este dispositivo no tiene SIM: no puede llamar ni mandar un SMS. Enseñará los teléfonos muy grandes para que llame quien lo encuentre."),
                TextColor = Color.FromArgb("#1A1A1A")
            });
        }
        lista.Add(new Label
        {
            Text = T("El nombre y los teléfonos se guardan aquí, en las copias y en tu Drive si sincronizas. Al pulsar el botón los puede ver cualquiera."),
            TextColor = Color.FromArgb("#555555")
        });
        Mostrar(T("Me he perdido"), MostrarMenu, lista);
    }

    private Grid CrearInterruptorAviso()
    {
        var interruptor = new Switch { IsToggled = DeviceOptions.AvisarPerdido, VerticalOptions = LayoutOptions.Center };
        var texto = T("Mandar un SMS con su ubicación");
        SemanticProperties.SetDescription(interruptor, texto);
        interruptor.Toggled += async (_, e) =>
        {
            DeviceOptions.AvisarPerdido = e.Value;
            if (!e.Value)
                return;
            string? falta;
            try
            {
                falta = await LostAlert.PedirPermisosAsync();
            }
            catch (Exception ex)
            {
                falta = TF($"No se pudo completar: {ex.Message}");
            }
            if (falta is null)
                return;
            interruptor.IsToggled = false;
            DeviceOptions.AvisarPerdido = false;
            MostrarEstado(falta, error: true);
        };
        var titulo = CrearTitulo(texto);
        titulo.VerticalOptions = LayoutOptions.Center;
        return CrearFilaInterruptor(interruptor, titulo);
    }
}

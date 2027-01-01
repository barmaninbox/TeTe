using Microsoft.Maui.Controls.Shapes;

namespace CommIA;

// El manual, siempre disponible y sin internet.
public partial class ParentsPage
{
    // Sin los que no valen para la versión de Google Play.
    private static string[] Juntar(params string?[] pasos) => pasos.OfType<string>().ToArray();

    private const string WebPrivacidad = "https://github.com/barmaninbox/TeTe/blob/HEAD/PRIVACY.md";

    private async void AbrirPrivacidad()
    {
        try { await Browser.Default.OpenAsync(WebPrivacidad, BrowserLaunchMode.External); }
        catch (Exception) { await DisplayAlertAsync(T("Privacidad"), WebPrivacidad, T("Cerrar")); }
    }

    private record TemaManual(string Icono, string Titulo, string[] Pasos, string? TextoIr = null, Action? Ir = null);

    private TemaManual[] TemasManual() => new TemaManual[]
    {
        new("👆", T("Cómo se usa el comunicador"), new[]
        {
            T("Al tocar un picto suena la palabra. Si se toca otro, la anterior se corta."),
            T("Una carpeta, como BEBIDAS, abre sus pictos."),
            T("🏠 vuelve a la pantalla principal y ⬅ a la pantalla anterior."),
            T("Los pictos de la barra de abajo están siempre a la vista."),
            T("En el móvil se cambia de página con ❮ y ❯, o arrastrando a los lados. Los puntos indican en cuál estás.")
        }),
        new("💬", T("Hacer frases"), new[]
        {
            T("En Ajustes, activa la barra de frase. Se elige en cada dispositivo."),
            T("Cada picto que se toca suena y se añade arriba. Caben ocho. Las carpetas no se añaden. Si se toca el mismo varias veces seguidas, entra solo una."),
            T("▶ enseña los pictos en grande, uno detrás de otro, mientras suenan."),
            T("⌫ quita el último. Si se mantiene pulsado un segundo, los quita todos."),
            T("Para cambiar uno de en medio, se toca en la barra: queda marcado en azul. ⌫ lo quita y el siguiente picto que se toque entra en ese hueco."),
            T("Tocar otra vez el picto marcado quita la marca."),
            T("Un toque en la pantalla cierra la frase."),
            T("El botón de los tres puntos unidos la envía como una imagen, por WhatsApp u otra app. Hay que activarlo en Ajustes.")
        }, T("Ajustes"), MostrarAjustes),
        new("💙", T("Consejos para usarlo con él"), new[]
        {
            T("Toca tú primero el picto mientras lo dices, y dáselo enseguida."),
            T("Espera unos segundos sin guiarle la mano."),
            T("Una mirada, un gesto o un sonido también son una respuesta."),
            T("No muevas los pictos de sitio: muchos niños aprenden dónde está cada uno."),
            T("Cambia una sola cosa cada vez y déjala unos días."),
            T("Ten los pictos principales en papel, por si se acaba la batería.")
        }),
        new("🖼️", T("Cambiar la foto, la palabra o la voz"), new[]
        {
            T("En el menú, entra en Buscar un picto, escribe su palabra y tócalo."),
            T("Hacer foto usa la cámara y quita el fondo sola. Elegir foto abre la galería."),
            T("Cada picto es único: si está en varias pantallas, lo que cambies en una cambia en todas. Su ficha dice dónde está."),
            T("Si en un sitio tiene que ser diferente, pulsa Hacerlo distinto solo aquí."),
            T("Buscar en ARASAAC enseña dibujos de su catálogo gratuito. Necesita internet solo para buscarlos: el que elijas queda guardado."),
            T("Si hay dos distintos con la misma palabra, la ficha avisa. Usar este en todos sus sitios los junta. Al final de Buscar un picto está la lista de repetidos."),
            T("Si el recorte no queda bien, pulsa Volver a la foto completa."),
            T("Si cambias una foto, o quitas o cambias una grabación por error, pulsa Recuperar. Funciona aunque ya hayas guardado, y guarda la última."),
            T("Para usar tu voz, pulsa Grabar mi voz, habla y pulsa Parar. Escuchar lo comprueba."),
            T("Pulsa Guardar.")
        }, T("Buscar un picto"), () => MostrarBuscador("", MostrarMenu)),
        new("➕", T("Añadir, mover u ocultar pictos"), new[]
        {
            T("Abre la pantalla que quieras cambiar."),
            T("Para añadir un picto, toca un hueco ＋. Puedes crear uno nuevo o poner uno que ya existe. Si escribes una palabra que ya tienes, te lo dice y te deja usar ese."),
            T("Si el tablero está lleno, pulsa Añadir una fila. Los demás pictos no se mueven, pero quedan algo más bajos."),
            T("En el móvil, los recuadros azules numerados enseñan qué pictos salen en cada página. Si mueves uno a otro recuadro, cambia de página."),
            T("Para mover, activa Mover pictos, toca uno y después el sitio donde lo quieres."),
            T("Para ocultar uno sin borrarlo, abre su ficha y desactiva Mostrar."),
            T("Para hacer una pantalla nueva, entra en Todas las pantallas y pulsa Crear una pantalla. Después añade pictos que ya existen y pulsa Hacerla la pantalla principal, si quieres que se abra al empezar."),
            T("Para poner una sección en una pantalla, toca un hueco ＋, pulsa Crear un picto nuevo y elige arriba qué pantalla abre, o crea una nueva. En un picto que ya existe, está en Pantalla que abre al tocarlo."),
            T("Para cambiar el nombre de una pantalla, ábrela: el nombre está debajo de los pictos."),
            T("Para quitarlo de una pantalla, abre su ficha desde ella y pulsa Quitar picto. En las demás sigue. Hasta que guardes, puedes recuperarlo con el botón de abajo."),
            T("Pulsa Guardar.")
        }, T("Todas las pantallas"), MostrarPantallas),
        new("📌", T("Elegir la barra de abajo"), new[]
        {
            TF($"Caben {BoardSettings.MaximoBarra} pictos en la tableta. En el móvil se ven los {BoardSettings.MaximoBarraMovil} primeros, o {BoardSettings.MaximoBarraMovilAmpliada} si lo activas ahí."),
            T("Para añadir, recorre sus tableros y toca los que quieras. No hace falta saber el nombre."),
            T("Añade los que necesite siempre a mano, como NO o AYUDA."),
            T("Toca uno de la barra para moverlo, editarlo o quitarlo.")
        }, T("Barra de abajo"), () => MostrarBarra(null)),
        new("📱", T("Preparar la versión corta para el móvil"), new[]
        {
            TF($"Elige hasta {BoardSettings.MaximoCorta} pictos. Son los mismos de sus tableros, no copias."),
            T("Recorre sus tableros y toca los que quieras. Las carpetas se abren, y dentro se pueden añadir enteras."),
            T("Solo en el móvil, activa Abrir TeTe con la versión corta en este dispositivo."),
            T("Pulsa Guardar.")
        }, T("Versión corta"), () => MostrarCorta(null)),
        new("🎨", T("Colores, tamaño y pantalla de inicio"), new[]
        {
            T("En Ajustes puedes elegir colores suaves, vivos o muy vivos."),
            T("El color de un picto se cambia en su ficha. Salen primero los de su pantalla, y con Crear un color puedes hacer el tuyo."),
            T("Ampliar los dibujos quita los márgenes vacíos. Basta con hacerlo una vez."),
            T("Ver el picto en grande al tocarlo ayuda a unos niños y molesta a otros: pruébalo."),
            T("Ahí se elige también qué pantalla se abre al empezar."),
            T("TeTe puede volver sola a la principal al tocar un picto en otra pantalla: se activa en Ajustes. En las que él toque varios seguidos, abre la pantalla y activa 📌 Fijar esta pantalla."),
            T("Ahí también se cambian el idioma de la app y el idioma en que habla, que pueden ser distintos.")
        }, T("Ajustes"), MostrarAjustes),
        new("🆘", T("El botón Me he perdido"), Juntar(
            T("Escribe su nombre y vuestros teléfonos, activa el botón y pulsa Guardar."),
            T("Al tocarlo, dice la frase a todo volumen y enseña los teléfonos. Repetir la dice otra vez."),
            T("Con SIM, quien ayude puede llamar desde ahí."),
            LostAlert.PuedeAvisar ? T("También puede mandaros un SMS con el mapa. Actívalo ahí mismo.") : null,
            T("Sin SIM, como en muchas tabletas, tendrá que llamar desde su propio teléfono."),
            LostAlert.PuedeAvisar ? T("Pruébalo en casa y comprueba que os llega el SMS.") : null,
            T("Enséñaselo jugando: tócalo tú primero y que vea lo que pasa."),
            T("Es una ayuda más: que lleve también vuestros teléfonos en una pulsera o en la ropa.")), T("Me he perdido"), MostrarPerdido),
        new("🔒", T("Fijar TeTe y soltarla"), new[]
        {
            T("En Ajustes, activa Fijar TeTe para que no se salga de ella."),
            T("Se fija al volver al comunicador. Si Android muestra un aviso, acéptalo."),
            T("Se suelta sola al entrar en el modo padres."),
            T("También se suelta con los botones de Android: mantén pulsados a la vez Atrás y Recientes, o desliza hacia arriba y mantén, según el dispositivo."),
            T("Si Android te pide un PIN al soltarla, es el de la tableta. Apúntalo en un sitio seguro.")
        }, T("Ajustes"), MostrarAjustes),
        new("☁️", T("Compartir entre la tableta y el móvil"), new[]
        {
            T("En el dispositivo donde editas, pulsa Crear el archivo en Drive y elige la cuenta."),
            T("En los demás, pulsa Unirse a un archivo que ya existe, con la misma cuenta."),
            T("El principal sube los cambios guardados al salir del modo padres. Los demás los reciben desde este mismo menú."),
            T("Drive puede tardar unos minutos. Si el dispositivo está sin wifi, puede esperar a tenerla: TeTe avisa en este menú."),
            T("Si se pierde el principal, en otro dispositivo pulsa Convertir este en el principal.")
        }, T("Sincronizar con Drive"), MostrarSincronizar),
        new("📥", T("Traer tableros de AsTeRICS Grid"), new[]
        {
            T("En Ajustes, pulsa Importar pantallas. Elige si quieres añadir las pantallas del archivo a las tuyas o sustituir las importadas antes."),
            T("Antes de importar se guarda sola una copia. Al terminar puedes deshacerlo, y también más tarde, en Copia de seguridad."),
            T("Ahí también puedes añadir las pantallas de ejemplo de TeTe, si las quitaste o si empezaste con una versión anterior."),
            T("Las pantallas añadidas se pueden eliminar una a una, desde la propia pantalla.")
        }, T("Ajustes"), MostrarAjustes),
        new("🔁", T("Llevar los tableros a AsTeRICS Grid"), new[]
        {
            T("En Ajustes, Exportar crea un archivo .grd con los tableros, las fotos y las voces."),
            T("En AsTeRICS Grid, crea un usuario nuevo y ábrelo ahí. Así no tocas los tableros que ya tengas."),
            T("No pasan la barra de abajo, los bordes destacados ni la voz elegida.")
        }, T("Ajustes"), MostrarAjustes),
        new("💾", T("Copias de seguridad"), new[]
        {
            T("Una copia lleva los pictos, los tableros, las fotos y las voces."),
            T("Haz una antes de un cambio grande y guarda alguna fuera de este dispositivo."),
            T("Restaurar una copia sustituye todo lo que haya."),
            T("La copia no tiene contraseña: guárdala en un sitio privado."),
            T("Si se desinstala TeTe sin tener copia, se pierde todo.")
        }, T("Copia de seguridad"), MostrarCopias),
        new("🔐", T("Privacidad"), Juntar(
            T("TeTe no tiene servidores, cuentas, publicidad ni estadísticas. Quien la ha creado no recibe ningún dato."),
            T("Las fotos, las voces y los tableros se guardan en este dispositivo. Solo salen si los compartes o si sincronizas con tu Drive."),
            !LostAlert.PuedeAvisar ? null : T("La ubicación solo se usa al pulsar Me he perdido, si has activado el SMS, y se manda a los teléfonos que has puesto."),
            T("Al buscar en ARASAAC se envía la palabra. Las voces que necesitan internet envían el texto a su fabricante."),
            T("Para borrarlo todo, borra los datos de TeTe en los ajustes de Android o desinstálala.")),
            T("la política completa"), AbrirPrivacidad),
        new("🛠️", T("Si algo no funciona"), new[]
        {
            T("No se oye: sube el volumen multimedia mientras suena un picto. En sitios con ruido, cambia en Ajustes el Volumen al hablar."),
            T("No te gusta la voz: en Ajustes, entra en Elegir la voz. Ahí puedes cambiar también la velocidad y el tono, y descargar más voces."),
            T("Ha desaparecido un picto: búscalo y activa Mostrar."),
            T("Faltan imágenes: conéctate a internet y descárgalas desde Ajustes."),
            T("No sube a Drive: los cambios están guardados aquí y se intentará más tarde."),
            T("Un cambio salió mal: si aún no has guardado, sal sin guardar. Si ya has guardado, restaura una copia.")
        })
    };

    private void MostrarManual()
    {
        var lista = NuevaLista();
        lista.Add(CrearTitulo(T("Toca un tema para abrirlo o cerrarlo.")));
        foreach (var tema in TemasManual())
            lista.Add(CrearTemaManual(tema));
        lista.Add(new Label
        {
            Text = TF($"TeTe {AppInfo.Current.VersionString} (revisión {AppInfo.Current.BuildString})"),
            FontSize = 12,
            TextColor = Color.FromArgb("#555555"),
            HorizontalTextAlignment = TextAlignment.Center
        });
        Mostrar(T("Manual"), MostrarMenu, lista);
    }

    private static Border CrearTemaManual(TemaManual tema)
    {
        var titulo = CrearTitulo($"{tema.Icono}  {tema.Titulo}");
        titulo.FontSize = 18;
        var flecha = new Label { Text = "▼", TextColor = Color.FromArgb("#555555"), VerticalOptions = LayoutOptions.Center };
        var cabecera = new Grid
        {
            Padding = 16,
            ColumnSpacing = 12,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        cabecera.Add(titulo, column: 0, row: 0);
        cabecera.Add(flecha, column: 1, row: 0);
        SemanticProperties.SetDescription(cabecera, tema.Titulo);

        var cuerpo = new VerticalStackLayout { Padding = 16, Spacing = 10, IsVisible = false };
        foreach (var paso in tema.Pasos)
        {
            var fila = new Grid
            {
                ColumnSpacing = 10,
                ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
            };
            fila.Add(new Label { Text = "•", FontSize = 16, TextColor = Color.FromArgb("#1F4E79") }, column: 0, row: 0);
            fila.Add(new Label { Text = paso, FontSize = 16, TextColor = Color.FromArgb("#1A1A1A") }, column: 1, row: 0);
            cuerpo.Add(fila);
        }
        if (tema.Ir is not null)
        {
            var ir = CrearBoton(TF($"Ir a {tema.TextoIr}"), "#1F4E79");
            ir.Clicked += (_, _) => tema.Ir();
            cuerpo.Add(ir);
        }

        AlTocar(cabecera, () =>
        {
            cuerpo.IsVisible = !cuerpo.IsVisible;
            flecha.Text = cuerpo.IsVisible ? "▲" : "▼";
        });

        return new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Stroke = new SolidColorBrush(Color.FromArgb("#BBBBBB")),
            BackgroundColor = Colors.White,
            Content = new VerticalStackLayout { Children = { cabecera, cuerpo } }
        };
    }
}

using System.Globalization;

namespace CommIA;

// Buscar un picto por su palabra.
public partial class ParentsPage
{
    /// <summary>Busca en todas las pantallas. Al tocar un picto se edita o, si se indica, se hace otra cosa con él.</summary>
    private void MostrarBuscador(string texto, Action atras, Action<Pictogram>? alElegir = null)
    {
        const int maximo = 30;
        var campo = CrearCampo(texto);
        campo.Placeholder = T("Escribe una palabra");
        var aviso = CrearTitulo("");
        var resultados = new Grid();
        CancellationTokenSource? espera = null;

        void Buscar()
        {
            resultados.Children.Clear();
            var buscado = (campo.Text ?? "").Trim();
            if (buscado == "")
            {
                aviso.Text = T("Da igual con tildes o sin ellas.");
                return;
            }

            var comparar = CultureInfo.CurrentCulture.CompareInfo;
            var encontrados = _tarjetas.Where(t => comparar.IndexOf(t.Palabra, buscado,
                CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0).ToList();
            // Para elegir, cada picto sale una vez; para editar, en cada sitio, porque en uno puede estar oculto.
            if (alElegir is not null)
                encontrados = encontrados.DistinctBy(t => t.Comun).ToList();
            aviso.Text = encontrados.Count switch
            {
                0 => T("No hay ningún picto con esa palabra."),
                > maximo => TF($"Hay {encontrados.Count}. Se ven los {maximo} primeros: escribe algo más."),
                _ => TF($"Encontrados: {encontrados.Count}")
            };

            PintarMiniaturas(resultados, encontrados.Take(maximo).ToList(), ColumnasComodas(), 150, null,
                alElegir ?? (picto => MostrarPicto(picto, () => MostrarBuscador(campo.Text ?? "", atras))),
                picto => alElegir is null ? NombreDe(picto.Categoria) : SitiosDe(picto));
        }

        // Se espera a que se deje de escribir, para que no vaya a tirones.
        campo.TextChanged += async (_, _) =>
        {
            espera?.Cancel();
            var turno = espera = new CancellationTokenSource();
            try
            {
                await Task.Delay(350, turno.Token);
                Buscar();
            }
            catch (OperationCanceledException)
            {
            }
        };

        var lista = NuevaLista();
        lista.Add(campo);
        lista.Add(aviso);
        lista.Add(resultados);
        if (alElegir is null && Repetidos().Count is > 0 and var cuantos)
        {
            var repetidos = CrearBoton(TF($"Ver los pictos repetidos ({cuantos})"), "#1F4E79");
            repetidos.Clicked += (_, _) => MostrarRepetidos(() => MostrarBuscador("", atras));
            lista.Add(repetidos);
        }
        Buscar();
        Mostrar(alElegir is null ? T("Buscar un picto") : T("Elegir un picto"), atras, lista);
    }
}

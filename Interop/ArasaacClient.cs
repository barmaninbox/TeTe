using System.Net;
using System.Text.Json;

namespace CommIA;

/// <summary>Busca pictogramas en el catálogo abierto de ARASAAC. Solo se le envía la palabra buscada.</summary>
public static class ArasaacClient
{
    public const int Maximo = 30;

    internal static string Servidor = "https://api.arasaac.org/api/pictograms";

    public record Picto(int Id, string Palabra)
    {
        public string Imagen => $"{Servidor}/{Id}?download=false&plural=false&color=true";
    }

    public static async Task<List<Picto>> BuscarAsync(string palabra, CancellationToken corte)
    {
        using var cliente = AstericsImporter.CrearCliente();
        try
        {
            using var respuesta = await cliente.GetAsync(
                $"{Servidor}/{Localization.Habla}/search/{Uri.EscapeDataString(palabra.Trim().ToLowerInvariant())}", corte);
            if (respuesta.StatusCode == HttpStatusCode.NotFound)
                return new(); // Así responde cuando no hay ninguno.
            respuesta.EnsureSuccessStatusCode();
            return Leer(await respuesta.Content.ReadAsStringAsync(corte), palabra.Trim());
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !corte.IsCancellationRequested)
        {
            throw new IOException(T("no se puede conectar con ARASAAC. Comprueba la conexión a internet."));
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            throw new IOException(T("ARASAAC ha respondido algo que no se entiende. Prueba más tarde."));
        }
    }

    /// <summary>Descarga el dibujo y lo guarda en TeTe. Devuelve el nombre del archivo.</summary>
    public static async Task<string> DescargarAsync(Picto picto)
    {
        using var cliente = AstericsImporter.CrearCliente();
        return await AstericsImporter.DescargarAsync(cliente, picto.Imagen)
            ?? throw new IOException(T("no se pudo descargar el dibujo. Comprueba la conexión a internet."));
    }

    private static List<Picto> Leer(string json, string buscada)
    {
        var pictos = new List<Picto>();
        using var documento = JsonDocument.Parse(json);
        foreach (var elemento in documento.RootElement.EnumerateArray())
        {
            if (!elemento.TryGetProperty("_id", out var id) || !id.TryGetInt32(out var numero))
                continue;

            var palabras = new List<string>();
            if (elemento.TryGetProperty("keywords", out var claves) && claves.ValueKind == JsonValueKind.Array)
                foreach (var clave in claves.EnumerateArray())
                    if (clave.TryGetProperty("keyword", out var texto) && texto.GetString() is { Length: > 0 } valor)
                        palabras.Add(valor);

            // Cada dibujo tiene varios nombres: se enseña el que se ha buscado, si está.
            pictos.Add(new Picto(numero, palabras.FirstOrDefault(p =>
                p.Equals(buscada, StringComparison.CurrentCultureIgnoreCase)) ?? palabras.FirstOrDefault() ?? buscada));
        }
        return pictos.DistinctBy(p => p.Id).Take(Maximo).ToList();
    }
}

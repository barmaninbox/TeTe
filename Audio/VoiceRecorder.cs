using Microsoft.Maui.Storage;
using Plugin.Maui.Audio;

namespace CommIA;

/// <summary>Graba con el micrófono en la carpeta privada de la app.</summary>
public class VoiceRecorder
{
    private IAudioRecorder? _grabador;
    private string? _nombre;

    public async Task EmpezarAsync()
    {
        var nombre = $"voz_{Guid.NewGuid():N}.wav";
        var grabador = AudioManager.Current.CreateRecorder();
        if (!grabador.CanRecordAudio)
            throw new InvalidOperationException(T("este dispositivo no tiene micrófono disponible."));

        await grabador.StartAsync(Path.Combine(FileSystem.AppDataDirectory, nombre));
        _grabador = grabador;
        _nombre = nombre;
    }

    /// <summary>Para y devuelve el nombre del archivo, o null si no se ha grabado nada.</summary>
    public async Task<string?> PararAsync()
    {
        if (_grabador is null || _nombre is null)
            return null;

        var nombre = _nombre;
        await _grabador.StopAsync();
        _grabador = null;
        _nombre = null;

        // Margen para que termine de escribirse el final del archivo.
        await Task.Delay(250);

        // Un WAV de solo cabecera ocupa 44 bytes: no contiene sonido.
        var archivo = new FileInfo(Path.Combine(FileSystem.AppDataDirectory, nombre));
        return archivo.Exists && archivo.Length > 1000 ? nombre : null;
    }
}

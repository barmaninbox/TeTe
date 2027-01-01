namespace CommIA;

/// <summary>El volumen y el micrófono de Android. Ver SpeechVolume.</summary>
internal class AndroidSound : SpeechVolume.ISound
{
    private const int Frecuencia = 16000;

    private readonly global::Android.Media.AudioManager _audio =
        (global::Android.Media.AudioManager)global::Android.App.Application.Context.GetSystemService(global::Android.Content.Context.AudioService)!;

    public int Nivel
    {
        get => _audio.GetStreamVolume(global::Android.Media.Stream.Music);
        set => _audio.SetStreamVolume(global::Android.Media.Stream.Music, value, (global::Android.Media.VolumeNotificationFlags)0);
    }

    public int Maximo => _audio.GetStreamMaxVolume(global::Android.Media.Stream.Music);

    // Con cable, USB, Bluetooth y audífonos. No se distingue un altavoz Bluetooth de unos auriculares.
    public bool HayAuriculares =>
        _audio.GetDevices(global::Android.Media.GetDevicesTargets.Outputs)?
            .Any(d => (int)d.Type is 3 or 4 or 8 or 11 or 22 or 23 or 26 or 27) == true;

    public double? MedirRuido()
    {
        var minimo = global::Android.Media.AudioRecord.GetMinBufferSize(
            Frecuencia, global::Android.Media.ChannelIn.Mono, global::Android.Media.Encoding.Pcm16bit);
        if (minimo <= 0)
            return null;

        using var micro = new global::Android.Media.AudioRecord(global::Android.Media.AudioSource.VoiceRecognition,
            Frecuencia, global::Android.Media.ChannelIn.Mono, global::Android.Media.Encoding.Pcm16bit, Math.Max(minimo, Frecuencia));
        if (micro.State != global::Android.Media.State.Initialized)
            return null;
        try
        {
            micro.StartRecording();
            var principio = new short[Frecuencia / 5]; // Al encenderse, el micrófono hace ruido.
            Leer(micro, principio);
            var muestras = new short[Frecuencia / 2];
            return SpeechVolume.Calcular(muestras, Leer(micro, muestras));
        }
        finally
        {
            micro.Stop();
            micro.Release();
        }
    }

    private static int Leer(global::Android.Media.AudioRecord micro, short[] destino)
    {
        var leidas = 0;
        while (leidas < destino.Length)
        {
            var n = micro.Read(destino, leidas, destino.Length - leidas);
            if (n <= 0)
                break;
            leidas += n;
        }
        return leidas;
    }
}

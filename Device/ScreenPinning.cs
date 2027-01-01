using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;

namespace CommIA;

/// <summary>Fija TeTe en la pantalla, para que no se salga de ella sin querer.</summary>
public static class ScreenPinning
{
    private const string Clave = "fijar_al_abrir";

    // Se guarda en el dispositivo y no en las copias: cada aparato decide.
    public static bool Activada
    {
        get => Preferences.Default.Get(Clave, false);
        set => Preferences.Default.Set(Clave, value);
    }

    /// <summary>Pide a Android fijar la app. La primera vez, Android muestra un aviso que hay que aceptar.</summary>
    public static async Task FijarAsync()
    {
        if (!Activada)
            return;

        // Android solo lo permite cuando la pantalla ya está delante.
        await Task.Delay(800);
#if ANDROID
        try
        {
            if (!EstaFijada())
                Platform.CurrentActivity?.StartLockTask();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"No se pudo fijar: {ex.Message}");
        }
#endif
    }

    /// <summary>Suelta la app para poder usar la cámara, la galería o Drive.</summary>
    public static void Soltar()
    {
#if ANDROID
        try
        {
            if (EstaFijada())
                Platform.CurrentActivity?.StopLockTask();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"No se pudo soltar: {ex.Message}");
        }
#endif
    }

#if ANDROID
    private static bool EstaFijada() =>
        Platform.CurrentActivity?.GetSystemService(global::Android.Content.Context.ActivityService)
            is global::Android.App.ActivityManager gestor &&
        gestor.LockTaskModeState != global::Android.App.LockTaskMode.None;
#endif
}

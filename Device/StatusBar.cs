namespace CommIA;

/// <summary>La hora y la batería de Android: oscuras sobre el fondo claro del comunicador, para que se lean.</summary>
public static class StatusBar
{
    public static void PonerIconos(bool oscuros)
    {
#if ANDROID
        // Antes de Android 16 la barra tiene su propio fondo oscuro, y ahí van bien en blanco.
        if (!OperatingSystem.IsAndroidVersionAtLeast(36))
            return;
        try
        {
            if (Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window is not { } ventana)
                return;
            var control = global::AndroidX.Core.View.WindowCompat.GetInsetsController(ventana, ventana.DecorView);
            if (control is not null)
                control.AppearanceLightStatusBars = oscuros;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Iconos sin cambiar: {ex.Message}");
        }
#endif
    }
}

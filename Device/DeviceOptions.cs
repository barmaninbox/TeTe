using Microsoft.Maui.Storage;

namespace CommIA;

/// <summary>Opciones propias de cada aparato: no van en las copias ni se sincronizan.</summary>
public static class DeviceOptions
{
    /// <summary>Barra de arriba para juntar pictos y oírlos como una frase.</summary>
    public static bool VerFrase
    {
        get => Preferences.Default.Get("ver_frase", false);
        set => Preferences.Default.Set("ver_frase", value);
    }

    /// <summary>Botón para enviar la frase como imagen.</summary>
    public static bool EnviarFrase
    {
        get => Preferences.Default.Get("enviar_frase", false);
        set => Preferences.Default.Set("enviar_frase", value);
    }

    /// <summary>En el móvil, seis pictos en la barra de abajo en vez de cuatro.</summary>
    public static bool BarraAmpliada
    {
        get => Preferences.Default.Get("barra_ampliada", false);
        set => Preferences.Default.Set("barra_ampliada", value);
    }

    public static int MaximoBarraMovil =>
        BarraAmpliada ? BoardSettings.MaximoBarraMovilAmpliada : BoardSettings.MaximoBarraMovil;

    /// <summary>Botón «Me he perdido» en el comunicador.</summary>
    public static bool BotonPerdido
    {
        get => Preferences.Default.Get("boton_perdido", false);
        set => Preferences.Default.Set("boton_perdido", value);
    }

    /// <summary>Al pulsarlo, mandar un SMS con la ubicación. Solo sirve con SIM.</summary>
    public static bool AvisarPerdido
    {
        get => Preferences.Default.Get("avisar_perdido", false);
        set => Preferences.Default.Set("avisar_perdido", value);
    }

    /// <summary>En el móvil, pasar de página arrastrando a los lados.</summary>
    public static bool Deslizar
    {
        get => Preferences.Default.Get("deslizar", true);
        set => Preferences.Default.Set("deslizar", value);
    }
}

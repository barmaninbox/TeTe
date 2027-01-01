using Microsoft.Maui.Layouts;

namespace CommIA;

// Elegir la voz que dice los pictos sin grabación.
public partial class ParentsPage
{
    private static string FraseDePrueba => Localization.LenguaHablada.Prueba;

    private async void MostrarVoces()
    {
        var voces = new VerticalStackLayout { Spacing = 8 };
        voces.Add(new Label { Text = T("Buscando las voces de este dispositivo…"), TextColor = Color.FromArgb("#555555") });

        var velocidad = CrearOpciones(new[] { (T("Lenta"), 0.75f), (T("Normal"), 1f), (T("Rápida"), 1.25f) },
            () => Speech.Ritmo, valor => Speech.Ritmo = valor);
        var tono = CrearOpciones(new[] { (T("Grave"), 0.8f), (T("Normal"), 1f), (T("Aguda"), 1.3f), (T("Muy aguda"), 1.6f) },
            () => Speech.Tono, valor => Speech.Tono = valor);

        var lista = NuevaLista();
        lista.Add(CrearTitulo(T("Toca una voz para oírla y usarla. Se guarda sola, y cada dispositivo tiene la suya.")));
        lista.Add(CrearTitulo(T("Velocidad")));
        lista.Add(velocidad);
        lista.Add(CrearTitulo(T("Tono")));
        lista.Add(tono);
        lista.Add(CrearTitulo(TF($"Voces en este idioma: {Localization.LenguaHablada.Nombre}")));
        lista.Add(voces);

        var descargar = CrearBoton(T("⬇ Descargar más voces"), "#1F4E79");
        descargar.Clicked += (_, _) => AbrirDescargaDeVoces();
        var actualizar = CrearBoton(T("Actualizar la lista"), "#5F5F5F");
        actualizar.Clicked += (_, _) => MostrarVoces();
        lista.Add(CrearFila(descargar, actualizar));
        lista.Add(new Label
        {
            Text = T("Los pictos con tu voz grabada no cambian. Después de descargar una voz, vuelve aquí y pulsa Actualizar la lista. Si no sale, cierra TeTe del todo y ábrela otra vez."),
            TextColor = Color.FromArgb("#555555")
        });
        Mostrar(T("Elegir la voz"), MostrarAjustes, lista);

        List<Locale> disponibles;
        try
        {
            disponibles = await Speech.VocesAsync();
        }
        catch (Exception ex)
        {
            voces.Children.Clear();
            voces.Add(new Label { Text = TF($"No se pueden ver las voces: {ex.Message}"), TextColor = Color.FromArgb("#B00020") });
            return;
        }

        voces.Children.Clear();
        if (disponibles.Count == 0)
        {
            var idiomas = await Speech.IdiomasAsync();
            voces.Add(new Label
            {
                Text = TF($"No se encuentran voces de {Localization.LenguaHablada.Nombre}. Pulsa «Descargar más voces» para instalarlas.") +
                    (idiomas == "" ? "" : TF($"\nIdiomas disponibles: {idiomas}")),
                TextColor = Color.FromArgb("#B00020")
            });
            return;
        }

        var botones = new List<(Button Boton, string Texto, string Clave)>();
        void MarcarVoz()
        {
            foreach (var (boton, texto, clave) in botones)
            {
                var elegida = clave == Speech.Elegida;
                boton.Text = (elegida ? "✓ " : "") + texto;
                boton.BackgroundColor = Color.FromArgb(elegida ? "#1B5E20" : "#1F4E79");
            }
        }

        void Agregar(string texto, string clave)
        {
            var boton = CrearBoton(texto, "#1F4E79");
            boton.Clicked += async (_, _) =>
            {
                Speech.Elegida = clave;
                MarcarVoz();
                await Speech.DecirAsync(FraseDePrueba);
            };
            botones.Add((boton, texto, clave));
            voces.Add(boton);
        }

        Agregar(T("Automática"), "");
        for (var i = 0; i < disponibles.Count; i++)
            Agregar(TF($"Voz {i + 1} · {Pais(disponibles[i])}") + (Speech.EsDeRed(disponibles[i]) ? T(" · necesita internet") : ""),
                Speech.Clave(disponibles[i]));
        MarcarVoz();
    }

    /// <summary>Botones entre los que se elige uno; al tocarlo se oye cómo queda.</summary>
    private static FlexLayout CrearOpciones((string Texto, float Valor)[] opciones, Func<float> leer, Action<float> guardar)
    {
        var botones = new List<(Button Boton, float Valor)>();
        void Marcar()
        {
            foreach (var (boton, valor) in botones)
                boton.BackgroundColor = Color.FromArgb(Math.Abs(leer() - valor) < 0.01 ? "#1B5E20" : "#1F4E79");
        }

        foreach (var (texto, valor) in opciones)
        {
            var boton = CrearBoton(texto, "#1F4E79");
            boton.Clicked += async (_, _) =>
            {
                guardar(valor);
                Marcar();
                await Speech.DecirAsync(FraseDePrueba);
            };
            botones.Add((boton, valor));
        }
        Marcar();
        return CrearFila(botones.Select(b => b.Boton).ToArray());
    }

    /// <summary>Abre la pantalla de Android donde se descargan voces.</summary>
    private void AbrirDescargaDeVoces()
    {
#if ANDROID
        // Primero la descarga del motor de voz; si no la tiene, los ajustes de texto a voz.
        foreach (var accion in new[] { "android.speech.tts.engine.INSTALL_TTS_DATA", "com.android.settings.TTS_SETTINGS" })
        {
            try
            {
                var pantalla = new global::Android.Content.Intent(accion);
                pantalla.AddFlags(global::Android.Content.ActivityFlags.NewTask);
                global::Android.App.Application.Context.StartActivity(pantalla);
                return;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"{accion}: {ex.Message}");
            }
        }
#endif
        MostrarEstado(T("No se puede abrir desde aquí. En los ajustes de Android, busca «texto a voz»."), error: true);
    }

    private static string Pais(Locale voz) => (voz.Country ?? "").ToUpperInvariant() switch
    {
        "ES" or "ESP" => T("España"),
        "US" or "USA" => T("Estados Unidos"),
        "MX" or "MEX" => T("México"),
        "AR" or "ARG" => T("Argentina"),
        "CO" or "COL" => T("Colombia"),
        "" => Localization.LenguaHablada.Nombre,
        var otro => otro
    };
}

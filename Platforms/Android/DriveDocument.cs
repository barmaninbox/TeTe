using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Microsoft.Maui.ApplicationModel;
using AndroidUri = Android.Net.Uri;

namespace CommIA;

/// <summary>Lee y escribe un archivo elegido por el usuario, por ejemplo en su Google Drive.</summary>
public static class DriveDocument
{
    private static readonly TimeSpan Limite = TimeSpan.FromSeconds(90);

    /// <summary>Abre el selector de Android. Devuelve la dirección del archivo, o null si se cancela.</summary>
    public static Task<string?> ElegirAsync(bool crear, string nombre) => PickDocumentActivity.PedirAsync(crear, nombre);

    public static Task LeerAsync(string direccion, string destino) => ConLimite(() =>
    {
        using var entrada = Almacen.OpenInputStream(AndroidUri.Parse(direccion)!)
            ?? throw new IOException("no se pudo abrir el archivo de Drive.");
        using var salida = File.Create(destino);
        entrada.CopyTo(salida);
    });

    public static Task EscribirAsync(string direccion, string origen) => ConLimite(() =>
    {
        // "wt" vacía el archivo antes de escribir.
        using var salida = Almacen.OpenOutputStream(AndroidUri.Parse(direccion)!, "wt")
            ?? throw new IOException("no se pudo escribir en el archivo de Drive.");
        using var entrada = File.OpenRead(origen);
        entrada.CopyTo(salida);
        salida.Flush();
    });

    public static bool EsDrive(string direccion) =>
        AndroidUri.Parse(direccion)?.Authority?.StartsWith("com.google.android.apps.docs") == true;

    /// <summary>El nombre con el que se ve el archivo, o vacío si no se puede saber.</summary>
    public static Task<string> NombreAsync(string direccion) => Task.Run(() =>
    {
        try
        {
            using var datos = Almacen.Query(AndroidUri.Parse(direccion)!, new[] { "_display_name" }, null, null, null);
            return datos is not null && datos.MoveToFirst() ? datos.GetString(0) ?? "" : "";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Sin nombre: {ex.Message}");
            return "";
        }
    });

    private static ContentResolver Almacen => global::Android.App.Application.Context.ContentResolver!;

    private static async Task ConLimite(Action accion)
    {
        try
        {
            await Task.Run(accion).WaitAsync(Limite);
        }
        catch (TimeoutException)
        {
            throw new IOException("Drive no responde. Comprueba la conexión a internet.");
        }
        catch (Java.Lang.SecurityException)
        {
            throw new IOException("TeTe ya no tiene permiso para ese archivo. Vuelve a vincularlo.");
        }
        catch (Exception ex) when (ex is Java.IO.FileNotFoundException or FileNotFoundException)
        {
            throw new IOException("no se encuentra el archivo en Drive, o no hay conexión.");
        }
    }
}

/// <summary>Pantalla invisible que abre el selector y recoge lo elegido.</summary>
[Activity(Exported = false, Theme = "@android:style/Theme.Translucent.NoTitleBar",
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.ScreenLayout |
                           ConfigChanges.SmallestScreenSize | ConfigChanges.KeyboardHidden | ConfigChanges.UiMode)]
public class PickDocumentActivity : Activity
{
    private const int Codigo = 7301;
    private static TaskCompletionSource<string?>? _espera;

    public static Task<string?> PedirAsync(bool crear, string nombre)
    {
        _espera?.TrySetResult(null);
        var espera = _espera = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);

        var actual = Platform.CurrentActivity ?? throw new InvalidOperationException("la pantalla no está lista.");
        var peticion = new Intent(actual, typeof(PickDocumentActivity));
        peticion.PutExtra("crear", crear);
        peticion.PutExtra("nombre", nombre);
        actual.StartActivity(peticion);
        return espera.Task;
    }

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        if (savedInstanceState is not null)
            return; // El selector ya está abierto.

        var crear = Intent?.GetBooleanExtra("crear", false) ?? false;
        var selector = new Intent(crear ? Intent.ActionCreateDocument : Intent.ActionOpenDocument);
        selector.AddCategory(Intent.CategoryOpenable);
        selector.SetType(crear ? "application/zip" : "*/*");
        if (crear)
            selector.PutExtra(Intent.ExtraTitle, Intent?.GetStringExtra("nombre"));
        selector.AddFlags(ActivityFlags.GrantReadUriPermission | ActivityFlags.GrantWriteUriPermission |
                          ActivityFlags.GrantPersistableUriPermission);
        try
        {
            StartActivityForResult(selector, Codigo);
        }
        catch (ActivityNotFoundException)
        {
            _espera?.TrySetException(new InvalidOperationException("este dispositivo no tiene selector de archivos."));
            Finish();
        }
    }

    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (requestCode != Codigo)
            return;

        if (resultCode == Result.Ok && data?.Data is { } direccion)
        {
            try
            {
                // Para que el permiso siga valiendo al cerrar la app o reiniciar.
                ContentResolver!.TakePersistableUriPermission(direccion,
                    ActivityFlags.GrantReadUriPermission | ActivityFlags.GrantWriteUriPermission);
                _espera?.TrySetResult(direccion.ToString());
            }
            catch (Java.Lang.SecurityException)
            {
                _espera?.TrySetException(new InvalidOperationException(
                    "ese sitio no deja guardar cambios. Elige un archivo de Google Drive."));
            }
        }
        else
        {
            _espera?.TrySetResult(null);
        }
        Finish();
    }
}

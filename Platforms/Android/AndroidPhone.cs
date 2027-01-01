using Microsoft.Maui.ApplicationModel;

#if !TIENDA
// «Me he perdido»: SMS a la familia con la ubicación. Solo si se activa en el modo padres.
[assembly: global::Android.App.UsesPermission(global::Android.Manifest.Permission.SendSms)]
[assembly: global::Android.App.UsesPermission(global::Android.Manifest.Permission.AccessCoarseLocation)]
[assembly: global::Android.App.UsesPermission(global::Android.Manifest.Permission.AccessFineLocation)]
#endif

namespace CommIA;

/// <summary>El teléfono de Android: saber si hay SIM, marcar un número y mandar un SMS.</summary>
internal class AndroidPhone : LostAlert.IPhone
{
    public bool TieneLinea =>
        global::Android.App.Application.Context.GetSystemService(global::Android.Content.Context.TelephonyService)
            is global::Android.Telephony.TelephonyManager gestor &&
        gestor.SimState == global::Android.Telephony.SimState.Ready;

    // ActionDial solo pone el número: no necesita permiso, y el niño no puede llamar sin querer.
    public void Marcar(string numero)
    {
        var intento = new global::Android.Content.Intent(global::Android.Content.Intent.ActionDial,
            global::Android.Net.Uri.Parse("tel:" + global::Android.Net.Uri.Encode(numero)));
        intento.AddFlags(global::Android.Content.ActivityFlags.NewTask);
        global::Android.App.Application.Context.StartActivity(intento);
    }

#if TIENDA
    public void MandarSms(string numero, string texto) => throw new NotSupportedException();

    public Task<bool> PedirPermisoSmsAsync() => Task.FromResult(false);
#else
    public void MandarSms(string numero, string texto)
    {
#pragma warning disable CA1422, CS0618 // Desde Android 12 hay otra forma, pero esta sirve en todas las versiones.
        var gestor = global::Android.Telephony.SmsManager.Default
            ?? throw new InvalidOperationException("Este dispositivo no manda SMS.");
#pragma warning restore CA1422, CS0618
        var partes = gestor.DivideMessage(texto) ?? new List<string> { texto };
        gestor.SendMultipartTextMessage(numero, null, partes, null, null);
    }

    public async Task<bool> PedirPermisoSmsAsync() =>
        await Permissions.RequestAsync<SmsPermission>() == PermissionStatus.Granted;

    // El de MAUI pide también leer los SMS, y no hace falta.
    private class SmsPermission : Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
            new[] { (global::Android.Manifest.Permission.SendSms, true) };
    }
#endif
}

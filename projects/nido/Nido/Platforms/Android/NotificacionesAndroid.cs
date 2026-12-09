#if ANDROID
using Android.App;
using Android.Content;
using Android.Util;

namespace Nido.Services;

internal static class NotificacionesAndroid
{
    private const string Canal = "nido_recordatorios";
    internal const string AccionDiaria = "Nido.RECORDATORIO_DIARIO";
    internal const string AccionPrueba = "Nido.RECORDATORIO_PRUEBA";
    private const int CodigoDiario = 1501;
    private const int CodigoPrueba = 1502;
    private static Context Contexto => global::Android.App.Application.Context;
    private static AlarmManager Alarmas =>
        (AlarmManager?)Contexto.GetSystemService(Context.AlarmService)
        ?? throw new InvalidOperationException("Servicio de alarmas no disponible.");
    private static NotificationManager Notificaciones =>
        (NotificationManager?)Contexto.GetSystemService(Context.NotificationService)
        ?? throw new InvalidOperationException("Servicio de notificaciones no disponible.");

    private static PendingIntent CrearIntent(bool prueba)
    {
        var intent = new Intent(Contexto, typeof(RecordatorioReceiver));
        intent.SetAction(prueba ? AccionPrueba : AccionDiaria);
        return PendingIntent.GetBroadcast(Contexto, prueba ? CodigoPrueba : CodigoDiario,
            intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)
            ?? throw new InvalidOperationException("No se pudo crear el recordatorio.");
    }

    internal static bool PuedeNotificar()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(33) &&
            Contexto.CheckSelfPermission(global::Android.Manifest.Permission.PostNotifications)
                != global::Android.Content.PM.Permission.Granted)
            return false;
        if (OperatingSystem.IsAndroidVersionAtLeast(24) && !Notificaciones.AreNotificationsEnabled())
            return false;
        if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            CrearCanal();
            if (Notificaciones.GetNotificationChannel(Canal)?.Importance == NotificationImportance.None)
                return false;
        }
        return true;
    }

    private static void CrearCanal()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            var canal = new NotificationChannel(Canal, "Recordatorios de Nido", NotificationImportance.Default)
            {
                Description = "Avisos locales para revisar las tareas del hogar"
            };
            Notificaciones.CreateNotificationChannel(canal);
        }
    }

    internal static void Reprogramar()
    {
        var pendiente = CrearIntent(false);
        Alarmas.Cancel(pendiente);
        if (!RecordatoriosService.Activo) return;

        TimeZoneInfo.ClearCachedData();
        var local = DateTime.SpecifyKind(RecordatoriosService.Proxima, DateTimeKind.Unspecified);
        // Los cambios de hora pueden producir una hora local inexistente.
        var zona = TimeZoneInfo.Local;
        while (zona.IsInvalidTime(local)) local = local.AddMinutes(1);
        var destino = new DateTimeOffset(local, zona.GetUtcOffset(local));
        Programar(destino, pendiente);
    }

    private static void Programar(DateTimeOffset destino, PendingIntent pendiente)
    {
        long milisegundos = destino.ToUnixTimeMilliseconds();
        // Alarma no exacta: no requiere permiso especial de alarmas exactas.
        if (OperatingSystem.IsAndroidVersionAtLeast(23))
            Alarmas.SetAndAllowWhileIdle(AlarmType.RtcWakeup, milisegundos, pendiente);
        else
            Alarmas.Set(AlarmType.RtcWakeup, milisegundos, pendiente);
    }

    internal static void ProgramarPrueba()
    {
        Programar(DateTimeOffset.Now.AddMinutes(1), CrearIntent(true));
    }

    internal static void Mostrar(bool prueba)
    {
        if (!PuedeNotificar()) return;
        CrearCanal();
        var manager = Notificaciones;
        var builder = OperatingSystem.IsAndroidVersionAtLeast(26)
            ? new Notification.Builder(Contexto, Canal)
            : new Notification.Builder(Contexto);
        builder.SetSmallIcon(global::Android.Resource.Drawable.IcDialogInfo);
        builder.SetContentTitle(prueba ? "Nido · Prueba de recordatorio" : "Nido · Tu hogar te espera");
        builder.SetContentText(prueba ? "Las notificaciones locales funcionan." : "Revisa tus tareas de hoy y las que están vencidas.");
        builder.SetAutoCancel(true);
        var paquete = Contexto.PackageName;
        var abrir = paquete is null ? null : Contexto.PackageManager?.GetLaunchIntentForPackage(paquete);
        if (abrir is not null)
        {
            var contenido = PendingIntent.GetActivity(Contexto, 1503, abrir,
                PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);
            if (contenido is not null) builder.SetContentIntent(contenido);
        }
        var notificacion = builder.Build();
        if (notificacion is not null) manager.Notify(prueba ? CodigoPrueba : CodigoDiario, notificacion);
    }
}

[BroadcastReceiver(Enabled = true, Exported = false)]
public class RecordatorioReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        try
        {
            if (intent?.Action == NotificacionesAndroid.AccionPrueba)
                NotificacionesAndroid.Mostrar(true);
            else if (intent?.Action == NotificacionesAndroid.AccionDiaria && RecordatoriosService.Activo)
            {
                // Se programa primero el siguiente día, incluso si no hay permiso de mostrar.
                NotificacionesAndroid.Reprogramar();
                NotificacionesAndroid.Mostrar(false);
            }
        }
        catch (Exception ex) { Log.Warn("Nido", ex.ToString()); }
    }
}

// Android borra las alarmas al reiniciar. Estos eventos permiten reconstruirlas.
[BroadcastReceiver(Enabled = true, Exported = true)]
[IntentFilter(new string[] { "android.intent.action.BOOT_COMPLETED", "android.intent.action.TIME_SET", "android.intent.action.TIMEZONE_CHANGED" })]
public class RecordatorioSistemaReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (intent?.Action is not ("android.intent.action.BOOT_COMPLETED" or
            "android.intent.action.TIME_SET" or "android.intent.action.TIMEZONE_CHANGED")) return;
        try { NotificacionesAndroid.Reprogramar(); }
        catch (Exception ex) { Log.Warn("Nido", ex.ToString()); }
    }
}
#endif
using Microsoft.Maui.Storage;
using Microsoft.Maui.ApplicationModel;

namespace Nido.Services;

public static class RecordatoriosService
{
    private const string ClaveActivo = "nido.recordatorio.activo";
    private const string ClaveMinutos = "nido.recordatorio.minutos";
    public static bool Activo => Preferences.Default.Get(ClaveActivo, false);
    public static TimeSpan Hora => TimeSpan.FromMinutes(
        Math.Clamp(Preferences.Default.Get(ClaveMinutos, 480), 0, 1439));
    public static DateTime Proxima => RecordatorioHorario.Proxima(DateTime.Now, Hora);

    public static bool EsAndroid
    {
        get
        {
#if ANDROID
            return true;
#else
            return false;
#endif
        }
    }

    public static async Task<bool> SolicitarPermisoAsync()
    {
#if ANDROID
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            var estado = await Permissions.RequestAsync<Permissions.PostNotifications>();
            if (estado != PermissionStatus.Granted) return false;
        }
        return NotificacionesAndroid.PuedeNotificar();
#else
        await Task.CompletedTask;
        return true;
#endif
    }

    public static void Guardar(bool activo, TimeSpan hora)
    {
        int minutos = (int)hora.TotalMinutes;
        if (hora < TimeSpan.Zero || hora >= TimeSpan.FromDays(1))
            throw new ArgumentOutOfRangeException(nameof(hora));
        bool anterior = Activo;
        int minutosAnteriores = (int)Hora.TotalMinutes;
        Preferences.Default.Set(ClaveMinutos, minutos);
        Preferences.Default.Set(ClaveActivo, activo);
        try
        {
#if ANDROID
            NotificacionesAndroid.Reprogramar();
#endif
        }
        catch
        {
            Preferences.Default.Set(ClaveMinutos, minutosAnteriores);
            Preferences.Default.Set(ClaveActivo, anterior);
#if ANDROID
            try { NotificacionesAndroid.Reprogramar(); } catch { /* conservar error original */ }
#endif
            throw;
        }
    }

    public static void ProbarAhora()
    {
#if ANDROID
        NotificacionesAndroid.Mostrar(true);
#endif
    }

    public static void ProbarEnUnMinuto()
    {
#if ANDROID
        NotificacionesAndroid.ProgramarPrueba();
#endif
    }
}
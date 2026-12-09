namespace Nido.Services;

public static class RecordatorioHorario
{
    // Devuelve la siguiente ocurrencia estrictamente futura en hora local.
    public static DateTime Proxima(DateTime ahora, TimeSpan hora)
    {
        if (hora < TimeSpan.Zero || hora >= TimeSpan.FromDays(1))
            throw new ArgumentOutOfRangeException(nameof(hora));

        var candidata = ahora.Date.Add(hora);
        return candidata > ahora ? candidata : candidata.AddDays(1);
    }
}

using Nido.Services;
using Xunit;

namespace Nido.Tests;

public class RecordatorioHorarioTests
{
    [Theory]
    [InlineData(2026, 12, 8, 7, 59, 8, 0, 0)]
    [InlineData(2026, 12, 8, 8, 0, 8, 0, 1)]
    [InlineData(2026, 12, 8, 8, 1, 8, 0, 1)]
    [InlineData(2026, 12, 31, 23, 50, 0, 0, 1)]
    [InlineData(2028, 2, 28, 23, 0, 8, 0, 1)]
    public void Proxima_RespetaHoraYDia(int anio, int mes, int dia, int horas, int minutos,
        int horaObjetivo, int minutoObjetivo, int diasEsperados)
    {
        var ahora = new DateTime(anio, mes, dia, horas, minutos, 0);
        var hora = new TimeSpan(horaObjetivo, minutoObjetivo, 0);
        Assert.Equal(ahora.Date.AddDays(diasEsperados).Add(hora), RecordatorioHorario.Proxima(ahora, hora));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1440)]
    public void Proxima_RechazaHorasInvalidas(int minutos)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RecordatorioHorario.Proxima(new DateTime(2026, 12, 8), TimeSpan.FromMinutes(minutos)));
    }
}

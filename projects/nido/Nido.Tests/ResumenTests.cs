using Nido.Models;
using Nido.ViewModels;
using Xunit;

namespace Nido.Tests;

public sealed class ResumenTests
{
    // Fecha fija: las estadísticas no dependen del día de ejecución.
    private static readonly DateTime Hoy = new(2026, 12, 8);
    private static TareaHogar Tarea(string nombre, int? dias) => new()
    {
        Nombre = nombre, Habitacion = "Cocina",
        FechaProgramada = dias.HasValue ? Hoy.AddDays(dias.Value) : null
    };
    private static RegistroLimpieza Registro(int dias, int? segundos = null, string habitacion = "Cocina") => new()
    {
        FechaRealizada = Hoy.AddDays(dias), DuracionSegundos = segundos, Habitacion = habitacion
    };

    [Fact]
    public void Calcular_SinDatos()
    {
        var r = ResumenDashboard.Calcular([], [], Hoy);
        Assert.Equal("0", r.Pendientes);
        Assert.Equal("0", r.Vencidas);
        Assert.Equal("0", r.Hoy);
        Assert.Equal("0", r.Completadas);
        Assert.Equal("Sin mediciones", r.Tiempo);
        Assert.Equal(7, r.Semanal.Split(Environment.NewLine).Length);
    }

    [Fact]
    public void Calcular_SeparaVencidasHoyYSinFecha()
    {
        var r = ResumenDashboard.Calcular([Tarea("A", -1), Tarea("B", 0), Tarea("C", 4), Tarea("D", null)], [], Hoy.AddHours(20));
        Assert.Equal("4", r.Pendientes);
        Assert.Equal("1", r.Vencidas);
        Assert.Equal("1", r.Hoy);
    }

    [Theory]
    [InlineData(-30, "0")]
    [InlineData(-29, "1")]
    [InlineData(0, "1")]
    [InlineData(1, "0")]
    public void Calcular_VentanaDeTreintaDias(int dias, string esperado)
    {
        var r = ResumenDashboard.Calcular([], [Registro(dias)], Hoy);
        Assert.Equal(esperado, r.Completadas);
    }

    [Fact]
    public void Calcular_SumaSoloDuracionesPositivasDelPeriodo()
    {
        var r = ResumenDashboard.Calcular([], [Registro(0, 3600), Registro(-1, 1800), Registro(-2), Registro(-3, 0), Registro(-4, -60), Registro(-30, 3600)], Hoy);
        Assert.Equal("5", r.Completadas);
        Assert.Equal("1 h 30 min", r.Tiempo);
        Assert.Contains("2 sesiones cronometradas", r.Promedio);
    }

    [Fact]
    public void Calcular_ProximasExcluyeFueraDeRangoYSinFecha()
    {
        var r = ResumenDashboard.Calcular([Tarea("Vencida", -2), Tarea("EnLimite", 7), Tarea("FueraDeRango", 8), Tarea("SinFecha", null)], [], Hoy);
        Assert.Contains("Vencida", r.Proximas);
        Assert.Contains("EnLimite", r.Proximas);
        Assert.DoesNotContain("FueraDeRango", r.Proximas);
        Assert.DoesNotContain("SinFecha", r.Proximas);
    }

    [Fact]
    public void Calcular_OrdenaHabitacionesPorActividad()
    {
        var r = ResumenDashboard.Calcular([], [Registro(0, habitacion: "Sala"), Registro(-1), Registro(-2), Registro(-30, habitacion: "Sala")], Hoy);
        var lineas = r.Habitaciones.Split(Environment.NewLine);
        Assert.Contains("Cocina: 2 limpiezas", lineas[0]);
        Assert.Contains("Sala: 1 limpiezas", lineas[1]);
    }
}

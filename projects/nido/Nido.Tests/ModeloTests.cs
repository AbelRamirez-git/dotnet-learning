using Nido.Models;
using Xunit;

namespace Nido.Tests;

public sealed class ModeloTests
{
    [Fact]
    public void Constructor_ConservaDatosYEliminaHora()
    {
        var fecha = new DateTime(2026, 12, 8, 21, 15, 0);
        var tarea = new TareaHogar("Limpiar baño", "Baño", fecha, 8);
        Assert.Equal("Limpiar baño", tarea.Nombre);
        Assert.Equal("Baño", tarea.Habitacion);
        Assert.Equal(fecha.Date, tarea.FechaProgramada);
        Assert.Equal(8, tarea.FrecuenciaDias);
        Assert.False(tarea.Completada);
    }

    [Theory]
    [InlineData(-2, "Vencida hace 2 días")]
    [InlineData(0, "Para hoy")]
    [InlineData(1, "Para mañana")]
    [InlineData(4, "Faltan 4 días")]
    public void EstadoFecha_ClasificaLaTarea(int dias, string esperado)
    {
        var tarea = new TareaHogar { FechaProgramada = DateTime.Today.AddDays(dias) };
        Assert.Equal(esperado, tarea.EstadoFecha);
    }

    [Fact]
    public void EstadoFecha_AdmiteTareasAntiguasSinFecha()
    {
        var tarea = new TareaHogar();
        Assert.Equal("Sin fecha programada", tarea.EstadoFecha);
    }

    [Fact]
    public void ResumenFecha_MuestraRecurrencia()
    {
        var tarea = new TareaHogar("Baño", "Baño", new DateTime(2026, 12, 16), 8);
        Assert.Contains("Cada 8 días", tarea.ResumenFecha);
    }
}

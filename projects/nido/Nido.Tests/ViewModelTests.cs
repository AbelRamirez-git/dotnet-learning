using Nido.Models;
using Nido.ViewModels;
using Xunit;

namespace Nido.Tests;

public sealed class ViewModelTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Guardar_RechazaNombreVacio(string nombre)
    {
        var db = new DatabaseDoble();
        var vm = new MainPageViewModel(db);
        await Assert.ThrowsAsync<ArgumentException>(async () => await vm.GuardarTareaAsync(nombre, "Sala", DateTime.Today, 0));
        Assert.Null(db.Insertada);
        Assert.Null(db.Actualizada);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3651)]
    public async Task Guardar_RechazaFrecuenciaInvalida(int frecuencia)
    {
        var db = new DatabaseDoble();
        var vm = new MainPageViewModel(db);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(async () => await vm.GuardarTareaAsync("Barrer", "Sala", DateTime.Today, frecuencia));
        Assert.Null(db.Insertada);
        Assert.Null(db.Actualizada);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    [InlineData(3650)]
    public async Task Guardar_InsertaTareaValida(int frecuencia)
    {
        var db = new DatabaseDoble();
        var vm = new MainPageViewModel(db);
        var fecha = new DateTime(2026, 12, 8, 21, 0, 0);
        await vm.GuardarTareaAsync("  Barrer  ", "Sala", fecha, frecuencia);
        var tarea = Assert.IsType<TareaHogar>(db.Insertada);
        Assert.Equal("Barrer", tarea.Nombre);
        Assert.Equal("Sala", tarea.Habitacion);
        Assert.Equal(frecuencia, tarea.FrecuenciaDias);
        Assert.Equal(fecha.Date, tarea.FechaProgramada);
        Assert.Null(db.Actualizada);
    }

    [Fact]
    public async Task Guardar_EditaSinCrearOtroIdentificador()
    {
        var db = new DatabaseDoble();
        var vm = new MainPageViewModel(db);
        var original = new TareaHogar { Id = 42, Nombre = "Anterior" };
        await vm.GuardarTareaAsync(" Nuevo ", "Baño", DateTime.Today, 8, original);
        var actualizada = Assert.IsType<TareaHogar>(db.Actualizada);
        Assert.Equal(42, actualizada.Id);
        Assert.Equal("Nuevo", actualizada.Nombre);
        Assert.Equal("Anterior", original.Nombre);
        Assert.Null(db.Insertada);
    }

    [Fact]
    public async Task Cargar_OrdenaYNotificaContadores()
    {
        var db = new DatabaseDoble();
        var hoy = DateTime.Today;
        db.Pendientes.AddRange([
            new TareaHogar { Nombre = "SinFecha" },
            new TareaHogar { Nombre = "Z", FechaProgramada = hoy },
            new TareaHogar { Nombre = "Vencida", FechaProgramada = hoy.AddDays(-1) },
            new TareaHogar { Nombre = "A", FechaProgramada = hoy },
            new TareaHogar { Nombre = "Futura", FechaProgramada = hoy.AddDays(2) }
        ]);
        var vm = new MainPageViewModel(db);
        var avisos = new List<string?>();
        vm.PropertyChanged += (_, e) => avisos.Add(e.PropertyName);
        await vm.CargarTareasAsync();
        Assert.Equal(new[] { "Vencida", "A", "Z", "Futura", "SinFecha" }, vm.Tareas.Select(t => t.Nombre).ToArray());
        Assert.Equal("5 tareas activas", vm.Contador);
        Assert.Equal("Vencidas: 1 | Hoy: 2 | Próximas: 1 | Sin fecha: 1", vm.EstadoGeneral);
        Assert.Contains(nameof(vm.Contador), avisos);
        Assert.Contains(nameof(vm.EstadoGeneral), avisos);
    }

    [Fact]
    public async Task Cargar_AgendaIncluyeVencidasYHastaTreceDias()
    {
        var db = new DatabaseDoble();
        var hoy = DateTime.Today;
        db.Pendientes.AddRange([
            new TareaHogar { Nombre = "Fuera", FechaProgramada = hoy.AddDays(14) },
            new TareaHogar { Nombre = "Limite", FechaProgramada = hoy.AddDays(13) },
            new TareaHogar { Nombre = "Vencida", FechaProgramada = hoy.AddDays(-5) },
            new TareaHogar { Nombre = "SinFecha" }
        ]);
        var vm = new MainPageViewModel(db);
        await vm.CargarTareasAsync();
        Assert.Equal(new[] { "Vencida", "Limite" }, vm.Agenda.Select(t => t.Nombre).ToArray());
    }

    [Fact]
    public async Task CargarHistorial_ReemplazaLaColeccionSinDuplicar()
    {
        var db = new DatabaseDoble();
        var vm = new MainPageViewModel(db);
        db.Registros.Add(new RegistroLimpieza { Id = 1 });
        await vm.CargarHistorialAsync();
        await vm.CargarHistorialAsync();
        Assert.Equal(1, Assert.Single(vm.Historial).Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(900)]
    public async Task Completar_EnviaTareaYDuracionAlServicio(int? segundos)
    {
        var db = new DatabaseDoble();
        var vm = new MainPageViewModel(db);
        var tarea = new TareaHogar { Id = 42 };
        await vm.CompletarTareaAsync(tarea, segundos);
        Assert.Same(tarea, db.Completada);
        Assert.Equal(segundos, db.Duracion);
    }

    [Fact]
    public async Task Eliminar_EnviaLaTareaCorrecta()
    {
        var db = new DatabaseDoble();
        var vm = new MainPageViewModel(db);
        var tarea = new TareaHogar { Id = 42 };
        await vm.EliminarTareaAsync(tarea);
        Assert.Same(tarea, db.Eliminada);
    }

    [Fact]
    public async Task Resumen_NotificaCambiosYUsaDatosDelServicio()
    {
        var db = new DatabaseDoble();
        db.Pendientes.Add(new TareaHogar { FechaProgramada = DateTime.Today });
        var vm = new MainPageViewModel(db);
        var avisos = new List<string?>();
        vm.PropertyChanged += (_, e) => avisos.Add(e.PropertyName);
        await vm.ActualizarResumenAsync();
        Assert.Equal("1", vm.Resumen.Pendientes);
        Assert.Equal("1", vm.Resumen.Hoy);
        Assert.Contains(nameof(vm.Resumen), avisos);
        Assert.Contains(nameof(vm.EstadoResumen), avisos);
    }

    [Fact]
    public async Task Resumen_ManejaErrorYPermiteReintentar()
    {
        var db = new DatabaseDoble { FallarConsulta = true };
        var vm = new MainPageViewModel(db);
        await vm.ActualizarResumenAsync();
        Assert.Contains("No se pudieron cargar", vm.EstadoResumen);
        db.FallarConsulta = false;
        await vm.ActualizarResumenAsync();
        Assert.Equal("0", vm.Resumen.Pendientes);
        Assert.StartsWith("Actualizado:", vm.EstadoResumen);
    }
}

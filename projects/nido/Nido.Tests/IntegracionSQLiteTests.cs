using System.Text.Json;
using Nido.Models;
using Nido.Services;
using SQLite;
using Xunit;

namespace Nido.Tests;

// Cada prueba usa una ruta aleatoria, nunca FileSystem.AppDataDirectory.
public sealed class IntegracionSQLiteTests : IAsyncLifetime
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "Nido.Tests", Guid.NewGuid().ToString("N"));
    private TareasDatabase _db = null!;
    private string Ruta => Path.Combine(_carpeta, "prueba.db3");

    public async ValueTask InitializeAsync()
    {
        Directory.CreateDirectory(_carpeta);
        _db = new TareasDatabase(Ruta);
        await _db.ObtenerHabitacionesAsync();
    }

    public async ValueTask DisposeAsync()
    {
        try { if (_db is not null) await _db.CerrarConexionAsync(); }
        finally { if (Directory.Exists(_carpeta)) Directory.Delete(_carpeta, true); }
    }

    private async Task<TareaHogar> Crear(int frecuencia = 0, string nombre = "Limpiar baño")
    {
        var tarea = new TareaHogar(nombre, "Baño", DateTime.Today, frecuencia);
        await _db.GuardarAsync(tarea);
        return tarea;
    }

    [Fact]
    public async Task Guardar_PersisteAlCerrarYReabrir()
    {
        var tarea = await Crear();
        await _db.CerrarConexionAsync();
        _db = new TareasDatabase(Ruta);
        var guardada = Assert.Single(await _db.ObtenerPendientesAsync());
        Assert.Equal(tarea.Id, guardada.Id);
        Assert.Equal(tarea.Nombre, guardada.Nombre);
    }

    [Fact]
    public async Task CompletarUnica_GuardaHistorialYDuracion()
    {
        var tarea = await Crear();
        await _db.RegistrarEjecucionAsync(tarea, 125);
        Assert.Empty(await _db.ObtenerPendientesAsync());
        var registro = Assert.Single(await _db.ObtenerHistorialAsync());
        Assert.Equal(tarea.Id, registro.TareaId);
        Assert.Equal(125, registro.DuracionSegundos);
        Assert.Null(registro.ProximaFecha);
    }

    [Fact]
    public async Task CompletarRecurrente_ActualizaFechaYConservaIdentidad()
    {
        var tarea = await Crear(8);
        await _db.RegistrarEjecucionAsync(tarea);
        var activa = Assert.Single(await _db.ObtenerPendientesAsync());
        var registro = Assert.Single(await _db.ObtenerHistorialAsync());
        Assert.Equal(tarea.Id, activa.Id);
        Assert.Equal(registro.FechaRealizada.Date.AddDays(8), activa.FechaProgramada);
        Assert.Equal(activa.FechaProgramada, registro.ProximaFecha);
    }

    [Fact]
    public async Task CompletarDosVeces_MismaTarjetaNoDuplicaHistorial()
    {
        var tarea = await Crear(8);
        await _db.RegistrarEjecucionAsync(tarea);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _db.RegistrarEjecucionAsync(tarea));
        Assert.Single(await _db.ObtenerHistorialAsync());
    }

    [Fact]
    public async Task Guardar_FrecuenciaNegativaNoInserta()
    {
        var tarea = new TareaHogar("Prueba", "Baño", DateTime.Today, -1);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _db.GuardarAsync(tarea));
        Assert.Empty(await _db.ObtenerPendientesAsync());
    }

    [Fact]
    public async Task Guardar_HabitacionInexistenteNoInserta()
    {
        var tarea = new TareaHogar("Prueba", "No existe", DateTime.Today, 0);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _db.GuardarAsync(tarea));
        Assert.Empty(await _db.ObtenerPendientesAsync());
    }

    [Fact]
    public async Task Renombrar_ActualizaTareaPeroNoHistorial()
    {
        var tarea = await Crear(8);
        await _db.RegistrarEjecucionAsync(tarea);
        var habitacion = (await _db.ObtenerHabitacionesAsync()).Single(h => h.Nombre == "Baño");
        await _db.RenombrarHabitacionAsync(habitacion.Id, "Baño principal");
        Assert.Equal("Baño principal", Assert.Single(await _db.ObtenerPendientesAsync()).Habitacion);
        Assert.Equal("Baño", Assert.Single(await _db.ObtenerHistorialAsync()).Habitacion);
    }

    [Fact]
    public async Task EliminarHabitacion_DesvinculaPlano()
    {
        var habitacion = (await _db.ObtenerHabitacionesAsync()).Single(h => h.Nombre == "Baño");
        await _db.VincularZonaPlanoAsync("bano", habitacion.Id);
        await _db.EliminarHabitacionAsync(habitacion.Id);
        var zona = (await _db.ObtenerZonasPlanoAsync()).Single(z => z.Clave == "bano");
        Assert.Null(zona.HabitacionId);
    }

    [Fact]
    public async Task Restaurar_ConservaIdsYVinculosOriginales()
    {
        var tarea = await Crear(8);
        await _db.RegistrarEjecucionAsync(tarea, 42);
        var copia = await _db.CrearRespaldoAsync();
        // Desplazar los IDs para que una inserción autoincremental normal falle esta prueba.
        var activa = Assert.Single(copia.Tareas);
        var registro = Assert.Single(copia.Historial);
        activa.Id = 80; registro.TareaId = 80; registro.Id = 92;
        var bano = copia.Habitaciones.Single(h => h.Nombre == "Baño");
        int idAnterior = bano.Id;
        bano.Id = 71;
        foreach (var zona in copia.ZonasPlano.Where(z => z.HabitacionId == idAnterior)) zona.HabitacionId = 71;
        await _db.RestaurarRespaldoAsync(copia);
        var restaurada = await _db.CrearRespaldoAsync();
        Assert.Equal(80, Assert.Single(restaurada.Tareas).Id);
        Assert.Equal(92, Assert.Single(restaurada.Historial).Id);
        Assert.Equal(80, Assert.Single(restaurada.Historial).TareaId);
        Assert.Equal(71, restaurada.Habitaciones.Single(h => h.Nombre == "Baño").Id);
        Assert.Equal(71, restaurada.ZonasPlano.Single(z => z.Clave == "bano").HabitacionId);
    }

    [Fact]
    public async Task Restaurar_HistorialHuerfanoNoReutilizaId()
    {
        var copia = await _db.CrearRespaldoAsync();
        copia.Historial.Add(new RegistroLimpieza { Id = 20, TareaId = 900, NombreTarea = "Eliminada", Habitacion = "Baño", FechaRealizada = DateTime.Today });
        await _db.RestaurarRespaldoAsync(copia);
        var nueva = await Crear();
        Assert.True(nueva.Id > 900);
        Assert.Equal(900, Assert.Single(await _db.ObtenerHistorialAsync()).TareaId);
    }

    [Fact]
    public async Task Restaurar_InvalidoNoBorraDatos()
    {
        var tarea = await Crear();
        var copia = await _db.CrearRespaldoAsync();
        copia.ZonasPlano[0].HabitacionId = 99999;
        await Assert.ThrowsAsync<InvalidDataException>(() => _db.RestaurarRespaldoAsync(copia));
        Assert.Equal(tarea.Id, Assert.Single(await _db.ObtenerPendientesAsync()).Id);
    }

    [Fact]
    public async Task Restaurar_FalloDeInsercionRevierteTransaccion()
    {
        var tarea = await Crear();
        var copia = await _db.CrearRespaldoAsync();
        copia.Tareas[0].Nombre = "Provocar fallo";
        // Trigger exclusivo de esta BD temporal. Fuerza un error DESPUÉS del borrado.
        var auxiliar = new SQLiteAsyncConnection(Ruta);
        await auxiliar.ExecuteAsync("CREATE TRIGGER prueba_fallo BEFORE INSERT ON TareaHogar WHEN NEW.Nombre = 'Provocar fallo' BEGIN SELECT RAISE(ABORT, 'fallo de prueba'); END");
        await Assert.ThrowsAsync<SQLiteException>(() => _db.RestaurarRespaldoAsync(copia));
        var original = Assert.Single(await _db.ObtenerPendientesAsync());
        Assert.Equal(tarea.Id, original.Id);
        Assert.Equal("Limpiar baño", original.Nombre);
        Assert.NotEmpty(await _db.ObtenerHabitacionesAsync());
    }

    [Fact]
    public void JsonIncompleto_RechazaTablasOmitidas()
    {
        const string json = "{\"Aplicacion\":\"Nido\",\"VersionFormato\":1,\"CreadoUtc\":\"2026-12-08T00:00:00Z\"}";
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<RespaldoNido>(json));
    }
}

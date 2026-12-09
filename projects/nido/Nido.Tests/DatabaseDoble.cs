using Nido.Models;
using Nido.Services;

namespace Nido.Tests;

// Doble de prueba: devuelve datos controlados y registra las llamadas.
// No pretende reproducir SQLite ni sus transacciones.
internal sealed class DatabaseDoble : ITareasDatabase
{
    public List<TareaHogar> Pendientes { get; } = new();
    public List<RegistroLimpieza> Registros { get; } = new();
    public TareaHogar? Insertada { get; private set; }
    public TareaHogar? Actualizada { get; private set; }
    public TareaHogar? Completada { get; private set; }
    public TareaHogar? Eliminada { get; private set; }
    public int? Duracion { get; private set; }
    public bool FallarConsulta { get; set; }

    public Task<List<TareaHogar>> ObtenerPendientesAsync() => FallarConsulta
        ? Task.FromException<List<TareaHogar>>(new InvalidOperationException("Consulta de prueba fallida"))
        : Task.FromResult(Pendientes.ToList());
    public Task<List<RegistroLimpieza>> ObtenerHistorialAsync() => Task.FromResult(Registros.ToList());
    public Task GuardarAsync(TareaHogar tarea) { Insertada = tarea; return Task.CompletedTask; }
    public Task ActualizarAsync(TareaHogar tarea) { Actualizada = tarea; return Task.CompletedTask; }
    public Task RegistrarEjecucionAsync(TareaHogar tarea, int? duracionSegundos = null)
    { Completada = tarea; Duracion = duracionSegundos; return Task.CompletedTask; }
    public Task EliminarAsync(TareaHogar tarea) { Eliminada = tarea; return Task.CompletedTask; }

    // Operaciones ajenas al alcance de estas pruebas: fallan si se invocan.
    public Task<List<HabitacionHogar>> ObtenerHabitacionesAsync() => throw new NotSupportedException();
    public Task CrearHabitacionAsync(string nombre) => throw new NotSupportedException();
    public Task RenombrarHabitacionAsync(int id, string nuevoNombre) => throw new NotSupportedException();
    public Task EliminarHabitacionAsync(int id) => throw new NotSupportedException();
    public Task<List<ZonaPlano>> ObtenerZonasPlanoAsync() => throw new NotSupportedException();
    public Task VincularZonaPlanoAsync(string clave, int? habitacionId) => throw new NotSupportedException();
    public Task<RespaldoNido> CrearRespaldoAsync() => throw new NotSupportedException();
    public Task RestaurarRespaldoAsync(RespaldoNido copia) => throw new NotSupportedException();
}

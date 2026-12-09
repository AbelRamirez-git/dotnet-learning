using System.Collections.Generic;
using System.Threading.Tasks;
using Nido.Models;

namespace Nido.Services;

public interface ITareasDatabase
{
    Task<List<TareaHogar>> ObtenerPendientesAsync();
    Task<List<RegistroLimpieza>> ObtenerHistorialAsync();
    Task GuardarAsync(TareaHogar tarea);
    Task ActualizarAsync(TareaHogar tarea);
    Task RegistrarEjecucionAsync(TareaHogar tarea, int? duracionSegundos = null);
    Task EliminarAsync(TareaHogar tarea);
    Task<List<HabitacionHogar>> ObtenerHabitacionesAsync();
    Task CrearHabitacionAsync(string nombre);
    Task RenombrarHabitacionAsync(int id, string nuevoNombre);
    Task EliminarHabitacionAsync(int id);
    Task<List<ZonaPlano>> ObtenerZonasPlanoAsync();
    Task VincularZonaPlanoAsync(string clave, int? habitacionId);
    Task<RespaldoNido> CrearRespaldoAsync();
    Task RestaurarRespaldoAsync(RespaldoNido copia);
}
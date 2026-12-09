using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Nido.Models;

namespace Nido.ViewModels;

// Instantánea de solo lectura. La fecha se recibe para permitir pruebas reproducibles.
public sealed class ResumenDashboard
{
    public string Pendientes { get; init; } = "—";
    public string Vencidas { get; init; } = "—";
    public string Hoy { get; init; } = "—";
    public string Completadas { get; init; } = "—";
    public string Tiempo { get; init; } = "Sin mediciones";
    public string Promedio { get; init; } = "";
    public string Semanal { get; init; } = "Cargando...";
    public string Proximas { get; init; } = "Cargando...";
    public string Habitaciones { get; init; } = "Cargando...";

    public static ResumenDashboard Calcular(IReadOnlyList<TareaHogar> tareas,
        IReadOnlyList<RegistroLimpieza> registros, DateTime fecha)
    {
        DateTime hoy = fecha.Date;
        DateTime inicio30 = hoy.AddDays(-29);
        var mesMovil = registros.Where(r => r.FechaRealizada.Date >= inicio30 &&
            r.FechaRealizada.Date <= hoy).ToList();
        var medidas = mesMovil.Where(r => r.DuracionSegundos is > 0).ToList();
        long segundos = medidas.Sum(r => (long)(r.DuracionSegundos ?? 0));
        var cultura = CultureInfo.GetCultureInfo("es-CO");
        var lineasSemana = new List<string>();
        for (int diasAtras = 6; diasAtras >= 0; diasAtras--)
        {
            DateTime dia = hoy.AddDays(-diasAtras);
            int totalDia = registros.Count(r => r.FechaRealizada.Date == dia);
            string barra = totalDia == 0 ? "·" : new string('■', Math.Min(totalDia, 12));
            lineasSemana.Add($"{dia.ToString("ddd dd/MM", cultura),-10}  {barra}  {totalDia}");
        }
        DateTime ultimo = hoy.AddDays(7);
        var atencion = tareas.Where(t => t.FechaProgramada.HasValue &&
                t.FechaProgramada.Value.Date <= ultimo)
            .OrderBy(t => t.FechaProgramada!.Value.Date).ThenBy(t => t.Nombre).Take(6)
            .Select(t => $"• {t.Nombre} ({t.Habitacion}) — {t.FechaProgramada:dd/MM/yyyy}").ToList();
        var porHabitacion = mesMovil.GroupBy(r => string.IsNullOrWhiteSpace(r.Habitacion)
                ? "Sin habitación" : r.Habitacion)
            .OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Take(5)
            .Select(g => $"• {g.Key}: {g.Count()} limpiezas").ToList();

        return new ResumenDashboard
        {
            Pendientes = tareas.Count.ToString(),
            Vencidas = tareas.Count(t => t.FechaProgramada.HasValue && t.FechaProgramada.Value.Date < hoy).ToString(),
            Hoy = tareas.Count(t => t.FechaProgramada.HasValue && t.FechaProgramada.Value.Date == hoy).ToString(),
            Completadas = mesMovil.Count.ToString(),
            Tiempo = medidas.Count == 0 ? "Sin mediciones" : $"{segundos / 3600} h {(segundos % 3600) / 60} min",
            Promedio = medidas.Count == 0
                ? "Las limpiezas anteriores al cronómetro no tienen duración registrada."
                : $"{medidas.Count} sesiones cronometradas · promedio {Math.Round(segundos / 60.0 / medidas.Count, 1):0.0} min por sesión",
            Semanal = string.Join(Environment.NewLine, lineasSemana),
            Proximas = atencion.Count == 0 ? "No tienes tareas vencidas ni programadas para los próximos 7 días."
                : string.Join(Environment.NewLine, atencion),
            Habitaciones = porHabitacion.Count == 0 ? "Todavía no hay limpiezas registradas en los últimos 30 días."
                : string.Join(Environment.NewLine, porHabitacion)
        };
    }
}

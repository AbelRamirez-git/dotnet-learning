using SQLite;

namespace Nido.Models;

public class RegistroLimpieza
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int TareaId { get; set; }

    public string NombreTarea { get; set; } = string.Empty;
    public string Habitacion { get; set; } = string.Empty;
    public DateTime FechaRealizada { get; set; }
    public DateTime? ProximaFecha { get; set; }
    public int? DuracionSegundos { get; set; }

    [Ignore]
    public string Resumen
    {
        get
        {
            string realizada = FechaRealizada.ToString("dd/MM/yyyy HH:mm");
            string duracion = DuracionSegundos is int segundos
                ? $" | Duración: {segundos / 60} min {segundos % 60:D2} s"
                : string.Empty;
            if (ProximaFecha is DateTime proxima)
                return $"Realizada: {realizada} | Próxima: {proxima:dd/MM/yyyy}{duracion}";

            return $"Realizada: {realizada} | Tarea única{duracion}";
        }
    }
}
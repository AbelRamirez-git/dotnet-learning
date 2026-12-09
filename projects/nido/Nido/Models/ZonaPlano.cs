using SQLite;

namespace Nido.Models;

public class ZonaPlano
{
    [PrimaryKey]
    public string Clave { get; set; } = string.Empty;

    public int? HabitacionId { get; set; }
}
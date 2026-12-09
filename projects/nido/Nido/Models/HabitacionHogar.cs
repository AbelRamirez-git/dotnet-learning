using SQLite;

namespace Nido.Models;

public class HabitacionHogar
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;
}
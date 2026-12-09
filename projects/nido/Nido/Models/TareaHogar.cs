
using SQLite;

namespace Nido.Models;

public class TareaHogar
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;
    public string Habitacion { get; set; } = string.Empty;
    public bool Completada { get; set; }

    // Nuevos campos: admiten registros antiguos.
    public DateTime? FechaProgramada { get; set; }
    public DateTime? FechaUltimaEjecucion { get; set; }
    public int? FrecuenciaDias { get; set; }

    // Se muestra en la pantalla, no se guarda como columna.
    [Ignore]
    public string ResumenFecha
    {
        get
        {
            if (FechaProgramada is null)
                return "Sin fecha registrada";

            string fecha =
                FechaProgramada.Value.ToString("dd/MM/yyyy");

            int dias = FrecuenciaDias ?? 0;

            return dias > 0
                ? $"Cada {dias} días · Próxima: {fecha}"
                : $"Programada: {fecha}";
        }
    }

    public TareaHogar()
    {
    }

    public TareaHogar(
        string nombre,
        string habitacion,
        DateTime fecha,
        int frecuenciaDias)
    {
        Nombre = nombre;
        Habitacion = habitacion;
        FechaProgramada = fecha.Date;
        FrecuenciaDias = frecuenciaDias;
        Completada = false;
    }

[Ignore]
public string EstadoFecha
{
    get
    {
        if (FechaProgramada == null)
            return "Sin fecha programada";

        int dias = (
            FechaProgramada.Value.Date - DateTime.Today
        ).Days;

        if (dias < 0)
            return $"Vencida hace {-dias} días";

        if (dias == 0)
            return "Para hoy";

        if (dias == 1)
            return "Para mañana";

        return $"Faltan {dias} días";
    }
}

}

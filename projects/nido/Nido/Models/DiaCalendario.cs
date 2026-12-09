using Microsoft.Maui.Graphics;

namespace Nido.Models;

// Modelo de presentación: no es una tabla SQLite.
public class DiaCalendario
{
    public DateTime? Fecha { get; set; }
    public string Numero { get; set; } = string.Empty;
    public string Marca { get; set; } = string.Empty;
    public bool Habilitado { get; set; }
    public Color ColorFondo { get; set; } = Colors.White;
    public Color ColorTexto { get; set; } = Color.FromArgb("#16473E");
}
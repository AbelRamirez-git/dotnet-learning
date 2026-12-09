using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Nido.Models;

// Archivo portátil: una instantánea de las tablas persistentes de Nido v1.0.
public sealed class RespaldoNido
{
    [JsonRequired]
    public string Aplicacion { get; set; } = "Nido";
    [JsonRequired]
    public int VersionFormato { get; set; } = 1;
    [JsonRequired]
    public DateTime CreadoUtc { get; set; } = DateTime.UtcNow;
    [JsonRequired]
    public List<TareaHogar> Tareas { get; set; } = new();
    [JsonRequired]
    public List<RegistroLimpieza> Historial { get; set; } = new();
    [JsonRequired]
    public List<HabitacionHogar> Habitaciones { get; set; } = new();
    [JsonRequired]
    public List<ZonaPlano> ZonasPlano { get; set; } = new();
}

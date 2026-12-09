using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Nido.Models;
using Nido.Services;

namespace Nido.ViewModels;

// No depende de ContentPage, Label, Picker ni de SQLite directamente.
public sealed class MainPageViewModel : INotifyPropertyChanged
{
    private readonly ITareasDatabase _database;
    private bool _actualizandoResumen;
    private string _contador = "0 tareas activas";
    private string _estadoGeneral = "Cargando estados...";
    private string _estadoResumen = "Cargando estadísticas...";
    private ResumenDashboard _resumen = new();

    public ObservableCollection<TareaHogar> Tareas { get; } = new();
    public ObservableCollection<TareaHogar> Agenda { get; } = new();
    public ObservableCollection<RegistroLimpieza> Historial { get; } = new();
    public string Contador => _contador;
    public string EstadoGeneral => _estadoGeneral;
    public string EstadoResumen => _estadoResumen;
    public ResumenDashboard Resumen => _resumen;
    public ICommand ActualizarResumenCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public MainPageViewModel(ITareasDatabase database)
    {
        _database = database ?? throw new ArgumentNullException(nameof(database));
        ActualizarResumenCommand = new ComandoAsync(ActualizarResumenAsync);
    }

    private void Notificar(string nombre) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombre));

    // Llamar desde el hilo de interfaz: las colecciones se enlazan a MAUI.
    public async Task CargarTareasAsync()
    {
        var pendientes = await _database.ObtenerPendientesAsync();
        var ordenadas = pendientes
            .OrderBy(t => t.FechaProgramada?.Date ?? DateTime.MaxValue)
            .ThenBy(t => t.Nombre).ToList();
        Tareas.Clear();
        foreach (var tarea in ordenadas) Tareas.Add(tarea);
        ActualizarContadores();
        ActualizarAgenda();
    }

    public void ActualizarAgenda()
    {
        DateTime ultimoDia = DateTime.Today.AddDays(13);
        var programadas = Tareas
            .Where(t => t.FechaProgramada.HasValue && t.FechaProgramada.Value.Date <= ultimoDia)
            .OrderBy(t => t.FechaProgramada!.Value.Date)
            .ThenBy(t => t.Nombre).ToList();
        Agenda.Clear();
        foreach (var tarea in programadas) Agenda.Add(tarea);
    }

    public async Task CargarHistorialAsync()
    {
        var registros = await _database.ObtenerHistorialAsync();
        Historial.Clear();
        foreach (var registro in registros) Historial.Add(registro);
    }

    public Task GuardarTareaAsync(string nombre, string habitacion, DateTime fecha,
        int frecuencia, TareaHogar? original = null)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("Escribe el nombre de la tarea.", nameof(nombre));
        if (frecuencia < 0 || frecuencia > 3650)
            throw new ArgumentOutOfRangeException(nameof(frecuencia), "La frecuencia debe estar entre 0 y 3650 días.");
        nombre = nombre.Trim();
        if (original is null)
            return _database.GuardarAsync(new TareaHogar(nombre, habitacion, fecha, frecuencia));
        return _database.ActualizarAsync(new TareaHogar
        {
            Id = original.Id,
            Nombre = nombre,
            Habitacion = habitacion,
            FechaProgramada = fecha.Date,
            FrecuenciaDias = frecuencia
        });
    }

    public Task CompletarTareaAsync(TareaHogar tarea, int? duracionSegundos = null) =>
        _database.RegistrarEjecucionAsync(tarea, duracionSegundos);

    public Task EliminarTareaAsync(TareaHogar tarea) => _database.EliminarAsync(tarea);

    public void ActualizarContadores()
    {
        DateTime hoy = DateTime.Today;
        int total = Tareas.Count;
        int vencidas = Tareas.Count(t => t.FechaProgramada.HasValue && t.FechaProgramada.Value.Date < hoy);
        int paraHoy = Tareas.Count(t => t.FechaProgramada.HasValue && t.FechaProgramada.Value.Date == hoy);
        int proximas = Tareas.Count(t => t.FechaProgramada.HasValue && t.FechaProgramada.Value.Date > hoy);
        int sinFecha = Tareas.Count(t => !t.FechaProgramada.HasValue);
        _contador = total == 1 ? "1 tarea activa" : $"{total} tareas activas";
        _estadoGeneral = $"Vencidas: {vencidas} | Hoy: {paraHoy} | Próximas: {proximas} | Sin fecha: {sinFecha}";
        Notificar(nameof(Contador));
        Notificar(nameof(EstadoGeneral));
    }

    public async Task ActualizarResumenAsync()
    {
        if (_actualizandoResumen) return;
        _actualizandoResumen = true;
        try
        {
            _estadoResumen = "Actualizando estadísticas...";
            Notificar(nameof(EstadoResumen));
            // Consultas independientes, de solo lectura. No reinician el selector del cronómetro.
            var tareas = await _database.ObtenerPendientesAsync();
            var registros = await _database.ObtenerHistorialAsync();
            _resumen = ResumenDashboard.Calcular(tareas, registros, DateTime.Today);
            Notificar(nameof(Resumen));
            _estadoResumen = $"Actualizado: {DateTime.Now:dd/MM/yyyy HH:mm}. Las tareas sin fecha no se cuentan como vencidas.";
        }
        catch (Exception ex)
        {
            _estadoResumen = $"No se pudieron cargar las estadísticas: {ex.Message}";
        }
        finally
        {
            _actualizandoResumen = false;
            Notificar(nameof(EstadoResumen));
        }
    }

    // ICommand básico, sin paquetes NuGet. El método de resumen controla sus errores.
    private sealed class ComandoAsync : ICommand
    {
        private readonly Func<Task> _accion;
        private bool _ejecutando;
        public ComandoAsync(Func<Task> accion) => _accion = accion;
        public event EventHandler? CanExecuteChanged;
        public bool CanExecute(object? parameter) => !_ejecutando;
        public async void Execute(object? parameter)
        {
            if (!CanExecute(parameter)) return;
            _ejecutando = true;
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
            try { await _accion(); }
            finally
            {
                _ejecutando = false;
                CanExecuteChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}

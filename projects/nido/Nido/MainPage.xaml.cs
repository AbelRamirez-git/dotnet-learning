using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using Microsoft.Maui.Storage;
using Microsoft.Maui.Dispatching;
using System.Collections.ObjectModel;
using Microsoft.Maui.Graphics;
using Nido.Models;
using Nido.Services;
using Nido.ViewModels;

namespace Nido;

public partial class MainPage : ContentPage
{
    private readonly MainPageViewModel _viewModel;
    private ObservableCollection<TareaHogar> _tareas => _viewModel.Tareas;
    private readonly ObservableCollection<HabitacionHogar> _habitaciones = new();
    private readonly ObservableCollection<DiaCalendario> _diasCalendario = new();
    private readonly ObservableCollection<TareaHogar> _calendarioTareas = new();
    private readonly ITareasDatabase _database;

    private TareaHogar? _tareaEnEdicion;
    private HabitacionHogar? _habitacionEnEdicion;
    private DateTime _mesCalendario = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateTime _diaSeleccionado = DateTime.Today;
    private readonly Dictionary<string, int?> _vinculosPlano = new();
    private readonly ObservableCollection<TareaHogar> _tareasPlano = new();
    private string? _zonaPlanoSeleccionada;
    private readonly Stopwatch _cronometro = new();
    private IDispatcherTimer? _temporizadorVista;
    private TareaHogar? _tareaCronometrada;
    private int _duracionObjetivoMinutos = 15;
    private bool _confirmandoTemporizador;
    private bool _procesando;

    public MainPage(ITareasDatabase database, MainPageViewModel viewModel)
    {
        _database = database ?? throw new ArgumentNullException(nameof(database));
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
        BindingContext = _viewModel;
        InicializarDisenoV16();
        HabitacionesView.ItemsSource = _habitaciones;
        CalendarioDiasView.ItemsSource = _diasCalendario;
        CalendarioTareasView.ItemsSource = _calendarioTareas;
        PlanoTareasView.ItemsSource = _tareasPlano;
        TemporizadorTareaPicker.ItemsSource = _tareas;
        FechaPicker.Date = DateTime.Today;
        ActualizarCalendario();
        ActualizarContador();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            await CargarHabitacionesAsync();
            await CargarTareasAsync();
            await ActualizarDashboardAsync();
        }
        catch (Exception ex)
        {
            MensajeLabel.Text = $"Error al cargar: {ex.Message}";
        }
    }

    private async Task CargarTareasAsync()
    {
        await _viewModel.CargarTareasAsync();
        ActualizarCalendario();
        if (_zonaPlanoSeleccionada is not null)
            MostrarTareasZonaPlano();
    }

    private void ActualizarAgenda() => _viewModel.ActualizarAgenda();

    private Task CargarHistorialAsync() => _viewModel.CargarHistorialAsync();

    private async void OnAgregarClicked(object? sender, EventArgs e)
    {
        if (_procesando) return;

        string nombre = NombreEntry.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(nombre))
        {
            MensajeLabel.Text = "Escribe el nombre de la tarea.";
            return;
        }

        if (!int.TryParse(FrecuenciaEntry.Text, out int frecuencia) ||
            frecuencia < 0 || frecuencia > 3650)
        {
            MensajeLabel.Text = "La frecuencia debe estar entre 0 y 3650 días.";
            return;
        }

        if (FechaPicker.Date is not DateTime fecha)
        {
            MensajeLabel.Text = "Selecciona una fecha.";
            return;
        }

        string habitacion = HabitacionPicker.SelectedItem?.ToString()
            ?? "Sin asignar";

        _procesando = true;
        try
        {
            if (_tareaEnEdicion is TareaHogar original)
            {
                await _viewModel.GuardarTareaAsync(nombre, habitacion, fecha, frecuencia, original);
                await CargarTareasAsync();
                ReiniciarFormulario();
                MensajeLabel.Text = "Cambios guardados. El historial se conserva.";
            }
            else
            {
                await _viewModel.GuardarTareaAsync(nombre, habitacion, fecha, frecuencia);
                await CargarTareasAsync();
                ReiniciarFormulario();
                MensajeLabel.Text = "Tarea guardada correctamente.";
            }
        }
        catch (Exception ex)
        {
            MensajeLabel.Text = $"Error al guardar: {ex.Message}";
        }
        finally
        {
            _procesando = false;
        }
    }

    private void OnEditarClicked(object? sender, EventArgs e)
    {
        if (_procesando || sender is not Button boton ||
            boton.CommandParameter is not TareaHogar tarea)
            return;

        _tareaEnEdicion = tarea;
        NombreEntry.Text = tarea.Nombre;

        int indice = HabitacionPicker.Items.IndexOf(tarea.Habitacion);
        if (indice < 0)
        {
            HabitacionPicker.Items.Add(tarea.Habitacion);
            indice = HabitacionPicker.Items.Count - 1;
        }
        HabitacionPicker.SelectedIndex = indice;

        FechaPicker.Date = tarea.FechaProgramada?.Date ?? DateTime.Today;
        FrecuenciaEntry.Text = (tarea.FrecuenciaDias ?? 0).ToString();
        FormularioTituloLabel.Text = $"Editando: {tarea.Nombre}";
        GuardarButton.Text = "Guardar cambios";
        CancelarEdicionButton.IsVisible = true;
        MensajeLabel.Text = "Modifica los campos y guarda los cambios.";
    }

    private void OnCancelarEdicionClicked(object? sender, EventArgs e)
    {
        if (_procesando) return;
        ReiniciarFormulario();
        MensajeLabel.Text = "Edición cancelada. No se modificó la tarea.";
    }

    private void ReiniciarFormulario()
    {
        _tareaEnEdicion = null;
        NombreEntry.Text = string.Empty;
        HabitacionPicker.SelectedIndex = 0;
        FrecuenciaEntry.Text = "0";
        FechaPicker.Date = DateTime.Today;
        FormularioTituloLabel.Text = "Nueva tarea";
        GuardarButton.Text = "Agregar tarea";
        CancelarEdicionButton.IsVisible = false;
    }

    private async void OnCompletarClicked(object? sender, EventArgs e)
    {
        if (_procesando || sender is not Button boton ||
            boton.CommandParameter is not TareaHogar tarea)
            return;

        _procesando = true;
        try
        {
            bool recurrente = (tarea.FrecuenciaDias ?? 0) > 0;
            await _viewModel.CompletarTareaAsync(tarea);
            if (_tareaEnEdicion?.Id == tarea.Id)
                ReiniciarFormulario();
            await CargarTareasAsync();

            MensajeLabel.Text = recurrente
                ? "¡Limpieza registrada! Próxima fecha actualizada."
                : "¡Tarea completada! La ejecución está en el historial.";
        }
        catch (Exception ex)
        {
            MensajeLabel.Text = $"Error al completar: {ex.Message}";
        }
        finally
        {
            _procesando = false;
        }
    }

    private async void OnEliminarClicked(object? sender, EventArgs e)
    {
        if (_procesando || sender is not Button boton ||
            boton.CommandParameter is not TareaHogar tarea)
            return;

        _procesando = true;
        try
        {
            bool confirmar = await DisplayAlertAsync(
                "Eliminar tarea",
                $"¿Eliminar '{tarea.Nombre}'? Se conservará el historial.",
                "Eliminar", "Cancelar");

            if (!confirmar) return;

            await _viewModel.EliminarTareaAsync(tarea);
            if (_tareaEnEdicion?.Id == tarea.Id)
                ReiniciarFormulario();
            await CargarTareasAsync();
            MensajeLabel.Text = "Tarea eliminada. El historial se conserva.";
        }
        catch (Exception ex)
        {
            MensajeLabel.Text = $"Error al eliminar: {ex.Message}";
        }
        finally
        {
            _procesando = false;
        }
    }

    private void OnVerPendientesClicked(object? sender, EventArgs e)
    {
        DashboardPanel.IsVisible = false;
        PendientesPanel.IsVisible = true;
        HistorialView.IsVisible = false;
        AgendaView.IsVisible = false;
        CalendarioPanel.IsVisible = false;
        HabitacionesPanel.IsVisible = false;
        PlanoPanel.IsVisible = false;
        TemporizadorPanel.IsVisible = false;
        RespaldosPanel.IsVisible = false;
    }

    private async void OnVerHistorialClicked(object? sender, EventArgs e)
    {
        if (_procesando) return;
        DashboardPanel.IsVisible = false;
        PendientesPanel.IsVisible = false;
        HistorialView.IsVisible = true;
        AgendaView.IsVisible = false;
        CalendarioPanel.IsVisible = false;
        HabitacionesPanel.IsVisible = false;
        PlanoPanel.IsVisible = false;
        TemporizadorPanel.IsVisible = false;
        RespaldosPanel.IsVisible = false;

        try
        {
            await CargarHistorialAsync();
        }
        catch (Exception ex)
        {
            MensajeLabel.Text = $"Error al cargar historial: {ex.Message}";
        }
    }

    private void OnVerAgendaClicked(object? sender, EventArgs e)
    {
        if (_procesando) return;
        ActualizarAgenda();
        DashboardPanel.IsVisible = false;
        PendientesPanel.IsVisible = false;
        HistorialView.IsVisible = false;
        AgendaView.IsVisible = true;
        CalendarioPanel.IsVisible = false;
        HabitacionesPanel.IsVisible = false;
        PlanoPanel.IsVisible = false;
        TemporizadorPanel.IsVisible = false;
        RespaldosPanel.IsVisible = false;
    }

    private void OnVerCalendarioClicked(object? sender, EventArgs e)
    {
        if (_procesando) return;
        DashboardPanel.IsVisible = false;
        PendientesPanel.IsVisible = false;
        HistorialView.IsVisible = false;
        AgendaView.IsVisible = false;
        HabitacionesPanel.IsVisible = false;
        PlanoPanel.IsVisible = false;
        TemporizadorPanel.IsVisible = false;
        RespaldosPanel.IsVisible = false;
        CalendarioPanel.IsVisible = true;
        ActualizarCalendario();
    }

    private async void OnVerHabitacionesClicked(object? sender, EventArgs e)
    {
        if (_procesando) return;
        DashboardPanel.IsVisible = false;
        PendientesPanel.IsVisible = false;
        HistorialView.IsVisible = false;
        AgendaView.IsVisible = false;
        CalendarioPanel.IsVisible = false;
        HabitacionesPanel.IsVisible = true;
        PlanoPanel.IsVisible = false;
        TemporizadorPanel.IsVisible = false;
        RespaldosPanel.IsVisible = false;
        try
        {
            await CargarHabitacionesAsync();
        }
        catch (Exception ex)
        {
            MensajeLabel.Text = $"Error al cargar habitaciones: {ex.Message}";
        }
    }

    private async Task CargarHabitacionesAsync()
    {
        string? anterior = HabitacionPicker.SelectedItem?.ToString();
        var registros = await _database.ObtenerHabitacionesAsync();
        _habitaciones.Clear();
        HabitacionPicker.Items.Clear();
        PlanoHabitacionPicker.Items.Clear();
        foreach (var habitacion in registros)
        {
            _habitaciones.Add(habitacion);
            HabitacionPicker.Items.Add(habitacion.Nombre);
            PlanoHabitacionPicker.Items.Add(habitacion.Nombre);
        }
        int indice = anterior is null ? -1 : HabitacionPicker.Items.IndexOf(anterior);
        HabitacionPicker.SelectedIndex = indice >= 0 ? indice :
            (HabitacionPicker.Items.Count > 0 ? 0 : -1);
    }

    private async void OnGuardarHabitacionClicked(object? sender, EventArgs e)
    {
        if (_procesando) return;
        string nombre = HabitacionNombreEntry.Text?.Trim() ?? string.Empty;
        if (nombre.Length < 2 || nombre.Length > 40)
        {
            MensajeLabel.Text = "El nombre debe tener entre 2 y 40 caracteres.";
            return;
        }

        _procesando = true;
        try
        {
            if (_habitacionEnEdicion is null)
                await _database.CrearHabitacionAsync(nombre);
            else
                await _database.RenombrarHabitacionAsync(_habitacionEnEdicion.Id, nombre);

            ReiniciarFormularioHabitacion();
            await CargarHabitacionesAsync();
            await CargarTareasAsync();
            MensajeLabel.Text = "Habitación guardada. Las tareas activas están actualizadas.";
        }
        catch (Exception ex)
        {
            MensajeLabel.Text = $"No se pudo guardar la habitación: {ex.Message}";
        }
        finally
        {
            _procesando = false;
        }
    }

    private void OnRenombrarHabitacionClicked(object? sender, EventArgs e)
    {
        if (_procesando || sender is not Button boton ||
            boton.CommandParameter is not HabitacionHogar habitacion) return;

        _habitacionEnEdicion = habitacion;
        HabitacionNombreEntry.Text = habitacion.Nombre;
        HabitacionFormularioLabel.Text = $"Renombrando: {habitacion.Nombre}";
        GuardarHabitacionButton.Text = "Guardar nombre";
        CancelarHabitacionButton.IsVisible = true;
    }

    private void OnCancelarHabitacionClicked(object? sender, EventArgs e)
    {
        if (_procesando) return;
        ReiniciarFormularioHabitacion();
    }

    private void ReiniciarFormularioHabitacion()
    {
        _habitacionEnEdicion = null;
        HabitacionNombreEntry.Text = string.Empty;
        HabitacionFormularioLabel.Text = "Agregar habitación";
        GuardarHabitacionButton.Text = "Agregar habitación";
        CancelarHabitacionButton.IsVisible = false;
    }

    private async void OnEliminarHabitacionClicked(object? sender, EventArgs e)
    {
        if (_procesando || sender is not Button boton ||
            boton.CommandParameter is not HabitacionHogar habitacion) return;
        _procesando = true;
        try
        {
            bool confirmar = await DisplayAlertAsync("Eliminar habitación",
                $"¿Eliminar '{habitacion.Nombre}'? Solo se permite sin tareas activas.",
                "Eliminar", "Cancelar");
            if (!confirmar) return;

            await _database.EliminarHabitacionAsync(habitacion.Id);
            if (_habitacionEnEdicion?.Id == habitacion.Id)
                ReiniciarFormularioHabitacion();
            await CargarHabitacionesAsync();
            MensajeLabel.Text = "Habitación eliminada; los registros históricos permanecen.";
        }
        catch (Exception ex)
        {
            MensajeLabel.Text = $"No se pudo eliminar la habitación: {ex.Message}";
        }
        finally
        {
            _procesando = false;
        }
    }

    private void OnMesAnteriorClicked(object? sender, EventArgs e)
    {
        _mesCalendario = _mesCalendario.AddMonths(-1);
        _diaSeleccionado = _mesCalendario;
        ActualizarCalendario();
    }

    private void OnMesSiguienteClicked(object? sender, EventArgs e)
    {
        _mesCalendario = _mesCalendario.AddMonths(1);
        _diaSeleccionado = _mesCalendario;
        ActualizarCalendario();
    }

    private void OnDiaCalendarioClicked(object? sender, EventArgs e)
    {
        if (sender is not Button boton ||
            boton.CommandParameter is not DiaCalendario dia ||
            dia.Fecha is not DateTime fecha) return;
        _diaSeleccionado = fecha.Date;
        ActualizarCalendario();
    }

    private void ActualizarCalendario()
    {
        var cultura = new System.Globalization.CultureInfo("es-CO");
        MesCalendarioLabel.Text =
            cultura.TextInfo.ToTitleCase(_mesCalendario.ToString("MMMM yyyy", cultura));

        _diasCalendario.Clear();
        DateTime inicio = new(_mesCalendario.Year, _mesCalendario.Month, 1);
        int desplazamiento = ((int)inicio.DayOfWeek + 6) % 7;
        int cantidadDias = DateTime.DaysInMonth(inicio.Year, inicio.Month);

        for (int casilla = 0; casilla < 42; casilla++)
        {
            int numero = casilla - desplazamiento + 1;
            if (numero < 1 || numero > cantidadDias)
            {
                _diasCalendario.Add(new DiaCalendario
                {
                    Numero = string.Empty,
                    Marca = string.Empty,
                    Habilitado = false
                });
                continue;
            }

            DateTime fecha = inicio.AddDays(numero - 1);
            int total = _tareas.Count(t => t.FechaProgramada?.Date == fecha);
            bool seleccionado = fecha == _diaSeleccionado;
            bool hoy = fecha == DateTime.Today;
            _diasCalendario.Add(new DiaCalendario
            {
                Fecha = fecha,
                Numero = numero.ToString(),
                Marca = total > 0 ? total.ToString() + " tarea(s)" : string.Empty,
                Habilitado = true,
                ColorFondo = seleccionado ? Color.FromArgb("#0F766E") :
                             hoy ? Color.FromArgb("#D7EFE8") :
                             total > 0 ? Color.FromArgb("#E6F3EF") : Colors.White,
                ColorTexto = seleccionado ? Colors.White : Color.FromArgb("#16473E")
            });
        }
        DiaSeleccionadoLabel.Text = $"Tareas del {_diaSeleccionado:dd/MM/yyyy}";
        _calendarioTareas.Clear();
        foreach (var tarea in _tareas.Where(t => t.FechaProgramada?.Date == _diaSeleccionado)
                                    .OrderBy(t => t.Nombre))
            _calendarioTareas.Add(tarea);
    }

    // Ajustar la altura del plano a la proporción real de la imagen (681:495).
    private void OnMapaSizeChanged(object? sender, EventArgs e)
    {
        if (MapaContenedor.Width <= 0) return;
        double altura = MapaContenedor.Width * 495.0 / 681.0;
        if (Math.Abs(MapaContenedor.HeightRequest - altura) > 1.0)
            MapaContenedor.HeightRequest = altura;
    }

    private async void OnVerPlanoClicked(object? sender, EventArgs e)
    {
        if (_procesando) return;
        DashboardPanel.IsVisible = false;
        PendientesPanel.IsVisible = false;
        HistorialView.IsVisible = false;
        AgendaView.IsVisible = false;
        CalendarioPanel.IsVisible = false;
        HabitacionesPanel.IsVisible = false;
        PlanoPanel.IsVisible = true;
        TemporizadorPanel.IsVisible = false;
        RespaldosPanel.IsVisible = false;
        try
        {
            await CargarVinculosPlanoAsync();
        }
        catch (Exception ex)
        {
            MensajeLabel.Text = $"Error al cargar plano: {ex.Message}";
        }
    }

    private async Task CargarVinculosPlanoAsync()
    {
        var zonas = await _database.ObtenerZonasPlanoAsync();
        _vinculosPlano.Clear();
        foreach (var zona in zonas)
            _vinculosPlano[zona.Clave] = zona.HabitacionId;
        MostrarTareasZonaPlano();
    }

    private static string NombreZonaPlano(string clave) => clave switch
    {
        "dormitorio_2" => "Dormitorio 2",
        "dormitorio_3" => "Dormitorio 3",
        "dormitorio_principal" => "Dormitorio principal",
        "sala" => "Sala",
        "bano" => "Baño",
        "cocina" => "Cocina",
        _ => "Zona desconocida"
    };

    private void OnZonaPlanoClicked(object? sender, EventArgs e)
    {
        if (sender is not Button boton || boton.CommandParameter is not string clave)
            return;
        if (!_vinculosPlano.ContainsKey(clave))
        {
            MensajeLabel.Text = "La zona no está registrada en la base de datos.";
            return;
        }
        _zonaPlanoSeleccionada = clave;
        MostrarTareasZonaPlano();
    }

    private void MostrarTareasZonaPlano()
    {
        _tareasPlano.Clear();
        if (_zonaPlanoSeleccionada is null)
        {
            PlanoZonaLabel.Text = "Selecciona una zona del plano";
            PlanoResumenLabel.Text = "Pulsa una zona para ver sus tareas.";
            PlanoHabitacionPicker.SelectedIndex = -1;
            return;
        }

        string clave = _zonaPlanoSeleccionada;
        int? id = _vinculosPlano.TryGetValue(clave, out int? valor) ? valor : null;
        HabitacionHogar? habitacion = _habitaciones.FirstOrDefault(h => h.Id == id);
        PlanoZonaLabel.Text = NombreZonaPlano(clave);

        if (habitacion is null)
        {
            PlanoHabitacionPicker.SelectedIndex = -1;
            PlanoResumenLabel.Text = "Zona sin vincular. Elige una habitación y pulsa Guardar vínculo.";
            return;
        }

        PlanoHabitacionPicker.SelectedIndex =
            PlanoHabitacionPicker.Items.IndexOf(habitacion.Nombre);

        var tareas = _tareas
            .Where(t => string.Equals(t.Habitacion, habitacion.Nombre,
                StringComparison.OrdinalIgnoreCase))
            .OrderBy(t => t.FechaProgramada?.Date ?? DateTime.MaxValue)
            .ThenBy(t => t.Nombre)
            .ToList();
        foreach (var tarea in tareas)
            _tareasPlano.Add(tarea);

        PlanoResumenLabel.Text = tareas.Count == 1
            ? $"{habitacion.Nombre}: 1 tarea activa."
            : $"{habitacion.Nombre}: {tareas.Count} tareas activas.";
    }

    private async void OnVincularZonaPlanoClicked(object? sender, EventArgs e)
    {
        if (_procesando || _zonaPlanoSeleccionada is null)
        {
            MensajeLabel.Text = "Primero selecciona una zona del plano.";
            return;
        }

        string? nombre = PlanoHabitacionPicker.SelectedItem?.ToString();
        HabitacionHogar? habitacion = _habitaciones.FirstOrDefault(h =>
            string.Equals(h.Nombre, nombre, StringComparison.OrdinalIgnoreCase));
        if (habitacion is null)
        {
            MensajeLabel.Text = "Selecciona una habitación válida.";
            return;
        }

        _procesando = true;
        try
        {
            await _database.VincularZonaPlanoAsync(_zonaPlanoSeleccionada, habitacion.Id);
            await CargarVinculosPlanoAsync();
            MensajeLabel.Text = $"Zona vinculada con {habitacion.Nombre}.";
        }
        catch (Exception ex)
        {
            MensajeLabel.Text = $"Error al vincular: {ex.Message}";
        }
        finally
        {
            _procesando = false;
        }
    }

    private async void OnDesvincularZonaPlanoClicked(object? sender, EventArgs e)
    {
        if (_procesando || _zonaPlanoSeleccionada is null)
        {
            MensajeLabel.Text = "Primero selecciona una zona del plano.";
            return;
        }
        _procesando = true;
        try
        {
            await _database.VincularZonaPlanoAsync(_zonaPlanoSeleccionada, null);
            await CargarVinculosPlanoAsync();
            MensajeLabel.Text = "Zona desvinculada. Las tareas siguen guardadas.";
        }
        catch (Exception ex)
        {
            MensajeLabel.Text = $"Error al desvincular: {ex.Message}";
        }
        finally
        {
            _procesando = false;
        }
    }

    private void OnNuevaTareaDesdePlanoClicked(object? sender, EventArgs e)
    {
        if (_zonaPlanoSeleccionada is null ||
            !_vinculosPlano.TryGetValue(_zonaPlanoSeleccionada, out int? id))
        {
            MensajeLabel.Text = "Selecciona una zona vinculada.";
            return;
        }
        HabitacionHogar? habitacion = _habitaciones.FirstOrDefault(h => h.Id == id);
        if (habitacion is null)
        {
            MensajeLabel.Text = "Esta zona todavía no está vinculada a una habitación.";
            return;
        }
        OnVerPendientesClicked(sender, e);
        HabitacionPicker.SelectedItem = habitacion.Nombre;
        MensajeLabel.Text = $"Nueva tarea en {habitacion.Nombre}: escribe su nombre y fecha.";
        NombreEntry.Focus();
    }

    private void OnVerTemporizadorClicked(object? sender, EventArgs e)
    {
        if (_procesando || _confirmandoTemporizador) return;
        DashboardPanel.IsVisible = false;
        PendientesPanel.IsVisible = false;
        HistorialView.IsVisible = false;
        AgendaView.IsVisible = false;
        CalendarioPanel.IsVisible = false;
        HabitacionesPanel.IsVisible = false;
        PlanoPanel.IsVisible = false;
        TemporizadorPanel.IsVisible = true;

        if (_tareaCronometrada is null &&
            TemporizadorTareaPicker.SelectedItem is null && _tareas.Count > 0)
            TemporizadorTareaPicker.SelectedItem = _tareas[0];

        ActualizarTemporizadorVisual();
    }

    private void OnCronometrarTareaClicked(object? sender, EventArgs e)
    {
        if (_procesando || _confirmandoTemporizador ||
            sender is not Button boton ||
            boton.CommandParameter is not TareaHogar tarea)
            return;

        OnVerTemporizadorClicked(sender, e);
        if (_tareaCronometrada is not null && _tareaCronometrada.Id != tarea.Id)
        {
            TemporizadorEstadoLabel.Text =
                $"Primero reinicia el cronómetro de '{_tareaCronometrada.Nombre}'.";
            return;
        }

        TemporizadorTareaPicker.SelectedItem = tarea;
    }

    private void OnTemporizadorTareaCambiada(object? sender, EventArgs e)
    {
        if (_tareaCronometrada is not null &&
            TemporizadorTareaPicker.SelectedItem is TareaHogar seleccionada &&
            seleccionada.Id != _tareaCronometrada.Id)
        {
            TemporizadorTareaPicker.SelectedItem = _tareaCronometrada;
            TemporizadorEstadoLabel.Text =
                "Reinicia el cronómetro antes de cambiar de tarea.";
        }
    }

    private void PrepararTemporizadorVisual()
    {
        if (_temporizadorVista is not null) return;
        _temporizadorVista = Dispatcher.CreateTimer();
        _temporizadorVista.Interval = TimeSpan.FromMilliseconds(250);
        _temporizadorVista.IsRepeating = true;
        _temporizadorVista.Tick += (_, _) =>
        {
            ActualizarTemporizadorVisual();
            if (_cronometro.IsRunning &&
                _cronometro.Elapsed >= TimeSpan.FromMinutes(_duracionObjetivoMinutos))
            {
                _cronometro.Stop();
                _temporizadorVista?.Stop();
                TemporizadorEstadoLabel.Text =
                    "Objetivo alcanzado. Puedes registrar la limpieza o reanudar para continuar.";
            }
        };
    }

    private void OnTemporizadorIniciarClicked(object? sender, EventArgs e)
    {
        if (_procesando || _confirmandoTemporizador || _cronometro.IsRunning)
            return;

        if (_tareaCronometrada is null)
        {
            if (TemporizadorTareaPicker.SelectedItem is not TareaHogar tarea)
            {
                TemporizadorEstadoLabel.Text = "Selecciona una tarea activa.";
                return;
            }
            if (!int.TryParse(TemporizadorMinutosEntry.Text, out int minutos) ||
                minutos < 1 || minutos > 240)
            {
                TemporizadorEstadoLabel.Text =
                    "Escribe una duración de 1 a 240 minutos.";
                return;
            }
            _tareaCronometrada = tarea;
            _duracionObjetivoMinutos = minutos;
            TemporizadorTareaPicker.IsEnabled = false;
            TemporizadorMinutosEntry.IsEnabled = false;
        }

        PrepararTemporizadorVisual();
        _cronometro.Start();
        _temporizadorVista!.Start();
        TemporizadorEstadoLabel.Text =
            $"Cronometrando: {_tareaCronometrada.Nombre}.";
        ActualizarTemporizadorVisual();
    }

    private void OnTemporizadorPausarClicked(object? sender, EventArgs e)
    {
        if (_procesando || _confirmandoTemporizador || _tareaCronometrada is null)
            return;
        _cronometro.Stop();
        _temporizadorVista?.Stop();
        TemporizadorEstadoLabel.Text = "Pausado. Puedes reanudar o registrar.";
        ActualizarTemporizadorVisual();
    }

    private void OnTemporizadorReiniciarClicked(object? sender, EventArgs e)
    {
        if (_procesando || _confirmandoTemporizador) return;
        ReiniciarTemporizador();
    }

    private void ReiniciarTemporizador()
    {
        _cronometro.Reset();
        _temporizadorVista?.Stop();
        _tareaCronometrada = null;
        _duracionObjetivoMinutos = 15;
        TemporizadorTareaPicker.IsEnabled = true;
        TemporizadorMinutosEntry.IsEnabled = true;
        TemporizadorMinutosEntry.Text = "15";
        TemporizadorTareaPicker.SelectedIndex = -1;
        TemporizadorEstadoLabel.Text = "Sesión reiniciada. Selecciona una tarea.";
        ActualizarTemporizadorVisual();
    }

    private static string FormatearTiempo(TimeSpan tiempo) =>
        $"{(int)tiempo.TotalHours:00}:{tiempo.Minutes:00}:{tiempo.Seconds:00}";

    private void ActualizarTemporizadorVisual()
    {
        TimeSpan transcurrido = _cronometro.Elapsed;
        TimeSpan objetivo = TimeSpan.FromMinutes(_duracionObjetivoMinutos);
        TimeSpan restante = objetivo > transcurrido
            ? objetivo - transcurrido : TimeSpan.Zero;

        TemporizadorRestanteLabel.Text = FormatearTiempo(restante);
        TemporizadorTranscurridoLabel.Text =
            $"Tiempo real: {FormatearTiempo(transcurrido)}";
        TemporizadorProgreso.Progress = Math.Clamp(
            transcurrido.TotalSeconds / objetivo.TotalSeconds, 0.0, 1.0);
    }

    private async void OnTemporizadorFinalizarClicked(object? sender, EventArgs e)
    {
        if (_procesando || _confirmandoTemporizador ||
            _tareaCronometrada is null)
        {
            TemporizadorEstadoLabel.Text = "Inicia primero una tarea.";
            return;
        }

        _cronometro.Stop();
        _temporizadorVista?.Stop();
        if (_cronometro.Elapsed.TotalSeconds < 1)
        {
            TemporizadorEstadoLabel.Text =
                "Registra al menos un segundo de trabajo.";
            return;
        }

        _confirmandoTemporizador = true;
        try
        {
            int segundos = (int)Math.Round(_cronometro.Elapsed.TotalSeconds);
            bool confirmar = await DisplayAlertAsync(
                "Registrar limpieza",
                $"¿Marcar '{_tareaCronometrada.Nombre}' como hecha y guardar {FormatearTiempo(_cronometro.Elapsed)} de trabajo?",
                "Registrar", "Cancelar");
            if (!confirmar)
            {
                TemporizadorEstadoLabel.Text =
                    "Registro cancelado. El cronómetro está pausado.";
                return;
            }

            _procesando = true;
            try
            {
                await _viewModel.CompletarTareaAsync(_tareaCronometrada, segundos);
                if (_tareaEnEdicion?.Id == _tareaCronometrada.Id)
                    ReiniciarFormulario();
                ReiniciarTemporizador();
                await CargarTareasAsync();
                await CargarHistorialAsync();
                MensajeLabel.Text =
                    $"Limpieza registrada con {segundos / 60} min {segundos % 60:D2} s.";
                TemporizadorEstadoLabel.Text =
                    "¡Guardado! Consulta el tiempo en Historial.";
            }
            catch (Exception ex)
            {
                TemporizadorEstadoLabel.Text =
                    $"No se pudo registrar: {ex.Message}. Puedes reintentar.";
            }
            finally
            {
                _procesando = false;
            }
        }
        finally
        {
            _confirmandoTemporizador = false;
        }
    }

    // No se guardan sesiones incompletas: se pausa al salir de la página.
    protected override void OnDisappearing()
    {
        _cronometro.Stop();
        _temporizadorVista?.Stop();
        base.OnDisappearing();
    }


    // Separa la exportación del acceso a SQLite: la base produce la instantánea,
    // mientras la interfaz decide dónde guardar el archivo.
    private static async Task<string> GuardarArchivoRespaldoAsync(
        RespaldoNido respaldo, string prefijo)
    {
#if WINDOWS
        string documentos = Environment.GetFolderPath(
            Environment.SpecialFolder.MyDocuments);
        if (string.IsNullOrWhiteSpace(documentos))
            throw new IOException("No se encontró la carpeta Documentos de Windows.");
        string carpeta = Path.Combine(documentos, "Nido_Respaldos", "Datos");
#else
        string carpeta = Path.Combine(FileSystem.AppDataDirectory, "Respaldos");
#endif
        Directory.CreateDirectory(carpeta);
        string nombre = prefijo + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") +
                        "_" + Guid.NewGuid().ToString("N")[..6] + ".json";
        string ruta = Path.Combine(carpeta, nombre);
        var opciones = new JsonSerializerOptions
        {
            WriteIndented = true,
            IgnoreReadOnlyProperties = true
        };
        await using var archivo = new FileStream(
            ruta, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await JsonSerializer.SerializeAsync(archivo, respaldo, opciones);
        await archivo.FlushAsync();
        return ruta;
    }

    private void OnVerRespaldosClicked(object? sender, EventArgs e)
    {
        if (_procesando || _confirmandoTemporizador) return;
        DashboardPanel.IsVisible = false;
        PendientesPanel.IsVisible = false;
        HistorialView.IsVisible = false;
        AgendaView.IsVisible = false;
        CalendarioPanel.IsVisible = false;
        HabitacionesPanel.IsVisible = false;
        PlanoPanel.IsVisible = false;
        TemporizadorPanel.IsVisible = false;
        RespaldosPanel.IsVisible = true;
    }

    private async void OnExportarRespaldoClicked(object? sender, EventArgs e)
    {
        if (_procesando || _confirmandoTemporizador) return;
        _procesando = true;
        try
        {
            RespaldoNido respaldo = await _database.CrearRespaldoAsync();
            string ruta = await GuardarArchivoRespaldoAsync(
                respaldo, "Nido_respaldo_");
            RespaldoEstadoLabel.Text =
                $"Respaldo creado: {ruta}. Contiene {respaldo.Tareas.Count} tareas, " +
                $"{respaldo.Historial.Count} limpiezas, " +
                $"{respaldo.Habitaciones.Count} habitaciones y " +
                $"{respaldo.ZonasPlano.Count} zonas. Conserva otra copia fuera del equipo.";
#if ANDROID
            await Microsoft.Maui.ApplicationModel.DataTransfer.Share.Default.RequestAsync(
                new Microsoft.Maui.ApplicationModel.DataTransfer.ShareFileRequest
                {
                    Title = "Guardar respaldo de Nido fuera del dispositivo",
                    File = new Microsoft.Maui.ApplicationModel.DataTransfer.ShareFile(ruta)
                });
#endif
        }
        catch (Exception ex)
        {
            RespaldoEstadoLabel.Text = $"No se pudo exportar: {ex.Message}";
        }
        finally
        {
            _procesando = false;
        }
    }

    private async void OnRestaurarRespaldoClicked(object? sender, EventArgs e)
    {
        if (_procesando || _confirmandoTemporizador) return;
        if (_cronometro.IsRunning || _cronometro.Elapsed > TimeSpan.Zero)
        {
            RespaldoEstadoLabel.Text =
                "Reinicia el cronómetro antes de restaurar datos.";
            return;
        }
        _procesando = true;
        try
        {
            var seleccionado = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Selecciona un respaldo JSON de Nido"
            });
            if (seleccionado is null) return;
            if (!seleccionado.FileName.EndsWith(".json",
                    StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Selecciona un archivo .json de Nido.");

            // Límite para impedir cargas excesivas por un archivo equivocado.
            const int maximoCaracteres = 20 * 1024 * 1024;
            using var flujo = await seleccionado.OpenReadAsync();
            using var lector = new StreamReader(flujo, Encoding.UTF8);
            char[] bloque = new char[8192];
            var contenido = new StringBuilder();
            int recibidos;
            while ((recibidos = await lector.ReadAsync(bloque, 0, bloque.Length)) > 0)
            {
                if (contenido.Length + recibidos > maximoCaracteres)
                    throw new InvalidDataException("El respaldo supera el tamaño permitido.");
                contenido.Append(bloque, 0, recibidos);
            }

            RespaldoNido datos = JsonSerializer.Deserialize<RespaldoNido>(
                contenido.ToString()) ??
                throw new InvalidDataException("El respaldo JSON está vacío.");
            TareasDatabase.ValidarRespaldo(datos);

            bool confirmar = await DisplayAlertAsync(
                "Restaurar datos de Nido",
                $"Copia: {datos.CreadoUtc.ToLocalTime():dd/MM/yyyy HH:mm}\n" +
                $"Tareas: {datos.Tareas.Count} | Historial: {datos.Historial.Count}\n" +
                $"Habitaciones: {datos.Habitaciones.Count} | Zonas: {datos.ZonasPlano.Count}\n\n" +
                "REEMPLAZARÁ todos los datos actuales. Antes se guardará " +
                "una copia de seguridad local. ¿Continuar?",
                "Restaurar", "Cancelar");
            if (!confirmar)
            {
                RespaldoEstadoLabel.Text = "Restauración cancelada; no hubo cambios.";
                return;
            }

            // Si no es posible guardar esta copia automática, NO restauramos.
            RespaldoNido antes = await _database.CrearRespaldoAsync();
            string copiaAnterior = await GuardarArchivoRespaldoAsync(
                antes, "Nido_antes_restauracion_");
            await _database.RestaurarRespaldoAsync(datos);

            ReiniciarFormulario();
            ReiniciarFormularioHabitacion();
            ReiniciarTemporizador();
            _zonaPlanoSeleccionada = null;
            await CargarHabitacionesAsync();
            await CargarTareasAsync();
            await CargarHistorialAsync();
            await CargarVinculosPlanoAsync();
            MensajeLabel.Text = "Respaldo restaurado correctamente.";
            RespaldoEstadoLabel.Text =
                $"Restauración correcta. Copia de seguridad anterior: {copiaAnterior}";
        }
        catch (Exception ex)
        {
            RespaldoEstadoLabel.Text = $"Restauración no completada: {ex.Message}";
        }
        finally
        {
            _procesando = false;
        }
    }

    // Nido v1.1: el panel SOLO lee registros; nunca modifica SQLite.

    private async void OnVerDashboardClicked(object? sender, EventArgs e)
    {
        if (_procesando || _confirmandoTemporizador) return;

        PendientesPanel.IsVisible = false;
        HistorialView.IsVisible = false;
        AgendaView.IsVisible = false;
        CalendarioPanel.IsVisible = false;
        HabitacionesPanel.IsVisible = false;
        PlanoPanel.IsVisible = false;
        TemporizadorPanel.IsVisible = false;
        RespaldosPanel.IsVisible = false;
        DashboardPanel.IsVisible = true;

        await ActualizarDashboardAsync();
    }



    private Task ActualizarDashboardAsync() => _viewModel.ActualizarResumenAsync();
    private void ActualizarContador() => _viewModel.ActualizarContadores();
}
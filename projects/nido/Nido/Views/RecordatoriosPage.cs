using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Nido.Services;

namespace Nido.Views;

public sealed class RecordatoriosPage : ContentPage
{
    private readonly ITareasDatabase _database;
    private readonly Switch _activo = new();
    private readonly TimePicker _hora = new() { Format = "HH:mm" };
    private readonly Label _estado = new() { LineBreakMode = LineBreakMode.WordWrap };
    private readonly Label _tareasHoy = new() { LineBreakMode = LineBreakMode.WordWrap };
    private readonly Button _guardar;
    private readonly Button _prueba;
    private readonly Button _pruebaProgramada;
    private readonly Button _volver;
    private bool _ocupado;

    public RecordatoriosPage(ITareasDatabase database)
    {
        _database = database;
        Title = "Recordatorios";
        this.SetAppThemeColor(BackgroundColorProperty, Color.FromArgb("#F4F7F5"), Color.FromArgb("#111C19"));
        _hora.SetAppThemeColor(TimePicker.TextColorProperty, Color.FromArgb("#183F35"), Color.FromArgb("#E7F4EB"));
        _hora.SetAppThemeColor(VisualElement.BackgroundColorProperty, Color.FromArgb("#FFFFFF"), Color.FromArgb("#1C2C27"));
        _activo.IsToggled = RecordatoriosService.Activo;
        _hora.Time = RecordatoriosService.Hora;
        _guardar = CrearBoton("Guardar configuración", Guardar);
        _prueba = CrearBoton("Probar ahora", Probar);
        _pruebaProgramada = CrearBoton("Programar prueba (+1 minuto)", ProbarProgramada);
        _pruebaProgramada.IsVisible = RecordatoriosService.EsAndroid;
        _volver = CrearBoton("Volver a Nido", Volver);
        var contenido = new VerticalStackLayout { Padding = new Thickness(20), Spacing = 14 };
        contenido.Children.Add(new Label { Text = "Recordatorios", FontSize = 28, FontAttributes = FontAttributes.Bold });
        contenido.Children.Add(new Label { Text = RecordatoriosService.EsAndroid
            ? "Recibe un aviso diario para revisar las tareas de hoy. Android puede retrasar los avisos."
            : "Modo de prueba Windows: la configuración se guarda, pero no se programan notificaciones del sistema." });
        var fila = new Grid { ColumnSpacing = 12 };
        fila.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
        fila.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var etiquetaActivo = new Label { Text = "Activar recordatorio diario", VerticalOptions = LayoutOptions.Center };
        fila.Children.Add(etiquetaActivo);
        Grid.SetColumn(_activo, 1);
        fila.Children.Add(_activo);
        contenido.Children.Add(fila);
        contenido.Children.Add(new Label { Text = "Hora local del aviso" });
        contenido.Children.Add(_hora);
        contenido.Children.Add(_guardar);
        contenido.Children.Add(_estado);
        contenido.Children.Add(_prueba);
        contenido.Children.Add(_pruebaProgramada);
        contenido.Children.Add(new Label { Text = "Tareas que requieren atención", FontSize = 20, FontAttributes = FontAttributes.Bold });
        contenido.Children.Add(_tareasHoy);
        contenido.Children.Add(_volver);
        foreach (var hijo in contenido.Children)
            if (hijo is Label etiqueta) EstiloEtiqueta(etiqueta);
        EstiloEtiqueta(etiquetaActivo);
        Content = new ScrollView { Content = contenido };
        ActualizarEstado();
    }

    private static void EstiloEtiqueta(Label etiqueta) =>
        etiqueta.SetAppThemeColor(Label.TextColorProperty, Color.FromArgb("#183F35"), Color.FromArgb("#E7F4EB"));

    private static Button CrearBoton(string texto, EventHandler handler)
    {
        var boton = new Button { Text = texto, CornerRadius = 12, MinimumHeightRequest = 44, Padding = new Thickness(12, 8) };
        boton.SetAppThemeColor(VisualElement.BackgroundColorProperty, Color.FromArgb("#08786A"), Color.FromArgb("#08786A"));
        boton.TextColor = Colors.White;
        boton.Clicked += handler;
        return boton;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            var hoy = DateTime.Today;
            var tareas = (await _database.ObtenerPendientesAsync())
                .Where(t => !t.Completada && t.FechaProgramada.HasValue && t.FechaProgramada.Value.Date <= hoy)
                .OrderBy(t => t.FechaProgramada).ThenBy(t => t.Nombre).ToList();
            _tareasHoy.Text = tareas.Count == 0 ? "No tienes tareas vencidas ni para hoy." :
                $"{tareas.Count} tarea(s) para atender:\n" + string.Join("\n", tareas.Select(t => $"• {t.Nombre} · {t.Habitacion} · {t.EstadoFecha}"));
        }
        catch (Exception ex) { _tareasHoy.Text = $"Error al consultar: {ex.Message}"; }
    }

    private void ActualizarEstado()
    {
        _estado.Text = RecordatoriosService.Activo
            ? $"Horario guardado: {RecordatoriosService.Hora:hh\\:mm}. Próxima hora objetivo: {RecordatoriosService.Proxima:dd/MM/yyyy HH:mm}."
                + (RecordatoriosService.EsAndroid ? " Sujeto a permisos y restricciones de Android." : " Simulación en Windows.")
            : "Recordatorio diario desactivado.";
    }

    private void Ocupado(bool valor)
    {
        _ocupado = valor;
        _guardar.IsEnabled = _prueba.IsEnabled = _pruebaProgramada.IsEnabled = _volver.IsEnabled = !valor;
        _activo.IsEnabled = _hora.IsEnabled = !valor;
    }

    private async void Guardar(object? sender, EventArgs e)
    {
        if (_ocupado || _hora.Time is not TimeSpan hora) return;
        Ocupado(true);
        try
        {
            if (_activo.IsToggled && !await RecordatoriosService.SolicitarPermisoAsync())
            {
                _estado.Text = "Permiso denegado. Habilita las notificaciones de Nido en los ajustes de Android y vuelve a guardar.";
                return;
            }
            RecordatoriosService.Guardar(_activo.IsToggled, hora);
            ActualizarEstado();
        }
        catch (Exception ex) { _estado.Text = $"No se pudo guardar: {ex.Message}"; }
        finally { Ocupado(false); }
    }

    private async void Probar(object? sender, EventArgs e) => await EjecutarPrueba(false);
    private async void ProbarProgramada(object? sender, EventArgs e) => await EjecutarPrueba(true);

    private async Task EjecutarPrueba(bool programada)
    {
        if (_ocupado) return;
        Ocupado(true);
        try
        {
            if (!RecordatoriosService.EsAndroid)
            {
                await DisplayAlertAsync("Nido · Simulación", "Revisa las tareas de hoy y las vencidas. Esta es una vista previa, no una notificación del sistema.", "Aceptar");
                return;
            }
            if (!await RecordatoriosService.SolicitarPermisoAsync())
            {
                _estado.Text = "No hay permiso de notificaciones.";
                return;
            }
            if (programada)
            {
                RecordatoriosService.ProbarEnUnMinuto();
                _estado.Text = "Prueba solicitada para dentro de un minuto. Android puede retrasarla.";
            }
            else
            {
                RecordatoriosService.ProbarAhora();
                _estado.Text = "Notificación de prueba solicitada. Revisa la bandeja de notificaciones.";
            }
        }
        catch (Exception ex) { _estado.Text = $"Error en la prueba: {ex.Message}"; }
        finally { Ocupado(false); }
    }

    private async void Volver(object? sender, EventArgs e)
    {
        if (_ocupado) return;
        Ocupado(true);
        try { await Navigation.PopModalAsync(); }
        catch (Exception ex) { _estado.Text = $"No se pudo volver: {ex.Message}"; }
        finally { Ocupado(false); }
    }
}

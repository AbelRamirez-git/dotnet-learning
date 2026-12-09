using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Storage;

namespace Nido;

public partial class MainPage
{
    private const string ClaveTemaDiseno = "nido.apariencia.tema";
    private (string Titulo, VisualElement Panel, Button Boton)[] _seccionesDiseno = [];
    private bool _disenoInicializado;

    private void InicializarDisenoV16()
    {
        if (_disenoInicializado) return;
        _disenoInicializado = true;
        _seccionesDiseno =
        [
            ("Resumen", DashboardPanel, NavDisenoResumen),
            ("Pendientes", PendientesPanel, NavDisenoPendientes),
            ("Agenda", AgendaView, NavDisenoAgenda),
            ("Calendario", CalendarioPanel, NavDisenoCalendario),
            ("Habitaciones", HabitacionesPanel, NavDisenoHabitaciones),
            ("Plano", PlanoPanel, NavDisenoPlano),
            ("Temporizador", TemporizadorPanel, NavDisenoTemporizador),
            ("Historial", HistorialView, NavDisenoHistorial),
            ("Respaldos", RespaldosPanel, NavDisenoRespaldos)
        ];

        foreach (var seccion in _seccionesDiseno)
        {
            seccion.Panel.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(VisualElement.IsVisible))
                {
                    if (seccion.Panel == PendientesPanel && seccion.Panel.IsVisible)
                        MostrarFormularioDiseno(true);
                    ActualizarSeccionDiseno();
                }
            };
            seccion.Boton.Clicked += (_, _) => MostrarMenuDiseno(false);
        }
        NavDisenoRecordatorios.Clicked += (_, _) => MostrarMenuDiseno(false);
        CancelarEdicionButton.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(VisualElement.IsVisible) && CancelarEdicionButton.IsVisible)
                MostrarFormularioDiseno(true);
        };
        AplicarTemaDiseno(Preferences.Default.Get(ClaveTemaDiseno, 0));
        ActualizarSeccionDiseno();
    }

    private void ActualizarSeccionDiseno()
    {
        foreach (var seccion in _seccionesDiseno)
        {
            bool activa = seccion.Panel.IsVisible;
            if (activa) SeccionDisenoLabel.Text = seccion.Titulo;
            seccion.Boton.SetAppThemeColor(VisualElement.BackgroundColorProperty,
                Color.FromArgb(activa ? "#08786A" : "#E4F1EB"),
                Color.FromArgb(activa ? "#08786A" : "#263E35"));
            seccion.Boton.SetAppThemeColor(Button.TextColorProperty,
                activa ? Colors.White : Color.FromArgb("#183F35"),
                activa ? Colors.White : Color.FromArgb("#E7F4EB"));
        }
    }

    private void MostrarMenuDiseno(bool mostrar)
    {
        MenuDisenoPanel.IsVisible = mostrar;
        AbrirMenuDisenoButton.Text = mostrar ? "Cerrar menú" : "Menú";
        ActualizarSeccionDiseno();
    }

    private void OnAbrirMenuDisenoClicked(object? sender, EventArgs e) =>
        MostrarMenuDiseno(!MenuDisenoPanel.IsVisible);

    private void MostrarFormularioDiseno(bool mostrar)
    {
        FormularioDisenoBorder.IsVisible = mostrar;
        FormularioDisenoButton.Text = mostrar ? "Ocultar formulario" : "Nueva tarea / mostrar formulario";
    }

    private void OnAlternarFormularioDisenoClicked(object? sender, EventArgs e) =>
        MostrarFormularioDiseno(!FormularioDisenoBorder.IsVisible);

    private void AplicarTemaDiseno(int modo)
    {
        modo = Math.Clamp(modo, 0, 2);
        var app = Application.Current;
        if (app is not null)
            app.UserAppTheme = modo switch
            {
                1 => AppTheme.Light,
                2 => AppTheme.Dark,
                _ => AppTheme.Unspecified
            };
        TemaDisenoButton.Text = modo switch
        {
            1 => "Tema: claro",
            2 => "Tema: oscuro",
            _ => "Tema: sistema"
        };
    }

    private void OnCambiarTemaDisenoClicked(object? sender, EventArgs e)
    {
        int modo = (Math.Clamp(Preferences.Default.Get(ClaveTemaDiseno, 0), 0, 2) + 1) % 3;
        Preferences.Default.Set(ClaveTemaDiseno, modo);
        AplicarTemaDiseno(modo);
    }
}

using Nido.Views;

namespace Nido;

public partial class MainPage
{
    private bool _abriendoRecordatorios;

    private async void OnVerRecordatoriosClicked(object? sender, EventArgs e)
    {
        if (_abriendoRecordatorios) return;
        _abriendoRecordatorios = true;
        try
        {
            await Navigation.PushModalAsync(new RecordatoriosPage(_database));
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Nido", $"No se pudo abrir Recordatorios: {ex.Message}", "Aceptar");
        }
        finally { _abriendoRecordatorios = false; }
    }
}
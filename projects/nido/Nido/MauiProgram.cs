using Nido.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Nido;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		// Una instancia del servicio de persistencia por aplicacion.
        builder.Services.AddSingleton<ITareasDatabase, TareasDatabase>();
        // Una pagina nueva cuando Shell necesita resolverla.
        builder.Services.AddTransient<Nido.ViewModels.MainPageViewModel>();
        builder.Services.AddTransient<MainPage>();

        return builder.Build();
	}
}

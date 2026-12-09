using Microsoft.Maui.Storage;

namespace Nido.Services;

public partial class TareasDatabase
{
    public TareasDatabase() : this(Path.Combine(FileSystem.AppDataDirectory, "nido.db3"))
    {
    }
}

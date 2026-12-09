using System.IO;
using Nido.Models;
using SQLite;

namespace Nido.Services;

public partial class TareasDatabase : ITareasDatabase
{
    private readonly SQLiteAsyncConnection _conexion;
    private readonly Task _inicializacion;

    // La ruta es inyectable para ejecutar pruebas con una base independiente.
    internal TareasDatabase(string ruta)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ruta);
        _conexion = new SQLiteAsyncConnection(ruta);
        _inicializacion = InicializarAsync();
    }

    internal async Task CerrarConexionAsync()
    {
        try { await _inicializacion; }
        finally { await _conexion.CloseAsync(); }
    }

    private async Task InicializarAsync()
    {
        await _conexion.CreateTableAsync<TareaHogar>();
        await _conexion.CreateTableAsync<RegistroLimpieza>();
        await InicializarHabitacionesAsync();
        await InicializarZonasPlanoAsync();
        // Indices para las consultas ordenadas y los vinculos del plano.
        await _conexion.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_Nido_Historial_Fecha ON RegistroLimpieza (FechaRealizada)");
        await _conexion.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_Nido_Zona_Habitacion ON ZonaPlano (HabitacionId)");
    }

    public async Task<List<TareaHogar>> ObtenerPendientesAsync()
    {
        await _inicializacion;
        return await _conexion.Table<TareaHogar>()
            .Where(t => !t.Completada)
            .ToListAsync();
    }

    public async Task<List<RegistroLimpieza>> ObtenerHistorialAsync()
    {
        await _inicializacion;
        return await _conexion.Table<RegistroLimpieza>()
            .OrderByDescending(r => r.FechaRealizada)
            .ToListAsync();
    }

    private static void ValidarDatosTarea(TareaHogar tarea)
    {
        if (string.IsNullOrWhiteSpace(tarea.Nombre) || tarea.Nombre.Trim().Length > 200)
            throw new ArgumentException("El nombre de la tarea debe tener entre 1 y 200 caracteres.");
        if (tarea.FrecuenciaDias is < 0 or > 3650)
            throw new ArgumentOutOfRangeException(nameof(tarea.FrecuenciaDias), "Frecuencia fuera de rango.");
        if (string.IsNullOrWhiteSpace(tarea.Habitacion))
            throw new ArgumentException("Selecciona una habitación.");
    }

    private static string ResolverHabitacion(SQLiteConnection conexion, string nombre)
    {
        string limpio = nombre.Trim();
        // Compatibilidad con tareas antiguas que no tenían habitación asignada.
        if (string.Equals(limpio, "Sin asignar", StringComparison.OrdinalIgnoreCase))
            return "Sin asignar";
        var habitacion = conexion.Table<HabitacionHogar>().ToList().FirstOrDefault(h =>
            string.Equals(h.Nombre, limpio, StringComparison.OrdinalIgnoreCase));
        return habitacion?.Nombre ?? throw new InvalidOperationException("La habitación ya no existe.");
    }

    public async Task GuardarAsync(TareaHogar tarea)
    {
        await _inicializacion;
        ArgumentNullException.ThrowIfNull(tarea);
        ValidarDatosTarea(tarea);
        if (tarea.Id != 0 || tarea.Completada || tarea.FechaUltimaEjecucion.HasValue)
            throw new ArgumentException("Una tarea nueva no puede tener identidad ni ejecuciones previas.");
        await _conexion.RunInTransactionAsync(conexion =>
        {
            tarea.Habitacion = ResolverHabitacion(conexion, tarea.Habitacion);
            tarea.Nombre = tarea.Nombre.Trim();
            tarea.FechaProgramada = tarea.FechaProgramada?.Date;
            conexion.Insert(tarea);
        });
    }

    public async Task RegistrarEjecucionAsync(TareaHogar tarea, int? duracionSegundos = null)
    {
        await _inicializacion;
        ArgumentNullException.ThrowIfNull(tarea);
        if (duracionSegundos is < 0)
            throw new ArgumentOutOfRangeException(nameof(duracionSegundos));
        DateTime ahora = DateTime.Now;

        await _conexion.RunInTransactionAsync(conexion =>
        {
            TareaHogar? actual = conexion.Find<TareaHogar>(tarea.Id);
            if (actual is null || actual.Completada)
                throw new InvalidOperationException("La tarea ya no esta activa.");

            // Evita registrar dos veces la misma ejecución desde una tarjeta obsoleta.
            if (actual.FechaUltimaEjecucion != tarea.FechaUltimaEjecucion ||
                actual.FechaProgramada != tarea.FechaProgramada)
                throw new InvalidOperationException("La tarea cambió. Actualiza la lista antes de registrar otra ejecución.");

            int frecuencia = actual.FrecuenciaDias ?? 0;
            if (frecuencia < 0 || frecuencia > 3650)
                throw new InvalidOperationException("Corrige la frecuencia de esta tarea antes de completarla.");
            DateTime? siguiente = frecuencia > 0
                ? ahora.Date.AddDays(frecuencia)
                : null;

            actual.FechaUltimaEjecucion = ahora;
            if (frecuencia > 0)
                actual.FechaProgramada = siguiente;
            else
                actual.Completada = true;

            conexion.Update(actual);
            conexion.Insert(new RegistroLimpieza
            {
                TareaId = actual.Id,
                NombreTarea = actual.Nombre,
                Habitacion = actual.Habitacion,
                FechaRealizada = ahora,
                ProximaFecha = siguiente,
                DuracionSegundos = duracionSegundos
            });
        });
    }

    public async Task ActualizarAsync(TareaHogar tarea)
    {
        await _inicializacion;
        ArgumentNullException.ThrowIfNull(tarea);
        ValidarDatosTarea(tarea);
        if (tarea.Id <= 0)
            throw new ArgumentException("La tarea no es válida.");

        await _conexion.RunInTransactionAsync(conexion =>
        {
            var actual = conexion.Find<TareaHogar>(tarea.Id);
            if (actual is null || actual.Completada)
                throw new InvalidOperationException("La tarea ya no está activa.");

            // Solo modificamos los datos editables: no borramos ejecuciones previas.
            actual.Nombre = tarea.Nombre.Trim();
            actual.Habitacion = ResolverHabitacion(conexion, tarea.Habitacion);
            actual.FechaProgramada = tarea.FechaProgramada?.Date;
            actual.FrecuenciaDias = tarea.FrecuenciaDias;
            conexion.Update(actual);
        });
    }

    public async Task EliminarAsync(TareaHogar tarea)
    {
        await _inicializacion;
        ArgumentNullException.ThrowIfNull(tarea);
        if (tarea.Id <= 0) throw new ArgumentException("Identificador inválido.");
        if (await _conexion.DeleteAsync(tarea) != 1)
            throw new InvalidOperationException("La tarea ya no existe.");
    }

    // Habitaciones: primera ejecución de v0.7 importa las habitaciones preexistentes.
    private async Task InicializarHabitacionesAsync()
    {
        await _conexion.CreateTableAsync<HabitacionHogar>();
        if (await _conexion.Table<HabitacionHogar>().CountAsync() != 0)
            return;

        var nombres = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Baño", "Cocina", "Sala", "Dormitorio principal"
        };
        var tareasAnteriores = await _conexion.Table<TareaHogar>().ToListAsync();
        foreach (var tarea in tareasAnteriores)
        {
            string nombre = tarea.Habitacion?.Trim() ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(nombre) && nombre != "Sin asignar")
                nombres.Add(nombre);
        }

        await _conexion.RunInTransactionAsync(conexion =>
        {
            if (conexion.Table<HabitacionHogar>().Count() > 0) return;
            foreach (var nombre in nombres.OrderBy(n => n))
                conexion.Insert(new HabitacionHogar { Nombre = nombre });
        });
    }

    public async Task<List<HabitacionHogar>> ObtenerHabitacionesAsync()
    {
        await _inicializacion;
        return await _conexion.Table<HabitacionHogar>()
            .OrderBy(h => h.Nombre)
            .ToListAsync();
    }

    public async Task CrearHabitacionAsync(string nombre)
    {
        await _inicializacion;
        nombre = ValidarNombreHabitacion(nombre);
        await _conexion.RunInTransactionAsync(conexion =>
        {
            var existe = conexion.Table<HabitacionHogar>().ToList().Any(h =>
                string.Equals(h.Nombre, nombre, StringComparison.OrdinalIgnoreCase));
            if (existe)
                throw new InvalidOperationException("La habitación ya existe.");
            conexion.Insert(new HabitacionHogar { Nombre = nombre });
        });
    }

    public async Task RenombrarHabitacionAsync(int id, string nuevoNombre)
    {
        await _inicializacion;
        nuevoNombre = ValidarNombreHabitacion(nuevoNombre);
        await _conexion.RunInTransactionAsync(conexion =>
        {
            var actual = conexion.Find<HabitacionHogar>(id);
            if (actual is null)
                throw new InvalidOperationException("No se encontró la habitación.");
            if (conexion.Table<HabitacionHogar>().ToList().Any(h =>
                h.Id != id && string.Equals(h.Nombre, nuevoNombre,
                    StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("Ya existe otra habitación con ese nombre.");

            string anterior = actual.Nombre;
            actual.Nombre = nuevoNombre;
            conexion.Update(actual);

            // Las tareas activas cambian de habitación de manera atómica.
            // Los registros históricos son instantáneas y NO se reescriben.
            var afectadas = conexion.Table<TareaHogar>().ToList().Where(t =>
                !t.Completada && string.Equals(t.Habitacion, anterior,
                    StringComparison.OrdinalIgnoreCase));
            foreach (var tarea in afectadas)
            {
                tarea.Habitacion = nuevoNombre;
                conexion.Update(tarea);
            }
        });
    }

    public async Task EliminarHabitacionAsync(int id)
    {
        await _inicializacion;
        await _conexion.RunInTransactionAsync(conexion =>
        {
            var habitacion = conexion.Find<HabitacionHogar>(id);
            if (habitacion is null)
                throw new InvalidOperationException("La habitación ya no existe.");
            if (conexion.Table<HabitacionHogar>().Count() <= 1)
                throw new InvalidOperationException("Debes conservar al menos una habitación.");

            bool tieneActivas = conexion.Table<TareaHogar>().ToList().Any(t =>
                !t.Completada && string.Equals(t.Habitacion, habitacion.Nombre,
                    StringComparison.OrdinalIgnoreCase));
            if (tieneActivas)
                throw new InvalidOperationException("Esa habitación tiene tareas activas. Cámbialas de habitación antes de eliminarla.");
            foreach (var zona in conexion.Table<ZonaPlano>()
                         .Where(z => z.HabitacionId == id).ToList())
            {
                zona.HabitacionId = null;
                conexion.Update(zona);
            }            conexion.Delete(habitacion);
        });
    }

    private static string ValidarNombreHabitacion(string? nombre)
    {
        nombre = nombre?.Trim() ?? string.Empty;
        if (nombre.Length < 2 || nombre.Length > 40)
            throw new ArgumentException("El nombre debe tener entre 2 y 40 caracteres.");
        return nombre;
    }


    // Primer inicio de v0.8: registrar las zonas del plano sin tocar las tareas existentes.
    private async Task InicializarZonasPlanoAsync()
    {
        await _conexion.CreateTableAsync<ZonaPlano>();
        var habitaciones = await _conexion.Table<HabitacionHogar>().ToListAsync();
        var predeterminadas = new (string Clave, string Nombre)[]
        {
            ("dormitorio_2", "Dormitorio 2"),
            ("dormitorio_3", "Dormitorio 3"),
            ("dormitorio_principal", "Dormitorio principal"),
            ("sala", "Sala"),
            ("bano", "Baño"),
            ("cocina", "Cocina")
        };

        await _conexion.RunInTransactionAsync(conexion =>
        {
            foreach (var zona in predeterminadas)
            {
                if (conexion.Find<ZonaPlano>(zona.Clave) is not null) continue;
                var habitacion = habitaciones.FirstOrDefault(h =>
                    string.Equals(h.Nombre, zona.Nombre,
                        StringComparison.OrdinalIgnoreCase));
                conexion.Insert(new ZonaPlano
                {
                    Clave = zona.Clave,
                    HabitacionId = habitacion?.Id
                });
            }
        });
    }

    public async Task<List<ZonaPlano>> ObtenerZonasPlanoAsync()
    {
        await _inicializacion;
        return await _conexion.Table<ZonaPlano>().ToListAsync();
    }

    public async Task VincularZonaPlanoAsync(string clave, int? habitacionId)
    {
        await _inicializacion;
        await _conexion.RunInTransactionAsync(conexion =>
        {
            if (habitacionId.HasValue &&
                conexion.Find<HabitacionHogar>(habitacionId.Value) is null)
                throw new InvalidOperationException("La habitación ya no existe.");

            var zona = conexion.Find<ZonaPlano>(clave)
                ?? throw new InvalidOperationException("La zona del plano no existe.");
            zona.HabitacionId = habitacionId;
            conexion.Update(zona);
        });
    }

    // Lectura consistente: todas las tablas se consultan en una transacción.
    public async Task<RespaldoNido> CrearRespaldoAsync()
    {
        await _inicializacion;
        var respaldo = new RespaldoNido { CreadoUtc = DateTime.UtcNow };
        await _conexion.RunInTransactionAsync(db =>
        {
            respaldo.Tareas = db.Table<TareaHogar>().ToList();
            respaldo.Historial = db.Table<RegistroLimpieza>().ToList();
            respaldo.Habitaciones = db.Table<HabitacionHogar>().ToList();
            respaldo.ZonasPlano = db.Table<ZonaPlano>().ToList();
        });
        return respaldo;
    }

    // Revisar datos externos ANTES de comenzar una transacción destructiva.
    public static void ValidarRespaldo(RespaldoNido copia)
    {
        ArgumentNullException.ThrowIfNull(copia);
        if (copia.Aplicacion != "Nido" || copia.VersionFormato != 1 ||
            copia.CreadoUtc == default)
            throw new InvalidDataException("Archivo o versión de respaldo no reconocidos.");
        if (copia.Tareas is null || copia.Historial is null ||
            copia.Habitaciones is null || copia.ZonasPlano is null)
            throw new InvalidDataException("Faltan tablas en el respaldo.");
        if (copia.Tareas.Count > 100000 || copia.Historial.Count > 300000 ||
            copia.Habitaciones.Count > 10000 || copia.ZonasPlano.Count > 10000)
            throw new InvalidDataException("El respaldo excede el tamaño admitido.");
        if (copia.Habitaciones.Count == 0)
            throw new InvalidDataException("El respaldo no incluye habitaciones.");
        if (copia.Tareas.Any(t => t is null || t.Id <= 0 ||
                string.IsNullOrWhiteSpace(t.Nombre) ||
                string.IsNullOrWhiteSpace(t.Habitacion)) ||
            copia.Historial.Any(h => h is null || h.Id <= 0 || h.TareaId <= 0) ||
            copia.Habitaciones.Any(h => h is null || h.Id <= 0 ||
                string.IsNullOrWhiteSpace(h.Nombre)) ||
            copia.ZonasPlano.Any(z => z is null || string.IsNullOrWhiteSpace(z.Clave)))
            throw new InvalidDataException("El respaldo contiene registros inválidos.");
        if (copia.Tareas.Select(t => t.Id).Distinct().Count() != copia.Tareas.Count ||
            copia.Historial.Select(h => h.Id).Distinct().Count() != copia.Historial.Count ||
            copia.Habitaciones.Select(h => h.Id).Distinct().Count() != copia.Habitaciones.Count ||
            copia.ZonasPlano.Select(z => z.Clave).Distinct(StringComparer.Ordinal).Count() !=
                copia.ZonasPlano.Count)
            throw new InvalidDataException("El respaldo contiene identificadores duplicados.");

        var idsHabitaciones = copia.Habitaciones.Select(h => h.Id).ToHashSet();
        if (copia.ZonasPlano.Any(z => z.HabitacionId.HasValue &&
                !idsHabitaciones.Contains(z.HabitacionId.Value)))
            throw new InvalidDataException("Una zona apunta a una habitación inexistente.");
        if (copia.Habitaciones.Select(h => h.Nombre.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase).Count() != copia.Habitaciones.Count)
            throw new InvalidDataException("El respaldo contiene habitaciones con nombres duplicados.");
        if (copia.Tareas.Any(t => t.FrecuenciaDias is < 0 or > 3650) ||
            copia.Historial.Any(r => r.DuracionSegundos is < 0 ||
                r.FechaRealizada == default || string.IsNullOrWhiteSpace(r.NombreTarea) ||
                string.IsNullOrWhiteSpace(r.Habitacion)))
            throw new InvalidDataException("El respaldo contiene frecuencias o registros históricos inválidos.");
        var nombresHabitaciones = copia.Habitaciones.Select(h => h.Nombre.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (copia.Tareas.Any(t => !t.Completada &&
                !string.Equals(t.Habitacion.Trim(), "Sin asignar", StringComparison.OrdinalIgnoreCase) &&
                !nombresHabitaciones.Contains(t.Habitacion.Trim())))
            throw new InvalidDataException("Una tarea activa apunta a una habitación inexistente.");
        // Un registro histórico puede referenciar una tarea eliminada: eso es válido.
    }

    // Atomicidad: si cualquier inserción falla, SQLite deshace TODO el reemplazo.
    public async Task RestaurarRespaldoAsync(RespaldoNido copia)
    {
        ValidarRespaldo(copia);
        await _inicializacion;
        await _conexion.RunInTransactionAsync(db =>
        {
            db.DeleteAll<ZonaPlano>();
            db.DeleteAll<RegistroLimpieza>();
            db.DeleteAll<TareaHogar>();
            db.DeleteAll<HabitacionHogar>();

            // InsertOrReplace incluye las columnas autoincrementales.
            // Las tablas están vacías y los identificadores ya se validaron.
            foreach (var h in copia.Habitaciones) db.InsertOrReplace(h);
            foreach (var t in copia.Tareas) db.InsertOrReplace(t);
            foreach (var r in copia.Historial) db.InsertOrReplace(r);
            foreach (var z in copia.ZonasPlano) db.Insert(z);

            // Evita reutilizar el ID de una tarea eliminada que vive en el historial,
            // incluso al importar una copia en un dispositivo nuevo.
            int maximoHistorico = copia.Historial.Select(r => r.TareaId).DefaultIfEmpty(0).Max();
            if (maximoHistorico > 0)
            {
                db.Execute("INSERT INTO sqlite_sequence(name, seq) SELECT ?, ? WHERE NOT EXISTS (SELECT 1 FROM sqlite_sequence WHERE name = ?)",
                    nameof(TareaHogar), maximoHistorico, nameof(TareaHogar));
                db.Execute("UPDATE sqlite_sequence SET seq = MAX(seq, ?) WHERE name = ?",
                    maximoHistorico, nameof(TareaHogar));
            }
        });
    }
}

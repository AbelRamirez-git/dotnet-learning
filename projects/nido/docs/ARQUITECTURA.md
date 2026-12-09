# Arquitectura técnica

## Capas

| Componente | Responsabilidad |
|---|---|
| `Models/` | Entidades y contrato JSON de respaldo. |
| `ViewModels/MainPageViewModel.cs` | Estado observable y operaciones de presentación. |
| `ViewModels/ResumenDashboard.cs` | Cálculos de indicadores. |
| `Services/ITareasDatabase.cs` | Contrato de persistencia. |
| `Services/TareasDatabase.cs` y archivo parcial MAUI | Inicialización y operaciones SQLite, transacciones y restauración. |
| `MainPage.xaml` y clases parciales | Interfaz, navegación y comportamiento visual. |
| `Services/RecordatoriosService.cs` | Preferencias y programación del aviso. |
| `Platforms/Android/` | Integración nativa cuando corresponde. |
| `Nido.Tests/` | Pruebas de modelos, ViewModel, estadísticas, horarios e integración. |

El contenedor de dependencias registra `ITareasDatabase` como singleton y resuelve la pantalla y el ViewModel. El estado observable y los enlaces XAML permiten reducir el acoplamiento entre controles y lógica.

## Modelo de datos conceptual

```mermaid
erDiagram
    HABITACION_HOGAR |o--o{ ZONA_PLANO : vincula
    HABITACION_HOGAR ||--o{ TAREA_HOGAR : nombre_logico
    TAREA_HOGAR |o--o{ REGISTRO_LIMPIEZA : historial_logico
    HABITACION_HOGAR {
        int Id PK
        string Nombre
    }
    TAREA_HOGAR {
        int Id PK
        string Nombre
        string Habitacion
        boolean Completada
        datetime FechaProgramada
        datetime FechaUltimaEjecucion
        int FrecuenciaDias
    }
    REGISTRO_LIMPIEZA {
        int Id PK
        int TareaId
        string NombreTarea
        string Habitacion
        datetime FechaRealizada
        datetime ProximaFecha
        int DuracionSegundos
    }
    ZONA_PLANO {
        string Clave PK
        int HabitacionId
    }
```

Diagrama conceptual, no DDL exacto. Las asociaciones son gestionadas por el servicio; la habitación en una tarea se identifica por nombre, y un registro histórico puede sobrevivir a la eliminación de su tarea. No implica que todas las relaciones estén impuestas por claves foráneas SQL.

## Flujos relevantes

- Completar una tarea: validar su estado, registrar ejecución y actualizar próxima fecha o estado en una transacción.
- Restaurar: validar el formato JSON, conservar identificadores y reemplazar los datos atómicamente. El flujo de interfaz crea un respaldo previo.
- Notificar: guardar preferencias, calcular próximo horario local y programar una alarma no exacta en Android; Windows usa simulación.

## Decisiones y deuda técnica

Persistencia local sin servidor para reducir complejidad. MVVM incremental; algunas operaciones visuales siguen en code-behind. JSON sin cifrado. No se ha medido rendimiento de producción. Falta validar restauración, notificaciones, permisos, reinicios y diseño en dispositivos Android reales.

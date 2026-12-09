# Technical architecture

## Component design

```mermaid
flowchart TD
    View["MAUI View / XAML"] --> VM["MainPageViewModel"]
    VM --> Contract["ITareasDatabase"]
    Contract --> DB["TareasDatabase"]
    DB --> SQLite[("SQLite")]
    VM --> Summary["ResumenDashboard"]
    View --> Reminders["RecordatoriosService"]
    Reminders --> Schedule["RecordatorioHorario"]
    Reminders --> Android["Android notification integration"]
```

The application uses incremental MVVM rather than claiming complete separation: some navigation, plan rendering and timer presentation remain in code-behind. The persistence implementation is registered via dependency injection. Platform-independent scheduling and statistical logic can be exercised without loading MAUI.

## Conceptual data model

```mermaid
erDiagram
    ROOM |o--o{ PLAN_ZONE : links
    ROOM ||--o{ TASK : logical_name
    TASK |o--o{ CLEANING_RECORD : logical_history
    ROOM {
        int Id PK
        string Nombre
    }
    TASK {
        int Id PK
        string Nombre
        string Habitacion
        boolean Completada
        datetime FechaProgramada
        int FrecuenciaDias
    }
    CLEANING_RECORD {
        int Id PK
        int TareaId
        datetime FechaRealizada
        int DuracionSegundos
    }
    PLAN_ZONE {
        string Clave PK
        int HabitacionId
    }
```

This is a conceptual diagram, not exact SQL DDL. Tasks refer to rooms by name; history can survive deletion of a task. Application-level integrity checks do not imply every relationship is enforced as a SQL foreign key.

## Key decisions

| Decision | Rationale / trade-off |
|---|---|
| Local SQLite | Offline operation; no remote synchronization |
| JSON backup | Portable and inspectable; not encrypted |
| Transactional completion | History insertion and task update succeed together |
| Preserve IDs during restore | Avoid broken associations and accidental identifier reuse |
| Incremental MVVM | Reduce regression risk while refactoring existing features |
| Non-exact Android alarm | Avoid special exact-alarm access; timing may vary |
| Separate test project | Run domain and persistence tests without a mobile UI |

## Scheduling logic

The production service `Nido/Services/RecordatorioHorario.cs` calculates the next reminder as the next strictly future occurrence of a local wall-clock time. This pure function receives the current time as an argument, making tests deterministic. It rejects times outside a single day. It does not resolve time-zone changes or daylight-saving ambiguities by itself; those require platform-level validation.

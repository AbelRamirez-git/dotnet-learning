# Nido — Household Task Management

**C# · .NET 10 · .NET MAUI · SQLite · MVVM · xUnit**

Nido is an offline-first household organization application for managing recurring routines, tracking completed work and reviewing activity over time.

**Project status:** portfolio case study of a locally validated application; version 2.0 is a release candidate. This directory contains technical documentation and an executable excerpt of the scheduling logic, not the complete MAUI application.

## Product capabilities

| Module | Capability |
|---|---|
| Task management | Create, edit, complete and reschedule recurring tasks |
| Planning | Due dates, agenda, calendar and overdue indicators |
| Spaces | Configurable rooms and interactive zone associations |
| Activity | Cleaning history, session timing and summary metrics |
| Persistence | Local SQLite storage and transactional JSON backup/restore |
| Reminders | Configurable daily Android reminder; Windows preview |
| Presentation | Grouped navigation and light/dark themes |

## Engineering highlights

- Incremental MVVM refactoring, observable state and commands.
- Dependency injection with an interface-based persistence service.
- Transactional completion and restoration, preserving record identifiers.
- Date-based scheduling isolated from platform-specific notification delivery.
- Automated unit and SQLite integration testing.

## Evidence and source

| Resource | Description |
|---|---|
| [Architecture](docs/ARCHITECTURE.md) | Components, data relationships and design trade-offs |
| [Quality and release status](docs/QUALITY.md) | Validation evidence, limitations and release criteria |
| [Scheduling sample](sample/RecordatorioHorario.cs) | Actual platform-independent scheduling logic |
| [xUnit tests](sample/RecordatorioHorarioTests.cs) | Seven parameterized cases covering boundaries and invalid input |

Run the standalone sample with the .NET 10 SDK, from the repository root:

```sh
dotnet test projects/nido/sample/Nido.Scheduling.Tests.csproj -c Release
```

This sample does not require MAUI, Android SDK or access to personal data. It does not test notification delivery.

## Validation

The developer reported 52 passing automated tests and successful Windows functional checks and Android compilation for v1.7. These are local results for the full project, not a coverage percentage or a result independently reproduced by this repository. Android installation, notification delivery and signed release verification remain open.

## Project context

Personal engineering learning project developed iteratively with AI-assisted implementation and documentation, local compilation, debugging and functional validation. No commercial deployment or employment experience is claimed.

The portfolio contains no personal records, residential plans, signing keys or production APK. No open-source license is granted by this case study.

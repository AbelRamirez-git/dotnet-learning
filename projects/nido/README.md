# Nido — Household Task Management

![Platform](https://img.shields.io/badge/.NET-10-512BD4) ![UI](https://img.shields.io/badge/UI-MAUI-08786A) ![Database](https://img.shields.io/badge/Database-SQLite-003B57) ![Release](https://img.shields.io/badge/Release-2.0.0--rc-orange)

Offline-first household organization application built with C#, .NET MAUI and SQLite. Nido manages recurring routines, records completion history and provides a calendar and activity dashboard. This portfolio edition contains the application source, the xUnit test project and a fictional demonstration map. The user interface is in Spanish.

## Features

| Area | Functionality |
|---|---|
| Planning | One-time and recurring tasks, due dates, agenda and calendar |
| Household spaces | Configurable rooms and interactive demonstration map |
| Activity | Completion history, session timing and summary statistics |
| Persistence | Local SQLite, JSON export and transactional restore |
| Reminders | Daily Android notification scheduling; Windows preview |
| Appearance | Grouped navigation, light, dark and system themes |

## Architecture

```mermaid
flowchart TD
    View[MAUI XAML and code-behind] --> VM[MainPageViewModel]
    VM --> Contract[ITareasDatabase]
    Contract --> DB[TareasDatabase]
    DB --> SQLite[(SQLite)]
    VM --> Dashboard[ResumenDashboard]
    View --> Reminders[RecordatoriosService]
    Reminders --> Schedule[RecordatorioHorario]
    Reminders --> Android[Android native notifications]
```

Incremental MVVM, constructor injection, observable collections and commands. Navigation, map rendering and timer presentation still use code-behind. Transactional persistence preserves historical records and identifiers during backup restoration.

## Repository structure

```text
Nido/          MAUI application (models, services, views and platform code)
Nido.Tests/    xUnit unit and SQLite integration tests
docs/          Architecture, user guide and release validation
```

## Run locally

Install the .NET 10 SDK and appropriate MAUI workloads. Windows development requires Windows; Android development requires a compatible Android SDK and JDK. From the repository root:

```powershell
dotnet test projects/nido/Nido.Tests/Nido.Tests.csproj -c Release
dotnet build projects/nido/Nido/Nido.csproj -f net10.0-windows10.0.19041.0
dotnet run --project projects/nido/Nido/Nido.csproj -f net10.0-windows10.0.19041.0
```

Android build from a configured development environment:

```powershell
dotnet build projects/nido/Nido/Nido.csproj -f net10.0-android
```

## Quality and release status

The developer reported 52 passing automated tests, Windows functional regression checks and successful Android compilation for v1.7. These are local results, not a coverage percentage. Version 2.0.0 remains a release candidate: rerun the suite for the portfolio edition and verify signed Release installation and real Android notification delivery before claiming production readiness.

See [quality and release status](docs/QUALITY.md) and [release checklist](docs/RELEASE.md). The tests link to production C# files and use temporary SQLite databases; they do not require a MAUI UI or emulator.

## Documentation

- [Technical architecture](docs/ARCHITECTURE.md) (English)
- [Architecture and data model](docs/ARQUITECTURA.md) (Spanish)
- [User guide](docs/MANUAL.md) (Spanish)
- [Release checklist](docs/RELEASE.md) (Spanish)
- [Version history](CHANGELOG.md)

## Privacy and limitations

The demo map is fictional. The repository excludes personal records, local databases, backups, production APKs, signing credentials and generated build output. The portfolio edition uses platform fonts rather than redistributing template font assets. Backups are not encrypted; preferences are device-local; unfinished timer sessions are not persisted. Android non-exact reminders may be delayed. iOS and Mac Catalyst template targets have not been validated.

Personal engineering learning project, developed iteratively with AI-assisted implementation, documentation and local validation. No commercial deployment or employment experience is claimed. No open-source license is granted by this publication.

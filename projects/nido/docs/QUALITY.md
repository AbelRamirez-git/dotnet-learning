# Quality and release readiness

## Validation record

| Check | Status |
|---|---|
| Full project: 52 automated tests (v1.7) | Passed, developer-reported local execution |
| Windows functional regression (v1.7) | Passed, developer-reported |
| Android development compilation (v1.7) | Passed, developer-reported |
| Signed Release APK and certificate verification (v2.0) | Pending confirmation |
| Installation and real notification delivery on Android | Pending |
| Full source import and independent CI execution | Pending |

The test count is not code coverage. Local results for the full application do not establish that every platform-specific behavior has been validated.

## Test strategy

- Unit tests: date states, validation, summaries and next reminder calculation.
- ViewModel tests: isolated persistence double and observable behavior.
- Integration tests: temporary SQLite databases, recurrence, restoration and rollback.
- Manual regression: task lifecycle, calendar, room associations, timer, appearance and backup.
- Device acceptance: permissions, notification delivery, reboot, installation and update behavior.

## Release gate

A production candidate should pass the full test suite, build in Release, be signed with a locally managed key, verify the APK certificate and checksum, and pass device acceptance checks. Keep signing credentials outside source control.

## Reproducible excerpt

The included scheduling module has seven xUnit cases. Run:

```sh
dotnet test projects/nido/sample/Nido.Scheduling.Tests.csproj -c Release
```

This excerpt verifies scheduling arithmetic only. Full SQLite and MAUI tests belong to the complete application, not this sample.

## Known limitations

Local backups are not encrypted; preferences are not included in the backup format; an unfinished timer session is lost if the app closes; Android may defer non-exact reminders. Performance has not been benchmarked.

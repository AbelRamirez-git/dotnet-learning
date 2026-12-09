# Quality and release readiness

## Validation record

| Check | Status |
|---|---|
| Full application: 52 automated tests (v1.7) | Passed, developer-reported local execution |
| Windows functional regression (v1.7) | Passed, developer-reported |
| Android development compilation (v1.7) | Passed, developer-reported |
| Portfolio edition: source and test references | Statically inspected; runtime test result pending |
| GitHub Actions | Configured; verify the latest run |
| Signed Release APK and certificate verification (v2.0) | Pending confirmation |
| Installation and real notification delivery on Android | Pending |

The test count is not code coverage. Local results for v1.7 do not establish that the portfolio edition or every platform-specific behavior has been validated.

## Test strategy

- Unit tests: date states, validation, summaries and next reminder calculation.
- ViewModel tests: isolated persistence double and observable behavior.
- Integration tests: temporary SQLite databases, recurrence, restoration and rollback.
- Manual regression: task lifecycle, calendar, room associations, timer, appearance and backup.
- Device acceptance: permissions, notification delivery, reboot, installation and update behavior.

## Reproduce the automated tests

From the repository root, with .NET 10 installed:

```sh
dotnet test projects/nido/Nido.Tests/Nido.Tests.csproj -c Release
```

The [test project](../Nido.Tests/) links the actual production source files. It does not require a MAUI UI, Android SDK or access to personal data. The CI workflow runs the same suite and retains a TRX report.

## Release gate

Pass the full test suite, build in Release, sign with a locally managed key, verify the certificate and checksum, and pass device acceptance checks. Keep signing credentials outside source control. See [release checklist](RELEASE.md).

## Known limitations

Local backups are not encrypted; preferences are not included in the backup format; an unfinished timer session is lost if the app closes; Android may defer non-exact reminders. Performance has not been benchmarked. iOS and Mac Catalyst are not validated targets.

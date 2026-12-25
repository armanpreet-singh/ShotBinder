# Changelog

All notable changes to ShotBinder are documented here.

## [Unreleased]

### Added
- Added `ShotBinder.Infrastructure.Storage.SessionRepository` with parameterized create, lookup by ID, project-scoped listing, update, and delete operations. It persists the defined SessionState values and UTC timestamps, orders lists deterministically, and respects capture foreign-key delete restrictions. P2-11 Windows CI is pending.
- Completed P2-10 in PR [#22](https://github.com/armanpreet-singh/ShotBinder/pull/22), adding `ShotBinder.Infrastructure.Storage.ProjectRepository` for parameterized project metadata create/read/update/delete operations against the `Projects` table. It keeps `RootPath` outside SQLite, uses canonical GUID and UTC timestamp representations, and preserves foreign-key delete restrictions. Merged at `dc9f78e20891ad7c0bf48be3af01ef97cbe4c853`; PR-head Windows run #92 passed a zero-warning/zero-error Release build and 122 tests (91 Core + 31 Infrastructure, 0 failed, 0 skipped). Post-merge run #93 is being verified.
- Completed P2-09 with `ProjectDatabaseSchemaVersionManager`, using SQLite `PRAGMA user_version` for DDL versioning, validating the six P2-08 baseline tables before recording version 1, and rejecting incomplete or newer databases. PR [#21](https://github.com/armanpreet-singh/ShotBinder/pull/21) merged at `60a5c57f8055cf3bb84bcf3808bf4d3115da93e6`; PR-head run #89 and post-merge run #90 passed a zero-warning/zero-error Release build and 113 tests (91 Core + 22 Infrastructure, 0 failed, 0 skipped).
- Completed P2-08 in PR [#20](https://github.com/armanpreet-singh/ShotBinder/pull/20), adding `ShotBinder.Infrastructure.Storage.ProjectDatabaseInitializer`, six planned SQLite metadata tables and indexes, transactional DDL, foreign-key enforcement, and Infrastructure tests. Merged at `ccb9c04019886485506f287b699e44328a95e13b`; PR-head Windows run #84 passed a zero-warning/zero-error Release build and 106 tests (91 Core + 15 Infrastructure, 0 failed, 0 skipped). Post-merge Windows Actions run #85 also passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 106 tests (91 Core + 15 Infrastructure, 0 failed, 0 skipped).
- Added the root `ShotBinder.sln` Visual Studio solution shell for P1-01.
- Added the packaged WinUI 3 `ShotBinder.App` project for P1-02 with the pinned Windows App SDK and MSIX manifest. Its x64 Release build passed CI run 51622075793 with zero warnings and errors.
- Added the platform-independent `ShotBinder.Core` class library for P1-03, targeting `net10.0` without WinUI or Windows-specific package references. Windows Actions run 51628500132 passed restore, formatting verification, and Release build with 0 warnings and 0 errors.
- Added the Windows-targeted `ShotBinder.Infrastructure` class library for P1-04, referencing Core and keeping Windows API implementations outside the domain assembly. PR #5 merged after Windows Actions run 51629860406 passed restore, formatting verification, and Release build.
- Added `ShotBinder.Core.Tests` for P1-05, targeting platform-neutral `net10.0`, referencing Core only, and using xUnit.net v3 with the VSTest-only package variant. Windows Actions run 51631976419 passed two Core architecture tests (2 passed, 0 failed).
- Added the P1-07 main window sizing implementation using stable `AppWindow.ResizeClient` and `OverlappedPresenter` APIs, with DPI-aware effective-to-physical pixel conversion via `XamlRoot.RasterizationScale`. PR #9 merged at `faa486c18931bdd5279a667c8c09c27bb45ecb4d`; PR-head Windows Actions run 51724039263 and post-merge integration run 51724834276 both passed the Release build with 0 warnings and 0 errors and both Core tests (2 passed, 0 failed, 0 skipped). Interactive Windows acceptance remains pending.
- Added P1-08 primary navigation in PR #10, merged at `a6d53ca291da4f501c0c2a717488647ce50958a1`. The WinUI `NavigationView` exposes Dashboard and Projects plus built-in Settings, with explicit placeholder landing content. PR-head run [51725303540](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51725303540) and post-merge integration run [51726480733](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51726480733) passed; manual navigation acceptance remains pending.
- Completed the P1-09 diagnostics logging implementation and merged PR #11 at `c70fbb668e6ea27e8565f0410823e4f3f6890e34`. Windows run #52 passed six tests (2 Core + 4 Infrastructure); docs run #54 and post-merge integration run [#55](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51728738857) passed. Manual Windows log-file inspection remains outstanding.
- Completed P1-10 global exception diagnostics and merged PR #12 at `94e8832fecf1495110e68fc215698a59c22d149e`. Windows Actions run [#57](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51729700357) passed Release build (0 warnings, 0 errors) and eight tests (2 Core + 6 Infrastructure, 0 failed, 0 skipped). Post-merge integration run [#58](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51730361364) also passed Release build (0 warnings, 0 errors) and eight tests (2 Core + 6 Infrastructure, 0 failed, 0 skipped). Manual Windows exception smoke acceptance remains outstanding.
- Completed P2-01's immutable platform-independent `ShotBinder.Core.Projects.Project` model and merged PR #13 at `f68965cee7f34ff1c4b53671ca56eda0ca167938`. PR-head Windows run #62 passed formatting, Release build (0 warnings, 0 errors), 14 Core tests, 6 Infrastructure tests, and TRX summary (20 passed, 0 failed, 0 skipped); post-merge integration run [#63](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51733125613) also passed formatting, Release build (0 warnings, 0 errors), and all 20 tests (14 Core + 6 Infrastructure, 0 failed, 0 skipped).
- Completed P2-02's immutable platform-independent `ShotBinder.Core.Sessions.Session` entity and `SessionState` enum. PR #14 merged at `f642ac7f6a01ab43a7d05b06ddd6e8599d307846`; Windows Actions run #65 passed formatting, Release build (0 warnings, 0 errors), and 33 tests (27 Core + 6 Infrastructure, 0 failed, 0 skipped). Post-merge integration run #66 also passed formatting, Release build (0 warnings, 0 errors), and all 33 tests.
- Completed P2-03's immutable platform-independent `ShotBinder.Core.Captures.CaptureItem` model and validation tests. PR #15 merged at `2db1b12c51ec56185fee2cde51e6b3d91f47a30d`; Windows Actions run #68 passed formatting, Release build (0 warnings, 0 errors), and 64 tests (58 Core + 6 Infrastructure, 0 failed, 0 skipped). Post-merge integration run #69 also passed formatting, Release build (0 warnings, 0 errors), and all 64 tests (58 Core + 6 Infrastructure, 0 failed, 0 skipped).
- Completed P2-04 by defining the canonical local project folder layout in `docs/PROJECT_FOLDER_LAYOUT.md`. PR #16 merged at `6d18bf32ee0baf709ff3c960288b671e2740575d`; PR-head Windows Actions run #72 passed formatting, packaged WinUI probe, Release build (0 warnings, 0 errors), and 64 tests (58 Core + 6 Infrastructure, 0 failed, 0 skipped). No separate post-merge run was recorded.
- Completed P2-05 by adding `ShotBinder.Core.Files.FileNameSanitizer`, Windows filename rules, focused Core tests, and the V1 technology-stack ADR. PR #17 merged at `b15fbde3ee5221ef0e1e532613b28a3b9eabf1e4`; PR-head Windows run #73 passed a zero-warning/zero-error Release build and 97 tests (91 Core + 6 Infrastructure, 0 failed, 0 skipped). Post-merge integration run [#74](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51753014566) also passed a zero-warning/zero-error Release build and 97 tests (91 Core + 6 Infrastructure, 0 failed, 0 skipped).
- Completed P2-06 by adding `ShotBinder.Infrastructure.Projects.ProjectDescriptorStore`, the root `project.json` JSON contract, and Infrastructure tests for round-trip, no-overwrite, malformed/incomplete JSON, and invalid metadata. PR #18 merged at `b94c46fe352c29014a184d143a43ce54f79e4782`; post-merge Windows Actions run #79 passed formatting, Release build (0 warnings, 0 errors), and all 102 tests (91 Core + 11 Infrastructure, 0 failed, 0 skipped). Writes remain non-atomic by design until P2-13.
- Initial V1 roadmap with all 133 approved task IDs.
- Repository contribution, architecture, database, setup, testing, performance, Windows integration, and implementation-log documentation.
- Windows GitHub Actions CI workflow for restore, format verification, Release build, tests, TRX summary, and failure artifacts.
- Read-only PowerShell development-environment verifier for the pinned .NET SDK, Visual Studio workloads, and Windows SDK; verified by Windows CI.

### Changed
- Centralized nullable reference types as a repository-wide compiler default in root `Directory.Build.props` for App, Core, Infrastructure, and Core.Tests (P1-06). PR #8 merged at `8433d0873aa73451b1ebabd5f0b2333cf4f0925b`; integration Windows Actions run 51635751227 passed restore, formatting, Release build, and the two Core tests.
- Established ShotBinder as the canonical product name in repository documentation.
- Recorded Windows 11 Home Single Language 25H2 (build 26200.8037) as the V1 product-test baseline on the same physical PC that dual-boots Windows 10 Enterprise 22H2. Windows 11 C: was measured at 335 GiB total / 221.9 GiB free; display/DPI validation remains deferred to P11-12.
- Added a Windows toolchain preflight to CI before solution discovery.
- Selected packaged WinUI 3 MSIX deployment for V1; Windows OCR is deferred to P6-06.
- Added a temporary packaged WinUI 3 prototype build to Windows CI, verified with Windows App SDK 2.7.2 and x64.
- Added a read-only environment inventory collector and recorded the Windows 10 and Windows 11 dual-boot environment snapshots. P0-07 is complete; display/DPI validation is deferred to P11-12.

### Fixed

### Performance

### Documentation
- Added the mandatory resume-checkpoint process and defined the recovery fields.

### Technical
- Kept SQLite DDL versioning (`PRAGMA user_version`) separate from the project metadata `SchemaVersion` field in `project.json` and the Projects table. Future DDL changes require explicit sequential migrations and tests before the supported version is incremented.
- Kept the P2-08 schema initializer separate from migrations and repositories: it does not create the database file/directory or update `PRAGMA user_version`; P2-09 owns database schema versioning.
- Completed P2-07 by adding `Microsoft.Data.Sqlite` 10.0.16 to the Windows-targeted Infrastructure project only. PR #19 merged at `3bfb1f4c1d51ea01f07470e7cde9a8c529ff1ff0`; PR-head run #81 and post-merge run #82 passed restore, format verification, Release build (0 warnings, 0 errors), and 102 tests (91 Core + 11 Infrastructure, 0 failed, 0 skipped). The .NET 10 package line matches the pinned application baseline and existing `Microsoft.Extensions.*` 10.0.16 dependencies. Core remains SQLite-free; no EF Core was added.
- Added .NET/Visual Studio build-output and Windows packaging exclusions to `.gitignore`.

- Verified P0-02 on the hosted Windows build environment using the pinned .NET 10 SDK and required Visual Studio workloads.
- Verified the packaged WinUI 3 prototype in Actions run 51606792928. The probe compiled for win-x64 with zero warnings and zero errors; solution-level build and test steps remain skipped until ShotBinder.sln exists.
- Recorded the deployment and OCR decision in docs/DECISIONS/0002-deployment-packaging-and-ocr.md.

- P1-01 solution restore, format verification, and Release build passed in Windows Actions run 51619949177. The test step succeeded, but no test project or test result was present yet.
- P1-02 packaged WinUI app project passed Windows CI restore, formatting verification, and x64 Release build in run 51622075793 (0 warnings, 0 errors). No TRX tests were produced and the app was not interactively launched.

- P0-07 Windows 11 test-machine inventory supplied by the user: Home Single Language 25H2, build 26200.8037, AMD64, Ryzen 3 5425U (4C/8T), 15.4 GiB RAM, C: 335 GiB total / 221.9 GiB free. The collector was executed locally; no local application build or launch is claimed.

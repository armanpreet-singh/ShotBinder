# Changelog

All notable changes to ShotBinder are documented here.

## [Unreleased]

### Added
- Added the root `ShotBinder.sln` Visual Studio solution shell for P1-01.
- Added the packaged WinUI 3 `ShotBinder.App` project for P1-02 with the pinned Windows App SDK and MSIX manifest. Its x64 Release build passed CI run 51622075793 with zero warnings and errors.
- Initial V1 roadmap with all 133 approved task IDs.
- Repository contribution, architecture, database, setup, testing, performance, Windows integration, and implementation-log documentation.
- Windows GitHub Actions CI workflow for restore, format verification, Release build, tests, TRX summary, and failure artifacts.
- Read-only PowerShell development-environment verifier for the pinned .NET SDK, Visual Studio workloads, and Windows SDK; verified by Windows CI.

### Changed
- Established ShotBinder as the canonical product name in repository documentation.
- Recorded Windows 11 x64 as the official V1 product-test baseline. The user confirmed Windows 10 Enterprise 22H2 and Windows 11 Home are dual-boot installations on the same x64 PC. The existing CPU/RAM inventory applies to both OS installations; Windows 11 full build and system-volume free space remain pending.
- Added a Windows toolchain preflight to CI before solution discovery.
- Selected packaged WinUI 3 MSIX deployment for V1; Windows OCR is deferred to P6-06.
- Added a temporary packaged WinUI 3 prototype build to Windows CI, verified with Windows App SDK 2.7.2 and x64.
- Added a read-only environment inventory collector and recorded the 2026-12-24 Windows 10 environment snapshot. The user's current Windows 11 machine profile remains pending for P0-07. Display/DPI validation is deferred to P11-12.

### Fixed

### Performance

### Documentation
- Added the mandatory resume-checkpoint process and defined the recovery fields.

### Technical
- Added .NET/Visual Studio build-output and Windows packaging exclusions to `.gitignore`.

- Verified P0-02 on the hosted Windows build environment using the pinned .NET 10 SDK and required Visual Studio workloads.
- Verified the packaged WinUI 3 prototype in Actions run 51606792928. The probe compiled for win-x64 with zero warnings and zero errors; solution-level build and test steps remain skipped until ShotBinder.sln exists.
- Recorded the deployment and OCR decision in docs/DECISIONS/0002-deployment-packaging-and-ocr.md.

- P1-01 solution restore, format verification, and Release build passed in Windows Actions run 51619949177. The test step succeeded, but no test project or test result was present yet.
- P1-02 packaged WinUI app project passed Windows CI restore, formatting verification, and x64 Release build in run 51622075793 (0 warnings, 0 errors). No TRX tests were produced and the app was not interactively launched.

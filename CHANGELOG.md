# Changelog

All notable changes to ShotBinder are documented here.

## [Unreleased]

### Added
- Initial V1 roadmap with all 133 approved task IDs.
- Repository contribution, architecture, database, setup, testing, performance, Windows integration, and implementation-log documentation.
- Windows GitHub Actions CI workflow for restore, format verification, Release build, tests, TRX summary, and failure artifacts.
- Read-only PowerShell development-environment verifier for the pinned .NET SDK, Visual Studio workloads, and Windows SDK; verified by Windows CI.

### Changed
- Established ShotBinder as the canonical product name in repository documentation.
- Recorded Windows 11 x64 as the initial development baseline.
- Added a Windows toolchain preflight to CI before solution discovery.

### Fixed

### Performance

### Documentation
- Added the mandatory resume-checkpoint process and defined the recovery fields.

### Technical
- Added .NET/Visual Studio build-output and Windows packaging exclusions to `.gitignore`.

- Verified P0-02 on the hosted Windows build environment using the pinned .NET 10 SDK and required Visual Studio workloads.

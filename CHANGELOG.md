# Changelog

All notable changes to ShotBinder are documented here.

## [Unreleased]

### Added
- Initial V1 roadmap with all 133 approved task IDs.
- Repository contribution, architecture, database, setup, testing, performance, Windows integration, and implementation-log documentation.
- Windows GitHub Actions CI workflow for restore, format verification, Release build, tests, TRX summary, and failure artifacts.

### Changed
- Established ShotBinder as the canonical product name in repository documentation.
- Recorded Windows 11 x64 as the initial development baseline.

### Fixed

### Performance

### Documentation
- Added the mandatory resume-checkpoint process and defined the recovery fields.

### Technical
- Added .NET/Visual Studio build-output and Windows packaging exclusions to .gitignore.

- Pinned the .NET 10 SDK and Windows App SDK stable baseline for repeatable bootstrap builds.
- Fixed bootstrap CI setup: NuGet caching stays disabled until package lock files exist, preventing setup-dotnet from failing on an empty solution tree.

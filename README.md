# ShotBinder

**Capture. Organize. Compare. Deliver.**

ShotBinder is a lightweight, local-first Windows desktop application for collecting screenshots into named projects and sessions, organizing and processing images, comparing visual changes, generating PDF/DOCX documents, and packaging deliverables into ZIP files.

V1 keeps project data on the user's device. It preserves original captures, uses derived copies for processing, and avoids cloud accounts, background polling, and unnecessary image decoding.

## V1 scope

- Capture screenshots copied by Windows Snipping Tool into an actively capturing session.
- Organize captures by project and session.
- Inspect metadata and identify exact duplicates.
- Build screenshot galleries with disk-backed thumbnails and virtualization.
- Resize and compress derived copies without overwriting originals.
- Compare two captures side by side or with an adjustable overlay.
- Generate PDF and DOCX documents from selected captures.
- Export selected project assets and metadata as a verified ZIP package.

Cloud sync, collaboration, mobile apps, accounts/billing, a general-purpose image editor, browser URL collection, video capture, and continuous AI analysis are out of scope for V1.

## Technology

- C# and .NET 10 LTS
- WinUI 3 and Windows App SDK
- SQLite through Microsoft.Data.Sqlite (direct SQL/repositories initially)
- Win32 clipboard notifications for Snipping Tool intake
- Windows Imaging Component behind an image-processing abstraction
- WebView2 PrintToPdfAsync for PDF output
- Open XML SDK for DOCX output
- System.IO.Compression for ZIP packages
- xUnit.net v3 for automated Core unit tests
- GitHub Actions on Windows runners

Pinned bootstrap baseline (24 December 2026): .NET SDK 10.0.405 with the .NET 10.0.16 LTS servicing runtime, and Windows App SDK 2.7.2 Stable. V1 uses packaged WinUI 3 MSIX deployment; Windows OCR is deferred to the P6-06 feasibility spike. See global.json, docs/DEVELOPMENT_SETUP.md, and ADR 0002. Preview and Experimental runtime packages are not permitted in release builds.

## System requirements

| Item | Current target |
|---|---|
| Minimum OS baseline | Windows 11 x64 |
| Target architecture | x64 first |
| Tested OS versions | None recorded yet |
| Exact minimum Windows build | To be fixed after compatibility validation and before release |

No support for older Windows versions is claimed until they are tested.

## Development prerequisites

Use a Windows development machine with:

- A supported Visual Studio installation with the .NET desktop and Windows app development workloads.
- The .NET 10 SDK.
- A Windows SDK compatible with the selected stable Windows App SDK.
- Visual Studio MSIX packaging tools and a Windows SDK with MSIX packaging components.
- Git.

The exact toolchain and test-machine profile are tracked in ROADMAP.md and will be recorded in docs/DEVELOPMENT_SETUP.md.

## Local setup

Clone the repository and switch to the development branch:

~~~powershell
git clone https://github.com/armanpreet-singh/shotbinder.git
cd shotbinder
git switch feature/v1-development
~~~

The root `ShotBinder.sln`, packaged `src/ShotBinder.App` WinUI 3 project, platform-independent `src/ShotBinder.Core` class library, Windows-targeted `src/ShotBinder.Infrastructure` class library, and `tests/ShotBinder.Core.Tests` unit-test project are present. Infrastructure references Core, never the reverse. Core tests validate the platform-neutral assembly boundary. Repository-wide nullable reference types are enabled through the root `Directory.Build.props` file.

~~~powershell
dotnet --info
dotnet restore ShotBinder.sln
dotnet format ShotBinder.sln --verify-no-changes --no-restore
dotnet build ShotBinder.sln --configuration Release --no-restore
dotnet test ShotBinder.sln --configuration Release --no-build --no-restore
~~~

## Documentation

- Roadmap and task tracker: ROADMAP.md
- Changelog: CHANGELOG.md
- Contribution workflow: CONTRIBUTING.md
- Architecture: docs/ARCHITECTURE.md
- Database schema: docs/DATABASE_SCHEMA.md
- Development setup: docs/DEVELOPMENT_SETUP.md
- Deployment decision: docs/DECISIONS/0002-deployment-packaging-and-ocr.md
- SDK pin: global.json
- Testing strategy: docs/TESTING.md
- Performance requirements: docs/PERFORMANCE.md
- Windows integration rules: docs/WINDOWS_INTEGRATION.md
- Implementation log: docs/IMPLEMENTATION_LOG.md
- Resume checkpoint: docs/RESUME_CHECKPOINT.md

## Current development status

The repository is under active development on `feature/v1-development`. The packaged WinUI 3 application shell, platform-independent Core library, Windows-targeted Infrastructure project, and Core unit-test project are present. P1-04 passed Windows Actions run 51629860406 and merged in PR #5. P1-05 added two Core architecture tests, both passing in Windows Actions run 51631976419. PR #6 merged at `d287fd490269de2280f592ddf239969d654c90c3`, and documentation closeout PR #7 merged at `acb5a18db8fb36661676cd3dbdb7b12a8847c5f6`. P1-06 centralizes nullable reference types in root `Directory.Build.props`; PR #8 merged into `feature/v1-development` at `8433d0873aa73451b1ebabd5f0b2333cf4f0925b`, and Windows Actions run 51635751227 passed restore, formatting, Release build, and the two Core tests. P1-07 is in progress on `feature/p1-07-main-window`. The initial main-window client area is being set to 1200 × 800 effective pixels through `AppWindow.ResizeClient`; the 800 × 600 minimum outer window bounds are enforced by `OverlappedPresenter`, with DPI-aware conversion through `XamlRoot.RasterizationScale`. Draft PR #9 remains open. Latest pre-fix Windows CI run 51722410925 failed on unsupported experimental XAML sizing properties and skipped unit tests. The branch now contains a correction awaiting CI validation. Manual Windows launch/resize/close acceptance remains pending. Product workflows, interactive launch validation, and concrete Windows adapters remain outstanding. Read `docs/RESUME_CHECKPOINT.md` before continuing work.

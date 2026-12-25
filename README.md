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
- xUnit.net v3 for automated Core and Windows Infrastructure tests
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

The root `ShotBinder.sln`, packaged `src/ShotBinder.App` WinUI 3 project, platform-independent `src/ShotBinder.Core` class library, Windows-targeted `src/ShotBinder.Infrastructure` class library, and the `tests/ShotBinder.Core.Tests` and `tests/ShotBinder.Infrastructure.Tests` unit-test projects are present. Infrastructure references Core, never the reverse. Core tests validate the platform-neutral assembly boundary. Repository-wide nullable reference types are enabled through the root `Directory.Build.props` file.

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
The repository is under active development on `feature/v1-development`. The packaged WinUI 3 application shell, platform-independent Core library, Windows-targeted Infrastructure project, and Core/Infrastructure test projects are present. P1-04 through P1-06 are complete. P1-07 through P1-10 implementations are merged; the Windows 11 manual acceptance checks remain outstanding. P2-01 Project model is merged in PR #13 at `f68965cee7f34ff1c4b53671ca56eda0ca167938`; PR-head run #62 and post-merge run #63 passed formatting, Release build (0 warnings, 0 errors), and 20 tests (14 Core + 6 Infrastructure, 0 failed, 0 skipped). P2-02 Session model is merged in PR #14 at `f642ac7f6a01ab43a7d05b06ddd6e8599d307846`; PR-head Windows run #65 passed formatting, Release build (0 warnings, 0 errors), and 33 tests (27 Core + 6 Infrastructure, 0 failed, 0 skipped). Post-merge integration run #66 also passed formatting, Release build (0 warnings, 0 errors), and all 33 tests (27 Core + 6 Infrastructure, 0 failed, 0 skipped). P2-03 CaptureItem model is being implemented on `feature/p2-03-capture-item-model`; draft PR #15 is open and its Windows CI is pending. Read `docs/RESUME_CHECKPOINT.md` before continuing work.

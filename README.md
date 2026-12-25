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
- Project folder layout: docs/PROJECT_FOLDER_LAYOUT.md
- Project descriptor contract: docs/PROJECT_DESCRIPTOR.md
- Development setup: docs/DEVELOPMENT_SETUP.md
- Deployment decision: docs/DECISIONS/0002-deployment-packaging-and-ocr.md
- Technology stack decision: docs/DECISIONS/0003-technology-stack.md
- Filename sanitization policy: docs/FILE_NAME_SANITIZATION.md
- SDK pin: global.json
- Testing strategy: docs/TESTING.md
- Performance requirements: docs/PERFORMANCE.md
- Windows integration rules: docs/WINDOWS_INTEGRATION.md
- Implementation log: docs/IMPLEMENTATION_LOG.md
- Resume checkpoint: docs/RESUME_CHECKPOINT.md

## Current development status
The repository is under active development on `feature/v1-development`. The packaged WinUI 3 application shell, platform-independent Core library, Windows-targeted Infrastructure project, and Core/Infrastructure test projects are present. P1-04 through P1-06 are complete. P1-07 through P1-10 implementations are merged; the Windows 11 manual acceptance checks remain outstanding. P2-01 Project model PR #13 and P2-02 Session model PR #14 are merged; their PR-head and post-merge Windows workflows passed with 20 and 33 tests respectively. P2-03 CaptureItem model PR #15 is merged at `2db1b12c51ec56185fee2cde51e6b3d91f47a30d`; PR-head run #68 passed formatting, Release build (0 warnings, 0 errors), and 64 tests (58 Core + 6 Infrastructure, 0 failed, 0 skipped). Post-merge integration run #69 also passed formatting, Release build (0 warnings, 0 errors), and all 64 tests (58 Core + 6 Infrastructure, 0 failed, 0 skipped). P2-04 project folder layout PR #16 is merged at `6d18bf32ee0baf709ff3c960288b671e2740575d`; PR-head Windows run #72 passed formatting, Release build (0 warnings, 0 errors), and 64 tests (58 Core + 6 Infrastructure, 0 failed, 0 skipped). P2-05 filename sanitization PR #17 is merged at `b15fbde3ee5221ef0e1e532613b28a3b9eabf1e4`; PR-head Windows run #73 passed a zero-warning/zero-error Release build and 97 tests (91 Core + 6 Infrastructure, 0 failed, 0 skipped). Post-merge integration run #74 also passed a zero-warning/zero-error Release build and 97 tests (91 Core + 6 Infrastructure, 0 failed, 0 skipped). P2-06 project descriptor is active on `feature/p2-06-project-descriptor`. See `docs/PROJECT_FOLDER_LAYOUT.md`, `docs/PROJECT_DESCRIPTOR.md`, `docs/FILE_NAME_SANITIZATION.md`, and `docs/RESUME_CHECKPOINT.md`.

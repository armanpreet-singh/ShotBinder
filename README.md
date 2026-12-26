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

The authoritative roadmap is `ROADMAP.md`; progress is **37 / 133 task IDs checked**. Phase 4 is in progress on `feature/v1-development`.

P4-01 through P4-09 are checked in the roadmap. P4-09 was merged in PR [#46](https://github.com/armanpreet-singh/ShotBinder/pull/46) at `abb8aac6208086bbaf3c37f4249c547fa1a3a0d0`; its PR-head and post-merge Windows workflows passed 339 tests (127 Core + 212 Infrastructure, 0 failed, 0 skipped) with a Release build reporting 0 warnings and 0 errors.

P4-10, configurable global ShotBinder hotkeys, was merged in PR [#47](https://github.com/armanpreet-singh/ShotBinder/pull/47) at `9c53817ff3a10aa7dcf4434f0e279ce76d637e7c`. It provides a configurable shortcut (default `Ctrl + Alt + S`), a Settings page, Win32 registration through a hidden window on the existing UI thread, conflict reporting and rollback, and atomic preference persistence at `%LOCALAPPDATA%/ShotBinder/settings.json`. Windows-key combinations are excluded, preserving operating-system shortcuts including Snipping Tool. Latest-head Windows CI [#51939193882](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51939193882) passed 380 tests (127 Core + 253 Infrastructure, 0 failed, 0 skipped), with a Release build at 0 warnings and 0 errors. Post-merge integration run [#51939665946](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51939665946) also passed its packaged WinUI probe, restore, formatting, Release build, and test stages. **Interactive Windows acceptance remains outstanding; P4-10 remains unchecked until that smoke test is recorded.**

P4-11, adding a system tray icon, was merged in PR [#48](https://github.com/armanpreet-singh/ShotBinder/pull/48) at `8115b5ae7d194168c5846a19df598e5d9d9c2ad3`. It adds close-to-tray behavior, restore/open and explicit Exit actions, native notification-area registration and Explorer-restart recovery, and UI-thread-bound cleanup. Thirteen Windows Infrastructure tests were added. PR-head run [#51941048167](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51941048167) and post-merge run [#51941423526](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51941423526) passed 393 tests (127 Core + 266 Infrastructure, 0 failed, 0 skipped) and the Release build with 0 warnings/errors. **Interactive tray/taskbar acceptance remains outstanding; P4-11 remains unchecked.**

P4-12, capture notifications, was merged in PR [#49](https://github.com/armanpreet-singh/ShotBinder/pull/49) at `b12fc8a2eb44dba872fc06df0151cbe29f523521`. The app uses the Windows App SDK `AppNotificationManager` with packaged activation and submits a generic screenshot-saved confirmation only after capture metadata commits. PR-head run [#51942832010](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51942832010) and post-merge run [#51943823737](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51943823737) both passed 394 tests (127 Core + 267 Infrastructure, 0 failed, 0 skipped) and clean Release builds. P4-15 now composes the full clipboard-to-commit pipeline. Live notification, activation, and real Snipping Tool acceptance remain in the P4-15 interactive Windows smoke test.

P4-13, Pause/Undo behavior, was merged in PR [#50](https://github.com/armanpreet-singh/ShotBinder/pull/50) at `953dc2d3d7124590530d53e7f0385580632b74ff`. It reuses persisted Pause/Resume and adds a confirmed **Undo latest capture** action for Capturing/Paused sessions. `CaptureUndoService` removes only the newest capture transactionally and restores original/thumbnail files if deletion fails. Six Infrastructure tests cover newest-only removal, paused undo, empty sessions, invalid states, stale snapshots, and dependency-blocked rollback. PR-head Windows CI [#51944731162](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51944731162) passed 400 tests (127 Core + 273 Infrastructure, zero failures/skips) and a clean Release build. Post-merge CI [#51945767581](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51945767581) also passed all 400 tests and a clean Release build. Interactive Windows acceptance remains outstanding, so P4-13 remains unchecked.

P4-14, manual image import, was merged in PR [#51](https://github.com/armanpreet-singh/ShotBinder/pull/51) at `0cc6f5dca0060994f53c3ef07d1376fbccb830a4`. Capturing sessions now expose an Import image action. A Windows file picker accepts PNG, JPEG, BMP, GIF, and TIFF. ImageFileImporter uses Windows Imaging Component to validate and normalize the selected first frame to PNG, with 256 MiB input/output and 64-million-pixel limits. It does not modify the source file. The normalized image uses the existing verified stager and metadata commit service and records `ManualImport`. Five importer tests and one end-to-end commit test were added. PR-head Windows run [#51946683966](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51946683966) passed 406 tests (127 Core + 279 Infrastructure, zero failures/skips), a packaged WinUI probe, formatting, and a clean Release build. Post-merge run [#51947031839](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51947031839) also passed all 406 tests, the packaged WinUI probe, formatting, and a clean Release build. Interactive Windows acceptance remains outstanding, so P4-14 remains unchecked.

P1/P3 interactive Windows acceptance items and the P4-10/P4-11 shortcut and tray smoke tests remain tracked in `ROADMAP.md` and `docs/RESUME_CHECKPOINT.md`.


P4-15, the clipboard capture pipeline, was merged in PR [#52](https://github.com/armanpreet-singh/ShotBinder/pull/52) at `372c0e687f6e1c5aba5f83e792fdef72f929dd1c`. The App owns one active pipeline per project target, using a native listener, synchronous clipboard byte copying on its owner thread, a bounded two-image queue, sequential WIC conversion, verified PNG staging, and the SQLite metadata commit. Pause/Complete disables intake; hiding to the tray keeps capture active; explicit Exit persists Pause and releases the listener before closing. The project detail page displays persisted per-session counts and updates them after commits. The synthetic 20-update Infrastructure proof uses the real hidden HWND and verifies 20 original files, sequential metadata rows, and SHA-256 values. PR-head Windows run [#51950658782](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51950658782) passed 410 tests (127 Core + 283 Infrastructure, zero failures/skips), the packaged WinUI probe, formatting, and a clean Release build. Post-merge run [#51951038914](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51951038914) also passed all 410 tests (127 Core + 283 Infrastructure, zero failures/skips), the packaged WinUI probe, formatting, and a Release build with zero warnings/errors. The synthetic test is not a substitute for the manual 20-real-screenshot Snipping Tool acceptance, which remains outstanding.



P5-01, thumbnail generation, was merged in PR [#54](https://github.com/armanpreet-singh/ShotBinder/pull/54) at `e0b72e186b9c1c671414711df1baeda5d8c8f671`. Windows PR-head run [#51952286323](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51952286323) and post-merge run [#51952643543](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51952643543) both passed 417 tests (127 Core + 290 Infrastructure, zero failures/skips), the packaged WinUI probe, formatting, and a Release build with zero warnings/errors. The generator reads immutable originals through WIC and returns aspect-preserving PNG previews capped at 320 pixels on the longest side.

P5-02, thumbnail persistence, is in progress on `feature/p5-02-persist-thumbnails`. The persistence service revalidates the capture and original SHA-256, then uses `AtomicFileWriter` to verify and atomically write the generated PNG to the canonical `Thumbnails/<session-id-N>/<capture-id-N>.png` path. The App queues thumbnail work after successful capture commits in a bounded background worker; thumbnail failures do not affect the original or the committed metadata. P5-02 does not change SQLite because P4-09 already reserved the canonical thumbnail path.


P5-02, thumbnail persistence, was merged in PR [#55](https://github.com/armanpreet-singh/ShotBinder/pull/55) at `a8745c29a20ad70683b4a49cff4797933309c09d`. PR-head run [#51953854814](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51953854814) and post-merge run [#51954231859](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51954231859) both passed 422 tests (127 Core + 295 Infrastructure, zero failures/skips), packaged WinUI probe, formatting, and a Release build with zero warnings/errors. The persistence service revalidates the source hash and capture metadata before atomically saving a PNG to the canonical thumbnail path; it does not modify SQLite.

P5-03, the bounded thumbnail cache, is in progress on `feature/p5-03-thumbnail-cache`. `ThumbnailBitmapCache` owns independent BGRA8 decoded bitmap copies and maintains a least-recently-used list keyed by project and capture IDs. Its initial decoded-memory budget is 64 MiB, charged at four bytes per pixel. It evicts old entries to stay within budget, rejects one entry larger than capacity without evicting useful cached previews, and disposes resident bitmaps on replacement, removal, clear, and App shutdown. Nine Infrastructure tests cover cache ordering, memory accounting, ownership, isolation, and cleanup. Gallery population is left to P5-04/P5-05.

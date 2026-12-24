# ShotBinder Resume Checkpoint

**Last verified:** 2026-12-24  
**Product:** ShotBinder  
**Repository:** armanpreet-singh/ShotBinder  
**Current development branch:** `feature/v1-development`

## Progress snapshot

- **Last completed task ID:** P0-04 — Pin the stable SDK baseline.
- **Current milestone:** M0 — Environment ready (in progress).
- **Next incomplete, dependency-ready task ID:** None currently available.
- **Next task by backlog order:** P0-02 — Install the development toolchain. It is blocked pending verification on the actual Windows development machine.
- **Roadmap progress:** 4 of 133 tasks checked (P0-01, P0-03, P0-04, P0-06). See `ROADMAP.md` for all task IDs and acceptance notes.

## Latest commits

- **Last completed task commit:** `5c6178655420e7ca7ccaa4a89a456373a6ad7514` — `P0-04: pin supported .NET and Windows App SDK baseline`.
- **Latest code/CI configuration commit before this checkpoint:** `1d5034c713d3ed3d09d1d458c421e9d564bc4b8f` — `ci: skip build workflow for documentation-only pushes`.
- **Checkpoint commit:** `07afa12d1699340f4a3ca5a0593d78c1aeffc36c` — `docs: add mandatory ShotBinder resume checkpoint`.
- The existing `main` branch and its initial commit were preserved. Development work is on `feature/v1-development`.

## Build and test status

- **Local build:** Not run. There is no `ShotBinder.sln` or application project yet.
- **Local tests:** Not run. There is no test project yet.
- **Latest GitHub Actions run:** <https://github.com/armanpreet-singh/ShotBinder/actions/runs/51603172199> — run `51603172199`, commit `1d5034c`, **completed successfully**.
- In that Actions run, checkout, .NET SDK setup, solution discovery, test-summary publication, and job cleanup succeeded. Restore, format verification, Release build, and tests were correctly skipped because `ShotBinder.sln` does not exist. They are **not reported as passing**.
- Two earlier CI runs failed because setup-dotnet caching expected `**/*.csproj` before project files existed. The workflow now disables NuGet caching during bootstrap; re-enable it when package lock files are committed.
- CI triggers on pushes to `feature/v1-development`, pull requests, and manual dispatch. Documentation-only pushes are excluded from push-triggered builds so a checkpoint update does not immediately stale its own CI status.

## In-progress and blocked work

- **P0-02 — Blocked:** Verify Visual Studio's .NET desktop and Windows app development workloads, .NET SDK 10.0.405, Windows SDK, and MSIX tooling as applicable on the actual Windows development machine. A hosted CI runner is not a substitute for verifying the developer's local installation.
- **P0-05 — Blocked:** Decide packaged versus unpackaged deployment and its OCR consequence after the WinUI prototype can be tested on Windows.
- **P0-07 — Blocked:** Record the actual test machine's Windows build, CPU, RAM, display scaling, and free disk space.
- **P1-01 and later:** Not started. Create `ShotBinder.sln` only after Phase 0 prerequisites have been resolved.

## Outstanding issues

1. The GitHub repository metadata still reports the registered repository name as `ShotBinder` (capital S and B). The connected GitHub actions available in this session do not expose a repository-rename operation. The README clone URL uses the requested lowercase `shotbinder` path; GitHub resolves repository URL casing, but the displayed repository name has not been changed.
2. The exact minimum supported Windows 11 build remains to be recorded after Windows App SDK/API compatibility validation and before release.
3. There is no separate GitHub Issues/Projects board. `ROADMAP.md` currently serves as the authoritative actionable checklist and contains all 133 task IDs.
4. CI dependency caching is intentionally disabled until project/package lock files exist.

## Implementation decisions to preserve

- Canonical product, solution, application, namespace, and executable naming: `ShotBinder`, `ShotBinder.sln`, `ShotBinder.App`, `ShotBinder.*`, and `ShotBinder.exe`. Use `shotbinder` for the lowercase repository path where a URL/slug is required.
- Development branch: `feature/v1-development`; do not develop directly on `main`.
- .NET SDK pin: `10.0.405` in root `global.json`; .NET 10 runtime servicing baseline: `10.0.16` (LTS).
- Windows App SDK baseline: `2.7.2` Stable. Apply this exact package version in the WinUI project when P1-02 creates it. Recheck stable servicing versions before release; do not use Preview or Experimental packages in production.
- Windows 11 x64 is the initial development/test baseline; no older Windows support is claimed until tested.
- Keep V1 local-first and single-process. Core stays independent of WinUI; Windows-specific integrations belong behind Infrastructure interfaces.
- Clipboard capture is event-driven and active only while a session is Capturing. Do not register or override `Win+Shift+S`, enumerate Clipboard History, or collect clipboard content while capture is inactive.
- Preserve original captures. Processed images are written under `Derived/`; use bounded queues/caches and lazy full-resolution loading.
- Use SQLite metadata and file-based images, WebView2 lazily for PDF, Open XML SDK for DOCX, and `System.IO.Compression` for ZIP.

## Resume procedure

1. Read this file first.
2. Verify the branch head, `ROADMAP.md`, implementation log, source tree, task tracker, commit history, and latest Actions run.
3. Resolve the P0-02/P0-05/P0-07 environment blockers, then select the next verified incomplete dependency-ready task.
4. After every completed implementation chunk, synchronize `ROADMAP.md`, `CHANGELOG.md`, relevant technical documentation, `docs/IMPLEMENTATION_LOG.md`, and this checkpoint.

# ShotBinder Resume Checkpoint

**Last verified:** 2026-12-24  
**Product:** ShotBinder  
**Repository:** armanpreet-singh/ShotBinder  
**Current development branch:** `feature/v1-development`

## Progress snapshot

- **Last completed task ID:** P0-02 — Install the development toolchain.
- **Current milestone:** M0 — Environment ready (in progress).
- **Next incomplete, dependency-ready task ID:** P0-05 — Decide packaged versus unpackaged deployment.
- **Next task by backlog order:** P0-05 — prototype the WinUI 3 app in the preferred MSIX mode and record the OCR decision.
- **Roadmap progress:** 5 of 133 tasks checked (P0-01, P0-02, P0-03, P0-04, P0-06). See `ROADMAP.md` for all task IDs and acceptance notes.

## Latest commits

- **Latest completed task implementation commit:** `10b3dec312ef75c57466645458144b69c56f3d1b` — `fix(devtools): correct PowerShell SDK status output`; this fixes the P0-02 verifier and is the commit validated by Actions run 51604470102.
- **P0-02 implementation introduced in:** `e847e42952fd83c4dc754934041e0f9caabbb223` — `P0-02: add Windows development toolchain verification`.
- **Previous checkpoint baseline:** `0dcceeb8581aaee4b815fad48cdb139e7844ceb9`.
- The existing `main` branch and its initial commit were preserved. Development work is on `feature/v1-development`.

## Build and test status

- **Local build:** Not run. There is no `ShotBinder.sln` or application project yet.
- **Local tests:** Not run. There is no test project yet.
- **Latest GitHub Actions run:** <https://github.com/armanpreet-singh/ShotBinder/actions/runs/51603172199> — run `51603172199`, commit `1d5034c`, **completed successfully**.
- In that Actions run, checkout, .NET SDK setup, solution discovery, test-summary publication, and job cleanup succeeded. Restore, format verification, Release build, and tests were correctly skipped because `ShotBinder.sln` does not exist. They are **not reported as passing**.
- Two earlier CI runs failed because setup-dotnet caching expected `**/*.csproj` before project files existed. The workflow now disables NuGet caching during bootstrap; re-enable it when package lock files are committed.
- CI triggers on pushes to `feature/v1-development`, pull requests, and manual dispatch. Documentation-only pushes are excluded from push-triggered builds so a checkpoint update does not immediately stale its own CI status.

## In-progress and blocked work

- **P0-05 — Next:** Prototype the WinUI 3 app in the selected packaging mode and record the OCR consequence. Keep the task open until the prototype is built/launched and the one-page ADR is committed.
- **P0-07 — Outstanding:** Record the actual first test machine's Windows build, CPU, RAM, display scaling, and free disk space in `docs/test-environment.md`.
- **Developer's personal PC:** Not inspected from this session. The P0-02 acceptance check is complete on the hosted Windows development/build environment; run `scripts/Verify-DevelopmentEnvironment.ps1` locally before WinUI work.
- **P1-01 and later:** Not started. Follow the P0-05 packaging decision before creating the solution and app project.

## Outstanding issues

1. The GitHub repository metadata still reports the registered repository name as `ShotBinder` (capital S and B). The connected GitHub actions available in this session do not expose a repository-rename operation. The README clone URL uses the requested lowercase `shotbinder` path; GitHub resolves repository URL casing, but the displayed repository name has not been changed.
2. The exact minimum supported Windows 11 build remains to be recorded after Windows App SDK/API compatibility validation and before release.
3. There is no separate GitHub Issues/Projects board. `ROADMAP.md` currently serves as the authoritative actionable checklist and contains all 133 task IDs.
4. CI dependency caching is intentionally disabled until project/package lock files exist.

## Implementation decisions to preserve

- Canonical product, solution, application, namespace, and executable naming: `ShotBinder`, `ShotBinder.sln`, `ShotBinder.App`, `ShotBinder.*`, and `ShotBinder.exe`. Use `shotbinder` for the lowercase repository path where a URL/slug is required.
- Development branch: `feature/v1-development`; do not develop directly on `main`.
- .NET SDK pin: `10.0.405` in root `global.json`; .NET 10 runtime servicing baseline: `10.0.16` (LTS). P0-02 is verified on the hosted Windows Actions image.
- Windows App SDK baseline: `2.7.2` Stable. Apply this exact package version in the WinUI project when P1-02 creates it. Recheck stable servicing versions before release; do not use Preview or Experimental packages in production.
- Windows 11 x64 is the initial development/test baseline; no older Windows support is claimed until tested.
- Keep V1 local-first and single-process. Core stays independent of WinUI; Windows-specific integrations belong behind Infrastructure interfaces.
- Clipboard capture is event-driven and active only while a session is Capturing. Do not register or override `Win+Shift+S`, enumerate Clipboard History, or collect clipboard content while capture is inactive.
- Preserve original captures. Processed images are written under `Derived/`; use bounded queues/caches and lazy full-resolution loading.
- Use SQLite metadata and file-based images, WebView2 lazily for PDF, Open XML SDK for DOCX, and `System.IO.Compression` for ZIP.

## Resume procedure

1. Read this file first.
2. Verify the branch head, `ROADMAP.md`, implementation log, source tree, task tracker, commit history, and latest Actions run.
3. Proceed to P0-05; collect the actual test-machine profile for P0-07.
4. After every completed implementation chunk, synchronize `ROADMAP.md`, `CHANGELOG.md`, relevant technical documentation, `docs/IMPLEMENTATION_LOG.md`, and this checkpoint.


## P0-02 verification details

- Verifier: `scripts/Verify-DevelopmentEnvironment.ps1`.
- CI run: [51604470102](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51604470102), success.
- Runner: Windows Server 2025, OS build 10.0.26100, image windows-2025-vs2026 20261213.340.1.
- .NET SDK: 10.0.405; runtime: 10.0.16.
- Visual Studio: 18.13.12503.80 with `Microsoft.VisualStudio.Workload.ManagedDesktop` and `Microsoft.VisualStudio.Workload.Universal`.
- Windows SDK: 10.0.26100.0.
- Build/test commands are still not run because the repository has no solution or test project.

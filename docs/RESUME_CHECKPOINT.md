# ShotBinder Resume Checkpoint

**Last verified:** 2026-12-24  
**Product:** ShotBinder  
**Repository:** armanpreet-singh/ShotBinder  
**Integration branch:** `feature/v1-development`  
**Current task branch:** `feature/p1-01-create-solution`

## Progress snapshot

- **Last completed task ID:** P0-06 — Create the task board.
- **Current milestone:** M0 — Environment ready (in progress).
- **Current implementation chunk:** P1-01 — Create the solution (in progress on `feature/p1-01-create-solution`).
- **Parallel environment validation:** P0-07 — Inventory the Windows 11 product-test machine remains open. It does not block creating the solution shell, but is required before M0's Windows 11 launch/acceptance gate.
- **Next implementation task after P1-01:** P1-02 — Create the WinUI 3 app project. Continue the P0-07 Windows 11 inventory in parallel before product launch validation.
- **Roadmap progress:** 6 of 133 tasks checked (P0-01 through P0-06). See `ROADMAP.md`.

## Latest commits

- **Latest completed integration-branch baseline:** `9d1835d4c2755bf96ee9120a81cc9320500146a9` — merge commit for P0-07 PR #1.
- **P0-07 initial task-branch commit:** `b6090b39ba215dc7b05061984c5b78f36520f1ba` — added the first collector draft.
- **Latest P0-07 scope-refinement commit:** `8821cbd38392b55a2df475ebc097ff457a0f95e3` — narrowed the inventory to OS/build, architecture, CPU, RAM, and system-drive capacity; moved display/DPI coverage to P11-12.
- **P0-07 development-workstation profile commit:** `6477351ea13ea3b7cf09ce26269c5fd309b8738e` — records the user's Windows 10 development workstation separately; it is not the Windows 11 product-test profile.

- **Latest P0-05 implementation/fix commit:** `b76c1194de35d2d00a2ca8e8fc140fc2df97aeed` — `fix(build): disable ReadyToRun in packaged CI probe`.
- **P0-05 prototype script introduced in:** `f4f0024a533f12c266adbca1c84d0f63d3dda9a5` — `P0-05: add packaged WinUI prototype verification`.
- Intermediate corrections fixed workflow expression escaping, separated Windows SDK Build Tools from the WinApp helper dependency, and added the `win-x64` runtime restore.
- **Checkpoint baseline before P0-05:** `827fabcde17a375e7f66b60fc4068d6887363898`.
- The existing `main` branch and its initial commit were preserved. Development work remains on `feature/v1-development`.

## Build and test status

- **P0-07 PR:** Merged as [PR #1](https://github.com/armanpreet-singh/ShotBinder/pull/1), merge commit `9d1835d4c2755bf96ee9120a81cc9320500146a9`. Windows CI run [51610082107](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51610082107) passed the PowerShell syntax check, Windows toolchain verification, and packaged WinUI prototype build. The Windows 11 test-machine inventory remains outstanding.

- **P0-05 packaged prototype:** Passed in Windows GitHub Actions run [51606792928](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51606792928), commit `b76c1194de35d2d00a2ca8e8fc140fc2df97aeed`.
- The temporary WinUI 3 app was generated in packaged mode, its MSIX manifest identity was verified, dependencies were restored for `win-x64`, and Release compilation completed with zero warnings and zero errors.
- The temporary prototype was built, not installed or interactively launched. The real `ShotBinder.App` and interactive launch check remain part of P1-02.
- **Root solution build/tests:** Not run. `ShotBinder.sln` does not exist. In run 51606792928, solution restore, format verification, root Release build, and tests were skipped by design. They are not reported as passing.
- **Local developer machine:** Not inspected. The CI runner's hardware/display configuration does not substitute for the actual test machine profile.

## In-progress and blocked work

- **Development workstation profile:** User supplied Windows 10 Enterprise 22H2 (build 19045.6456), 64-bit, Ryzen 3 5425U (4C/8T), 15.35 GiB RAM, and C: with 13.59 GiB free. This is for development only. User confirms other local drives have ample free space, so C: capacity is not a project-wide storage constraint.
- **P0-07 — In progress:** Inventory the separate Windows 11 x64 machine that will be used for product compatibility, launch, and acceptance testing. The OS baseline is confirmed; actual test-host build and hardware inventory remain pending. Display/DPI validation is deferred to P11-12.
- **Developer's personal PC:** Toolchain verification was completed on the hosted Windows Actions image only. Run `scripts/Verify-DevelopmentEnvironment.ps1` locally before beginning the real WinUI app project.
- **P0-07 preparation:** PR #1 adds the inventory script, separate development-workstation record, CI syntax validation, and PR workflow guidance. The collector scope is limited to OS/build, architecture, CPU, RAM, and system-drive capacity. P0-07 remains incomplete until the actual Windows 11 product-test machine is inventoried and the PR is reviewed/merged with explicit authorization.
- **P1-01 and later:** Not started. Continue in task ID order after P0-07 is completed.

## Outstanding issues

1. The GitHub repository metadata still reports the registered repository name as `ShotBinder` (capital S and B). The connected GitHub actions available in this session do not expose a repository-rename operation. The README clone URL uses the requested lowercase `shotbinder` path; GitHub resolves repository URL casing, but the displayed repository name has not been changed.
2. The exact minimum supported Windows 11 build remains to be recorded after API compatibility and test-machine validation, before release.
3. There is no separate GitHub Issues/Projects board. `ROADMAP.md` currently serves as the authoritative actionable checklist and contains all 133 task IDs.
4. CI dependency caching is intentionally disabled until project/package lock files exist.
5. MSIX signing, certificate ownership, update distribution, and release installer validation remain open for P11-14.

## Implementation decisions to preserve

- Canonical product, solution, application, namespace, and executable naming: `ShotBinder`, `ShotBinder.sln`, `ShotBinder.App`, `ShotBinder.*`, and `ShotBinder.exe`. Use `shotbinder` for the lowercase repository path where a URL/slug is required.
- Development branch: `feature/v1-development`; do not develop directly on `main`.
- .NET SDK pin: `10.0.405` in root `global.json`; .NET 10 runtime servicing baseline: `10.0.16` (LTS).
- Windows App SDK baseline: `2.7.2` Stable. Apply this exact package version in the WinUI project when P1-02 creates it. Recheck stable servicing versions before release; do not use Preview or Experimental packages in production.
- Windows 11 x64 is the official V1 product-test baseline. The user's Windows 10 Enterprise 22H2 workstation is used for development only and is not product-test evidence.
- **Deployment:** packaged WinUI 3 desktop app with single-project MSIX. See `docs/DECISIONS/0002-deployment-packaging-and-ocr.md`.
- **OCR:** excluded from the V1 baseline and deferred to P6-06 feasibility. P6-07 is conditional on a passing spike and explicit approval. Core capture/storage/export must not depend on OCR.
- Keep V1 local-first and single-process. Core stays independent of WinUI; Windows-specific integrations belong behind Infrastructure interfaces.
- Clipboard capture is event-driven and active only while a session is Capturing. Do not register or override `Win+Shift+S`, enumerate Clipboard History, or collect clipboard content while capture is inactive.
- Preserve original captures. Processed images are written under `Derived/`; use bounded queues/caches and lazy full-resolution loading.
- Use SQLite metadata and file-based images, WebView2 lazily for PDF, Open XML SDK for DOCX, and `System.IO.Compression` for ZIP.

## Resume procedure

1. Read this file first.
2. Verify the branch head, `ROADMAP.md`, implementation log, source tree, task tracker, commit history, and latest Actions run.
3. Continue P1-01/P1-02 on task branches and PRs. In parallel, capture the Windows 11 product-test machine profile for P0-07; the user's Windows 10 development workstation is documented separately. Do not claim local Windows build or launch success based on CI.
4. All repository changes must be submitted through pull requests targeting `feature/v1-development`; do not commit directly to the integration branch, and do not merge without explicit authorization.
5. After every implementation chunk, synchronize `ROADMAP.md`, `CHANGELOG.md`, relevant technical documentation, `docs/IMPLEMENTATION_LOG.md`, and this checkpoint.

## P0-02 verification details

- Verifier: `scripts/Verify-DevelopmentEnvironment.ps1`.
- CI run: [51604470102](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51604470102), success.
- Runner: Windows Server 2025, OS build 10.0.26100, image windows-2025-vs2026 20261213.340.1.
- .NET SDK: 10.0.405; runtime: 10.0.16.
- Visual Studio: 18.13.12503.80 with `Microsoft.VisualStudio.Workload.ManagedDesktop` and `Microsoft.VisualStudio.Workload.Universal`.
- Windows SDK: 10.0.26100.0.

## P0-05 verification details

- Decision record: `docs/DECISIONS/0002-deployment-packaging-and-ocr.md`.
- Prototype verifier: `scripts/Verify-PackagedWinUIPrototype.ps1`.
- CI run: [51606792928](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51606792928), success.
- Generated target framework: `net10.0-windows10.0.26100.0`.
- Windows App SDK: 2.7.2.
- Windows SDK Build Tools: 10.0.26100.9457.
- WinApp helper: 0.9.0.
- Generated `Package.appxmanifest` contained a non-empty package identity.
- `win-x64` Release build completed with zero warnings and zero errors.
- The temporary app was not installed or launched; `ShotBinder.sln` and the real app project do not exist yet.
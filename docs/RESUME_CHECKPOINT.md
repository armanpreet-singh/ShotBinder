# ShotBinder Resume Checkpoint

**Last verified:** 2026-12-24  
**Product:** ShotBinder  
**Repository:** armanpreet-singh/ShotBinder  
**Integration branch:** `feature/v1-development`  
**Current task branch:** `feature/p1-03-create-core-project`

## Progress snapshot

- **Last completed task IDs:** P0-01 through P0-07, P1-01, and P1-02.
- **Current milestone:** M0 — Environment ready (in progress).
- **Current implementation chunk:** P1-03 — Create the Core project. The platform-independent class-library project and solution entry have been added on the current task branch. Windows CI verification is pending.
- **Next implementation task after P1-03 PR #4 is merged:** P1-04 — Create the Infrastructure project on a new branch from the latest integration-branch head.
- **Roadmap progress:** 9 of 133 tasks checked. P1-03 remains unchecked until CI restore, format verification, and Release build pass. See `ROADMAP.md`.

## Latest commits and pull requests

- **Latest verified integration baseline:** `7cec12ab095ece15e05e022a54937e236e3942d4` — merge commit for PR #3 (P0-07 / P1-02).
- **P1-02 / P0-07 PR #3:** [merged](https://github.com/armanpreet-singh/ShotBinder/pull/3) into `feature/v1-development`.
- **PR #3 final-head CI:** [run 51626966954](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51626966954) passed for head `dc00ddd7e6b3c1e6d49b522b105b3d203de7e49e`.
- **P1-03 task branch:** `feature/p1-03-create-core-project`, created from integration commit `7cec12ab095ece15e05e022a54937e236e3942d4`.
- **P1-03 PR #4:** pending creation; target is `feature/v1-development`. Do not merge without explicit user authorization.
- **main:** remains at initial commit `7f0b6c7b9c0161224dc7948ad8aa3eac500ac914`. Do not update it during implementation.

## Current P1-03 change

- Added `src/ShotBinder.Core/ShotBinder.Core.csproj` as an SDK-style C# class library targeting platform-neutral `net10.0`.
- Nullable reference types and implicit usings are enabled.
- Root namespace and assembly name are `ShotBinder.Core`.
- Added the project to `ShotBinder.sln` with Debug and Release / Any CPU configurations.
- No NuGet dependencies or references to WinUI, Windows App SDK, or Windows-specific APIs.
- Domain models and use cases remain assigned to later roadmap tasks. This task establishes the project boundary only.

## Build and test status

- **P1-03:** Implementation is committed on the current task branch. Windows CI restore, format verification, and Release build are pending. No local build is claimed.
- **P1-02 actual app build:** Windows Actions run [51622075793](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51622075793) passed the packaged deployment probe, solution restore, formatting, and the actual `ShotBinder.App` x64 Release build with 0 warnings and 0 errors.
- **P1-02 follow-up CI:** Runs [51622762748](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51622762748) and [51626966954](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51626966954) completed successfully; the latter verified PR #3's final head.
- **Tests:** No unit-test project exists yet. The CI test step may exit successfully without producing TRX files; do not claim unit-test coverage until P1-05 creates tests and results are generated.
- **App launch/package:** CI built the app assembly but did not install the MSIX or interactively launch it. Local Windows installation/launch evidence remains outstanding.
- **Local development toolchain:** No local development-toolchain verifier run is recorded. CI evidence does not prove the user's personal Windows toolchain state.

## Environment status

- **Physical system:** One x64 PC with Windows 10 Enterprise 22H2 and Windows 11 Home Single Language installed in a dual-boot configuration.
- **Windows 11 product-test baseline:** Home Single Language (CoreSingleLanguage), 25H2, build 26200.8037, AMD64; AMD Ryzen 3 5425U with Radeon Graphics; 4 physical / 8 logical cores; 15.4 GiB RAM as rounded by the collector; C: 335 GiB total / 221.9 GiB free. Inventory captured 2026-12-25 03:32:41 +05:30, as reported by the test PC.
- **Windows 10 historical snapshot:** Enterprise 22H2, build 19045.6456; C: 131.27 GiB total / 13.59 GiB free. These values apply only to the Windows 10 system volume at capture time.
- **P0-07 — Complete:** Windows 11 edition, version/build, x64 architecture, hardware profile, and active system-volume capacity/free space are recorded in `docs/test-environment.md`.
- **Deferred UI checks:** Display resolution, scaling, DPI, and multi-monitor behavior remain assigned to P11-12.

## Outstanding issues

1. Verify the P1-03 Windows Actions run for the current PR head. After it passes, update the implementation log and mark P1-03 complete in the roadmap.
2. Run `scripts/Verify-DevelopmentEnvironment.ps1` locally before relying on this PC for builds.
3. Validate a local Windows 11 Release build, MSIX installation, and interactive app launch.
4. The exact minimum supported Windows 11 build remains a pre-release compatibility decision.
5. The repository metadata displays the name `ShotBinder`; lowercase `shotbinder` is used in repository URLs.
6. CI dependency caching remains disabled until package lock files exist.
7. MSIX signing, certificate ownership, update distribution, and release installer validation remain open for P11-14.

## Implementation decisions to preserve

- Canonical product, solution, application, namespace, and executable naming: `ShotBinder`, `ShotBinder.sln`, `ShotBinder.App`, `ShotBinder.*`, and `ShotBinder.exe`.
- All implementation changes go through short-lived task branches and PRs targeting `feature/v1-development`. Never commit directly to the integration branch or the default branch. Do not merge without explicit user authorization.
- .NET SDK pin: `10.0.405` in root `global.json`; .NET 10 runtime servicing baseline: `10.0.16` (LTS).
- Windows App SDK baseline: `2.7.2` Stable. Recheck stable servicing versions before release; do not use Preview or Experimental packages in production.
- Windows 11 Home Single Language x64 is the official V1 product-test baseline on the dual-boot PC.
- Core targets platform-neutral `net10.0`; it must not reference WinUI, Windows App SDK, or Windows-specific APIs.
- Infrastructure may implement Core interfaces. App/UI consumes Core and must not own Windows platform adapters.
- Deployment: packaged WinUI 3 desktop app with single-project MSIX. See `docs/DECISIONS/0002-deployment-packaging-and-ocr.md`.
- Package identity `ShotBinder.App` / `CN=ShotBinder Development` is provisional and must be replaced/validated for release signing.
- OCR is excluded from the V1 baseline and deferred to P6-06 feasibility. P6-07 is conditional on a passing spike and explicit approval. Core capture/storage/export must not depend on OCR.
- Keep V1 local-first and single-process. Windows-specific integrations belong behind Infrastructure interfaces/adapters.
- Clipboard capture is event-driven and active only while a session is Capturing. Do not register or override `Win+Shift+S`, enumerate Clipboard History, or collect clipboard content while capture is inactive.
- Preserve original captures. Processed images are written under `Derived/`; use bounded queues/caches and lazy full-resolution loading.
- Use SQLite metadata and file-based images, WebView2 lazily for PDF, Open XML SDK for DOCX, and `System.IO.Compression` for ZIP.

## Resume procedure

1. Read this file first.
2. Verify the integration branch head, current task branch, `ROADMAP.md`, implementation log, source tree, commit history, PR state, and latest Actions run.
3. Finish P1-03 by verifying its Windows CI run and updating the checkpoint with the final PR/head state. After PR #4 is merged, continue with P1-04 on a new task branch from the latest verified integration head.
4. Submit all repository changes through PRs targeting `feature/v1-development`; do not commit directly to the integration branch or `main`, and do not merge without explicit user authorization.
5. After every implementation chunk, synchronize `ROADMAP.md`, `CHANGELOG.md`, relevant technical documentation, `docs/IMPLEMENTATION_LOG.md`, and this checkpoint.

## P0-02 verification details

- Verifier: `scripts/Verify-DevelopmentEnvironment.ps1`.
- CI run: [51604470102](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51604470102), success.
- Runner: Windows Server 2025, OS build 10.0.26100.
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
- The temporary app was built, not installed or launched.

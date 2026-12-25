# ShotBinder Resume Checkpoint

**Last verified:** 2026-12-25  
**Product:** ShotBinder  
**Repository:** armanpreet-singh/ShotBinder  
**Integration branch:** `feature/v1-development`  
**Current task branch:** `feature/p1-07-main-window`

## Progress snapshot

- **Last completed task IDs:** P0-01 through P0-07, P1-01 through P1-06.
- **Current milestone:** Phase 1 — Application skeleton (in progress).
- **Current implementation chunk:** P1-07 — Add the main window. Draft PR #9 is open. CI run #43 (51722410925) tested the pre-correction source and failed the Release build with WMC0011 for unsupported `Window` sizing attributes; the test step was skipped, so no test assertions ran. The task branch now removes those experimental attributes and uses stable `AppWindow.ResizeClient` and `OverlappedPresenter` sizing APIs with `XamlRoot.RasterizationScale` conversion. Fresh CI validation and manual Windows acceptance are pending.
- **Next incomplete task:** P1-07 — validate the stable AppWindow/OverlappedPresenter correction in Windows CI, confirm actual test execution, then perform Windows 11 launch/resize/close acceptance. P1-08 is dependency-blocked until P1-07 is complete.
- **Roadmap progress:** 13 of 133 tasks checked. P1-04 through P1-06 are complete; P1-07 is in progress pending Windows runtime acceptance. See `ROADMAP.md`.

## Latest commits and pull requests

- **Latest verified integration baseline:** `8433d0873aa73451b1ebabd5f0b2333cf4f0925b` — merge commit for PR #8 (P1-06 nullable reference types).
- **P1-04 PR #5:** [merged](https://github.com/armanpreet-singh/ShotBinder/pull/5) into `feature/v1-development` on 2026-12-24.
- **P1-04 final-head CI:** [run 51629860406](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51629860406) passed for head `51e2697032b76febd5ea2fe99685c3cadf1dbbe0`, including toolchain check, packaged WinUI probe, restore, formatting, Release build, and the then-empty test step.
- **P1-05 task branch:** `feature/p1-05-create-unit-test-project`, created from integration commit `ad9bc7f144f070340e1cce30c64358ff37e9dbdf`; tested code/config head `166b317ac3c3a34011c13d69485906bd7979a644`.
- **P1-05 PR #6:** [merged](https://github.com/armanpreet-singh/ShotBinder/pull/6) into `feature/v1-development` at `d287fd490269de2280f592ddf239969d654c90c3` on 2026-12-24. Windows Actions run [51631976419](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51631976419) passed for the tested code/config head.
- **P1-05 documentation PR #7:** [merged](https://github.com/armanpreet-singh/ShotBinder/pull/7) at `acb5a18db8fb36661676cd3dbdb7b12a8847c5f6`; Windows Actions run [51632835082](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51632835082) passed.
- **P1-06 PR #8:** [merged](https://github.com/armanpreet-singh/ShotBinder/pull/8) into `feature/v1-development` at `8433d0873aa73451b1ebabd5f0b2333cf4f0925b` on 2026-12-25. Integration Windows Actions run [51635751227](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51635751227) passed restore, formatting, Release build, and TRX reporting (2 passed, 0 failed, 0 skipped).
- **P1-07 task branch:** `feature/p1-07-main-window`, created from integration commit `8433d0873aa73451b1ebabd5f0b2333cf4f0925b`.
- **P1-07 implementation commit:** `44e9d076e66832ae60d9e4c64a81e3381e348b5e` — `P1-07: set main window size constraints`.
- **P1-07 PR #9:** [draft/open](https://github.com/armanpreet-singh/ShotBinder/pull/9), targets `feature/v1-development`. Pre-correction Actions run [51722410925](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51722410925) failed Release build with four XAML WMC0011 errors; tests were skipped. Stable AppWindow/OverlappedPresenter correction is now on the task branch; fresh CI and manual runtime acceptance are pending.
- **main:** remains at initial commit `7f0b6c7b9c0161224dc7948ad8aa3eac500ac914`. Do not update it during implementation.

## P1-07 implementation

- Preserved the ShotBinder title, Mica backdrop, custom title bar, and root content frame.
- Initial client size: 1200 × 800 effective pixels, set through `AppWindow.ResizeClient` after conversion using `XamlRoot.RasterizationScale`.
- Minimum outer window bounds: 800 × 600 effective pixels, enforced using `OverlappedPresenter.PreferredMinimumWidth` and `PreferredMinimumHeight`, converted to physical pixels. DPI-dependent setup runs from `RootFrame.Loaded` so `XamlRoot` is attached before reading `RasterizationScale`; minimum constraints are recalculated when the scale changes.
- Removed the unsupported `Window.Width`, `Height`, `MinWidth`, and `MinHeight` attributes. Current Microsoft Learn documentation identifies these Window sizing properties as experimental; the pinned production SDK is stable Windows App SDK 2.7.2.
- No new packages or native interop were added.
- First implementation commit `44e9d076e66832ae60d9e4c64a81e3381e348b5e` is retained as history; the task branch now contains the stable-API correction. Draft PR #9 remains open.
- Fresh CI and manual acceptance pending: launch, verify title and client size, resize both directions, verify minimum outer bounds, close normally, and relaunch. P1-07 remains unchecked until all acceptance passes.

## P1-06 implementation

- Added root `Directory.Build.props` with `Nullable=enable` so all SDK-style projects inherit nullable reference types.
- Removed the repeated nullable setting from App, Core, Infrastructure, and Core.Tests project files.
- Retained project-specific target frameworks, implicit usings, and package settings.
- Windows Actions run 51634451551 passed restore, formatting, Release build, and both existing Core tests (2 passed, 0 failed, 0 skipped). No local build is claimed.

## P1-04 implementation

- Added `src/ShotBinder.Infrastructure/ShotBinder.Infrastructure.csproj` as an SDK-style C# class library targeting `net10.0-windows10.0.26100.0`.
- Set `TargetPlatformMinVersion` to `10.0.17763.0`, matching the minimum platform version declared by the App project.
- Nullable reference types and implicit usings are enabled.
- Root namespace and assembly name are `ShotBinder.Infrastructure`.
- Added a project reference from Infrastructure to `ShotBinder.Core`; Core does not reference Infrastructure.
- Added Infrastructure to `ShotBinder.sln` with Debug and Release / Any CPU configurations.
- No NuGet package references have been added. WinUI and Windows App SDK remain confined to the App project.
- Concrete Windows adapters are not implemented by this project-creation task; add the required packages/APIs in the later adapter tasks.

## Build and test status

- **P1-04:** Complete. PR #5 merged at `ad9bc7f144f070340e1cce30c64358ff37e9dbdf`; Windows Actions run 51629860406 passed restore, formatting, and Release build.
- **P1-03 CI:** GitHub Actions run [51628500132](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51628500132) passed toolchain verification, collector syntax validation, packaged WinUI probe, solution restore, formatting verification, and Release build for commit `64461fbff3c5cfd815d15a4c099febba7bf5d906`. Core and App assemblies were produced with 0 warnings and 0 errors.
- **P1-03 final-head CI:** Run [51629082188](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51629082188) passed for the documentation-updated PR #4 head.
- **P1-05:** Complete and merged. CI run 51631191425 exposed the xUnit MTP v2/VSTest mismatch. The project switched to `xunit.v3.mtp-off`, retained the VSTest adapter, and made missing/empty TRX output fail CI. Run 51631976419 passed with **2 passed, 0 failed, 0 skipped**, including TRX summary validation. No local build or test run is claimed.
- **P1-06:** Complete and merged via PR #8 at `8433d0873aa73451b1ebabd5f0b2333cf4f0925b`. Integration Windows Actions run 51635751227 passed restore, formatting, Release build, and TRX reporting with 2 passed, 0 failed, 0 skipped.
- **P1-07:** Draft PR #9's latest run #43 (51722410925) failed before the correction, with WMC0011 errors for experimental Window sizing attributes. Tests were skipped because Release build failed. The task branch now uses stable `AppWindow.ResizeClient` and `OverlappedPresenter` APIs with DPI scaling; a fresh CI run is required to validate it. Manual Windows launch/resize/close acceptance remains outstanding.
- **App launch/package:** CI builds the app assembly but does not install the MSIX or interactively launch it. Local Windows installation/launch evidence remains outstanding.
- **Local development toolchain:** No local development-toolchain verifier run is recorded. CI evidence does not prove the user's personal Windows toolchain state.

## Environment status

- **Physical system:** One x64 PC with Windows 10 Enterprise 22H2 and Windows 11 Home Single Language installed in a dual-boot configuration.
- **Windows 11 product-test baseline:** Home Single Language (CoreSingleLanguage), 25H2, build 26200.8037, AMD64; AMD Ryzen 3 5425U with Radeon Graphics; 4 physical / 8 logical cores; 15.4 GiB RAM as rounded by the collector; C: 335 GiB total / 221.9 GiB free. Inventory captured 2026-12-25 03:32:41 +05:30, as reported by the test PC.
- **Windows 10 historical snapshot:** Enterprise 22H2, build 19045.6456; C: 131.27 GiB total / 13.59 GiB free. These values apply only to the Windows 10 system volume at capture time.
- **P0-07 — Complete:** Windows 11 edition, version/build, x64 architecture, hardware profile, and active system-volume capacity/free space are recorded in `docs/test-environment.md`.
- **Deferred UI checks:** Display resolution, scaling, DPI, and multi-monitor behavior remain assigned to P11-12.

## Outstanding issues

1. Validate the P1-07 stable AppWindow/OverlappedPresenter sizing correction in Windows CI, confirm actual test execution and TRX counts, then complete and record the Windows desktop launch/resize/close smoke test. Keep P1-07 unchecked until both automated and manual acceptance pass.
2. Run `scripts/Verify-DevelopmentEnvironment.ps1` locally before relying on this PC for builds.
3. Validate a local Windows 11 Release build, MSIX installation, and interactive app launch.
4. The exact minimum supported Windows 11 build remains a pre-release compatibility decision.
5. CI dependency caching remains disabled until package lock files exist.
6. MSIX signing, certificate ownership, update distribution, and release installer validation remain open for P11-14.

## Implementation decisions to preserve

- Canonical product, solution, application, namespace, and executable naming: `ShotBinder`, `ShotBinder.sln`, `ShotBinder.App`, `ShotBinder.*`, and `ShotBinder.exe`.
- All implementation changes go through short-lived task branches and PRs targeting `feature/v1-development`. Never commit directly to the integration branch or the default branch. Do not merge without explicit user authorization.
- .NET SDK pin: `10.0.405` in root `global.json`; .NET 10 runtime servicing baseline: `10.0.16` (LTS).
- Windows App SDK baseline: `2.7.2` Stable. Recheck stable servicing versions before release; do not use Preview or Experimental packages in production.
- Windows 11 Home Single Language x64 is the official V1 product-test baseline on the dual-boot PC.
- Core targets platform-neutral `net10.0`; it must not reference WinUI, Windows App SDK, Infrastructure, or Windows-specific APIs.
- Infrastructure targets `net10.0-windows10.0.26100.0` and may reference Core. Core must never reference Infrastructure.
- Infrastructure owns Windows-specific adapters and implementations of Core interfaces. App is the composition root and may consume Infrastructure, but Windows platform adapters do not belong in App.
- Add platform-specific NuGet packages only when a concrete adapter task requires them. Do not add EF Core; V1 uses Microsoft.Data.Sqlite with direct SQL/repositories.
- Deployment: packaged WinUI 3 desktop app with single-project MSIX. See `docs/DECISIONS/0002-deployment-packaging-and-ocr.md`.
- Package identity `ShotBinder.App` / `CN=ShotBinder Development` is provisional and must be replaced/validated for release signing.
- OCR is excluded from the V1 baseline and deferred to P6-06 feasibility. P6-07 is conditional on a passing spike and explicit approval. Core capture/storage/export must not depend on OCR.
- Keep V1 local-first and single-process. Clipboard capture is event-driven and active only while a session is Capturing. Do not register or override `Win+Shift+S`, enumerate Clipboard History, or collect clipboard content while capture is inactive.
- Preserve original captures. Processed images are written under `Derived/`; use bounded queues/caches and lazy full-resolution loading.
- Use SQLite metadata and file-based images, WebView2 lazily for PDF, Open XML SDK for DOCX, and `System.IO.Compression` for ZIP.

## Resume procedure

1. Read this file first.
2. Verify integration branch head, current task branch, roadmap, implementation log, source tree, PR state, and latest Actions run.
3. P1-04 and P1-05 are complete and merged. P1-06 PR #8 is merged at `8433d0873aa73451b1ebabd5f0b2333cf4f0925b`; integration CI run 51635751227 passed build and both Core tests. P1-07 draft PR #9's pre-correction head `3f8c7f84cdf4c7cd19e85f3b78cdea503f4338c1` failed Release build in Actions run 51722410925: WMC0011 rejected four experimental Window sizing attributes; tests were skipped because the build failed. The branch now uses stable AppWindow/OverlappedPresenter APIs. Verify with fresh CI, then perform manual desktop acceptance.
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

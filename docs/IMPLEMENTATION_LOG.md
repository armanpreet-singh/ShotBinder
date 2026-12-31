# Implementation log

This log records completed implementation chunks and verification evidence. It is the detailed history; the current recovery state is in docs/RESUME_CHECKPOINT.md.

## 2026-12-31 — P7-01 image-processing boundary (completed)

**Branch:** `feature/v1-development`  
**PR:** [#100](https://github.com/armanpreet-singh/ShotBinder/pull/100)  
**Merge commit:** `c818b04fe1e23dd6458c5d9ac7f3c4d74ce5c16e`

- Added platform-independent Core contracts in `ShotBinder.Core.Imaging`: `IImageProcessor`, image inspection and pixel-buffer values, thumbnail/resize/encoding options, and encoded-image metadata.
- Added `WindowsImageProcessor` in Infrastructure as the WIC implementation for inspect, BGRA8 decode, thumbnail generation, resize, and PNG/JPEG/BMP encoding. Source images are read-only; output is returned in memory. Source size, pixel count, thumbnail dimensions/bytes, and cancellation are checked.
- Routed the Project detail full-resolution viewer and gallery thumbnail loading through `IImageProcessor`. The App converts returned BGRA8 pixels to WinUI `SoftwareBitmap` only for display; the page no longer creates `BitmapDecoder` or `BitmapEncoder` instances.
- Refactored `CaptureThumbnailGenerator` into a compatibility adapter so the existing persistence path also delegates codec work through the shared interface. Added Core contract tests and Windows Infrastructure tests for inspection, decode, thumbnail, resize, encode, and cancellation.
- PR-head Windows CI [#52914123378](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52914123378) passed formatting, Release build, and 512 tests (179 Core + 333 Infrastructure, 0 failed, 0 skipped). PR-head MSIX packaging [#52914123359](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52914123359) passed and uploaded artifact `18309142209`. Post-merge Windows CI [#52914493895](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52914493895) and MSIX packaging [#52914493889](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52914493889) passed. P7-01 is complete and checked in the roadmap.
- **P6-06:** The user requested deferring the packaged offline OCR test. It has not been run and P6-06 remains unchecked. P6-07 remains blocked and no OCR indexing work was started.

## 2026-12-24 — Repository and documentation bootstrap

**Branch:** feature/v1-development  
**Task IDs completed:** P0-01, P0-03, P0-06  
**Changed:** README system baseline and setup guidance; .gitignore; all 133 roadmap task IDs; contributor workflow; architecture, data, setup, test, performance, and Windows-integration documentation; initial Windows CI workflow; baseline ADR.

**Verification:**
- GitHub repository inspected: initial commit contained only README.md.
- No solution, source projects, test project, CI workflow, docs tree, or open GitHub issues existed before this chunk.
- Development branch created from the original main commit; no existing commits were rewritten.
- No local .NET build or Windows desktop test was run. The repository has no solution yet and this environment does not establish the state of the Windows development machine.
- GitHub Actions had no prior runs. The first run after workflow creation is to be inspected separately.

**Open work:** P0-02 toolchain verification; P0-04 stable SDK version check; P0-05 packaging/OCR decision; P0-07 test machine profile. See the resume checkpoint.


## 2026-12-24 — P0-04: pin the stable SDK baseline

**Branch:** `feature/v1-development`  
**Task ID completed:** P0-04  
**Decisions:** .NET SDK 10.0.405; .NET runtime 10.0.16 (active LTS); Windows App SDK 2.7.2 Stable. Root `global.json` and Windows CI now use the exact .NET SDK version. The app package reference will be pinned to Windows App SDK 2.7.2 when P1-02 creates the WinUI project.

**Source verification:** Microsoft's official .NET download and support policy pages and Windows App SDK stable downloads/release-channel pages were checked on 2026-12-24. .NET 10 remains active LTS; Windows App SDK 2.7.2 is listed as the current Stable release.

**Local verification:** Not run. No ShotBinder solution or project exists yet, and the connected repository service does not report the installed local Windows toolchain. CI is the first executable check and is tracked in the resume checkpoint.


## 2026-12-24 — CI bootstrap correction

**Related task:** P0-04 / CI bootstrap maintenance  
**Observed failure:** The first Windows Actions run installed .NET SDK 10.0.405 and runtime 10.0.16 successfully, then failed because setup-dotnet's cache dependency path (`**/*.csproj`) matched no files before P1-01/P1-05 create projects. Restore, format, build, and test steps were therefore skipped.

**Correction:** Disable NuGet caching while the repository has no solution or package lock files. Re-enable it once lock files exist; this avoids a false-green or false-failure setup step while preserving deterministic SDK setup.

**Verification:** A new Windows Actions run was triggered by this correction. Its final status is recorded in the resume checkpoint.


## 2026-12-24 — P0-02: add repeatable Windows toolchain verification

**Task status:** In progress pending CI execution; not yet marked complete.  
**Changed:** Added `scripts/Verify-DevelopmentEnvironment.ps1` and a CI preflight that checks the exact SDK selected by `global.json`, Visual Studio .NET desktop and WinUI workloads, and a Windows SDK. Documented both workload IDs and how to run the verifier locally.

**Why:** The previous CI setup step proved that .NET SDK 10.0.405 could be installed, but it did not prove the required Visual Studio workloads or a Windows SDK were present. The new preflight makes those conditions explicit.

**Scope:** The hosted runner is a verified build environment candidate, not a claim about the developer's personal PC. P0-07 still requires a real test-machine profile. The verifier is read-only and does not install or modify tooling.

**Verification:** Awaiting the first CI run containing the toolchain preflight.


**First CI attempt:** The exact SDK and both Visual Studio workloads were detected successfully. The Windows SDK detail-message expression used an invalid PowerShell invocation form and caused the script to exit before emitting the Windows SDK result. Corrected by assigning the detail string before calling the verifier helper; the task remains incomplete pending a successful rerun.


## 2026-12-24 — P0-02: verify the Windows development toolchain

**Task ID completed:** P0-02  
**Verification:** GitHub Actions run [51604470102](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51604470102) completed successfully on Windows Server 2025 (OS build 10.0.26100, image windows-2025-vs2026 20261213.340.1).

**Verified values from the verifier output:**
- .NET SDK selected by root `global.json`: 10.0.405.
- .NET runtime: 10.0.16.
- Visual Studio: 18.13.12503.80.
- Visual Studio workloads in the same installation: `Microsoft.VisualStudio.Workload.ManagedDesktop` and `Microsoft.VisualStudio.Workload.Universal`.
- Windows SDK: 10.0.26100.0.

**Result:** The P0-02 acceptance condition (expected SDK and Visual Studio workloads visible) passed on the hosted Windows build environment. The verifier is reusable on a developer machine. A local machine's installation is not asserted by the hosted result.

**Build/test status:** No solution exists yet. Restore, formatting, Release build, and test steps were skipped by design. This run verifies the toolchain only, not ShotBinder application compilation or runtime behavior.

**Next:** P0-05 — prototype WinUI 3 packaging and decide the V1 OCR consequence. P0-07 remains outstanding and requires a documented test-machine hardware/display profile.


## 2026-12-24 — P0-05: choose MSIX packaging and defer Windows OCR

**Task ID completed:** P0-05  
**Decision:** Use a packaged WinUI 3 desktop application with single-project MSIX packaging for V1. Defer Windows OCR from the V1 baseline to the P6-06 feasibility spike. Consider P6-07 only if the local OCR spike passes and the capability is explicitly approved. Capture, storage, organization, comparison, compression, and export remain independent of OCR. See `docs/DECISIONS/0002-deployment-packaging-and-ocr.md`.

**Prototype:** Added `scripts/Verify-PackagedWinUIPrototype.ps1` and a Windows CI step. The script uses Microsoft's pinned WinUI C# template pack `0.0.8-alpha` only as a scaffolding tool, generates a temporary packaged blank app outside the repository, verifies the generated `.csproj`, Windows App SDK package, Windows SDK Build Tools package, WinApp helper package, and MSIX manifest identity, then restores and compiles for `win-x64`.

**Pinned prototype inputs:** .NET SDK 10.0.405; .NET target `net10.0-windows10.0.26100.0`; Windows App SDK 2.7.2; Windows SDK Build Tools 10.0.26100.9457; WinApp helper 0.9.0. The template pack is not a ShotBinder runtime dependency.

**Verification:** GitHub Actions run [51606792928](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51606792928) completed successfully on the Windows runner. The packaged prototype build reported zero warnings and zero errors. The generated package identity was present in `Package.appxmanifest`.

**Limitations:** The probe is a temporary blank app, not the product UI. It was built but not installed or interactively launched in headless CI. The repository still has no `ShotBinder.sln`, so solution restore, formatting, Release build, and test steps were skipped by design. The hosted runner does not establish the state or display profile of the developer's personal test machine. P0-07 remains open.

**CI corrections:** The initial attempts surfaced and corrected three independent probe issues: separate Windows SDK Build Tools from the WinApp helper package, restore with the `win-x64` runtime identifier, and disable ReadyToRun optimization for the compile-only probe. The final run passed.

## 2026-12-24 — P0-07 preparation: test-machine inventory collector

**Task status:** In progress; P0-07 is not complete.

**Changed in task branch:** Added scripts/Collect-TestEnvironment.ps1 and docs/test-environment.md. The read-only collector records the Windows edition/version/full build, CPU model and core counts, installed RAM, per-monitor resolution and effective scaling, and system-drive capacity/free space. It intentionally omits the computer name, account name, serial numbers, and network identifiers. It refuses to overwrite an existing report unless -Force is supplied.

**Verification planned:** Windows CI parses the PowerShell source without executing it or recording the hosted runner as the test machine. The actual test-machine script execution and manual display-scale comparison must happen on the developer's Windows PC.

**Acceptance remains open:** No actual developer-machine inventory was available in this session. Do not mark P0-07 complete until docs/test-environment.md contains verified values from that machine and the manual checklist is complete.

**Workflow change:** Updated CONTRIBUTING.md to require task branches and pull requests targeting feature/v1-development. Direct commits to the integration branch are no longer the workflow; PRs stay open until explicit merge authorization.

## 2026-12-24 — P0-07: define the first test machine

**Task status:** In progress. The Windows 10 development-workstation inventory is recorded, but it is not the Windows 11 product-test machine required by P0-07.  
**Development profile source:** User-run PowerShell inventory output supplied in this conversation, captured 2026-12-24 20:32:43 +05:30.

**Recorded values:** Windows 10 Enterprise 22H2, build 19045.6456, 64-bit; AMD Ryzen 3 5425U with Radeon Graphics, 4 physical cores / 8 logical processors; 15.35 GiB RAM; C: drive 131.27 GiB total / 13.59 GiB free. See docs/test-environment.md.

**Environment separation:** The user clarified that Windows 10 Enterprise 22H2 is used only as the development workstation. Product compatibility, launch, and acceptance testing will use a separate Windows 11 x64 machine. The Windows 11 test host's actual build and hardware profile have not yet been supplied, so P0-07 remains open. The user also confirmed that other local drives have ample free space; the 13.59 GiB C: free-space figure is only a per-volume measurement and is not a project-wide storage constraint.

**External lifecycle check:** Microsoft's Windows 10 Enterprise lifecycle page lists the general 22H2 retirement date as 2025-10-14. An Enterprise ESU enrollment or applicable LTSC entitlement was not established by the inventory. Microsoft's Windows App SDK support table separately lists Windows 10 22H2 among supported client releases. The product's previously agreed Windows 11 baseline is unchanged.

**Verification:** User supplied the complete PowerShell inventory output. Updated the profile, roadmap, setup instructions, implementation log, and resume checkpoint. The refined P0-07 PR CI run [51610082107](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51610082107) passed: PowerShell syntax validation, Windows toolchain check, and packaged WinUI prototype build. Solution-level checks were skipped because ShotBinder.sln does not exist yet.

**Next:** Finish P0-07 by inventorying the actual Windows 11 product-test machine. P1-01 follows once P0-07 is complete and PR #1 is integrated into feature/v1-development; do not merge without explicit user authorization.


## 2026-12-24 — P1-01: create the solution

**Task ID completed:** P1-01  
**PR:** [#2](https://github.com/armanpreet-singh/ShotBinder/pull/2), merged into `feature/v1-development` as `4da2cce3b31633127b25e37d7c49ce0f3af502ed`.

**Changed:** Added the root `ShotBinder.sln` in traditional Visual Studio SLN format with Debug and Release / Any CPU configurations. Project entries are added by their own roadmap tasks.

**Verification:** Windows Actions run [51619949177](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51619949177) passed. The packaged WinUI 3 prototype, solution discovery, `dotnet restore`, `dotnet format --verify-no-changes`, and Release build all succeeded. The `dotnet test` workflow step also exited successfully, but no test project or TRX result existed; therefore no product/unit tests are claimed.

**Local verification:** No local build or app launch result is claimed from this environment.

## 2026-12-24 — P1-02: create the WinUI 3 app project

**Task status:** In progress pending Windows CI validation.

**Changed on task branch:** Creating `src/ShotBinder.App` as a packaged WinUI 3 desktop project targeting .NET 10 and x64. It uses the pinned Windows App SDK 2.7.2, Windows SDK Build Tools 10.0.26100.9457, and WinApp helper 0.9.0. The app contains only the WinUI startup shell and empty main page; primary navigation and product features remain assigned to later tasks.

**Package identity:** The manifest currently uses the provisional development identity `ShotBinder.App` / `CN=ShotBinder Development`. Signing and production publisher identity remain release-hardening work. No unnecessary capabilities are added beyond `runFullTrust`.

**Environment note:** The user now reports the active machine is running Windows 11. Exact edition/build and hardware inventory remain pending for P0-07. The Windows 10 inventory captured on 2026-12-24 is kept as a historical snapshot.

**Verification:** Pending the P1-02 Windows Actions run. No local Windows build, package installation, or interactive launch is claimed in this implementation environment.


## 2026-12-24 — P0-07 environment clarification

**User clarification:** Windows 10 Enterprise 22H2 and Windows 11 Home are dual-boot installations on the same physical x64 PC, not separate machines.

**Shared hardware confirmed by the user:** AMD Ryzen 3 5425U with Radeon Graphics; 4 physical cores / 8 logical processors; 15.35 GiB RAM. These values from the 2026-12-24 inventory apply to both OS installations.

**Still pending for P0-07:** Windows 11 display version and full OS build/revision, plus the active Windows 11 system-volume total/free capacity. Do not copy the Windows 10 C: volume measurement to Windows 11 because a dual-boot setup may use a separate partition or volume.

**Documentation correction:** The earlier statement implying a separate Windows 11 test PC was inaccurate. `docs/test-environment.md`, setup guidance, roadmap, and resume checkpoint now describe one dual-boot physical PC. P0-07 remains open until the Windows 11 OS and active system-volume details are verified.


## P0-07 completion — Windows 11 test-machine inventory

**Task status:** Complete. This closes the environment-profile acceptance criteria for P0-07; it does not claim that ShotBinder has been built, installed, or interactively launched locally.

**Source:** The user ran scripts/Collect-TestEnvironment.ps1 from a clean repository clone while booted into Windows 11 and supplied the complete output. The collector timestamp was **2026-12-25 03:32:41 +05:30**, as emitted by the test PC.

**Recorded Windows 11 profile:**
- Edition: Microsoft Windows 11 Home Single Language (CoreSingleLanguage).
- Display version and full build: 25H2, build 26200.8037.
- Architecture: AMD64 (x64).
- CPU: AMD Ryzen 3 5425U with Radeon Graphics; 4 physical cores / 8 logical processors.
- Installed RAM: 15.4 GiB, rounded to one decimal place.
- Active system volume: C:, 335 GiB total / 221.9 GiB free.

**Unit note:** The collector prints these quantities with a GB suffix but divides bytes by PowerShell's binary 1GB unit. The documentation therefore records the supplied memory and disk values as GiB. The 15.4 GiB Windows 11 reading is consistent with the earlier 15.35 GiB Windows 10 inventory within rounding.

**Environment scope:** Windows 10 Enterprise 22H2 and Windows 11 Home Single Language are dual-boot installations on the same physical PC. The Windows 10 C: capacity/free-space values remain historical and are not applied to the Windows 11 installation. The user previously confirmed that other local drives have ample free space.

**Deferred checks:** Display/DPI/multi-monitor testing remains P11-12. The submitted display table contained terminal encoding artifacts, so no display acceptance claim is made from it.

**Result:** P0-07 is checked in ROADMAP.md and the Windows 11 profile is recorded in docs/test-environment.md. The local collector execution verifies inventory only; local toolchain verification, app build, MSIX installation, and interactive launch remain outstanding.


## 2026-12-24 — P1-03: create the Core project

**Task ID completed:** P1-03.

**Changed:**
- Added `src/ShotBinder.Core/ShotBinder.Core.csproj` as an SDK-style C# class library targeting the platform-neutral `net10.0` target.
- Enabled nullable reference types and implicit usings.
- Set the root namespace and assembly name to `ShotBinder.Core`.
- Added the Core project to `ShotBinder.sln` with Debug and Release / Any CPU solution configurations.
- Added no NuGet dependencies and no references to WinUI, Windows App SDK, or Windows-specific APIs.
- Updated README, architecture, development setup, roadmap, changelog, and this checkpoint.

**Architecture boundary:** Core remains independently buildable and testable without a Windows desktop runtime. Domain models and use cases remain assigned to their own later roadmap tasks; this task establishes the project boundary only.

**Verification:** GitHub Actions run [51628500132](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51628500132) completed successfully for commit `64461fbff3c5cfd815d15a4c099febba7bf5d906`. The Windows toolchain check, collector syntax check, packaged WinUI probe, solution restore, formatting verification, and Release build passed. The solution build produced `ShotBinder.Core.dll` and `ShotBinder.App.dll` with **0 warnings and 0 errors**.

**Test limitation:** The CI `dotnet test` step exited successfully, but no test project exists yet and no TRX results were produced. This is not unit-test coverage. No local Windows build is claimed.

**Next:** P1-04 — Create the Infrastructure project after this PR is merged into `feature/v1-development`.


## 2026-12-24 — P1-04: create the Infrastructure project

**Task ID completed:** P1-04.

**Changed:**
- Added `src/ShotBinder.Infrastructure/ShotBinder.Infrastructure.csproj` as an SDK-style C# class library targeting `net10.0-windows10.0.26100.0`, with minimum Windows platform version `10.0.17763.0`.
- Enabled nullable reference types and implicit usings; set the root namespace and assembly name to `ShotBinder.Infrastructure`.
- Added a project reference from Infrastructure to `ShotBinder.Core`. Core does not reference Infrastructure.
- Added Infrastructure to `ShotBinder.sln` with Debug and Release / Any CPU solution configurations.
- Added no NuGet dependencies. WinUI and Windows App SDK remain confined to the App project; native/Windows packages will be added only when a concrete adapter task requires them.

**Verification:** PR [#5](https://github.com/armanpreet-singh/ShotBinder/pull/5) merged into `feature/v1-development` at `ad9bc7f144f070340e1cce30c64358ff37e9dbdf`. Windows Actions run [51629860406](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51629860406) completed successfully for final PR head `51e2697032b76febd5ea2fe99685c3cadf1dbbe0`. The Windows toolchain check, collector syntax check, packaged WinUI probe, solution restore, formatting verification, Release build, and test command all passed. At that time no unit-test project existed and no TRX test results were produced; the successful test command is not unit-test coverage. No local Windows build is claimed.

**Next:** P1-05 — Create the unit-test project.

## 2026-12-24 — P1-05: create the unit-test project

**Task ID completed:** P1-05. PR [#6](https://github.com/armanpreet-singh/ShotBinder/pull/6) merged into `feature/v1-development` at `d287fd490269de2280f592ddf239969d654c90c3` on 2026-12-24.

**Changed:**
- Added `tests/ShotBinder.Core.Tests/ShotBinder.Core.Tests.csproj`, a non-packable `net10.0` test project with nullable reference types and implicit usings enabled.
- Added a project reference to `ShotBinder.Core` only. The test project has no reference to App or Infrastructure.
- Selected xUnit.net v3 with `xunit.v3.mtp-off` 4.0.4, `xunit.runner.visualstudio` 4.0.2, and `Microsoft.NET.Test.Sdk` 18.13.0. The `mtp-off` variant disables Microsoft Testing Platform for this test project and retains the existing VSTest `dotnet test` and TRX workflow.
- Added architecture tests asserting that Core targets platform-neutral .NET 10 and has no direct references to App, Infrastructure, WinUI, Windows App SDK, or Windows API assemblies.
- Added the test project and Debug/Release configurations to `ShotBinder.sln`.
- Updated README, architecture, testing, setup, roadmap, changelog, and this checkpoint. P1-04 was marked complete based on its merged PR and passing CI.

**Verification:** Windows Actions run [51631976419](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51631976419) passed for commit `166b317ac3c3a34011c13d69485906bd7979a644`. Toolchain verification, packaged WinUI probe, dependency restore, formatting, Release build, the test step, and the TRX summary step all passed. Test output: **2 passed, 0 failed, 0 skipped**. The strengthened summary step also rejects absent TRX files or zero discovered tests. No local .NET build or test run is claimed.

**Scope note:** Core does not yet contain product domain models or use cases. The initial tests protect architecture and target-framework boundaries; behavioral unit tests will be added with the relevant domain/use-case tasks rather than testing placeholder behavior.

**Next:** P1-05 is complete and merged. P1-06 follows after this documentation closeout is merged.


## 2026-12-24 — P1-05 CI correction: align xUnit runner with .NET 10

**Observed failure:** Windows Actions run [51631191425](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51631191425) passed the toolchain check, packaged WinUI probe, dependency restore, formatting verification, and Release build (0 warnings, 0 errors). The test step failed before discovery with the Microsoft.Testing.Platform v2 diagnostic: VSTest target is no longer supported by MTP on .NET 10 SDK and later unless the new `dotnet test` experience is selected.

**Root cause:** The default `xunit.v3` 4.0.4 package includes Microsoft Testing Platform v2 support, while ShotBinder's pinned .NET 10 workflow explicitly uses the VSTest-style `dotnet test --logger trx` command and its existing TRX parser. The runner configuration was inconsistent; the two architecture tests themselves compiled successfully.

**Correction:** Switch to the official `xunit.v3.mtp-off` 4.0.4 package variant, retaining `xunit.runner.visualstudio` and `Microsoft.NET.Test.Sdk`. This explicitly disables MTP for the test project while preserving xUnit.net v3 and the solution's current VSTest/TRX workflow. Strengthen the CI summary so missing TRX output or zero discovered tests fails instead of producing a false-green summary.

**Verification:** Corrected on the P1-05 task branch. Windows Actions run [51631976419](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51631976419) passed with 2 discovered tests, 2 passed, 0 failed, 0 skipped, and successful TRX summary validation. No local build or test run is claimed.


## 2026-12-24 — P1-06: set nullable reference types

**Task ID completed:** P1-06. PR [#8](https://github.com/armanpreet-singh/ShotBinder/pull/8) is open and awaits user merge.

**Changed:**
- Added root `Directory.Build.props` with `<Nullable>enable</Nullable>` in the shared property group. This setting is inherited by all SDK-style projects below the repository root.
- Removed duplicate project-level `Nullable` declarations from `ShotBinder.App`, `ShotBinder.Core`, `ShotBinder.Infrastructure`, and `ShotBinder.Core.Tests`. Nullable analysis is now governed by one repository-wide setting rather than four repeated declarations.
- Left target frameworks, implicit usings, package references, and other compiler/build properties unchanged.
- Updated README, architecture, development setup, roadmap, changelog, and this checkpoint.

**Verification:** Windows Actions run [51634451551](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51634451551) passed for implementation commit `3842cd2e183467e5b193e1f8c10313d66d0333ce`. The Windows toolchain verifier, collector syntax, packaged WinUI probe, solution restore, formatting verification, and Release build all passed. Test output: **2 passed, 0 failed, 0 skipped**. The strengthened TRX summary step also passed. No local build is claimed.

**Next:** P1-07 — Add the main window. PR #8 has since merged; the verified next task is P1-07.


## 2026-12-25 — P1-07: add the main window

**Task status:** Implementation merged. Automated verification is complete; interactive Windows desktop acceptance remains outstanding.

**Implementation:**
- Preserved the ShotBinder title, Mica backdrop, custom title bar, and root content frame.
- Removed unsupported `Window.Width`, `Height`, `MinWidth`, and `MinHeight` XAML attributes.
- Set the initial 1200 × 800 effective-pixel client area through `Window.AppWindow.ResizeClient`.
- Enforced 800 × 600 effective-pixel minimum outer window bounds through stable `OverlappedPresenter.PreferredMinimumWidth` and `PreferredMinimumHeight` properties.
- Converted effective pixels to physical pixels with `XamlRoot.RasterizationScale`. Deferred setup to `RootFrame.Loaded` so `XamlRoot` is attached; reapply minimums when the scale changes.
- No package dependency or native interop was added.

**Failure and correction history:**
- Initial commit `44e9d076e66832ae60d9e4c64a81e3381e348b5e` incorrectly placed `Width`, `Height`, `MinWidth`, and `MinHeight` on the Window XAML element. Windows Actions run #43 failed Release build with four WMC0011 errors, so tests were skipped.
- Correction commit `c0f97480c6a4cded8867306900e35888064e73de` replaced the experimental Window sizing attributes with stable AppWindow/OverlappedPresenter APIs.
- Lifecycle correction commit `85993670ee1725bae769c71c7a90cd3dfffa78b5` deferred DPI setup to `RootFrame.Loaded`.
- PR [#9](https://github.com/armanpreet-singh/ShotBinder/pull/9) merged into `feature/v1-development` at `faa486c18931bdd5279a667c8c09c27bb45ecb4d`.

**Verification:**
- Windows Actions run [51724039263](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51724039263) for corrected head `85993670ee1725bae769c71c7a90cd3dfffa78b5` passed all steps: toolchain, packaged WinUI probe, restore, formatting, Release build, test execution, and TRX summary.
- Release build: **0 warnings, 0 errors**.
- Tests: **2 passed, 0 failed, 0 skipped**.
- The post-merge integration workflow [51724834276](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51724834276) passed for merge commit `faa486c18931bdd5279a667c8c09c27bb45ecb4d`, including Release build (0 warnings, 0 errors) and tests (2 passed, 0 failed, 0 skipped).
- Interactive Windows launch, initial client size, minimum outer bounds, resize, close, and relaunch are not yet validated. CI does not install or interactively launch the MSIX.

**Next:** P1-08 — Add primary navigation. P1-07's code-level dependency is merged and passed CI; keep its manual window acceptance item open until it is exercised on the Windows 11 product-test machine.


## 2026-12-25 — P1-08: add primary navigation

**Task status:** Implementation merged in PR [#10](https://github.com/armanpreet-singh/ShotBinder/pull/10) at `a6d53ca291da4f501c0c2a717488647ce50958a1`. Automated PR-head and post-merge Windows verification passed. Manual navigation acceptance remains outstanding.

**Scope:**
- Add the WinUI `NavigationView` as the persistent primary application navigation.
- Provide Dashboard and Projects in the left menu and use NavigationView's built-in Settings destination.
- Route selection to a content Frame and show a minimal section landing page so each destination is visibly distinct.
- Keep destination landing copy explicit that Projects and Settings workflows arrive in later tasks. Do not imply the product features themselves are implemented by this navigation task.
- Keep the shell in the App project; do not introduce dependencies into Core or Infrastructure.

**Changed on this task branch:**
- Replaced the empty `MainPage` Grid with a left-pane `NavigationView` and content Frame.
- Added Dashboard and Projects navigation items with standard WinUI symbols and the built-in Settings item.
- Added `NavigationPlaceholderPage` and a small `NavigationDestination` record to display route-specific headings and descriptions.
- Navigation selection changes clear the content Frame back stack because this shell does not expose page-level back navigation.
- Added manual smoke tests for default selection, destination changes, Settings selection, keyboard use, and resize behavior.

**Verification:**
- PR [#10](https://github.com/armanpreet-singh/ShotBinder/pull/10) merged into `feature/v1-development`; merge commit: `a6d53ca291da4f501c0c2a717488647ce50958a1`; implementation commit: `f8a105ceffe2af5865c5d375e1b2803e2875dd6d`.
- Windows Actions run [51725303540](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51725303540) passed for the PR head, and post-merge integration run [51726480733](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51726480733) passed for merge commit `a6d53ca291da4f501c0c2a717488647ce50958a1`.
- Toolchain verification, PowerShell validation, packaged WinUI probe, solution discovery, restore, formatting, Release build, test execution, and TRX summary all passed.
- Release build: **0 warnings, 0 errors**.
- Tests: **2 passed, 0 failed, 0 skipped**.
- No WinUI UI-automation test project exists yet; the two automated tests remain Core architecture tests only. Post-merge integration run [51726480733](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51726480733) also passed.
- Local Windows build, MSIX installation, and interactive app launch are not performed in this environment.

**Next:** Complete the Windows 11 smoke test for Dashboard, Projects, Settings, keyboard selection, and resizing. P1-08 remains unchecked until those manual acceptance checks pass.


## 2026-12-25 — P1-09: add basic diagnostics logging

**Task status:** Implementation is merged in PR [#11](https://github.com/armanpreet-singh/ShotBinder/pull/11) at `c70fbb668e6ea27e8565f0410823e4f3f6890e34`. Manual Windows log-file acceptance remains outstanding. The PR source run #52 passed; documentation run #54 and post-merge integration run [#55](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51728738857) also passed.

**Scope and architecture:**
- Use `Microsoft.Extensions.Logging` from the App composition root and keep the file-system provider in Infrastructure.
- Keep Core platform-independent; App references Infrastructure only for the Windows/local diagnostics provider.
- Use the .NET 10 logging package line `10.0.16`, matching the pinned .NET 10 LTS servicing baseline.

**Changed on this task branch:**
- Added `ShotBinderFileLoggerProvider` under `ShotBinder.Infrastructure.Diagnostics`.
- Write UTF-8 log files below the app's Local Application Data directory in `ShotBinder/Logs`, named by UTC date.
- Retain seven days of logs, cap each file at 1 MiB, and cap each UTC day at three files. Entries are appended under a lock; when a file-system error occurs, a Debug diagnostic is emitted and the application is not failed by the logger.
- Configure the App logger factory at Information level. Current call sites record app initialization, launch, window activation/close, and primary navigation changes.
- Do not log clipboard/screenshot payloads, screenshot bytes/content, project content, or other sensitive user data. P1-10 adds a privacy-conscious global exception boundary.
- Added `tests/ShotBinder.Infrastructure.Tests` as a Windows-targeted xUnit project and added it to the solution. Tests cover severity/event/exception formatting, rotation and daily caps, concurrent writes, and retention cleanup.
- No native interop or additional logging framework was added.

**Verification:**
- Windows Actions run [51727523648](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51727523648) passed the packaged WinUI probe, restore, formatting, Release build, both test projects, and TRX summary.
- Release build: **0 warnings, 0 errors**.
- Test discovery/results: `ShotBinder.Core.Tests` **2 passed**, `ShotBinder.Infrastructure.Tests` **4 passed**; **6 passed, 0 failed, 0 skipped** total.
- No local Windows build or test run is claimed.
- Interactive MSIX installation/launch and inspection of the resulting local log file remain manual acceptance items.

**Next:** Perform a Windows 11 manual launch/navigation/log-file check, verifying expected lifecycle/navigation events and absence of clipboard/screenshot or project content. P1-09 remains unchecked until manual acceptance passes.


## 2026-12-25 — P1-10: add a global exception boundary

**Task status:** Implementation is merged in PR [#12](https://github.com/armanpreet-singh/ShotBinder/pull/12) at `94e8832fecf1495110e68fc215698a59c22d149e`. PR-head run [#57](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51729700357) and post-merge integration run [#58](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51730361364) both passed. Manual Windows exception smoke checks remain outstanding. The branch was based on P1-09 merge commit `c70fbb668e6ea27e8565f0410823e4f3f6890e34`.

**Changed on this task branch:**
- Register the WinUI/XAML `Application.UnhandledException`, `AppDomain.CurrentDomain.UnhandledException`, and `TaskScheduler.UnobservedTaskException` callbacks before application XAML initialization.
- Route those callbacks to the existing local logger. Fatal/unhandled UI and AppDomain exceptions use Critical; unobserved task exceptions use Error.
- Preserve default failure behavior: do not mark WinUI exceptions handled and do not call `SetObserved` for unobserved tasks.
- Add `ExceptionDiagnosticFormatter`, which logs exception type names and stack metadata but omits exception messages and `Exception.Data` values to avoid persisting user-provided content.
- Keep the global callback best-effort. If the logger is unavailable or fails, emit a minimal Debug fallback and do not throw while handling another exception.
- Add formatter tests for nested and aggregate exception types and for omission of messages/Data values.
- Move logger-factory disposal to process exit so the normal window-close event and last-chance process diagnostics still use the provider.

**Verification:**
- PR-head Windows Actions run #57 and post-merge run #58 both passed packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), Core tests (2 passed), Infrastructure tests (6 passed), and TRX summary (8 passed, 0 failed, 0 skipped).
- No local Windows build, MSIX installation, or interactive exception smoke test is claimed.
- The manual smoke-test procedure is recorded in `docs/TESTING.md`; fault injection must remain temporary and local to a disposable test build.

**Next:** Complete the disposable Windows exception smoke checks, confirming Critical/Error diagnostics, omission of exception messages/Data, and unchanged default failure behavior. Keep P1-10 unchecked until manual acceptance passes.


## 2026-12-25 — P2-01: add the Project model

**Task status:** Implementation merged in PR [#13](https://github.com/armanpreet-singh/ShotBinder/pull/13) at `f68965cee7f34ff1c4b53671ca56eda0ca167938`. PR-head Windows Actions run [#62](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51731178185) passed. Post-merge integration run [#63](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51733125613) passed formatting, Release build (0 warnings, 0 errors), and all 20 tests (14 Core + 6 Infrastructure, 0 failed, 0 skipped).

**Model contract:**
- Added `ShotBinder.Core.Projects.Project` as a platform-independent Core entity.
- Properties: `Guid Id`, `string Name`, `DateTimeOffset CreatedUtc`, `string RootPath`, and `int SchemaVersion`.
- Properties are read-only after construction.
- Reject an empty Guid, null/empty/whitespace Name or RootPath, a creation timestamp whose UTC offset is not zero, and a non-positive schema version.
- Preserve Name and RootPath exactly as supplied. Do not sanitize display names or normalize filesystem paths in this task; filename sanitization, folder layout, project descriptor, and persistence are later tasks.
- No filesystem access, SQLite package, database schema, or Infrastructure reference is introduced into Core.

**Tests added:**
- Verify construction with complete valid metadata.
- Verify exact Name/RootPath preservation.
- Verify invalid identity, blank metadata, non-UTC offset, and non-positive schema version rejection. Null string cases accept the documented `ArgumentNullException` subtype through `Assert.ThrowsAny<ArgumentException>`.
- Tests are added to the existing platform-neutral `ShotBinder.Core.Tests` project.

**Verification:**
- Windows Actions run #62 passed packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), Core tests (14 passed), Infrastructure tests (6 passed), and TRX summary (20 passed, 0 failed, 0 skipped). Post-merge run #63 also passed formatting, Release build (0 warnings, 0 errors), and all 20 tests (14 Core + 6 Infrastructure, 0 failed, 0 skipped). No local build or test run is claimed.
- P1-10 baseline: PR #12 merged at `94e8832fecf1495110e68fc215698a59c22d149e`; PR-head run #57 and post-merge run #58 both passed. Each recorded 0 warnings, 0 errors and 8 passing tests (2 Core + 6 Infrastructure).

**Next:** No further P2-01 implementation work is planned. PR-head run #62 and post-merge integration run #63 both passed; no manual Windows acceptance is required for this Core-only entity task.


## 2026-12-25 — P2-02: add the Session model

**Task status:** Implementation is on `feature/p2-02-session-model`, based on P2-01 merge commit `f68965cee7f34ff1c4b53671ca56eda0ca167938`. Draft PR [#14](https://github.com/armanpreet-singh/ShotBinder/pull/14) is open; task-specific Windows CI is pending on the final checkpoint head.

**Model contract:**
- Added `ShotBinder.Core.Sessions.Session` as an immutable platform-independent Core entity.
- Fields: `Id`, `ProjectId`, `Name`, `State`, `StartedUtc`, optional `EndedUtc`, and `SortOrder`, matching the planned Session fields in `docs/DATABASE_SCHEMA.md`.
- Added `SessionState` values `Ready`, `Capturing`, `Paused`, and `Completed`. This enum is the state vocabulary only; transition rules and state-dependent behavior remain assigned to P3-08.
- Reject empty session/project IDs, null/empty/whitespace names, undefined state values, start/end timestamps with non-zero UTC offsets, an end timestamp earlier than the start, and negative sort order.
- Preserve the session name as supplied. No filename sanitization, filesystem access, persistence, repository, or Infrastructure dependency is introduced.

**Tests added:**
- Verify valid metadata, Project ownership, state, timestamps, and ordering.
- Verify an open session with no end timestamp and preservation of the supplied name.
- Verify rejection of empty identifiers, blank names, undefined states, non-UTC timestamps, invalid timestamp order, and negative sort order.
- Tests are added to the platform-neutral `ShotBinder.Core.Tests` project.

**Verification:**
- P2-02 Windows CI and PR are pending. No local build or test run is claimed.
- P2-01 baseline: PR #13 merged at `f68965cee7f34ff1c4b53671ca56eda0ca167938`; PR-head Windows run #62 passed formatting, Release build (0 warnings, 0 errors), 14 Core tests and 6 Infrastructure tests (20 passed, 0 failed, 0 skipped). Post-merge integration run #63 passed.

**Next:** Open the P2-02 draft PR, run Windows CI, inspect formatting/Release build/TRX output, and correct any failures before requesting merge.


## 2026-12-25 — P2-02: add the Session model

**Task status:** Merged in PR [#14](https://github.com/armanpreet-singh/ShotBinder/pull/14) at `f642ac7f6a01ab43a7d05b06ddd6e8599d307846`.

**Verification:**
- PR-head Windows Actions run [#65](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51733737943) passed formatting and Release build with **0 warnings, 0 errors**.
- TRX results: `ShotBinder.Core.Tests` **27 passed** and `ShotBinder.Infrastructure.Tests` **6 passed**; **33 passed, 0 failed, 0 skipped** total.
- Post-merge integration run [#66](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51737481036) passed formatting, Release build (0 warnings, 0 errors), Core tests (27 passed), Infrastructure tests (6 passed), and TRX summary (33 passed, 0 failed, 0 skipped).
- No local build, MSIX install, or interactive Windows validation is claimed. P2-02 is Core-only and does not add a manual UI acceptance requirement.

## 2026-12-25 — P2-03: add the CaptureItem model

**Task status:** Merged in PR [#15](https://github.com/armanpreet-singh/ShotBinder/pull/15) at `2db1b12c51ec56185fee2cde51e6b3d91f47a30d`.

**Model contract:**
- Added immutable, platform-independent `ShotBinder.Core.Captures.CaptureItem` with Id, SessionId, Sequence, CapturedUtc, CaptureMethod, RelativePath, ThumbnailPath, Width, Height, ByteSize, MimeType, Hash, and optional SourceAppName.
- Reject empty capture/session IDs, non-positive sequence numbers, capture timestamps with non-zero UTC offsets, blank required metadata strings, non-positive pixel dimensions, and non-positive byte size. A supplied SourceAppName must be nonblank.
- Use a positive one-based sequence convention. Enforcing uniqueness across captures in one session remains a persistence-layer responsibility.
- Preserve all metadata strings as supplied. CaptureMethod stays an opaque string until the capture adapters establish the accepted vocabulary. Hash stays an opaque nonblank string until P6-02 defines the fingerprint algorithm and encoding.
- No path normalization or filesystem existence checks, image decoding, fingerprint calculation, SQLite, repository, or Infrastructure dependency is introduced.

**Tests added:**
- Verify full metadata construction, session ownership, optional source application metadata, and exact metadata-string preservation.
- Verify invalid identifiers, sequence values, timestamp offset, required strings, dimensions, byte size, and optional source application input.
- Tests are added to the platform-neutral `ShotBinder.Core.Tests` project.

**Verification:**
- PR-head Windows Actions run [#68](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51738249479) passed formatting and Release build with **0 warnings, 0 errors**.
- TRX results: `ShotBinder.Core.Tests` **58 passed** and `ShotBinder.Infrastructure.Tests` **6 passed**; **64 passed, 0 failed, 0 skipped** total.
- Post-merge integration run [#69](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51748498396) also passed formatting, Release build (0 warnings, 0 errors), and TRX summary (64 passed, 0 failed, 0 skipped).
- No local build or test run is claimed. P2-03 is Core-only and requires no manual UI acceptance.

**Next:** P2-04 — define and verify the canonical project folder layout.



## 2026-12-25 — P2-04: define the project folder layout

**Task status:** Merged in PR [#16](https://github.com/armanpreet-singh/ShotBinder/pull/16) at `6d18bf32ee0baf709ff3c960288b671e2740575d`.

**Layout decision:**
- Treat `Project.RootPath` as the selected project root; do not automatically nest another folder named after the project display name.
- Put `project.json` at the root and SQLite metadata at `.shotbinder/project.db`.
- Use `.shotbinder/staging/{captures,derived,comparisons,exports}` for temporary writes on the same volume as final assets.
- Store immutable normalized PNG captures at `Originals/<session-id-N>/<capture-id-N>.png`; thumbnails at `Thumbnails/<session-id-N>/<capture-id-N>.<format>`.
- Store processed assets at `Derived/<capture-id-N>/<derived-asset-id-N>.<format>`, comparison outputs in `Comparisons/`, deliverables in `Exports/`, and reserve `Trash/` for P5-10.
- Use stable GUID components instead of user display names for internal path segments. Store project-relative paths with forward slashes. Infrastructure must enforce root containment when resolving paths.
- Keep session metadata in SQLite rather than introducing a `Sessions/` folder. Keep application logs under Local Application Data, outside the project.
- Exclude `.shotbinder` and staging from ordinary handoff content; P10 tasks define exact archive membership.

**Verification:**
- PR-head Windows Actions run [#72](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51749441680) passed toolchain verification, packaged WinUI probe, restore, formatting, Release build (**0 warnings, 0 errors**), Core tests (**58 passed**), Infrastructure tests (**6 passed**), and TRX summary (**64 passed, 0 failed, 0 skipped**).
- No separate post-merge integration run was found for merge commit `6d18bf32ee0baf709ff3c960288b671e2740575d`.
- This is a documentation-only task. It does not create directories, descriptor files, databases, or filesystem code. No local build/test or interactive Windows validation is claimed.

**Next:** P2-05 — sanitize project-derived and file names without changing display names or GUID-based internal path components.

## 2026-12-25 — P2-05: sanitize project and file names

**Task status:** Merged in PR [#17](https://github.com/armanpreet-singh/ShotBinder/pull/17) at `b15fbde3ee5221ef0e1e532613b28a3b9eabf1e4`.

**Implementation:**
- Added `ShotBinder.Core.Files.FileNameSanitizer` as a pure, platform-independent helper that converts a proposed name into one safe Windows filename component.
- Replace Windows-invalid filename characters and U+0000–U+001F control characters with underscores; trim leading ASCII spaces and trailing ASCII spaces/periods; use `Untitled` if no usable component remains.
- Prefix reserved DOS device names, including names with extensions and the superscript COM/LPT forms.
- Treat input as one leaf component rather than parsing or accepting a path. Preserve valid Unicode and leading dots.
- Keep `Project.Name`, `Session.Name`, and `Project.RootPath` unchanged. Sanitized names are not unique identifiers and do not replace the GUID-based canonical paths.
- Do not claim file creation, path containment, uniqueness, or a universal path-length guarantee. The filesystem/storage layer retains those responsibilities.
- Recorded the V1 stack decision in ADR 0003: retain C#/.NET 10 and WinUI 3; a Rust component is benchmark-gated and must be narrowly scoped.

**Tests:**
- Cover blank input, invalid characters, control characters, trimming, dot-only fallback, leading-dot/Unicode preservation, reserved names, path-like input, long components, and unchanged Project display names in Core.

**Verification:**
- PR-head Windows Actions run [#73](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51752023347) passed formatting and packaged WinUI probe, Release build (**0 warnings, 0 errors**), Core tests (**91 passed**), Infrastructure tests (**6 passed**), and TRX summary (**97 passed, 0 failed, 0 skipped**).
- Post-merge integration run [#74](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51753014566) also passed formatting, Release build (**0 warnings, 0 errors**), Core tests (**91 passed**), Infrastructure tests (**6 passed**), and TRX summary (**97 passed, 0 failed, 0 skipped**).
- No local build or test run is claimed.

**Next:** P2-06 — create and load the root project descriptor without persisting the machine-specific RootPath.

## 2026-12-25 — P2-06: create the project descriptor

**Task status:** Complete; PR [#18](https://github.com/armanpreet-singh/ShotBinder/pull/18) merged into `feature/v1-development` at `b94c46fe352c29014a184d143a43ce54f79e4782`.

**Implementation:**
- Added `ShotBinder.Infrastructure.Projects.ProjectDescriptorStore` to create and load the root `project.json`.
- Persist only project ID, display name, UTC creation timestamp, and positive schema version as UTF-8, indented, camel-case JSON. Derive `Project.RootPath` from the directory supplied to loading; do not serialize a machine-specific absolute path.
- Refuse to overwrite an existing descriptor. Remove a newly created partial file if serialization or flushing fails.
- Reject malformed JSON, missing required metadata, and values rejected by the Core `Project` invariants. Unknown JSON properties remain ignored for additive evolution; schema migrations belong to P2-09.
- Do not create the remaining canonical project folders or SQLite database in this task.
- Descriptor writes are intentionally direct/non-atomic; P2-13 owns the shared atomic file writer.

**Tests:** Added Windows Infrastructure coverage for the JSON contract, omission of `RootPath`, round-trip loading, no-overwrite behavior, malformed/incomplete JSON, and invalid project metadata. Async operations pass `TestContext.Current.CancellationToken`.

**CI remediation and verification:**
- PR-head run [#75](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51754332367) stopped at format verification on 12 xUnit1051 diagnostics because cancellation tokens were omitted. The Release build and test steps were skipped, not failed. Corrected the test calls in commit `26798a85cee3c63c7efc2d7299c72373f529bb1c`.
- PR-head run [#76](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51755287338) completed as part of PR validation; the PR was subsequently merged.
- Post-merge Windows Actions run [#79](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51756332434) completed successfully. Toolchain verification, packaged WinUI probe, restore, formatting, Release build, and test job all reported success. The job log confirms a zero-warning/zero-error Release build and 102 passing tests (91 Core + 11 Infrastructure, 0 failed, 0 skipped).
- No local Windows build/test or interactive acceptance is claimed.

**Files:** `src/ShotBinder.Infrastructure/Projects/ProjectDescriptorStore.cs`, `tests/ShotBinder.Infrastructure.Tests/ProjectDescriptorStoreTests.cs`, `docs/PROJECT_DESCRIPTOR.md`, and synchronized project docs.

**Next:** P2-07 — add `Microsoft.Data.Sqlite` to Infrastructure. Keep schema creation (P2-08), schema versioning (P2-09), and repositories (P2-10 through P2-12) in their existing task boundaries.

## 2026-12-25 — P2-07: add SQLite provider dependency

**Task status:** Complete; PR [#19](https://github.com/armanpreet-singh/ShotBinder/pull/19) merged into `feature/v1-development` at `3bfb1f4c1d51ea01f07470e7cde9a8c529ff1ff0`.

**Implementation:**
- Added `Microsoft.Data.Sqlite` version `10.0.16` to `src/ShotBinder.Infrastructure/ShotBinder.Infrastructure.csproj`.
- Selected the .NET 10 package line to match the pinned product SDK baseline and existing `Microsoft.Extensions.Logging.Abstractions` 10.0.16 dependency. No EF Core package or dependency was introduced.
- Kept SQLite out of `ShotBinder.Core`; no schema, migrations, connection factory, repositories, or SQLite persistence code was included in P2-07.

**Verification:**
- PR-head Windows Actions run [#81](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51758648651) passed toolchain verification, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 102 tests (91 Core + 11 Infrastructure, 0 failed, 0 skipped).
- Post-merge Windows Actions run [#82](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51759148912) also passed those checks and all 102 tests (91 Core + 11 Infrastructure, 0 failed, 0 skipped).
- No local Windows build/test is claimed.

**Next:** P2-08 — create the initial SQLite schema. Schema versioning remains P2-09; repositories remain P2-10 through P2-12.

## 2026-12-25 — P2-08: create the initial SQLite schema

**Task status:** Complete; PR [#20](https://github.com/armanpreet-singh/ShotBinder/pull/20) merged into `feature/v1-development` at `ccb9c04019886485506f287b699e44328a95e13b`.

**Implementation:**
- Added `ShotBinder.Infrastructure.Storage.ProjectDatabaseInitializer`. It requires an already-open `SqliteConnection`, enables and verifies foreign-key enforcement on that connection, and executes schema DDL inside one transaction. It does not create the project folder or database file.
- Added the initial `Projects`, `Sessions`, `Captures`, `DerivedAssets`, `Comparisons`, and `ExportRecords` tables, plus indexes for session ordering, derived assets by capture, comparisons by either capture, and export creation time.
- Added primary/foreign keys, non-empty metadata checks, positive dimensions/byte sizes/schema version, non-negative session ordering, the defined SessionState vocabulary, and unique capture sequence per session. Foreign keys use RESTRICT rather than cascading deletion.
- Kept `Projects.RootPath` out of SQLite because the project root is derived from the selected directory; `Projects.SchemaVersion` remains project metadata and is not the SQLite DDL version.

**Tests:** `ProjectDatabaseInitializerTests` verifies all six tables, Project row columns/root-path omission, foreign-key activation, idempotent initialization, session/capture relationships, per-session sequence uniqueness, restricted deletion, and the open-connection precondition.

**Verification:**
- PR-head Windows Actions run [#84](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51759850678) passed toolchain verification, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 106 tests (91 Core + 15 Infrastructure, 0 failed, 0 skipped).
- Post-merge integration run [#85](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51760184012) also passed toolchain verification, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 106 tests (91 Core + 15 Infrastructure, 0 failed, 0 skipped).
- No local Windows build/test is claimed.

**Next:** P2-09 — add SQLite DDL schema versioning. Keep this distinct from the project metadata `SchemaVersion` field.

## 2026-12-25 — P2-09: add SQLite schema versioning

**Task status:** Complete; PR [#21](https://github.com/armanpreet-singh/ShotBinder/pull/21) merged into `feature/v1-development` at `60a5c57f8055cf3bb84bcf3808bf4d3115da93e6`.

**Implementation:**
- Added `ShotBinder.Infrastructure.Storage.ProjectDatabaseSchemaVersionManager`, using SQLite's native `PRAGMA user_version` as the database DDL version.
- Defined current baseline schema version 1. Version 0 represents the unversioned P2-08 baseline. `EnsureCurrentVersionAsync` verifies that all six baseline tables exist before it records version 1.
- Records the version stamp inside a transaction and re-reads the version after acquiring the transaction. The call is idempotent for already-versioned databases.
- Rejects an incomplete version-0 schema without changing its version, and rejects a database reporting a version newer than the application supports. It never silently downgrades a database.
- Kept SQLite DDL versioning separate from the project metadata `SchemaVersion` field in `project.json` and the Projects table. The required call order is: open connection, call `ProjectDatabaseInitializer.InitializeAsync`, then call `ProjectDatabaseSchemaVersionManager.EnsureCurrentVersionAsync`.
- Future DDL changes must add explicit sequential migration code and tests before incrementing `CurrentVersion`. This task does not add a migration-history table, repositories, or schema changes beyond stamping the P2-08 baseline.

**Tests added:** `ProjectDatabaseSchemaVersionManagerTests` covers initial version stamping, idempotence, refusal to version an empty database, refusal to version an incomplete baseline, rejection of a newer version without modifying it, and the open-connection precondition.

**Verification:**
- PR-head Windows Actions run [#89](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51760920135) passed toolchain verification, packaged WinUI probe, restore, format verification, Release build (0 warnings, 0 errors), and 113 tests (91 Core + 22 Infrastructure, 0 failed, 0 skipped).
- Post-merge integration run [#90](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51761408800) also passed toolchain verification, packaged WinUI probe, restore, format verification, Release build (0 warnings, 0 errors), and 113 tests (91 Core + 22 Infrastructure, 0 failed, 0 skipped).
- No local Windows build/test is claimed.

**Next:** P2-10 — add the project repository.

## 2026-12-25 — P2-10: add the project repository

**Task status:** Complete; PR [#22](https://github.com/armanpreet-singh/ShotBinder/pull/22) merged into `feature/v1-development` at `dc9f78e20891ad7c0bf48be3af01ef97cbe4c853`.

**Implementation:**
- Added `ShotBinder.Infrastructure.Storage.ProjectRepository` with parameterized create, lookup-by-ID, update, and delete operations for the per-project `Projects` table.
- Kept `RootPath` out of SQLite and rehydrated it from the root directory supplied to the repository. Create and update reject a Project with a different root directory.
- Serialized IDs using canonical Guid `N` strings and UTC timestamps using invariant ISO-8601 round-trip text. Invalid stored metadata is surfaced as `InvalidDataException`.
- The repository uses, but does not own or dispose, the caller's open SQLite connection. It does not create directories/database files or initialize/version the schema. Delete behavior is governed by the schema's `ON DELETE RESTRICT` foreign key.

**Tests added:** `ProjectRepositoryTests` covers metadata round-trip and RootPath omission, duplicate-create protection, missing lookups, empty IDs, update behavior, delete behavior, foreign-key delete restrictions, root-directory binding, and the open-connection precondition.

**Verification:**
- PR-head Windows Actions run [#92](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51762665575) passed toolchain verification, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 122 tests (91 Core + 31 Infrastructure, 0 failed, 0 skipped).
- Post-merge integration run [#93](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51763293057) also passed toolchain verification, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 122 tests (91 Core + 31 Infrastructure, 0 failed, 0 skipped).
- No local Windows build/test is claimed.

**Next:** P2-11 — add the session repository.

## 2026-12-25 — P2-11: add the session repository

**Status:** Complete. PR [#23](https://github.com/armanpreet-singh/ShotBinder/pull/23) merged at `0f1206a1b4efcbfb4bb7e7599c5cac478ae98ae7`.

- Added `ShotBinder.Infrastructure.Storage.SessionRepository` with parameterized create, lookup by ID, list by Project ID, update, and delete operations over the existing `Sessions` table.
- Stored Session and Project identifiers as canonical Guid `N` strings, SessionState using the defined enum names, and UTC timestamps as invariant ISO-8601 round-trip text. Lists are ordered by SortOrder, StartedUtc, then ID.
- Preserved caller ownership of the open SQLite connection and retained the schema's foreign-key restriction against deleting sessions that still have captures.
- Kept lifecycle transitions out of the repository; P3-08 owns the session state machine.

**Tests added:** `SessionRepositoryTests` covers full metadata round-trip, nullable EndedUtc, duplicate-create protection, missing-project FK rejection, missing lookup, project-scoped deterministic listing, empty lists, updates, deletes, capture FK restrictions, invalid stored state, empty identifiers, and the open-connection precondition.

**Verification:** PR-head Windows Actions run [#95](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51764319522) and post-merge run [#96](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51765195100) both passed the toolchain checks, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 135 tests (91 Core + 44 Infrastructure, 0 failed, 0 skipped).

**Next:** P2-12 — add the capture repository.

## 2026-12-25 — P2-12: add the capture repository

**Status:** Complete. PR [#24](https://github.com/armanpreet-singh/ShotBinder/pull/24) merged at `2bedc603249a93bb5a2ccd2f26dde18caa03d4ae`.

- Added `ShotBinder.Infrastructure.Storage.CaptureRepository` with parameterized create, lookup by capture ID, list by Session ID, update, and delete operations over the existing `Captures` table.
- Stored Capture and Session identifiers as canonical Guid `N` strings; capture timestamps use invariant ISO-8601 round-trip UTC text; optional SourceAppName is persisted as SQL NULL when absent.
- Lists are ordered by Sequence, CapturedUtc, and ID. The existing schema's `UNIQUE (SessionId, Sequence)` constraint enforces sequence uniqueness within a session.
- Preserved the caller-owned open SQLite connection. The repository does not create files, initialize/version the schema, access image files, normalize paths, or calculate image metadata. Deletion respects DerivedAssets and Comparisons foreign-key restrictions.

**Tests added:** `CaptureRepositoryTests` covers metadata round-trip, nullable source application name, duplicate identifiers, missing-session FK rejection, missing lookup, session-scoped sequence ordering, empty lists, per-session sequence uniqueness, update/delete behavior, DerivedAssets and Comparisons FK restrictions, invalid identifiers, invalid persisted timestamps, and the open-connection precondition.

**Verification:** PR-head run [#97](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51765676919), final-head run [#98](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51766020266), and post-merge integration run [#99](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51766445297) passed toolchain checks, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 150 tests (91 Core + 59 Infrastructure, 0 failed, 0 skipped).

**Next:** P2-13 — add the reusable atomic file writer.

## 2026-12-25 — P2-13: add an atomic file writer

**Status:** Complete. PR [#25](https://github.com/armanpreet-singh/ShotBinder/pull/25) merged at `4fedaa799c0fea55b97b2fcf1f3531d0d71e4779`.

- Added `ShotBinder.Infrastructure.Storage.AtomicFileWriter`, bound to a selected project root. It accepts a project-relative destination and a content-writing callback.
- Writes each operation to a unique temporary file below `.shotbinder/staging/` (or a caller-selected subdirectory beneath it), flushes the completed file, and commits it with a same-volume rename. It never streams partial content directly into the final destination.
- Rejects rooted paths, traversal segments, paths outside the project root, staging destinations, and staging directories outside the canonical staging tree.
- Preserves the existing destination by default. Replacing an existing destination requires explicit `overwriteExisting: true`.
- Honors cancellation during content generation and flush; once the synchronous commit rename begins, it completes without cancellation. Failed/cancelled writes clean up their temporary file while preserving the original destination.
- Updated `ProjectDescriptorStore.CreateAsync` to use the shared writer without changing create-new semantics. Descriptor serialization now commits atomically and creates the required `.shotbinder/staging/` directory when writing a new descriptor.

**Tests added:** `AtomicFileWriterTests` covers project-relative writes, custom staging subdirectories, default no-overwrite behavior, explicit replacement, destination preservation and temp cleanup after writer failure, cleanup for new-file failure and cancellation, rooted/traversal path rejection, staging path restrictions, and concurrent create-only writes.

**Verification:** PR-head Windows run [#101](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51767538972), final-head run [#102](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51767880628), and post-merge run [#103](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51780975128) passed toolchain checks, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 164 tests (91 Core + 73 Infrastructure, 0 failed, 0 skipped). The first PR run #100 stopped at formatting before build/tests; run #101 passed after formatting and test-analyzer fixes. No manual Windows desktop acceptance is claimed.

**Next:** P2-14 — add storage repository integration tests.

## 2026-12-25 — P2-14: add storage repository tests

**Status:** Complete. PR [#26](https://github.com/armanpreet-singh/ShotBinder/pull/26) merged at `e6668b3a8db74aacf10866078b864d548fd4f4ec`.

- Added `ProjectStorageIntegrationTests` using real temporary project directories and on-disk SQLite databases at the canonical `.shotbinder/project.db` path.
- Exercised the joined project-storage workflow: create and load `project.json`, initialize and version the SQLite database, persist Project and Session rows, write an original capture below its canonical project-relative path with `AtomicFileWriter`, and persist CaptureItem metadata only after the file commit.
- Added a close/reopen test that opens the project again and verifies descriptor, Project, Session, Capture metadata, schema version, original bytes, and staging cleanup.
- Added a failed-replacement test that proves a write callback failure leaves the committed original bytes and associated database metadata intact and removes temporary staging content.
- Added a two-project isolation test proving that separate project roots and SQLite databases do not expose each other's Session/Capture rows or original files.
- Kept recovery scanning, interrupted-operation reconciliation, orphan cleanup, and missing-file policy in P11-01 through P11-03. These tests verify completed operations and failure cleanup only; they do not claim crash recovery.

**Tests added:** Three end-to-end Infrastructure tests in `ProjectStorageIntegrationTests`.

**CI diagnosis and correction:** Initial Windows run [#104](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51781463376) passed the Windows toolchain, packaged WinUI probe, restore, formatting, and Release build, but all three new tests failed during temporary-directory cleanup because SQLite connection pooling retained `project.db` file handles after connection disposal. Set `Pooling = false` in the integration-test connection-string helper. This is test-only isolation and ensures the close/reopen tests release the on-disk database handle before deleting the temporary project root; no production storage behavior changed.

**Verification:** Final-head Windows run [#106](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51782418635) and post-merge Windows run [#107](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51782948197) passed the Windows toolchain checks, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and all 167 tests (91 Core + 76 Infrastructure, 0 failed, 0 skipped).

**Next:** P3-01 — build the Dashboard empty state.


## 2026-12-25 — P3-01: build the Dashboard empty state

**Status:** Merged in PR [#27](https://github.com/armanpreet-singh/ShotBinder/pull/27) at `6423f7c90ad1d0473a4688fdc2d18309fd5e2a60`; manual Dashboard acceptance remains outstanding.

- Added `DashboardPage.xaml` and its code-behind as a dedicated first-run Dashboard view.
- The view presents a page heading and a centered, theme-aware empty-state card explaining that projects and recent capture activity will appear after a project is created.
- Updated `MainPage.NavigateTo` so the default Dashboard destination loads `DashboardPage`; Projects and Settings continue to use their existing navigation placeholders.
- Kept the layout responsive with a ScrollViewer, bounded content width, theme brushes, and centered card content.
- Did not add project creation, project enumeration, recent-activity data access, or a nonfunctional CTA. Those capabilities remain assigned to P3-02 and P3-03.

**CI diagnosis and correction:** Initial Windows run [#108](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51783512659) passed toolchain checks, packaged WinUI probe, restore, and formatting, then failed the Release build because WinUI `SymbolIcon` does not expose a `FontSize` property. The test step was skipped after the build failure. Replaced the unsupported property with a fixed-size `Viewbox` around the `SymbolIcon`.

**Verification:** Final-head run [#110](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51784257344) and post-merge run [#111](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51784689734) passed toolchain checks, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and all 167 tests (91 Core + 76 Infrastructure, 0 failed, 0 skipped). Interactive layout, keyboard, theme, and resize acceptance remains a Windows manual smoke test.

**Next:** P3-02 — add the Create Project dialog.



## 2026-12-25 — P3-02: add the Create Project dialog

**Status:** Merged in PR [#28](https://github.com/armanpreet-singh/ShotBinder/pull/28) at `3479f340df6129b61ca000ed2e303f42d0bf1ad7`. Manual Windows dialog acceptance remains outstanding.

- Added the Dashboard "Create project" action and a modal `CreateProjectDialog` with project-name input, folder picker, progress feedback, validation, and user-facing error messages.
- The selected directory is used as the actual Project.RootPath. The implementation does not append a name-derived child directory or sanitize the display name.
- Added `ProjectCreationService` to Infrastructure. It preserves the project display name exactly as supplied, creates the root `project.json` using `ProjectDescriptorStore`, exclusively creates `.shotbinder/project.db`, initializes the six-table SQLite schema, records the SQLite DDL version, and inserts the Project row.
- Existing descriptors, databases, and SQLite sidecar files are refused rather than overwritten. Failed creation attempts perform best-effort cleanup of only metadata created by the current attempt.
- The initial project metadata schema version is 1. Project root paths remain absent from `project.json` and the Projects table. Final asset directories are not created by this task.
- The Dashboard reports project creation; device-local catalog registration and the Projects list are added in P3-03. Opening remains P3-04.

**Tests added:** Five Infrastructure tests cover descriptor/database/Project row creation at the selected root, exact display-name preservation, schema-version initialization, no-overwrite behavior for existing metadata, blank-name validation, and concurrent creation attempts.

**Verification:** Final PR-head run [#113](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51785949160) and post-merge run [#114](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51786286953) passed Windows toolchain checks, packaged WinUI probe, restore, formatting, Release build, and 172 tests (91 Core + 81 Infrastructure, 0 failed, 0 skipped). The final-head build emitted one duplicate-using compiler warning in the new test file; the redundant directive is removed on the P3-03 branch. Folder-picker, validation, cancellation, existing-project refusal, successful creation, and access-denied UI acceptance remain manual Windows checks.

**Next:** P3-03 — show the project list.


## 2026-12-25 — P3-03: show the project list

**Follow-up documentation PR:** PR [#30](https://github.com/armanpreet-singh/ShotBinder/pull/30) merged at `02407c0527f7f5deec3a8c98baa5d398f0ed12b3`. It synchronized the successful Windows run #115 evidence into the integration branch and clarified that the Projects catalog records projects created through ShotBinder; it did not introduce project import.


**Status:** Implementation merged in PR [#29](https://github.com/armanpreet-singh/ShotBinder/pull/29) at `6b812feb7ce33d043b004d61902223be000aaa6d`. Automated Windows validation passed; interactive Projects-page acceptance remains outstanding.

- Added `RecentProjectStore`, which persists project IDs and canonical root paths in `%LOCALAPPDATA%/ShotBinder/recent-projects.json`, outside project roots. Writes use a flushed temporary file and same-directory replacement.
- The catalog is a list of known projects, not a drive scanner. Each entry is revalidated against the root `project.json`; missing, inaccessible, malformed, or replaced roots are omitted from the current results while their catalog references are retained.
- Dashboard registers a newly created project after its descriptor and database are successfully committed. A catalog-write failure does not roll back or misreport the already-created project; the Dashboard displays a clear warning message.
- Replaced the Projects navigation placeholder with `ProjectsPage`, which displays available projects newest-first with their display name, creation time, and root path, plus loading, empty, refresh, and safe error states.
- Project selection/opening, recent activity, and project/session operations remain outside this task; opening is P3-04.

**Tests added:** Six Infrastructure catalog tests cover persistence across store instances, newest-first ordering and deduplication, stale/replaced root handling, descriptor identity validation, malformed-catalog refusal without overwrite, and skipping a malformed project descriptor while retaining its catalog reference. A follow-up aggregate-count test was added in PR #31 after review found the first Projects page did not display the session/capture totals required by the handoff. Removed a duplicate using directive in the P3-02 test file to clear its compiler warning.

**Verification:** Baseline PR-head run [#115](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51787872360), post-merge integration run [#116](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51788160782), and final task-branch validation [#117](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51788447859) passed 178 tests before the count correction. The P3-03 follow-up in PR #31 then passed Windows run [#122](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51790235099) with packaged WinUI probe, restore, formatting, Release builds (0 warnings, 0 errors), and 185 tests (91 Core + 94 Infrastructure, 0 failed, 0 skipped). Manual Projects page selection, displayed counts, refresh, persistence-after-restart, unavailable-folder, replaced-project, and catalog-error checks remain required.

**Next:** P3-04 — open a project.



## 2026-12-25 — P3-04: open a project

**Status:** Merged in PR [#31](https://github.com/armanpreet-singh/ShotBinder/pull/31) at `2cdeb03529375253b634f99bf1ed9b8be284672d`. The PR incorporated PR #30's integration commit and resolved conflicts through merge commit `4e7d63d94e5ddec9d49d873c4f23ec9c149d8793`. Post-merge Windows run [#127](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51792369026) passed. Manual WinUI acceptance remains outstanding.

- Added `ProjectOpeningService` to Infrastructure. It reloads the selected root's `project.json`, verifies that the descriptor still matches the selected project identity, confirms `.shotbinder/project.db` exists, opens the SQLite connection in read-only mode, checks the exact supported SQLite `user_version`, validates the Projects row against the descriptor, and loads sessions through `SessionRepository`.
- Opening does not initialize tables, run migrations, or write to the project database. A missing database, stale descriptor identity, missing Project row, mismatched stored metadata, or unsupported/unversioned database schema is rejected with a recoverable error.
- Added `ProjectDetailPage`, showing project name/root and the stored sessions in deterministic repository order, with loading, empty, error, and back-to-projects states.
- Updated the Projects list to display session/capture totals using two read-only aggregate queries. Counts are read from SQLite metadata only; original image files and thumbnails are not opened. If a project's database is unavailable or invalid, its descriptor-backed row remains visible with an unavailable-count message so the user can select it and see the detailed open error.
- Made project rows actionable and navigate to the detail page. Returning through the Back button or primary navigation returns to Projects; after a successful open, the device-local recent-project catalog is refreshed best-effort.
- Kept project database access read-only for this task. Recent-project catalog recency is device-local state outside the project root; catalog-write failure does not invalidate an otherwise successful open.

**Tests added:** Seven Infrastructure tests cover ordered session loading, read-only aggregate session/capture counts, stale selected descriptor rejection, database Project-row mismatch, unsupported schema refusal without migration, missing database, and an unversioned database.

**Files added:** `src/ShotBinder.Infrastructure/Projects/ProjectOpeningService.cs`; `src/ShotBinder.App/ProjectDetailPage.xaml`; `src/ShotBinder.App/ProjectDetailPage.xaml.cs`; `tests/ShotBinder.Infrastructure.Tests/ProjectOpeningServiceTests.cs`.

**Files modified:** `src/ShotBinder.App/ProjectsPage.xaml`; `src/ShotBinder.App/ProjectsPage.xaml.cs`; `src/ShotBinder.App/App.xaml.cs`; `src/ShotBinder.App/MainPage.xaml.cs`; `src/ShotBinder.App/ShotBinder.App.csproj`; `src/ShotBinder.App/Package.appxmanifest`; `src/ShotBinder.Infrastructure/Projects/RecentProjectStore.cs`; roadmap, changelog, architecture, testing guidance, and this checkpoint.

**Verification:** Windows run [#122](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51790235099) completed successfully against PR head `4b8a9e3e62115a0542307ea0e9ba9393b375d593`. The packaged WinUI deployment probe, dependency restore, formatting verification, Release builds, and test suite all passed. Build output reported 0 warnings and 0 errors; tests reported 91 Core + 94 Infrastructure = 185 passed, 0 failed, 0 skipped. The workflow tested the P3-03 count correction, P3-04 opening flow, and explicit `ShotBinder.exe` assembly/manifest mapping. The packaged probe is not an interactive app launch.

**Manual Windows acceptance required:** Open a project from the Projects list; verify the correct name/root and sessions; verify empty-session state; return to Projects through Back and primary navigation; verify unavailable folder/database, corrupt database, and unsupported schema errors are readable; confirm the project database is not modified or migrated by opening.

**Next:** Complete manual Windows acceptance for P3-03 and P3-04; P3-05 implementation and CI are merged, but manual rename acceptance remains outstanding.



## 2026-12-25 — P3-05: rename a project

**Status:** Merged in PR [#32](https://github.com/armanpreet-singh/ShotBinder/pull/32) at `9d8693eeb38d50ade3a1ce34206472f18d898ac7`. PR-head Windows run #128 passed 194 tests; post-merge Windows run [#131](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51793638483) passed. Manual WinUI acceptance remains outstanding.

- Added a **Rename project** action to the project detail page. The dialog opens with the existing display name and offers Rename and Cancel actions. Blank/whitespace-only input is rejected before persistence.
- Added `ProjectRenameService`. It reloads the selected root `project.json`, verifies the selected identity, confirms the existing `.shotbinder/project.db` exists, opens that database in read-write mode without create semantics, verifies the supported SQLite `PRAGMA user_version`, and verifies the Projects row matches the descriptor.
- A rename changes only the display name. It preserves Project ID, creation timestamp, metadata schema version, and root path. It does not rename/move the project folder or alter session/capture rows or original screenshot files. The supplied nonblank display name is persisted exactly as entered.
- Added transaction-aware `ProjectRepository.UpdateAsync` support. The Projects row is updated inside a SQLite transaction and the root descriptor is replaced through `AtomicFileWriter`. If descriptor replacement fails before commit, the database transaction is rolled back. If the descriptor was replaced but transaction commit fails, the service attempts to restore the prior descriptor; an incomplete rollback/compensation is reported as an aggregate failure requiring metadata verification. This is not a crash-proof cross-resource transaction.
- Extended `ProjectDescriptorStore.UpdateAsync` with stale-descriptor and immutable-identity checks; the existing create-new descriptor path is unchanged.
- Same-name rename is a no-op after descriptor and database validation.

**Tests added:** Nine Infrastructure tests cover successful rename and subsequent reopen, preservation of immutable identity fields, exact preservation of supplied display names, blank-name rejection without mutation, stale selection rejection, database/descriptor mismatch rejection, missing database refusal without recreation, unsupported schema refusal without changing metadata, same-name no-op, and database rollback when the atomic descriptor replacement cannot start.

**Files added:** `src/ShotBinder.Infrastructure/Projects/ProjectRenameService.cs`; `tests/ShotBinder.Infrastructure.Tests/ProjectRenameServiceTests.cs`.

**Files modified:** `src/ShotBinder.Infrastructure/Projects/ProjectDescriptorStore.cs`; `src/ShotBinder.Infrastructure/Storage/ProjectRepository.cs`; `src/ShotBinder.App/ProjectDetailPage.xaml`; `src/ShotBinder.App/ProjectDetailPage.xaml.cs`; `src/ShotBinder.App/App.xaml.cs`.

**Verification:** PR-head Windows Actions run [#128](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51792799599) passed the Windows toolchain checks, packaged WinUI deployment probe, dependency restore, `dotnet format --verify-no-changes`, Release build (0 warnings, 0 errors), and 194 tests (91 Core + 103 Infrastructure, 0 failed, 0 skipped). The probe verifies packaged build capability, not interactive app launch. The PR is still a draft and has not been merged.

**Manual Windows acceptance required:** Open a project from Projects and activate Rename project. Verify the dialog is prefilled, keyboard editing works, and Cancel leaves the name unchanged. Save a valid name containing punctuation and leading/trailing spaces; verify exact display-name preservation on the detail page and Projects list. Restart ShotBinder and confirm the name persists. Reject whitespace-only names with readable validation. Using disposable project copies, verify stale descriptor, mismatched database row, missing database, unsupported schema, and write failure produce recoverable errors without partially changing metadata. Compare the descriptor and database before/after to verify matching names and unchanged ID, root, creation timestamp, schema version, sessions, captures, and original screenshot files.

**Next:** Complete manual Windows acceptance for P3-03 through P3-05, then complete P3-06 manual deletion acceptance before checking off the relevant tasks. The next feature task is P3-07 — Add Create Session dialog.



## 2026-12-25 — P3-06: add project deletion confirmation

- Implemented and merged in PR [#33](https://github.com/armanpreet-singh/ShotBinder/pull/33) at 3560f4fdfadb57de362181b1a3d8b04c3e2a8565.
- ProjectDeletionService validates the descriptor, existing SQLite database, supported DDL version, and matching Projects row before moving the complete root through the Windows shell Recycle Bin. It rejects volume roots and root reparse points and does not permanently delete project files.
- The recent-project catalog reference is retained while the root is unavailable, allowing restore to reintroduce the same project. The detail back stack is cleared after deletion; conflicting project operations are disabled.
- Eight deletion-service tests plus a catalog restore test cover validation, reversible move behavior, failure, and cancellation.
- PR-head run #135 and post-merge run [#51804473684](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51804473684) passed. Post-merge run #51804473684 passed 91 Core + 112 Infrastructure = 203 tests, 0 failed, 0 skipped. Manual Windows acceptance remains outstanding.

## 2026-12-25 — P3-07: add Create Session dialog

**Status:** Merged in PR [#34](https://github.com/armanpreet-singh/ShotBinder/pull/34) at `b7fbe209e09d38fbbadee8ebc6d852dc5b3cf266`. Final-head Windows run [#51806440989](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51806440989) passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 214 tests (91 Core + 123 Infrastructure, 0 failed, 0 skipped). Post-merge run [#51807044274](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51807044274) passed. Manual Windows acceptance remains outstanding.

- Added a Create session action to the opened project detail page. It is enabled only after the selected project has opened successfully and remains disabled while another project action runs.
- Added a WinUI ContentDialog that focuses the session name field, keeps the dialog open when the name is empty or whitespace-only, and supports Cancel without writing session metadata.
- Added SessionCreationService. It reloads root project.json, validates the selected identity against the descriptor, verifies that .shotbinder/project.db already exists, opens it read-write without create semantics, checks the exact supported SQLite PRAGMA user_version, and confirms the database Projects row matches the descriptor.
- The service creates a Session with a stable ID, validated owning Project ID, exact supplied nonblank display name, UTC start timestamp, null end timestamp, and initial Ready state. The next project-scoped SortOrder is calculated and the session inserted inside one SQLite transaction. Invalid or exhausted sort-order values are rejected.
- Extended SessionRepository.CreateAsync with a caller-owned transaction overload. The original overload remains source-compatible.
- Session creation does not create a Sessions, Originals, or Thumbnails directory. Session metadata stays in SQLite; capture asset directories belong to later capture-storage tasks. Lifecycle transition logic remains P3-08.
- Added SessionCreationServiceTests for successful first-session persistence, exact name preservation, sequential project-scoped ordering, null/empty/whitespace rejection, stale selection, descriptor/database mismatch, missing database refusal without recreation, unsupported schema refusal without mutation, sort-order overflow, and cancellation before database access.

**Files added:** src/ShotBinder.Infrastructure/Projects/SessionCreationService.cs; tests/ShotBinder.Infrastructure.Tests/SessionCreationServiceTests.cs.

**Files modified:** src/ShotBinder.App/ProjectDetailPage.xaml; src/ShotBinder.App/ProjectDetailPage.xaml.cs; src/ShotBinder.App/App.xaml.cs; src/ShotBinder.Infrastructure/Storage/SessionRepository.cs; roadmap, changelog, architecture, testing guidance, and this checkpoint.

**Automated verification:** Windows PR run [#51806011467](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51806011467) passed the packaged WinUI deployment probe, dependency restore, formatting verification, Release build (0 warnings, 0 errors), and complete test suites: 91 Core + 123 Infrastructure = 214 passed, 0 failed, 0 skipped. The packaged probe does not verify interactive app launch.

**Manual Windows acceptance required:** On the documented Windows 11 x64 test environment and a disposable project, open its detail page and confirm Create session is available only after successful project loading. Confirm dialog focus/editing and Cancel without a new row. Submit empty and whitespace-only names and confirm validation keeps the dialog open. Create a name containing punctuation and leading/trailing spaces; verify the exact value, Ready state, UTC start time, null end time, and next SortOrder. Confirm the empty state is replaced with the session list, multiple sessions appear in expected order, and sessions persist after closing/relaunching ShotBinder. Using disposable copies, test stale descriptor, mismatched Projects row, missing database, unsupported schema, and database write failure; verify no partial session row is added. Record Windows build, app commit, fixture, and result here and in the checkpoint.

**Next:** P3-08 — implement the session state machine. P3-07's PR and automated CI are complete; its separate manual Windows acceptance remains outstanding.


## 2026-12-25 — P3-08: implement the session state machine

**Status:** Merged in PR [#35](https://github.com/armanpreet-singh/ShotBinder/pull/35) at `2e3ed458cdbdeb848f36a019af9140f55b53bdef`.

- Added the platform-independent Core `SessionStateMachine`. Its `CanTransition` method exposes the allowed transition graph, and `Transition` applies a validated transition to the immutable Session model by returning a new Session instance.
- Allowed edges are Ready → Capturing, Ready → Completed, Capturing → Paused, Capturing → Completed, Paused → Capturing, and Paused → Completed. Completed is terminal. Self-transitions, skipped transitions, undefined target values, and attempts to leave Completed are rejected.
- Completing a session requires a caller-supplied UTC timestamp. The machine rejects non-UTC timestamps and timestamps earlier than StartedUtc. Non-completion transitions reject a completion timestamp. Active sessions with an existing EndedUtc are rejected as inconsistent.
- A transition preserves Session ID, Project ID, Name, StartedUtc, and SortOrder. The original Session object remains unchanged. Only the Completed result receives EndedUtc.
- The state machine does not read the system clock, access Infrastructure, persist metadata, subscribe to clipboard events, or depend on WinUI.

**Files added:** `src/ShotBinder.Core/Sessions/SessionStateMachine.cs`; `tests/ShotBinder.Core.Tests/SessionStateMachineTests.cs`.

**Files modified:** `src/ShotBinder.Core/Sessions/Session.cs` XML documentation; `src/ShotBinder.Core/Sessions/SessionState.cs` XML documentation; roadmap, changelog, implementation log, checkpoint, architecture, database schema, and testing guidance.

**Automated verification:** Final-head Windows Actions run [#51807587628](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51807587628) and post-merge Windows run [#51807954880](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51807954880) passed the Windows toolchain checks, packaged WinUI deployment probe, restore, formatting, and Release build (0 warnings, 0 errors). Each run passed 127 Core + 123 Infrastructure = 250 tests, 0 failed, 0 skipped.

**Acceptance coverage:** Core tests cover every current/next state pair, all six allowed edges, Ready completion without capture, pause/resume, completion from Capturing and Paused, terminal Completed behavior, rejection of invalid edges/self-transitions/undefined states, required completion timestamp, UTC and chronological timestamp validation, timestamp misuse on non-completion transitions, invalid active-session end timestamp, immutable identity/order preservation, and unchanged original session instances. No separate interactive UI acceptance gate applies to this domain-only task.

**Next:** P3-09 — Add session controls.


## 2026-12-25 — P3-09: add session lifecycle controls

**Status:** Merged through PR [#36](https://github.com/armanpreet-singh/ShotBinder/pull/36) at `d46d984c7566f251b165202fc2dddec631c50296`.

- Added Start capture, Pause, Resume, and Complete actions to each session row on the project detail page. The primary action follows the persisted state: Ready shows Start capture, Capturing shows Pause, and Paused shows Resume. Completed displays a terminal label and no lifecycle action buttons.
- Added Infrastructure `SessionLifecycleService`. It validates the selected Project against root `project.json`, the existing SQLite database, supported DDL version, and matching Projects row. It reloads the current session within a transaction, compares the complete displayed snapshot to reject stale UI state, applies Core `SessionStateMachine`, and persists the updated immutable Session in the same transaction.
- Completion time is generated as UTC by the Infrastructure service only for the Completed transition. Ready sessions may be completed without capture. Non-completion transitions retain a null EndedUtc.
- Extended `SessionRepository.GetByIdAsync` and `UpdateAsync` with caller-owned transaction overloads while preserving their existing signatures. No schema migration or capture asset directory was introduced.
- Project and session actions are disabled while a lifecycle transition is in progress. A successful save replaces the row's immutable view model; a failure is logged and displayed as a readable status message.
- Clipboard listener setup and capture ingestion remain Phase 4 work. P3-10 adds only explicit UI placeholders for capture status and count.

**Files added:** `src/ShotBinder.Infrastructure/Projects/SessionLifecycleService.cs`; `tests/ShotBinder.Infrastructure.Tests/SessionLifecycleServiceTests.cs`.

**Files modified:** `src/ShotBinder.App/ProjectDetailPage.xaml`; `src/ShotBinder.App/ProjectDetailPage.xaml.cs`; `src/ShotBinder.App/App.xaml.cs`; `src/ShotBinder.Infrastructure/Storage/SessionRepository.cs`.

**Automated tests added:** Eleven Infrastructure tests cover the persisted Ready → Capturing → Paused → Capturing → Completed flow, completing a Ready empty session, invalid transition rejection without mutation, stale session snapshot rejection without overwriting the current row, cross-project session rejection, stale project selection, Projects-row/descriptor mismatch, missing database refusal without recreation, unsupported schema refusal without version/session mutation, missing session rejection, and cancellation before database access.

**Automated verification:** Final-head Windows run [#51809138933](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51809138933) passed 261 tests (127 Core + 134 Infrastructure, 0 failed, 0 skipped) with 0 Release build warnings/errors. Post-merge integration run [#51809521788](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51809521788) passed. No local .NET build or test run is claimed.

**Manual Windows acceptance required:** On the documented Windows 11 x64 product-test environment and a disposable project, verify Start capture changes Ready to Capturing, Pause changes Capturing to Paused, and Resume returns Paused to Capturing. Verify Complete is available from Ready, Capturing, and Paused, sets Completed with a UTC EndedUtc, and leaves no further lifecycle controls. Complete an empty Ready session. Close and relaunch ShotBinder and verify each state and completion timestamp persist without changing session ID, project ID, name, StartedUtc, or SortOrder. Confirm unrelated sessions remain unchanged. Exercise rapid repeated activation, stale selection, unavailable/missing database, descriptor/database mismatch, unsupported schema, and missing-session error paths; confirm a failed transition does not partially update metadata. Record Windows build, app commit, fixture, and each result in this log and the checkpoint.

**Next:** P3-10 — Add capture status and counter placeholders.
# 2026-12-25 — P3-08: implement the session state machine

**Status:** Merged in PR [#35](https://github.com/armanpreet-singh/ShotBinder/pull/35) at `2e3ed458cdbdeb848f36a019af9140f55b53bdef`.

- Added the platform-independent Core `SessionStateMachine`. Its `CanTransition` method exposes the allowed transition graph, and `Transition` applies a validated transition to the immutable Session model by returning a new Session instance.
- Allowed edges are Ready → Capturing, Ready → Completed, Capturing → Paused, Capturing → Completed, Paused → Capturing, and Paused → Completed. Completed is terminal. Self-transitions, skipped transitions, undefined target values, and attempts to leave Completed are rejected.
- Completing a session requires a caller-supplied UTC timestamp. The machine rejects non-UTC timestamps and timestamps earlier than StartedUtc. Non-completion transitions reject a completion timestamp. Active sessions with an existing EndedUtc are rejected as inconsistent.
- A transition preserves Session ID, Project ID, Name, StartedUtc, and SortOrder. The original Session object remains unchanged. Only the Completed result receives EndedUtc.
- The state machine does not read the system clock, access Infrastructure, persist metadata, subscribe to clipboard events, or depend on WinUI. P3-09 will connect user controls to the Core transition rules and persistence.

**Files added:** `src/ShotBinder.Core/Sessions/SessionStateMachine.cs`; `tests/ShotBinder.Core.Tests/SessionStateMachineTests.cs`.

**Files modified:** `src/ShotBinder.Core/Sessions/Session.cs` XML documentation; `src/ShotBinder.Core/Sessions/SessionState.cs` XML documentation; roadmap, changelog, implementation log, checkpoint, architecture, database schema, and testing guidance.

**Automated verification:** Final-head Windows run [#51807587628](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51807587628) and post-merge run [#51807954880](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51807954880) passed 250 tests (127 Core + 123 Infrastructure, 0 failed, 0 skipped) with 0 Release warnings/errors.

**Acceptance coverage:** Core tests cover every current/next state pair, all six allowed edges, Ready completion without capture, pause/resume, completion from Capturing and Paused, terminal Completed behavior, rejection of invalid edges/self-transitions/undefined states, required completion timestamp, UTC and chronological timestamp validation, timestamp misuse on non-completion transitions, invalid active-session end timestamp, immutable identity/order preservation, and unchanged original session instances.

**Next:** P3-09 — Add session controls. Do not mark P3-08 complete until Windows CI passes and the transition API is ready for P3-09 integration.


## 2026-12-25 — P3-10: add capture status and counter placeholders

**Branch:** `feature/p3-10-capture-placeholders`  
**PR:** [#37](https://github.com/armanpreet-singh/ShotBinder/pull/37), targeting `feature/v1-development`.  
**Status:** Merged in PR [#37](https://github.com/armanpreet-singh/ShotBinder/pull/37) at `752a8785385525d4fd3ad1208acbbb2276154f8f`. PR-head and post-merge Windows CI passed; manual Windows UI acceptance remains outstanding.

- Added a compact capture summary area to every session row on the project detail page.
- The capture-status value is explicitly `Pending integration`; the capture-count value is `Not tracked yet`. Supporting text explains that live values will appear when screenshot capture is implemented.
- The UI does not display a fabricated zero, claim that clipboard capture is connected, or infer capture availability from Ready/Capturing/Paused/Completed lifecycle state.
- No Core or Infrastructure code, SQLite schema, repository query, clipboard listener, capture file, or capture asset directory was added. Live capture remains in Phase 4.

**Files modified:** `src/ShotBinder.App/ProjectDetailPage.xaml`; `ROADMAP.md`; `CHANGELOG.md`; `docs/ARCHITECTURE.md`; `docs/TESTING.md`; `docs/IMPLEMENTATION_LOG.md`; `docs/RESUME_CHECKPOINT.md`.

**Automated verification:** PR-head Windows run [#51810787510](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51810787510) and post-merge integration run [#51811588964](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51811588964) passed the packaged WinUI deployment probe, restore, formatting, and Release build with 0 warnings/errors. Both runs passed 127 Core + 134 Infrastructure = 261 tests, 0 failed, 0 skipped.

**Manual Windows acceptance:** Pending. Verify all session states, placeholder wording, unchanged placeholders through lifecycle transitions and relaunch, unchanged empty state, theme resources, keyboard use, and minimum-window layout. See the P3-10 section in `docs/TESTING.md`.

**Next:** P4-01 — Create the clipboard listener host.


## 2026-12-25 — P4-01: create the clipboard listener host

**Branch:** `feature/p4-01-clipboard-listener-host`  
**Status:** Merged in PR [#38](https://github.com/armanpreet-singh/ShotBinder/pull/38) at `ac3e8baf6fb3fcfff9eabfdae68b06b1eabbed69`.

- Added `ShotBinder.Infrastructure.Capture.ClipboardListenerHost`, which creates an invisible Win32 message-only window using `HWND_MESSAGE`.
- The host creates a unique native window class per instance and dispatches `WM_CLIPBOARDUPDATE` to a managed `ClipboardUpdated` event on the owning thread.
- Native callback ownership is rooted while the HWND exists. Subscriber exceptions are contained at the unmanaged window-procedure boundary, and one failing subscriber does not block later subscribers.
- Disposal is same-thread only and destroys the HWND before unregistering its native window class. Multiple host instances remain independent.
- This task does not call `AddClipboardFormatListener`, does not add/remove clipboard registration, does not open/read clipboard data, and does not wire the host into App launch/shutdown. Registration is P4-02; explicit removal is P4-03; lifecycle integration follows in later Phase 4 work.

**Files added:** `src/ShotBinder.Infrastructure/Capture/ClipboardListenerHost.cs`; `tests/ShotBinder.Infrastructure.Tests/ClipboardListenerHostTests.cs`.

**Automated tests added:** Six Windows Infrastructure tests cover invisible message-only window creation, synthetic `WM_CLIPBOARDUPDATE` event dispatch and zero return value, subscriber exception isolation, independent host instances, idempotent native destruction, and owner-thread disposal enforcement.

**Automated verification:** Final PR-head Windows run [#51814283844](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51814283844) and post-merge integration run [#51814684585](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51814684585) passed the toolchain checks, packaged WinUI deployment probe, restore, formatting, and Release build with 0 warnings/errors. Both runs passed 127 Core + 140 Infrastructure = 267 tests, 0 failed, 0 skipped.

**Manual acceptance:** No separate interactive app acceptance is required for this host-only chunk. The Windows-targeted Infrastructure tests exercise the native HWND lifecycle and message dispatch. Real clipboard registration/notifications are deliberately deferred to P4-02.

**Next:** P4-02 — Register the clipboard format listener.


## 2026-12-26 — P4-02: register the clipboard format listener

**Branch:** `feature/p4-02-register-clipboard-listener`  
**Status:** Merged in PR [#39](https://github.com/armanpreet-singh/ShotBinder/pull/39) at `0df894b5103918b65b5ab8c255b7dc0817c98142`. PR-head Windows CI [#51919194320](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51919194320) passed 272 tests (127 Core + 145 Infrastructure, 0 failed, 0 skipped), the packaged WinUI probe, restore, formatting, and Release build with 0 warnings/errors. Post-merge integration run [#51919590845](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51919590845) passed 272 tests (127 Core + 145 Infrastructure, 0 failed, 0 skipped), with 0 Release warnings/errors.

- Added `ClipboardListenerHost.Register()`, which calls the Win32 `AddClipboardFormatListener` API for the existing message-only HWND. Registration is explicit rather than automatic during construction, so creating the host does not begin listening before the capture workflow requests it.
- Registration is restricted to the HWND's owning thread, is idempotent per host, and updates `IsRegistered` only after the native API succeeds. Native failures are surfaced as `Win32Exception` with the immediately captured Win32 error code.
- Disposing the host clears its managed registration state after successfully destroying its HWND. Explicit `RemoveClipboardFormatListener` handling remains P4-03.
- No clipboard data is opened, read, copied, decoded, or persisted. Session-state gating and supported-format inspection remain later tasks.

**Files modified:** `src/ShotBinder.Infrastructure/Capture/ClipboardListenerHost.cs`; `tests/ShotBinder.Infrastructure.Tests/ClipboardListenerHostTests.cs`; `ROADMAP.md`; `CHANGELOG.md`; `docs/IMPLEMENTATION_LOG.md`; `docs/RESUME_CHECKPOINT.md`; `docs/TESTING.md`; `docs/WINDOWS_INTEGRATION.md`.

**Automated tests added:** Five Windows Infrastructure tests cover native registration success, idempotent repeated calls, owner-thread enforcement, rejection after disposal, and registration-state reset on host disposal.

**Verification:** Windows run [#51929634034](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51929634034) passed toolchain checks, the packaged WinUI probe, restore, formatting, and Release build with 0 warnings/errors. Core passed 127/127; Infrastructure passed 192/193. WIC accepted a modified IDAT zlib header, so explicit PNG chunk CRC and structure validation has been added before WIC decoding. The corrected test and implementation are awaiting a new Windows CI run. No local Windows build or test run is claimed. No real clipboard contents were changed or read.

**Next:** P4-02 — verify PR-head Windows CI, then record the result and close the task.


## 2026-12-26 — P4-03: unregister the clipboard format listener

**Branch:** `feature/p4-03-unregister-clipboard-listener`  
**Status:** Merged in PR [#40](https://github.com/armanpreet-singh/ShotBinder/pull/40) at `b36c8e6f258eba878446d04062a8e96f40ad6fa0`.

- Added `ClipboardListenerHost.Unregister()`, which calls Win32 `RemoveClipboardFormatListener` for a registered message-only HWND.
- Unregistration is owner-thread-only and idempotent. `IsRegistered` becomes false only after the native API succeeds; failures throw `Win32Exception` with the captured Win32 error.
- `Dispose()` now explicitly unregisters a registered host before destroying its HWND. If native removal fails, disposal aborts before HWND destruction and preserves registration state so cleanup can be retried.
- Re-registration after successful unregistration is supported. No clipboard contents are opened, read, copied, decoded, or persisted.

**Files modified:** `src/ShotBinder.Infrastructure/Capture/ClipboardListenerHost.cs`; `tests/ShotBinder.Infrastructure.Tests/ClipboardListenerHostTests.cs`; `ROADMAP.md`; `CHANGELOG.md`; `docs/IMPLEMENTATION_LOG.md`; `docs/RESUME_CHECKPOINT.md`; `docs/TESTING.md`; `docs/WINDOWS_INTEGRATION.md`.

**Automated tests added:** Six Windows Infrastructure tests cover successful unregistration, idempotence, re-registration, owner-thread enforcement, disposed-host rejection, and disposal cleanup of a registered HWND.

**Verification:** PR-head Windows run [#51919832099](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51919832099) and post-merge integration run [#51920098023](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51920098023) passed the Windows toolchain checks, packaged WinUI deployment probe, restore, formatting, and Release build with 0 warnings/errors. Both runs passed 127 Core + 151 Infrastructure = 278 tests, 0 failed, 0 skipped. No real clipboard contents were changed or read.

**Manual acceptance:** No separate interactive UI acceptance gate applies to this Infrastructure host-lifecycle task; actual clipboard data access remains later scope.

**Next:** P4-04 — gate clipboard intake by session state.


## 2026-12-26 — P4-04: gate clipboard intake by session state

**Branch:** `feature/p4-04-session-clipboard-gate`  
**Status:** Merged in PR [#41](https://github.com/armanpreet-singh/ShotBinder/pull/41) at `14bb90ea47ef2cdddfa2ebdb5461450f815db076`. PR-head Windows run [#51920857871](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51920857871) passed 290 tests (127 Core + 163 Infrastructure, 0 failed, 0 skipped) with 0 Release build warnings/errors. Post-merge integration run [#51923501609](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51923501609) also passed 290 tests (127 Core + 163 Infrastructure, 0 failed, 0 skipped) with 0 Release build warnings/errors.

- Added `ClipboardSessionGate`, which binds a dedicated `ClipboardListenerHost` to one persisted `Session` identity. The host is registered only for `Capturing`; `Ready`, `Paused`, and `Completed` states unregister it.
- Session updates are accepted only for the same session/project identity and must match the existing `SessionStateMachine` transition rules and immutable metadata. The gate opens only after native registration succeeds. For pause/completion, the managed event gate closes before native unregistration so queued notifications remain suppressed if removal fails.
- The gate forwards `ClipboardUpdated` only when the session is `Capturing`, the host remains registered, and disposal has not started. It is owner-thread-only, retries cleanup after a native unregistration failure, and does not own or dispose the supplied host.
- No WinUI/App composition, schema migration, clipboard format inspection, clipboard data read/copy, image decoding, or file persistence is introduced. The caller must apply session snapshots returned by `SessionLifecycleService`; later Phase 4 work will compose the gate into the capture flow.

**Files added:** `src/ShotBinder.Infrastructure/Capture/ClipboardSessionGate.cs`; `tests/ShotBinder.Infrastructure.Tests/ClipboardSessionGateTests.cs`.

**Automated tests added:** Windows Infrastructure tests cover inactive initial states, active registration and event forwarding, pause/resume, completion, invalid transitions, session identity, owner-thread enforcement, reconciliation of a pre-registered host, and disposal. All clipboard messages are synthetic; no real clipboard contents are read or changed.

**Verification:** PR-head Windows run [#51920857871](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51920857871) passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 290 tests (127 Core + 163 Infrastructure, 0 failed, 0 skipped). Post-merge integration run [#51923501609](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51923501609) passed 290 tests (127 Core + 163 Infrastructure, 0 failed, 0 skipped) with 0 Release build warnings/errors. No real clipboard contents were read or changed.

**Next:** P4-05 — detect supported clipboard image formats.


## 2026-12-26 — P4-05: detect supported clipboard image formats

**Branch:** `feature/p4-05-detect-clipboard-image-formats`  
**Status:** Merged in PR [#42](https://github.com/armanpreet-singh/ShotBinder/pull/42) at `d710f796d4288510b61fe7d52cc9559dfad1647e`.

- Added `ClipboardImageFormatDetector` and a testable clipboard-format API boundary. The detector reports registered PNG, CF_DIBV5, CF_DIB, and CF_BITMAP in preferred order, including native format IDs.
- Registered PNG is optional. If `RegisterClipboardFormatW("PNG")` returns zero, standard bitmap format detection continues.
- Each detection call rechecks availability through `IsClipboardFormatAvailable`; detection does not open the clipboard or retrieve, lock, copy, or decode image data.
- Seven Windows Infrastructure tests use a fake format API and verify preference ordering, filtering, no-match behavior, PNG-registration fallback, repeated detection, zero-ID handling, and null argument validation. No real clipboard contents are accessed.

**Files added:** `src/ShotBinder.Infrastructure/Capture/ClipboardImageFormatDetector.cs`; `tests/ShotBinder.Infrastructure.Tests/ClipboardImageFormatDetectorTests.cs`.

**Verification:** PR-head Windows run [#51924768366](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51924768366) and post-merge integration run [#51925272739](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51925272739) both passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 297 tests (127 Core + 170 Infrastructure, 0 failed, 0 skipped). No real clipboard contents were read or changed.

**Next:** P4-06 — copy clipboard data quickly.


## 2026-12-26 — P4-06: copy clipboard data quickly

**Branch:** `feature/p4-06-copy-clipboard-data-quickly`  
**Status:** Merged in PR [#43](https://github.com/armanpreet-singh/ShotBinder/pull/43) at `55e6923bedaebf6e03fbd803e1ec2d3eba6bd19b`.

- Added `IClipboardDataApi`, `Win32ClipboardDataApi`, `ClipboardDataCopier`, and the process-owned `ClipboardImageData` result.
- The copier opens the clipboard with the listener window handle, retries a busy clipboard up to three times with short delays, and checks the preferred supported formats only after opening the clipboard.
- PNG, CF_DIBV5, and CF_DIB HGLOBAL data is copied into a new managed byte array while locked, then unlocked. The clipboard is closed in a `finally` block before the result is returned. Clipboard-owned handles are never freed or retained.
- CF_BITMAP is converted to a top-down 32-bit BI_RGB DIB with `GetDIBits` while the clipboard remains open. The HBITMAP remains clipboard-owned.
- A 256 MiB maximum payload size protects the copy boundary from unbounded allocations. No image decoding, normalization to PNG, hashing, or disk I/O is introduced.
- Thirteen Windows Infrastructure tests use a fake API and verify preferred-format copying, fallback after failed retrieval/zero-sized or un-lockable global memory, empty formats, failed bitmap conversion, clipboard contention, unconditional close, native close failure, the size cap, CF_BITMAP handling, thread affinity, and null argument validation. No real clipboard is opened or changed by the tests.

**Files added:** `src/ShotBinder.Infrastructure/Capture/IClipboardDataApi.cs`; `src/ShotBinder.Infrastructure/Capture/ClipboardImageData.cs`; `src/ShotBinder.Infrastructure/Capture/ClipboardDataCopier.cs`; `src/ShotBinder.Infrastructure/Capture/Win32ClipboardDataApi.cs`; `tests/ShotBinder.Infrastructure.Tests/ClipboardDataCopierTests.cs`.

**Verification:** PR-head Windows run [#51926084559](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51926084559) and post-merge integration run [#51926976013](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51926976013) both passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 310 tests (127 Core + 183 Infrastructure, 0 failed, 0 skipped). No real clipboard contents were read or changed.

**Next:** P4-07 — convert clipboard image data to a lossless capture file.


## 2026-12-26 — P4-07: convert clipboard image to a lossless PNG capture

**Branch:** `feature/p4-07-convert-clipboard-image-to-png`  
**Status:** Merged in PR [#44](https://github.com/armanpreet-singh/ShotBinder/pull/44) at `a76ed475cfe75a69eefc3883074c77e233b91470`.

- Added `ClipboardImagePngConverter` and `LosslessCaptureImage`. The result contains the complete PNG file payload, source clipboard format, validated pixel dimensions, byte size, MIME type, and canonical extension.
- PNG clipboard data is checked for a valid signature, chunk ordering, supported critical chunks, complete IDAT/IEND structure, and per-chunk CRC checksums before Windows Graphics Imaging materializes pixel data. Valid source bytes are then preserved byte-for-byte so their original lossless payload, metadata, and color profile are retained.
- DIB, DIBV5, and the DIB representation returned for CF_BITMAP are validated and wrapped with a BMP file header. The Windows Graphics Imaging decoder creates a BGRA8 straight-alpha software bitmap; the built-in PNG encoder writes a lossless PNG.
- Supported DIB headers are BITMAPINFOHEADER, BITMAPV2INFOHEADER, BITMAPV3INFOHEADER, BITMAPV4HEADER, and BITMAPV5HEADER. Validation checks header fields, dimensions, planes, bit depth, compression, color table bounds, optional V5 profile bounds, and uncompressed pixel-array length.
- The converter rejects images exceeding 64 million decoded pixels or 256 MiB of input/output data. It does not create files, write to staging, hash image content, or update capture metadata; P4-08 owns staging and verification.
- Ten Windows Infrastructure tests use a fake clipboard API to supply controlled image bytes and exercise the actual Windows image codec. They cover PNG byte preservation and rejection of corrupted IDAT data with a stale CRC, DIB and DIBV5 conversion, CF_BITMAP conversion, truncated/unsupported DIB headers, excessive pixel dimensions, malformed PNG data, and cancellation.

**Files added:** `src/ShotBinder.Infrastructure/Capture/LosslessCaptureImage.cs`; `src/ShotBinder.Infrastructure/Capture/ClipboardImagePngConverter.cs`; `tests/ShotBinder.Infrastructure.Tests/ClipboardImagePngConverterTests.cs`.

**Verification:** PR-head Windows run [#51931291166](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51931291166) and post-merge integration run [#51931911132](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51931911132) both passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 320 tests (127 Core + 193 Infrastructure, 0 failed, 0 skipped). No local Windows build or test run is claimed.

**Next:** P4-08 — add capture staging and verification.


## 2026-12-26 — P4-08: stage and verify original capture files

**Branch:** `feature/p4-08-stage-and-verify-captures`  
**Status:** Merged in PR [#45](https://github.com/armanpreet-singh/ShotBinder/pull/45) at `2c4f80835c2198122f783ecb697e4ed7273eb49c`.

- Extended `AtomicFileWriter.WriteAsync` with an optional caller-supplied verifier that receives a read-only stream over the fully flushed temporary file before the destination rename. Verification failure or cancellation leaves no final destination and the temporary file is removed.
- Added `CaptureFileStager`. It accepts a validated `LosslessCaptureImage`, requires non-empty session/capture IDs, and writes to the canonical `Originals/<session-id-N>/<capture-id-N>.png` relative path. The temporary file is placed below `.shotbinder/staging/captures` on the same project volume.
- Before promotion, the stager verifies the temporary file length and compares every byte against the validated in-memory PNG. Only then does the atomic writer rename it to Originals. Existing capture files are never overwritten.
- Added immutable `StagedCaptureFile` output containing session/capture IDs, canonical relative path, source format, dimensions, verified byte size, and MIME type. P4-08 does not create or modify SQLite rows; P4-09 owns metadata commit.
- Added two `AtomicFileWriter` verifier tests and four `CaptureFileStager` tests for pre-rename verification, failed verification cleanup, canonical path and exact content, duplicate destinations, invalid IDs, and pre-write cancellation.

**Files added:** `src/ShotBinder.Infrastructure/Capture/CaptureFileStager.cs`; `src/ShotBinder.Infrastructure/Capture/StagedCaptureFile.cs`; `tests/ShotBinder.Infrastructure.Tests/CaptureFileStagerTests.cs`.

**Files updated:** `src/ShotBinder.Infrastructure/Storage/AtomicFileWriter.cs`; `tests/ShotBinder.Infrastructure.Tests/AtomicFileWriterTests.cs`; `tests/ShotBinder.Infrastructure.Tests/ClipboardImagePngConverterTests.cs`.

**Verification:** PR-head Windows run [#51932909017](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51932909017) and post-merge integration run [#51933785985](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51933785985) both passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 326 tests (127 Core + 199 Infrastructure, 0 failed, 0 skipped). No local Windows build or test run is claimed.

**Next:** P4-09 — commit capture metadata.


## 2026-12-26 — P4-09: commit capture metadata

**Branch:** `feature/p4-09-commit-capture-metadata`  
**Status:** Merged in PR [#46](https://github.com/armanpreet-singh/ShotBinder/pull/46) at `abb8aac6208086bbaf3c37f4249c547fa1a3a0d0`.

- Added `CaptureCommitService` to validate the selected project against its current root descriptor and supported SQLite database, then re-read the session inside the capture transaction. The expected session must still be Capturing and must match the caller's complete session snapshot; commits after Pause/Complete or a stale session are rejected.
- The service accepts the `StagedCaptureFile` returned by P4-08 and the exact `LosslessCaptureImage` used to produce it. It checks canonical GUID-derived Originals path and staged metadata, opens the final PNG without write/delete sharing, verifies byte size and every byte against the validated source, and computes a lowercase `sha256:<hex>` fingerprint while streaming.
- Capture sequence is allocated per session under the same SQLite transaction as the insert. The stored `CaptureItem` includes UTC capture time, method, canonical original path, reserved canonical thumbnail path, dimensions, byte size, MIME type, content hash, and optional source application name.
- Added a transaction-aware `CaptureRepository.CreateAsync` overload. The service commits the Capture row only after the already-promoted file has been revalidated. It does not create a thumbnail or clean up a final original after a failed metadata transaction; orphan recovery remains P11-01.
- Thirteen Windows Infrastructure tests cover a successful metadata/hash round trip, session-scoped sequence allocation, non-Capturing and stale-session rejection, session/project mismatch, changed or missing original files, descriptor/database mismatch, unsupported schema, non-UTC timestamp, duplicate ID rollback, and cancellation.

**Files added:** `src/ShotBinder.Infrastructure/Projects/CaptureCommitService.cs`; `tests/ShotBinder.Infrastructure.Tests/CaptureCommitServiceTests.cs`.

**Files updated:** `src/ShotBinder.Infrastructure/Storage/CaptureRepository.cs`.

**Verification:** PR-head Windows run [#51934567162](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51934567162) and post-merge integration run [#51935329931](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51935329931) both passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 339 tests (127 Core + 212 Infrastructure, 0 failed, 0 skipped). No local Windows build or test run is claimed.

**Next:** P4-10 — add user-configurable ShotBinder hotkeys.


## 2026-12-26 — P4-10: add user-configurable ShotBinder hotkeys

**Branch:** `feature/p4-10-configurable-hotkeys`  
**Status:** Merged in PR [#47](https://github.com/armanpreet-singh/ShotBinder/pull/47) at `9c53817ff3a10aa7dcf4434f0e279ce76d637e7c`. Latest-head Windows CI passed; post-merge integration CI is running; interactive Windows acceptance remains outstanding.

- Added `GlobalHotkeyGesture` with supported modifier flags and virtual-key validation. The default is Ctrl + Alt + S. The shortcut must include Ctrl or Alt; unsupported virtual keys and F12 are rejected. Windows-key combinations are not offered because they are reserved for the operating system; Win + Shift + S remains assigned to Windows Snipping Tool.
- Added `GlobalHotkeyHost`, an invisible message-only HWND that receives `WM_HOTKEY` through the existing UI thread/message pump. `RegisterHotKey` is called with `MOD_NOREPEAT`; registration/unregistration and HWND lifecycle are restricted to the creating thread. A subscriber failure does not escape the native window procedure.
- Added `GlobalHotkeyService` to load/register the saved shortcut, surface registration conflict status without preventing application startup, update the shortcut, and attempt to restore the previous registration if the new shortcut cannot be registered or persisted. It loads the settings store before constructing the native host so a local-settings initialization failure cannot leak the hidden HWND/window class.
- Added `HotkeySettingsStore` to persist the shortcut atomically outside project content at `%LOCALAPPDATA%/ShotBinder/settings.json`.
- Wired the app startup/shutdown lifecycle to own the service. The hotkey activates the main window. Settings now exposes modifier and key selection, current shortcut, apply action, and status text. This task does not bind capture, pause, or undo actions.
- Added 41 Windows Infrastructure test cases for gesture validation/display and parsing, settings persistence and invalid settings, message-only host registration lifecycle/message routing/thread affinity, service startup/conflict behavior, update/persistence rollback, and event routing.

**Files added:** `src/ShotBinder.Infrastructure/Hotkeys/GlobalHotkeyGesture.cs`; `src/ShotBinder.Infrastructure/Hotkeys/IGlobalHotkeyApi.cs`; `src/ShotBinder.Infrastructure/Hotkeys/Win32GlobalHotkeyApi.cs`; `src/ShotBinder.Infrastructure/Hotkeys/GlobalHotkeyHost.cs`; `src/ShotBinder.Infrastructure/Hotkeys/HotkeySettingsStore.cs`; `src/ShotBinder.Infrastructure/Hotkeys/GlobalHotkeyService.cs`; `src/ShotBinder.App/SettingsPage.xaml`; `src/ShotBinder.App/SettingsPage.xaml.cs`; four hotkey test files.

**Files updated:** `src/ShotBinder.App/App.xaml.cs`; `src/ShotBinder.App/MainPage.xaml.cs`.

**Verification:** Latest-head PR Windows run [#51939193882](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51939193882) passed toolchain checks, PowerShell syntax validation, packaged WinUI 3 deployment probe, restore, formatting, Release build (0 warnings, 0 errors), and 380 tests (127 Core + 253 Infrastructure, 0 failed, 0 skipped). Post-merge integration run [#51939665946](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51939665946) passed the packaged WinUI probe, restore, formatting, Release build, and test stages. No local Windows build or interactive test is claimed.

**Next:** P4-11 — add a system tray icon.


## 2026-12-26 — P4-11: add a system tray icon

**Branch:** `feature/p4-11-system-tray-icon`  
**Status:** Merged in PR [#48](https://github.com/armanpreet-singh/ShotBinder/pull/48) at `8115b5ae7d194168c5846a19df598e5d9d9c2ad3`.

- Added `SystemTrayIconHost` and `Win32SystemTrayIconApi` for the Windows notification area using `Shell_NotifyIcon`, a stable icon GUID, a tooltip, and a native callback window.
- The callback window is an invisible top-level Win32 window on the existing WinUI UI thread. It receives the registered `TaskbarCreated` broadcast and re-adds the icon after Windows Explorer restarts. No worker thread or background polling was introduced.
- The icon's left-click/key selection opens ShotBinder. Its native context menu provides **Open ShotBinder** and **Exit ShotBinder**.
- The main window's `AppWindow.Closing` event hides the window when tray registration is healthy. Tray Exit permits the window to close, which removes the tray icon and releases the tray and global hotkey hosts. If tray startup fails, the application remains usable and closes normally.
- Added 13 Windows Infrastructure tests for window creation/visibility, icon registration, click/open routing, context-menu actions, Explorer-restart restoration, cleanup ordering, registration failure, legacy callback fallback, delete retry, owner-thread enforcement, subscriber isolation, and invalid owner handles.
- PR-head Windows run [#51941048167](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51941048167) and post-merge integration run [#51941423526](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51941423526) passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 393 tests (127 Core + 266 Infrastructure, 0 failed, 0 skipped).

**Manual acceptance:** The P4-11 smoke test in `docs/TESTING.md` remains outstanding. Keep P4-11 unchecked until the tray icon, Open/Exit, close-to-tray, hotkey restore, Explorer restart, and native cleanup checks are recorded.

**Next:** P4-12 — add capture notifications.


## 2026-12-26 — P4-12: add capture notifications

**Branch:** `feature/p4-12-capture-notifications`  
**Status:** Merged in PR [#49](https://github.com/armanpreet-singh/ShotBinder/pull/49) at `b12fc8a2eb44dba872fc06df0151cbe29f523521`.

- Added `WindowsAppNotificationHost` using the Windows App SDK `AppNotificationManager` and `AppNotificationBuilder`. The host subscribes to notification activation before registration, shows a generic screenshot-saved confirmation with the one-based sequence, and unregisters on app shutdown.
- Updated `Package.appxmanifest` with the desktop toast-activation extension and matching COM executable registration for packaged MSIX notification activation. The App checks app-notification launch activation after registering its handler.
- Added a post-commit `CaptureCommitService.CaptureCommitted` event. It fires only after SQLite commits, and each observer is isolated so notification/UI failures cannot misreport or undo saved metadata.
- Wired the App-owned capture commit service to queue notifications through the main window dispatcher. Notification activation brings ShotBinder forward. Exceptions from registration and display are logged but do not block capture; Windows can silently suppress notifications in unsupported elevated/admin execution.
- Notification content is privacy-preserving and generic; it includes neither project/session names, source app names, file paths, image bytes, nor screenshot content.
- Added one new Infrastructure observer-isolation test; the existing duplicate-ID rollback test was extended to assert the event is not raised for a failed commit.
- The notification host is ready for the capture-intake composition planned in P4-15. This change does not claim that the clipboard-to-commit pipeline or a live Windows notification has been manually exercised.

**Files added:** `src/ShotBinder.App/WindowsAppNotificationHost.cs`.

**Files updated:** `src/ShotBinder.App/App.xaml.cs`; `src/ShotBinder.App/Package.appxmanifest`; `src/ShotBinder.Infrastructure/Projects/CaptureCommitService.cs`; `tests/ShotBinder.Infrastructure.Tests/CaptureCommitServiceTests.cs`.

**Verification:** PR-head run [#51942832010](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51942832010) and post-merge integration run [#51943823737](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51943823737) both passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 394 tests (127 Core + 267 Infrastructure, 0 failed, 0 skipped). No local Windows build or interactive notification test is claimed.

**Manual acceptance:** Follow the P4-12 smoke test in `docs/TESTING.md` after P4-15 composes the capture pipeline. Keep P4-12 unchecked until it is recorded.

**Next:** P4-13 — add Pause/Undo behavior.



## 2026-12-26 — P4-13: add Pause/Undo behavior

**Branch:** `feature/p4-13-pause-undo-behavior`  
**Status:** Merged in PR [#50](https://github.com/armanpreet-singh/ShotBinder/pull/50) at `953dc2d3d7124590530d53e7f0385580632b74ff`.

- Reused the persisted P3-09 session Pause/Resume transitions and P4-04 clipboard gate. Pausing unregisters clipboard intake; resuming registers it. Undo is allowed while Capturing or Paused and does not change the session state.
- Added `CaptureUndoService` to revalidate project/session metadata and undo exactly the newest capture from the selected session.
- The service moves the original and any existing thumbnail to `.shotbinder/staging/undo/<undo-operation-id-N>/`, deletes the capture row inside a caller-owned SQLite transaction, then removes the staged files after commit. If metadata deletion or commit fails, it restores the moved files. Foreign-key references from derived assets and comparisons prevent deletion and trigger file restoration.
- Added transaction-aware overloads to `CaptureRepository` for session capture listing and capture deletion.
- Added an explicit confirmation action on each session card. It is visible only for Capturing/Paused; Ready/Completed sessions cannot undo. An empty session reports that no capture is available.
- Added six Infrastructure tests for newest-only removal, undo while paused, empty sessions, Ready/Completed rejection, stale session snapshots, and rollback/file restoration when a derived asset restricts deletion.

**Files added:** `src/ShotBinder.Infrastructure/Projects/CaptureUndoService.cs`; `tests/ShotBinder.Infrastructure.Tests/CaptureUndoServiceTests.cs`.

**Files updated:** `src/ShotBinder.Infrastructure/Storage/CaptureRepository.cs`; `src/ShotBinder.App/App.xaml.cs`; `src/ShotBinder.App/ProjectDetailPage.xaml`; `src/ShotBinder.App/ProjectDetailPage.xaml.cs`.

**Verification:** PR-head Windows run [#51944731162](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51944731162) passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 400 tests (127 Core + 273 Infrastructure, 0 failed, 0 skipped). Post-merge integration run [#51945767581](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51945767581) also passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 400 tests (127 Core + 273 Infrastructure, 0 failed, 0 skipped). No local Windows build or interactive UI test is claimed.

**Manual acceptance:** Follow the P4-13 Pause/Undo smoke test in `docs/TESTING.md`. Keep P4-13 unchecked until the pause/intake, undo confirmation, newest-only removal, dependency rollback, and restart checks are recorded.

**Next:** P4-14 — add manual image import. P4-13 remains unchecked until interactive Windows acceptance is recorded.



## 2026-12-26 — P4-14: add manual image import

**Branch:** feature/p4-14-manual-image-import  
**Status:** Merged in PR [#51](https://github.com/armanpreet-singh/ShotBinder/pull/51) at `0cc6f5dca0060994f53c3ef07d1376fbccb830a4`.

- Added CaptureImageSourceFormat to distinguish clipboard image representations from ImportedFile in the normalized capture pipeline.
- Added ImageFileImporter, which accepts the StorageFile returned by the WinUI picker, reads it without modification, decodes through Windows Imaging Component, materializes BGRA pixels, and normalizes the first frame to PNG. It rejects empty/oversized input, images over 64 million pixels, invalid/unsupported files, and normalized output over 256 MiB. GIF uses its first frame.
- Added Import image to the session card only when the authoritative UI snapshot is Capturing. The Windows file picker accepts PNG, JPEG, BMP, GIF, and TIFF. It is initialized with the app window HWND and passes the selected StorageFile to Infrastructure to retain picker-granted access.
- Manual imports use the existing CaptureFileStager byte verification and atomic Originals promotion, then CaptureCommitService with CaptureMethod=ManualImport. The source app name is null and the original selected file remains unchanged.
- Added five Infrastructure importer tests for valid PNG, corrupt contents, empty file, file removed after selection, and cancellation; extended capture commit tests with one end-to-end manual import persistence check.

**Files added:** src/ShotBinder.Infrastructure/Capture/CaptureImageSourceFormat.cs; src/ShotBinder.Infrastructure/Capture/ImageFileImporter.cs; tests/ShotBinder.Infrastructure.Tests/ImageFileImporterTests.cs.

**Files updated:** src/ShotBinder.Infrastructure/Capture/LosslessCaptureImage.cs; src/ShotBinder.Infrastructure/Capture/StagedCaptureFile.cs; src/ShotBinder.Infrastructure/Capture/ClipboardImagePngConverter.cs; src/ShotBinder.App/ProjectDetailPage.xaml; src/ShotBinder.App/ProjectDetailPage.xaml.cs; tests/ShotBinder.Infrastructure.Tests/ClipboardImagePngConverterTests.cs; tests/ShotBinder.Infrastructure.Tests/CaptureCommitServiceTests.cs.

**Verification:** PR-head Windows run [#51946683966](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51946683966) and post-merge integration run [#51947031839](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51947031839) both passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 406 tests (127 Core + 279 Infrastructure, 0 failed, 0 skipped). No local Windows build or interactive file-picker test is claimed.

**Manual acceptance:** Follow the P4-14 manual image import smoke test in docs/TESTING.md. Keep P4-14 unchecked until format support, source-file preservation, invalid/cancel behavior, session-state gating, and reopen consistency are recorded.

**Next:** P4-15 — run the 20-screenshot proof of concept. Keep P4-14 unchecked until interactive image-picker acceptance is recorded.



## 2026-12-26 — P4-15: compose clipboard capture and 20-update proof

**Branch:** `feature/p4-15-20-screenshot-proof`  
**Status:** Merged in PR [#52](https://github.com/armanpreet-singh/ShotBinder/pull/52) at `372c0e687f6e1c5aba5f83e792fdef72f929dd1c`.

- Added `ClipboardCaptureProcessor` to turn an independent copied clipboard payload into a validated PNG, atomically staged original, and SQLite capture record using `CaptureMethod=Clipboard`.
- Added `ClipboardCapturePipeline`. It owns the native listener and session gate on the creating UI thread, copies image bytes in the clipboard callback and closes the clipboard before any conversion or storage, then queues copied payloads in a bounded channel with capacity two. A single worker processes conversion, file staging, and SQLite commit sequentially. Queue-full and capture-failure events are isolated and reported to the App.
- The App owns the pipeline independently of the page. The listener remains active when the main window is hidden to the tray. Pause/Complete stop it; Resume creates a new instance. Switching to another project or session pauses the previous active session before retargeting. Explicit Tray Exit and real window close without a tray pause the session and release the listener before closing.
- Added a transactional single-Capturing-session-per-project rule to `SessionLifecycleService`, together with transaction-aware project session listing and a regression test. This prevents one global clipboard update from being duplicated across several active sessions in a project.
- Added per-session capture counts to `ProjectOpeningService` using a metadata-only query that includes empty sessions. Session cards now display status/count and update the count after each successful commit, whether clipboard or manual import. A project reopen reloads the authoritative counts from SQLite.
- Added `ClipboardCapturePipelineTests.ProcessesTwentyClipboardUpdatesIntoTwentyVerifiedCaptureRecords`. It sends 20 synthetic `WM_CLIPBOARDUPDATE` messages through the real hidden listener HWND with a deterministic injected clipboard-data API, then verifies all 20 sequential capture records, canonical original files, exact PNG bytes, and SHA-256 metadata. This is an automated synthetic pipeline proof, not 20 actual Snipping Tool screenshots.

**Files added:** `src/ShotBinder.Infrastructure/Capture/ClipboardCaptureProcessor.cs`; `src/ShotBinder.Infrastructure/Capture/ClipboardCapturePipeline.cs`; `tests/ShotBinder.Infrastructure.Tests/ClipboardCapturePipelineTests.cs`.

**Files updated:** `src/ShotBinder.App/App.xaml.cs`; `src/ShotBinder.App/ProjectDetailPage.xaml`; `src/ShotBinder.App/ProjectDetailPage.xaml.cs`; `src/ShotBinder.Infrastructure/Projects/ProjectOpeningService.cs`; `src/ShotBinder.Infrastructure/Projects/SessionLifecycleService.cs`; `src/ShotBinder.Infrastructure/Storage/SessionRepository.cs`; `tests/ShotBinder.Infrastructure.Tests/ProjectOpeningServiceTests.cs`; `tests/ShotBinder.Infrastructure.Tests/SessionLifecycleServiceTests.cs`.

**Verification:** PR-head Windows run [#51950658782](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51950658782) and post-merge integration run [#51951038914](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51951038914) both passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 410 tests (127 Core + 283 Infrastructure, 0 failed, 0 skipped). No local Windows build or actual Snipping Tool acceptance is claimed.

**Manual acceptance:** Follow the P4-15 twenty-screenshot clipboard proof in `docs/TESTING.md`. Keep P4-15 unchecked until 20 real screenshots, original files, metadata counts/hashes, notifications, Pause/Resume/Complete, tray hide, explicit Exit, and restart consistency are recorded.

**Next:** P5-01 — implement thumbnail generation. Keep P4-15 unchecked until the real Snipping Tool run, notification, Pause/Resume/Complete, tray, Exit, and restart checks are recorded.



## 2026-12-26 — P5-01: implement thumbnail generation

**Branch:** `feature/p5-01-thumbnail-generation`  
**Status:** Merged in PR [#54](https://github.com/armanpreet-singh/ShotBinder/pull/54) at `e0b72e186b9c1c671414711df1baeda5d8c8f671`.

- Added `CaptureThumbnailGenerator`. It reads a committed original by file path through a read-only `StorageFile` stream and WIC, verifies the source size and decoded dimensions against the 256 MiB and 64-million-pixel limits, and resizes with Fant interpolation.
- Selected PNG as the thumbnail encoding. The longest output side is capped at 320 pixels, aspect ratio is preserved by nearest-pixel rounding, and small source images are not enlarged. Generated PNG output is capped at 4 MiB.
- Added `GeneratedCaptureThumbnail`, an in-memory result containing PNG bytes, output width/height, byte size, MIME type, and extension.
- P5-01 does not persist the thumbnail, update `CaptureItem.ThumbnailPath`, or change SQLite metadata. P5-02 owns verified atomic persistence to the canonical Thumbnails path.
- Added seven Infrastructure tests covering 1280 × 640 resize to 320 × 160, no-upscale behavior for small inputs, non-integral aspect ratio rounding, corrupt and empty sources, missing originals, and pre-cancelled operations. The resize test verifies the original bytes remain unchanged.

**Files added:** `src/ShotBinder.Infrastructure/Capture/CaptureThumbnailGenerator.cs`; `src/ShotBinder.Infrastructure/Capture/GeneratedCaptureThumbnail.cs`; `tests/ShotBinder.Infrastructure.Tests/CaptureThumbnailGeneratorTests.cs`.

**Verification:** PR-head run [#51952286323](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51952286323) and post-merge integration run [#51952643543](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51952643543) passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 417 tests (127 Core + 290 Infrastructure, 0 failed, 0 skipped). No local Windows build or UI test is claimed.

**Next:** P5-02 — persist generated thumbnails atomically to disk. P4-15 real Snipping Tool acceptance remains outstanding.



## 2026-12-26 — P5-02: persist generated thumbnails

**Branch:** `feature/p5-02-persist-thumbnails`  
**Status:** Merged in PR [#55](https://github.com/armanpreet-singh/ShotBinder/pull/55) at `a8745c29a20ad70683b4a49cff4797933309c09d`.

- Added `CaptureThumbnailPersistenceService`, created by the App-owned `CaptureCommitService` so it shares the operation semaphore with capture commits and Undo.
- The service revalidates project descriptor/database identity, owning session, persisted capture snapshot, canonical original and thumbnail paths, original file size, and original SHA-256.
- It uses `CaptureThumbnailGenerator` to produce a PNG and persists it through `AtomicFileWriter` with a private `.shotbinder/staging/thumbnails/` directory and byte-for-byte verification of the fully flushed temporary file before atomic promotion.
- Existing/stale preview files may be atomically replaced. SQLite is not updated because P4-09 already stores the canonical PNG thumbnail path in `CaptureItem.ThumbnailPath`.
- The App queues committed clipboard and manual-import captures to a bounded 32-item single-reader worker. Thumbnail processing is off the clipboard callback/UI notification path, errors are logged without affecting committed originals, and the queue drains during shutdown. Queue overflow drops only the regenerable thumbnail.
- Added four Infrastructure tests for successful persistence/original and metadata preservation, atomic regeneration, original SHA-256 mismatch, and rejection after Undo. Added a concurrency test proving the shared operation gate prevents orphan thumbnails after an Undo racing persistence.

**Files added:** `src/ShotBinder.Infrastructure/Projects/CaptureThumbnailPersistenceService.cs`.

**Files updated:** `src/ShotBinder.Infrastructure/Projects/CaptureCommitService.cs`; `src/ShotBinder.App/App.xaml.cs`; `tests/ShotBinder.Infrastructure.Tests/CaptureCommitServiceTests.cs`.

**Verification:** PR-head run [#51953854814](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51953854814) and post-merge integration run [#51954231859](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51954231859) both passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 422 tests (127 Core + 295 Infrastructure, 0 failed, 0 skipped). No local Windows build or UI test is claimed.

**Next:** P5-03 — add a bounded thumbnail cache.



## 2026-12-26 — P5-03: add a bounded thumbnail cache

**Branch:** `feature/p5-03-thumbnail-cache`  
**Status:** Implementation in progress; Windows CI pending.

- Added `ThumbnailBitmapCache`, an App-owned Infrastructure cache keyed by Project ID and Capture ID.
- Cache entries are independent BGRA8 `SoftwareBitmap` copies. Decoded memory is charged at four bytes per pixel against a default 64 MiB budget.
- The LRU list promotes hits to the most-recently-used position. New entries evict least-recently-used bitmaps until the incoming entry fits. A bitmap larger than the full cache capacity is rejected without evicting current entries.
- Replacement, Remove, Clear, and Dispose release resident SoftwareBitmap resources and update decoded-byte accounting. Cache hits return a caller-owned copy that must be disposed by its consumer.
- The App owns one cache instance for its lifetime and disposes it during application shutdown. P5-03 does not load gallery items or add UI bindings; P5-04/P5-05 populate the cache for visible/near-visible items.
- Added nine Infrastructure tests for the default budget, copy ownership, LRU eviction, replacement accounting, oversize rejection, project-scoped keys, remove/clear, invalid input/capacity, and disposal.

**Files added:** `src/ShotBinder.Infrastructure/Capture/ThumbnailBitmapCache.cs`; `tests/ShotBinder.Infrastructure.Tests/ThumbnailBitmapCacheTests.cs`.

**Files updated:** `src/ShotBinder.App/App.xaml.cs`.

**Verification:** Windows CI pending. No local Windows build, gallery UI, or performance measurement is claimed.

**Next:** Run P5-03 Windows CI, resolve any WinRT bitmap/API or formatting issues, then open the PR.


## 2026-12-27 — P5-04: create the screenshot gallery grid

**Branch:** `feature/p5-04-screenshot-gallery-grid`  
**Task ID:** P5-04 — Create the screenshot gallery grid  
**Implementation commit:** `4f001956aeed450f19497165a27f0720882d0e0e`

**Implemented:**
- Added `ProjectOpeningService.GetCapturesBySessionAsync`. It revalidates the selected project's descriptor, supported SQLite schema, and Projects row, verifies session ownership, and returns capture metadata using the existing sequence-ordered repository query. The connection remains read-only; no image files are opened by the query.
- Added a per-session screenshot grid to the Project detail page. A user opens one session gallery on demand; captures are loaded from SQLite in persisted order and display their sequence number and stored original filename.
- Gallery previews use only the project-relative `ThumbnailPath`. Path traversal and rooted paths are rejected. Stored thumbnail files are checked against the 4 MiB / 320-pixel preview bounds before WIC decode.
- The page uses the App-owned 64 MiB `ThumbnailBitmapCache`. Cached hit copies and displayed `SoftwareBitmapSource` objects have explicit lifetimes; collapsing the gallery or navigating away releases displayed preview sources. Missing or corrupt thumbnails show a placeholder without hiding other capture cards or loading original screenshots.
- The gallery is intentionally a simple non-virtualized grid in P5-04. P5-05 remains responsible for virtualizing large galleries.

**Files created:** None.  
**Files modified:** `ProjectDetailPage.xaml`, `ProjectDetailPage.xaml.cs`, `ProjectOpeningService.cs`, `ProjectOpeningServiceTests.cs`, `ROADMAP.md`, `CHANGELOG.md`, `docs/ARCHITECTURE.md`, `docs/TESTING.md`, `docs/IMPLEMENTATION_LOG.md`, `docs/RESUME_CHECKPOINT.md`.

**Tests added:** Three Infrastructure tests verify sequence ordering/session scoping, rejection of a session from another project, and rejection of an empty session ID. Tests and the WinUI Release build are pending the Windows GitHub Actions run for this pull request.

**Verification:** No local Windows build or interactive WinUI run is claimed from this environment. GitHub Actions status will be recorded after the PR workflow completes.

**Manual acceptance:** Pending on Windows 11 x64. Verify gallery expand/collapse, stored sequence order, previews, empty sessions, missing/corrupt thumbnail placeholders, refresh after capture, Undo removal, and resource release when navigating away.

**Next:** P5-05 — Virtualize the gallery. P5-04's automated CI gate has passed; its manual Windows acceptance remains an open verification item.


## 2026-12-27 — P5-05: virtualize the screenshot gallery

**Branch:** `feature/p5-05-gallery-virtualization`  
**Task ID:** P5-05 — Virtualize the gallery  
**Base:** P5-04 merge commit `3706fe1e891021514d7e72b95d7d323a458ff7d4`  
**Implementation commit:** `7c4a7ca5ef440fb42e656aca20400b8a6cf6c5ad`

**Implemented:**
- Replaced the gallery's non-virtualized `ItemsControl` / `WrapGrid` with WinUI `ItemsRepeater` using `UniformGridLayout` inside a bounded-height vertical `ScrollViewer`. The bounded viewport lets the repeater virtualize realized card elements while retaining a responsive wrapping layout.
- Gallery loading now materializes only lightweight capture metadata. It no longer decodes a `SoftwareBitmapSource` for every capture before displaying the gallery.
- The `ElementPrepared` lifecycle starts thumbnail decode for an item when the repeater realizes its card. Cache hits use independent caller-owned copies; cache misses read only the validated persisted thumbnail file, decode to BGRA8, and populate the shared 64 MiB LRU cache.
- The `ElementClearing` lifecycle cancels the card's pending preview request, detaches its image source, and disposes its displayed `SoftwareBitmapSource`. A request identity check prevents an older async decode from assigning an image to a recycled element.
- Clearing a session gallery on collapse, refresh, Undo, or navigation removes its metadata items and causes realized repeater elements to release their display resources. The cache itself remains App-owned and bounded.
- Original images remain unopened by gallery rendering. The gallery uses only project-contained persisted thumbnail paths. Missing/corrupt previews continue to show per-card placeholders.

**Tests:** The existing Windows CI compiles the WinUI/XAML surface and runs the repository test suites. No new Infrastructure test was appropriate for the ItemsRepeater lifecycle itself; the required 500-capture scroll, recycle, cancellation, and memory checks are documented as manual Windows acceptance.

**Verification:** Windows PR Actions run [#52056760152](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52056760152) completed successfully. Toolchain verification, packaged WinUI deployment probe, dependency restore, formatting, Release build, and automated tests all passed. No local Windows build, interactive UI test, or numeric performance measurement is claimed from this environment.

**Manual acceptance:** Pending on Windows 11 x64. Use a disposable 500-capture project with valid thumbnails. Confirm that the repeater realizes only viewport/near-viewport elements, scrolls smoothly to the last capture, releases image sources as cards are recycled, survives rapid scrolling and gallery collapse/reopen without stale images or exceptions, and keeps the cache's `CachedBytes` within the 64 MiB resident budget.

**Merge:** PR [#58](https://github.com/armanpreet-singh/ShotBinder/pull/58) merged at `a1329865e0763a423b04695447b69e3babbc01df` after Windows Actions run [#52056760152](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52056760152) passed all workflow stages.

**Next:** P5-06 — Add single selection. The 500-capture Windows virtualization acceptance for P5-05 and the interactive gallery acceptance for P5-04 remain outstanding.

## 2026-12-27 — P5-06: add single selection to the screenshot gallery

**Branch:** `feature/p5-06-single-selection`  
**Task ID:** P5-06 — Add single selection  
**Base:** P5-05 merge commit `a1329865e0763a423b04695447b69e3babbc01df`  
**Implementation commits:** `49c87426a49a56d543d75e59680c9bb45d6908ee`, `e463ed1a0f737b97449f10fe7513a519e932dd2c`

**Implemented:**
- Each gallery card is now an accessible `ToggleButton` with a descriptive automation name and a visible accent outline while selected.
- The gallery enforces one selected capture at a time. Selecting a different card clears the previous card's checked state and selection outline.
- Selection is stored on the lightweight gallery item by capture identity, not on a realized element. `ElementPrepared` reapplies the model's checked/selected state, so virtualization and element recycling do not transfer selection to a different capture.
- Refresh preserves the selected capture if it is still present in the refreshed metadata. If it no longer exists, the selection resets.
- The gallery status label reports the selected sequence. Collapsing the gallery, switching sessions, navigating away, or undoing the selected capture clears selection.
- Selection is presentation-only. It does not write to SQLite, touch original screenshots, or load full-resolution images.

**Tests:** No new automated UI test project exists for the WinUI interaction surface. Windows PR CI is required for XAML compilation and regression coverage; the documented manual test verifies pointer/keyboard behavior, single-selection exclusivity, refresh, virtualization recycling, and lifecycle clearing.

**Verification:** PR-head Windows Actions run [#52058047845](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52058047845) passed the packaged WinUI 3 deployment probe, dependency restore, formatting, Release build, and automated tests. The earlier failed run stopped at compilation, before tests ran; the namespace fix is included in the merged head. Post-merge integration run [#52058423621](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52058423621) passed toolchain checks, the packaged WinUI 3 deployment probe, dependency restore, formatting, Release build (0 warnings, 0 errors), and 434 automated tests (127 Core + 307 Infrastructure, 0 failed, 0 skipped). No local Windows build or interactive UI acceptance is claimed from this environment.

**Merge:** PR [#59](https://github.com/armanpreet-singh/ShotBinder/pull/59) merged into `feature/v1-development` at `ea415b9e0b05865d8d21cdbdb559b3a744863891`.

**Manual acceptance:** Pending on Windows 11 x64. Follow the P5-06 test in `docs/TESTING.md`. Keep the task unchecked until pointer/keyboard behavior, one-at-a-time selection, virtualization recycling, refresh preservation/reset, clearing after collapse/session switch/navigation/Undo, and read-only behavior are recorded.

**Next:** P5-07 — Add multi-selection, after P5-06 manual Windows acceptance is recorded. P5-04 gallery interaction and P5-05 500-capture virtualization acceptance also remain outstanding.


## 2026-12-27 — CI MSIX packaging workflow (implementation in progress)

**Branch:** `feature/ci-msix-test-packaging`  
**Base:** `feature/v1-development`

**Goal:** Provide a seven-day GitHub Actions artifact containing an installable x64 MSIX of the actual ShotBinder app so a Windows tester does not need a local Visual Studio/Windows SDK installation.

**Repository inspection:**
- Existing `.github/workflows/ci.yml` builds/tests the actual solution on `windows-latest`; it was not modified.
- SDK is pinned to 10.0.405.
- App project uses Windows App SDK 2.7.2, Windows SDK Build Tools NuGet 10.0.26100.9457, x64, `AssemblyName=ShotBinder`, and MSIX tooling.
- Manifest identity is `ShotBinder.App`, publisher `CN=ShotBinder Development`; project currently sets `AppxPackageSigningEnabled=false`.
- Package signing uses an ephemeral self-signed certificate created on the runner. Only the public CER is intended for artifact upload; the temporary PFX is excluded and removed.
- Installer checks dependencies from the generated MSIX manifest and does not equate the .NET 10 runtime with Windows App SDK runtime availability.

**Implemented on branch:**
- `.github/workflows/package-shotbinder.yml`
- `scripts/package/Install-ShotBinder.ps1`
- `scripts/package/Uninstall-ShotBinder.ps1`
- `scripts/package/README-INSTALLATION.md`
- Documentation updates describing CI-generated test packages and local tester workflow.

**Verification:** Pending first GitHub Actions execution. A valid package, successful signature verification, uploaded artifact, artifact size, and local install/launch have not yet been verified. The runtime dependency report will be based on the actual generated MSIX manifest.

**Manual acceptance remains open:** P5-04, P5-05 and P5-06 are not marked accepted. P5-07 has not started.


### First packaging-run result and correction

- Initial package workflow run [#52101594336](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52101594336) failed at the solution restore step, before the actual App MSIX build, manifest inspection, signing, or artifact upload.
- Root cause from the Windows job log: `dotnet restore ShotBinder.sln -p:Platform=x64` forced `Debug|x64`, which is not a declared solution configuration (MSB4126).
- Follow-up fix branch `fix/ci-msix-package-restore` removes the platform override from solution-wide restore. The actual App project build continues to target x64 explicitly.
- No MSIX or signing result is claimed for run #52101594336. A follow-up PR and packaging run are required.


### Second packaging-run result and signature-chain correction

- Packaging run [#52102082815](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52102082815) passed source validation, restore, actual ShotBinder.App MSIX build and generated-manifest inspection. It generated a 30,472,519-byte x64 MSIX with identity `ShotBinder.App` and publisher `CN=ShotBinder Development`.
- The generated manifest declares one framework dependency: `Microsoft.WindowsAppRuntime.2`, publisher `CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US`, minimum version `2.7.2.0`. CI downloaded the official Microsoft Windows App Runtime 2.7.2 x64 installer and its Authenticode signature check passed. The manifest did not declare Microsoft VCLibs.
- MSIX signing with the ephemeral certificate succeeded, but SignTool `verify /pa` failed because the self-signed signer chain terminated at a root not trusted by the runner's Authenticode trust provider. The failure occurred in verification after signing; the package artifact was therefore not uploaded.
- Follow-up branch `fix/ci-msix-signature-chain-validation` temporarily trusts the ephemeral certificate in the runner's `CurrentUser\Root` store only for SignTool verification and removes it during unconditional cleanup. The end-user installer still imports only into `LocalMachine\TrustedPeople`, consistent with Microsoft's test-sideload guidance.
- The installer now accepts PowerShell's `UnknownError` only when the embedded signer exists and matches the supplied public certificate thumbprint. `Add-AppxPackage` performs the authoritative Windows package verification after the exact certificate is trusted in `LocalMachine\TrustedPeople`.
- The workflow's runtime-installer size output now measures the file bytes rather than the path string length.
- No installable artifact, valid SignTool verification, or local installation/launch is claimed yet. A new PR and package run are required.


### 2026-12-27 — Remove certificate dependency from CI test packaging

- Repeated hosted-runner hangs were traced to certificate-store import commands after the actual MSIX had already been built and signed. The final diagnostic run timed out in Import-Certificate to Cert:\CurrentUser\Root; the MSIX signing operation itself reported success.
- The repository's current tester baseline is Windows 11 build 26200. Microsoft documents unsigned MSIX packages for Windows 11 local testing using the reserved publisher OID OID.2.25.311729368913984317654407730594956997722=1 and Add-AppxPackage -AllowUnsigned.
- Switching the package workflow to unsigned test mode removes certificate creation, signing, trust-store mutation, PFX cleanup, and CER distribution. CI changes the publisher only in its temporary runner checkout before building; the repository manifest retains the normal publisher CN=ShotBinder Development.
- Installer validation checks the unsigned manifest identity, absence of AppxSignature.p7x, Windows 11 x64, admin elevation, .NET 10, and the exact framework dependencies declared by the generated AppX manifest. Installation uses Add-AppxPackage -AllowUnsigned.
- This is strictly a test installation path. Production distribution must remove the reserved OID and use a trusted package-signing identity.
- No claim of successful local installation or launch is made until the tester runs the artifact on Windows 11. P5-04/05/06 manual acceptance remains pending; P5-07 remains unstarted.

## 2026-12-28 — PR #71 responsive session and gallery layout: manual acceptance

**Branch:** `feature/v1-development`  
**PR:** [#71 — Make project session and gallery text responsive](https://github.com/armanpreet-singh/ShotBinder/pull/71)  
**Merge commit:** `2c36ef07e0d6a1460ce15453414a7f93d35d99a1`

**Implementation verified:**
- Session title, state, start details, capture status, and capture count use the available card width and wrap instead of being squeezed beside the action controls.
- Session actions use a two-row, three-column layout with wrapping button labels.
- The clipboard/status message has its own row below the project heading instead of appearing over screenshot thumbnails.
- Long project/session labels and gallery captions can wrap; gallery items have additional height for two-line captions.
- The package manifest was advanced to version `0.1.3.0`.

**Manual Windows visual result (user-reported):** On 2026-12-28 the user confirmed that responsiveness is working in the installed Windows app. The supplied screenshot shows the completed `test responsiveness` session, a reported capture count of 7, and gallery thumbnails/captions with no status message covering the thumbnails. This is a manual visual confirmation, not an automated UI test or a complete window-size/DPI matrix.

**Post-merge verification:**
- [Windows CI run #52234522591](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52234522591): completed successfully. The packaged WinUI probe, restore, formatting verification, Release build, and automated test steps all passed.
- [MSIX packaging run #52234522615](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52234522615): completed successfully. The x64 unsigned test MSIX was built, inspected, and uploaded as an Actions artifact.

**Scope and remaining work:** This closes the visual verification for the PR #71 layout correction only. It does not satisfy the separate P5-06 gallery-selection acceptance criteria. Keep P5-06 unchecked until its pointer/keyboard, single-selection, virtualization-recycling, refresh, lifecycle-clearing, and read-only checks are recorded. P5-07 remains dependent on P5-06.

**Next:** Complete the remaining P5-06 manual gallery-selection acceptance, then proceed to P5-07.

## 2026-12-28 — Partial manual gallery acceptance evidence received

**Environment:** User-provided Windows desktop screenshots. The app/package version and Windows build are not visible in the supplied evidence.

**P5-04 — Screenshot gallery: partial pass**
- A populated completed session displays a capture count of 7 and visible gallery cards with sequence labels and stored filenames (captures 1–6 are visible in the supplied viewport).
- A separate Ready session with 0 captures displays the message "No screenshots have been saved to this session yet."
- This confirms basic populated-gallery rendering and the empty-session state only.
- Not yet verified: a project with two sessions in one complete recorded run, missing/corrupt thumbnail placeholders, refresh after a new capture or thumbnail generation, Undo/gallery consistency, collapse/navigation resource release, and read-only preservation of capture metadata and original screenshot bytes.
- P5-04 remains unchecked.

**P5-05 — Virtualization: not tested**
- No 500-capture fixture, realized-element count, rapid-scroll/recycle behavior, cancellation evidence, or measured `ThumbnailBitmapCache.CachedBytes` was supplied.
- P5-05 remains unchecked.

**P5-06 — Single selection: initial-state check passed; remaining acceptance pending**
- The screenshots show the gallery status "No screenshot selected" before a card has been selected.
- Not yet verified: mouse selection, exclusive selection, keyboard Tab/Space/Enter, selection persistence after recycling and Refresh, reset when the selected capture disappears, Undo interaction, clearing after collapse/session switch/navigation, and read-only integrity.
- P5-06 remains unchecked.

**Next:** Finish the remaining P5-04 gallery checks before using the 500-capture fixture for P5-05 and the 20-capture fixture for P5-06. P5-07 remains blocked until P5-06 is fully accepted.

## 2026-12-28 — Open existing project folders and preserve the device-local catalog

**Implementation branch:** feature/open-existing-project-and-catalog-recovery  
**Scope:** P3-04 existing-project discovery and packaged test-install safety.

**Existing-project discovery:**
- Added an **Open existing project** action to the Dashboard empty state and Projects page header/empty state.
- Added ExistingProjectFolderPicker, using the Windows App SDK FolderPicker initialized with the host window ID.
- Added ProjectOpeningService.OpenAsync(string projectRootPath). It requires a real folder with root project.json, loads the descriptor, then delegates to the established read-only project-opening path that verifies .shotbinder/project.db, the exact supported SQLite DDL version, and the matching Projects row.
- The app registers the project in RecentProjectStore only after validation succeeds. Re-opening the same root uses the catalog's existing path/ID de-duplication. No project files are moved or written by the folder-open flow.
- Added two Infrastructure tests: successful direct open from the root with byte-for-byte descriptor/database preservation, and rejection of an unrelated folder without project.json.

**MSIX catalog preservation:**
- Updated Uninstall-ShotBinder.ps1 to copy the packaged recent-project catalog to %LOCALAPPDATA%/ShotBinder/InstallBackup/recent-projects.json before removing the package. The backup is byte-for-byte verified and stored outside the package container.
- Updated Install-ShotBinder.ps1 to back up an existing catalog before replacement; remove/reinstall only when the installed package version is equal to the artifact; use in-place package update when the artifact is newer; refuse downgrades; and restore the external backup only when the installed package has no valid catalog.
- The external catalog backup contains only project IDs, root folder paths, and registration timestamps. It does not contain project databases, screenshots, thumbnails, or exports. Project folders remain at their existing locations.
- Updated the packaged installation README and Windows CI PowerShell syntax-validation path documentation.

**Manual acceptance pending:** Use the Dashboard and Projects folder picker to reopen an existing project after an empty catalog, reject unrelated/invalid folders, verify duplicate registration is prevented, and compare project descriptor/database/original hashes before and after. Then exercise uninstaller backup and installer restore. Do not mark P3-04 complete until these Windows checks pass.

## 2026-12-28 — Repeated gallery Refresh closes package 0.1.4.0; incremental reconciliation added

**User reproduction and diagnostic evidence**
- On package 0.1.4.0, the user reports the first Refresh flickers and the second Refresh closes ShotBinder.
- Packaged log: `%LOCALAPPDATA%/Packages/ShotBinder.App_afhbsz50je2p4/LocalCache/Local/ShotBinder/Logs/shotbinder-20261228.log`.
- The initial gallery load completed with 3 captures. First Refresh request (LoadVersion 3) cleared all 3 gallery items, loaded 3 captures, and logged `Gallery load completed`. The second Refresh request (LoadVersion 4) repeated the full clear/repopulate path and also logged `Gallery load completed`.
- The corrupt thumbnail emitted a caught `COMException (0x88982F50)` warning from `TryLoadThumbnailSourceAsync`; the healthy preview continued to display. No `Critical`, `Unhandled`, or gallery-load failure entry appeared before the process exited.
- This evidence shows the metadata refresh and managed exception path completed. It does not prove the exact native termination site; the failure may occur in the subsequent WinUI/ItemsRepeater preview lifecycle.

**Candidate fix in branch `fix/gallery-refresh-preserve-realized-previews`:**
- Refresh now leaves existing gallery items and realized thumbnail image sources in place while re-reading metadata.
- Reconciles persisted captures by stable capture ID: keeps unchanged cards/previews, inserts newly persisted captures in sequence order, and removes only captures no longer present.
- Preserves selected capture identity if it remains in the refreshed metadata; selection clears when the selected capture was removed.
- Adds a page-level in-flight guard and temporarily disables the Refresh button to prevent overlapping refresh requests.
- Adds diagnostic events for card preparation, card clearing, and successful preview attachment.
- Package version advanced from `0.1.4.0` to `0.1.5.0`.

**Verification status:** Windows CI/MSIX validation and manual Windows regression are pending. This is a targeted stabilization change based on the observed clear/recreate lifecycle, not a proven root-cause diagnosis until the repeated-refresh test passes. Keep issue #74 and P5-04 open until the two-refresh Windows acceptance passes.

## 2026-12-28 — Burst Refresh still exits; keep the gallery-owning session view-model stable

**Additional user reproduction after PR #77 / package 0.1.5.0**
- A single Refresh leaves ShotBinder open and retains the healthy preview plus the missing/corrupt placeholders.
- Rapidly spamming Refresh many times still closes the application.
- Issue #74 remains open.

**Additional code-path finding**
- PR #77 retained the inner `ObservableCollection<CaptureGalleryItem>`, but the handler still replaced the outer `SessionListItem` through `_sessions[index] = ... with { IsGalleryRefreshing = true/false }`.
- `LoadSessionGalleryAsync` also replaced the outer session item after metadata reload to update capture count and selection/status labels.
- The outer session item owns the XAML gallery subtree. Replacing it can recreate the entire session template and native image controls, undermining the inner collection reconciliation.

**Candidate fix in branch `fix/gallery-refresh-stable-session-viewmodel`:**
- Convert `SessionListItem` from an immutable record into a stable `INotifyPropertyChanged` view-model instance.
- Mutate bound properties (capture count, gallery expansion, loading state, status, selection, and action enablement) in place.
- Remove all `with`-expression replacements of session items; only actual session state replacement creates a new item after disposing its gallery.
- Add a 1.5-second page-level cooldown to absorb queued rapid clicks, in addition to the existing single-flight guard and disabled Refresh binding.
- Package version advanced from `0.1.5.0` to `0.1.6.0`.

**Verification:** Windows CI, MSIX packaging, and manual burst-refresh acceptance are pending. The exact native process-exit site is still not proven; this change removes the identified outer-template recreation path and throttles burst input. Keep issue #74/P5-04 open until 10–20 rapid clicks and subsequent spaced refreshes pass on the packaged app and project/original hashes remain unchanged.

## 2026-12-28 — Pause-after-capture crash report and diagnostic instrumentation

**User-supplied reproduction:**
- Installed packaged version: `0.1.6.0`.
- User resumed an existing Paused session, copied/took a screenshot, then clicked Pause; ShotBinder closed.
- Created separate GitHub issue [#79](https://github.com/armanpreet-singh/ShotBinder/issues/79). This is distinct from gallery Refresh issue #74.

**Log observations from `shotbinder-20261228.log` (UTC):**
- Gallery initially loaded 3 captures.
- Gallery Refresh operations completed normally.
- Clipboard pipeline start/stop events occurred at 10:48:25.955, 10:48:27.589, 10:48:28.819, 10:48:29.374, and 10:48:30.215.
- Capture notification submissions for sequences 4 and 5 occurred at 10:48:35.356 and 10:48:35.494, showing that two new captures were committed.
- A clipboard pipeline stop event was written at 10:48:39.436.
- A subsequent gallery load read 5 captures and completed at 10:48:39.892, followed by card preparation events.
- The log does not explicitly identify a Pause button action or the persisted Paused state. Existing code only logged exception type names around the transition; native listener teardown and UI cleanup had no stage markers. The stop event indicates that at least one pipeline disposal completed, but the exact failing action/time cannot yet be assigned from this log alone.

**Diagnostic branch `diagnostics/session-pause-clipboard-shutdown`:**
- Log primary session action requests with current and target state.
- Log lifecycle persistence start/completion.
- Log start/stop pipeline request and results.
- Log clipboard session gate unregistration, native listener window destruction, queue completion, cancellation, worker shutdown, and final cleanup.
- Log capture worker processing/commit/failure with capture ID, sequence and session ID.
- Log gallery resource disposal and session view-model replacement following a lifecycle transition.
- Log full exceptions and stack traces from transition and pipeline-disposal boundaries, including a final safety boundary on the async-void UI event handler.
- Bump package version from `0.1.6.0` to `0.1.7.0`.

**Verification pending:** Windows CI, MSIX packaging, and one controlled Pause-after-capture test. Do not repeat the crash sequence before the diagnostic package is installed. Keep issue #79 open; this branch adds diagnostics, not a claimed root-cause fix.

## 2026-12-28 — Pause-after-capture manual retest passed

- PR #80 merged to `feature/v1-development` as `20098150cc91dc765eda5fcfa2efffdf2f6869ae`.
- Post-merge Windows CI [#52280214949](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52280214949) passed.
- Post-merge MSIX packaging [#52280214929](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52280214929) passed and uploaded the `ShotBinder-Windows-x64-MSIX` artifact.
- The diagnostic package version is `0.1.7.0`. The user's screenshot did not show the installed version, so the manual run is recorded as following the PR #80 diagnostic release without independently asserting the installed version from the screenshot.
- User confirmed that the resumed-session capture followed by Pause is now working. Screenshot evidence shows ShotBinder remains open, the session status is **Paused**, and the gallery displays **8 captures**.
- Issue [#79](https://github.com/armanpreet-singh/ShotBinder/issues/79) was closed as no longer reproducing in the latest manual retest. The precise native failure mechanism was not conclusively isolated; reopen the issue if the failure returns.
- Gallery Refresh burst/stress issue #74 remains separate and open pending its own acceptance.

## 2026-12-28 — Gallery Refresh manual retest confirmed working

- The user confirmed that gallery **Refresh is now working properly** on the latest integrated ShotBinder build.
- This follows the Refresh lifecycle changes merged in PR [#77](https://github.com/armanpreet-singh/ShotBinder/pull/77) and PR [#78](https://github.com/armanpreet-singh/ShotBinder/pull/78): capture-ID-based reconciliation, stable session view-model instances, in-place property updates, a single-flight guard, and a 1.5-second post-refresh cooldown.
- The user had previously reported that repeated Refresh clicks closed the app. The latest confirmation indicates that the Refresh failure is no longer reproducing in their manual use.
- The exact installed package version and number/timing of clicks in this final confirmation were not separately captured. Do not characterize it as a measured 10–20-click stress run.
- GitHub issue [#74](https://github.com/armanpreet-singh/ShotBinder/issues/74) was closed based on the user's manual confirmation.
- **Remaining gallery work:** Undo/add/remove reconciliation, large-gallery virtualization, native resource-release behavior, and project/original file-integrity checks remain separate acceptance items. P5-04 remains open until its full manual acceptance checklist is complete.

## 2026-12-28 — Snipping Tool duplicate capture report and clipboard deduplication

**User report:**
- While a session is Capturing, pressing Print Screen opens Snipping Tool; after selecting/cropping and confirming one screenshot, ShotBinder sometimes counts two captures for that one user operation.
- The supplied screenshot showed five captures, including two similar portrait-shaped wallpaper previews corresponding to the report.
- Created separate GitHub issue [#81](https://github.com/armanpreet-singh/ShotBinder/issues/81).

**Code finding:**
- `ClipboardCapturePipeline.OnClipboardUpdated` previously copied and enqueued every image-bearing `WM_CLIPBOARDUPDATE` notification without checking whether it represented the same clipboard state or image payload.
- The 20-screenshot integration proof intentionally models 20 distinct clipboard states; its fake clipboard now increments the simulated sequence number for each distinct capture.

**Candidate fix in branch `fix/capture-dedupe-snipping-tool-clipboard`:**
- Extend `IClipboardDataApi` with `GetClipboardSequenceNumber`, implemented using the Win32 API.
- Attach the clipboard sequence number to each copied `ClipboardImageData`.
- Add `ClipboardImageDuplicateFilter`: repeated non-zero sequence numbers are always ignored; identical payload hashes received under a new sequence within 1.5 seconds are also ignored. A zero sequence falls back to payload comparison.
- Different payloads are accepted immediately, even inside the duplicate window. An identical image intentionally copied again after 1.5 seconds is accepted as a new capture.
- Log each suppressed duplicate with session ID, clipboard sequence, source format, and payload size.
- Added seven focused Infrastructure tests for sequence repeats, successive identical payloads, different image payloads, expired windows, zero-sequence fallback, empty payload, and UTC validation. Updated the clipboard copier and 20-image proof fakes.
- Bumped the Windows test package from `0.1.7.0` to `0.1.8.0`.

**Verification pending:** Windows CI, MSIX packaging, and the packaged Snipping Tool manual acceptance in `docs/TESTING.md`. Keep issue #81 open until one Snipping Tool crop creates exactly one capture and distinct rapid screenshots are still accepted.

## 2026-12-28 — 47-capture gallery evidence and keyboard focus-order issue

- User supplied a Windows screenshot showing the `Gallery performance` session with **47 captures**, a selected Capture 4, and a multi-row gallery. User confirmed the performance test was fine. Record this as positive responsive-gallery evidence for a 47-capture fixture only; do not mark the dedicated 500-capture virtualization acceptance P5-05 complete.
- User reports that after selecting a capture, pressing Tab moves focus to the left Dashboard/Projects navigation items rather than advancing among capture cards. The primary selected page remains vulnerable to accidental navigation during intended gallery interaction.
- Created [issue #83](https://github.com/armanpreet-singh/ShotBinder/issues/83).
- Code finding: gallery cards are ToggleButtons inside a WinUI ItemsRepeater, whose documented default `TabFocusNavigation` is `Once`. This makes the repeater behave as one tab-navigation stop rather than exposing each capture ToggleButton in the local tab sequence.
- Candidate fix in branch `fix/gallery-tab-focus-navigation`: set `ItemsRepeater.TabFocusNavigation=Local`; explicitly enable `XYFocusKeyboardNavigation`; set each card ToggleButton as a tab stop; and explicitly set `NavigationView.SelectionFollowsFocus=Disabled`.
- Bump Windows test package from `0.1.8.0` to `0.1.9.0`.
- **Verification pending:** Windows CI/MSIX and manual test with at least 20 captures: Tab/Shift+Tab traversal in order, Space/Enter single selection, arrow-key directional focus, sidebar remains inactive until focus leaves the gallery. P5-06 remains unchecked.

## 2026-12-28 — Gallery keyboard focus retest passed; issue #83 closed

- PR [#84](https://github.com/armanpreet-singh/ShotBinder/pull/84) merged to `feature/v1-development` as `3bbee4a645b23ec97157b686323ae44bd2339a60`.
- Post-merge Windows CI [#52331326743](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52331326743) and MSIX packaging [#52331326718](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52331326718) both passed for the PR #84 head.
- User confirmed that the gallery keyboard navigation now works. This resolves the reported symptom where Tab moved focus to the Dashboard/Projects sidebar instead of navigating capture cards.
- The merged change applies local tab navigation to the gallery ItemsRepeater, enables XY directional focus, makes capture ToggleButtons explicit tab stops, and prevents NavigationView selection from following focus.
- GitHub issue [#83](https://github.com/armanpreet-singh/ShotBinder/issues/83) closed based on the user's manual confirmation.
- P5-06 remains open because the user has not yet confirmed all remaining behaviors: Space/Enter activation and single-selection exclusivity, selection through recycling, preservation/reset after refresh, Undo behavior, gallery lifecycle clearing, and no-mutation integrity.
- P5-05 remains open: the user confirmed a responsive 47-capture gallery, but the separate 500-capture virtualization acceptance has not been completed.
- Issue #81 (Snipping Tool duplicate capture suppression) remains open pending the dedicated packaged 0.1.8.0 manual test that one crop creates one capture while distinct rapid crops are retained.

## 2026-12-28 — Snipping Tool duplicate-capture retest passed; issue #81 closed

- PR [#82](https://github.com/armanpreet-singh/ShotBinder/pull/82) merged to `feature/v1-development` as `62ff1f5ca23bf9013fa16db31a51ff3107dcb597`.
- PR #82 Windows CI run [#52298203198](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52298203198) passed for commit `0f8481282387f8cbbd96619c0ab20779250aae49`.
- PR #82 MSIX packaging run [#52298203220](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52298203220) passed and uploaded `ShotBinder-Windows-x64-MSIX` (artifact ID `18052036023`).
- PR #82 introduced Win32 clipboard sequence-number tracking and a 1.5-second identical-payload filter. Different screenshot payloads remain eligible immediately; identical content after the duplicate window is accepted as a later intentional capture.
- The current integrated package manifest is `0.1.9.0`; the duplicate-detection change from package 0.1.8.0 is included in this later integrated build.
- User confirmed on 2026-12-28 that Snipping Tool duplicate capture is now fixed on the latest integrated build.
- GitHub issue [#81](https://github.com/armanpreet-singh/ShotBinder/issues/81) closed based on the user's manual confirmation. The exact package version used for that manual retest and detailed 20-real-screenshot/lifecycle outcomes were not separately supplied.
- P4-15 remains unchecked until 20 real Snipping Tool screenshots, distinct rapid-capture acceptance, notifications, Pause/Resume/Complete listener behavior, tray hide, explicit Exit, and restart consistency are all recorded.

## 2026-12-28 — Full capture and gallery acceptance confirmed

The user confirmed that all previously outstanding capture/gallery test items discussed in this development cycle are now working:

- **P4-15:** real Snipping Tool capture flow, duplicate suppression, distinct rapid screenshots, clipboard notifications, and session/clipboard lifecycle checks.
- **P5-04:** gallery rendering, empty state, missing/corrupt thumbnails, Refresh, Undo/add/remove behavior, preview resource handling, and project/original integrity.
- **P5-05:** virtualized gallery performance, including the 500-capture acceptance test.
- **P5-06:** mouse/keyboard selection, Tab/Shift+Tab, arrow-key focus, Space/Enter, single-selection exclusivity, refresh/recycling behavior, Undo, lifecycle clearing, and read-only integrity.

These four roadmap tasks are now marked complete based on the user's explicit manual confirmation. No individual per-test measurements, exact package versions, or profiling traces were supplied in this confirmation, so the record does not invent them.

Related crash/behavior issues #74 (gallery Refresh), #79 (pause after capture), #81 (duplicate Snipping Tool captures), and #83 (gallery keyboard focus) are all closed. A current repository open-issue search returned no open issues.

## 2026-12-28 — User confirmed all remaining capture/gallery checks pass

- The user clarified that all remaining items previously listed as outstanding are now fixed and passing.
- Marked P4-15, P5-04, P5-05, and P5-06 complete in ROADMAP.md.
- P4-15: user confirms 20 real Snipping Tool captures, one operation/one capture behavior, distinct rapid screenshots, notification behavior, Pause/Resume/Complete, tray, Exit, and restart checks.
- P5-04: user confirms gallery rendering and empty state, missing/corrupt previews, Refresh, live additions, Undo/removal, preview resource cleanup, and project/original integrity.
- P5-05: user confirms virtualized scrolling and the 500-capture performance scenario.
- P5-06: user confirms mouse/keyboard navigation, Tab/Shift+Tab, directional focus, Space/Enter, single-selection exclusivity, refresh/recycling, Undo, lifecycle clearing, and data integrity.
- This is recorded as user-confirmed manual acceptance. Exact per-test metrics, memory figures, capture counts, package versions for each run, and detailed run logs were not included in the final confirmation and are not fabricated.
- Related GitHub issues #74, #79, #81, and #83 are closed. Repository search returned no open issues.
- Next roadmap feature after P5-06 is P5-07: multi-selection.

## 2026-12-28 — P5-07 multi-selection implementation candidate

- Started P5-07 in branch `feat/gallery-multi-selection`.
- Added pure Core `CaptureSelectionState` with ordered ID-based semantics:
  - plain click replaces selection;
  - Ctrl+click toggles a single capture;
  - Shift+click selects a contiguous range from the active anchor;
  - Ctrl+Shift+click adds a contiguous range;
  - Ctrl+A selects every capture in the expanded gallery;
  - Escape clears the selection.
- Each `SessionListItem` owns its transient selection state. The gallery reports a single selected sequence or an aggregate selected count, and selected cards receive the existing accent outline / checked ToggleButton state.
- Refresh reconciles the selection against persisted capture IDs, retaining still-existing selections and dropping removed IDs. Undo removes only the deleted capture from the selected set. Collapsing the gallery clears the transient selection.
- Added 12 Core tests for replacement, Ctrl toggle, range selection/shrink, additive range, select-all, reconciliation, clear, missing anchor fallback, unknown IDs, and duplicate IDs.
- Added a P5-07 Windows manual acceptance procedure covering mouse/keyboard modifiers, Ctrl+A, Escape, Refresh, Undo, virtualization/recycling, and read-only integrity.
- Bumped Windows test package from `0.1.9.0` to `0.1.10.0`.
- **Verification pending:** Windows CI, MSIX packaging, and manual Windows P5-07 acceptance. Keep roadmap P5-07 unchecked until the packaged test passes.


## 2026-12-28 — P5-08 drag/drop capture reorder implementation

- Started P5-08 on branch `feat/gallery-drag-drop-reorder`, based on the integrated P5-07 merge commit.
- Added pure Core `CaptureSequenceOrder.MoveBefore` to move stable capture IDs without mutating the input order. Added eight tests covering upward/downward moves, same-item drops, input immutability, unknown IDs, empty/duplicate IDs, and null input.
- Added Infrastructure `CaptureReorderService`. It validates the project descriptor and database metadata, reloads the expected session snapshot, computes the new order from stable IDs, then updates sequence values in one SQLite transaction. Existing sequence values are moved above the current maximum before assigning final values, avoiding collisions with the unique `(SessionId, Sequence)` constraint.
- Added `CaptureRepository.UpdateSequenceAsync`, scoped by both capture and session IDs and requiring a caller-owned transaction.
- The App exposes the reorder service through the same capture-operation semaphore used by capture commits, thumbnail persistence, and Undo. This serializes order changes against concurrent capture/thumbnail/Undo operations without adding a background worker or schema migration.
- Gallery cards use WinUI drag/drop. A drop is accepted only within the same session; dragging is rejected while more than one capture is selected. The view-model collection is moved by stable ID, and mutable capture metadata raises binding notifications for updated sequence labels. Retained gallery item instances and thumbnail preview resources are reused where WinUI virtualization permits.
- Updated Undo to remove the chronologically newest capture by `CapturedUtc` rather than its visual sequence. After deletion it compacts remaining display sequence values in the same SQLite transaction, preserving one-based contiguous numbering.
- Added Infrastructure tests for sequence-update transaction rollback/session isolation and for reordering without moving originals followed by Undo of the most recently captured item.
- Bumped the Windows test package from `0.1.10.0` to `0.1.11.0`.
- **Verification pending:** branch CI, MSIX packaging, and batched manual Windows acceptance for P5-07/P5-08. Neither P5-07 nor P5-08 is marked complete pending that combined manual test cycle.


## 2026-12-28 — P5-09 capture rename implementation

- Started P5-09 on stacked branch feat/gallery-capture-rename, based on P5-08 branch head c2bd88e3b784158e3812d9368e1319c373d52760. PR #86 remains separate and unmerged.
- Added optional CaptureItem.DisplayName with a 120-character maximum. Null means the UI should use the automatic Capture N label. The value is independent from immutable capture IDs, sequence, timestamps, original paths, thumbnail paths, dimensions, hashes, and file bytes.
- Extended CaptureRepository insert/read/update mapping and added a session-scoped UpdateDisplayNameAsync transaction method.
- Added CaptureRenameService to validate project and expected-session identity, normalize blank input to null and trim names, then update the selected capture in a SQLite transaction. The service shares the operation gate with capture commit, thumbnail persistence, reorder, and Undo.
- Added a gallery context-menu command and F2 shortcut. The rename dialog limits entry length, shows the current value, and treats blank input as restore automatic name. Multi-selection must be cleared before renaming one item.
- Bumped SQLite DDL schema version from 1 to 2. The sequential migration adds nullable checked Captures.DisplayName in its own transaction. Project opening validates the descriptor and stored Project identity before automatically applying supported old-schema migrations. New projects are created directly at schema v2; project metadata SchemaVersion remains unchanged.
- Updated the P5-08 reorder copy operation to preserve DisplayName when it clones capture metadata.
- Added Core validation tests, repository set/reset tests, v1-to-v2 migration/data-preservation tests, project-open auto-migration tests, and an integration test that hashes the original and thumbnail bytes before and after rename/reset.
- Bumped the Windows test package from 0.1.11.0 to 0.1.12.0.
- Verification pending: feature-branch Windows CI, MSIX packaging, and batched manual acceptance for P5-07/P5-08/P5-09. All three roadmap items remain unchecked until that combined Windows test cycle passes.


## 2026-12-28 — P5-10 delete-to-project-trash implementation

- Started P5-10 on stacked branch `feat/gallery-delete-to-trash`, based on the P5-09 PR #87 head. PR #87 remains open and unmerged; PR #86 remains open and unmerged.
- Added SQLite DDL schema v3 migration. The new `CaptureTrash` table stores the original capture ID, session, display sequence, captured timestamp, capture method, canonical original/thumbnail paths, dimensions, size, MIME type, hash, source app, optional display name, deletion timestamp, operation ID, and trash directory. Session foreign keys preserve project/session consistency.
- Added `CaptureTrashRepository` and `CaptureTrashService`. The service validates the selected project and session, resolves and checks canonical project-relative paths, moves originals and available thumbnails into `.shotbinder/trash/{operationId}/{captureId}`, writes a recovery metadata record, removes active capture rows, and compacts the remaining session sequence numbers in a single SQLite transaction.
- Reorder, rename, trash, capture commit, thumbnail persistence, and Undo share the same capture-operation semaphore through `CaptureCommitService`.
- File moves are tracked and rolled back in reverse order if metadata persistence fails. A foreign-key restriction from a derived asset or comparison is reported clearly and the original/thumbnail files are returned to their canonical locations. Trashed metadata is retained for future restoration; this chunk does not add a restore UI or permanent-delete operation.
- Gallery cards expose Move to project trash in the context menu and respond to the Delete key. If the focused card belongs to the current multi-selection, all selected capture IDs are moved together; otherwise only that card is moved. A confirmation dialog precedes every move, thumbnails are evicted from the cache, retained gallery cards are reconciled by stable ID, and active sequence labels are refreshed.
- Added integration tests for multi-capture trashing, original/thumbnail byte preservation in trash, metadata preservation, sequence compaction, and rollback when a derived asset prevents deletion. Extended schema migration and project-opening tests to confirm schema v3 exists after v1 project upgrade.
- Bumped the Windows test package from `0.1.12.0` to `0.1.13.0`.
- **Verification pending:** Windows CI and MSIX packaging for the P5-10 stacked branch, plus batched manual Windows acceptance for P5-07 through P5-10. None of these tasks is marked manually complete.


## 2026-12-28 — P5-11 selected image details panel

- Started P5-11 on branch `feat/gallery-image-details`, stacked on P5-10 branch head `a539a87e53a12ee566984756b77a5087f4819d56`. PR #88 remains open and unmerged.
- Added a details panel within each expanded session gallery. The panel is visible only when exactly one capture is selected; no-selection and multi-selection states keep it collapsed.
- The panel shows display name/sequence, original dimensions, formatted original file size, MIME type, capture method, local capture time, source application, original filename and project-relative path, and content hash.
- Detail values are projected from the existing CaptureItem metadata through CaptureGalleryItem properties. Capture item notifications refresh the panel after rename/reorder without replacing item models. Selecting an item or changing selection updates the selected-details binding through the existing SynchronizeGallerySelection path.
- No original image is opened or decoded, no new cache is added, no SQLite schema change is made, and no additional file I/O occurs for the details panel.
- Bumped the Windows test package from `0.1.13.0` to `0.1.14.0`.
- **Verification pending:** feature-branch Windows CI and MSIX packaging for the stacked PR, plus batched manual acceptance for P5-07 through P5-11. P5-11 remains unchecked until the combined Windows test cycle passes.


## 2026-12-28 — P5-12 on-demand full-resolution viewer

- Started P5-12 on branch `feat/gallery-full-resolution-viewer`, stacked on P5-11 branch head `b270e6636474b4b29c32f30edf81e56953435108`. PR #89 remains open and unmerged.
- Added a full-resolution viewer opened by double-clicking a gallery card or choosing View full resolution from its context menu.
- The viewer opens only the stable-ID capture's canonical `Originals/{sessionId}/{captureId}.png` path. It validates the path remains inside the project, the original exists, its byte size matches persisted metadata and does not exceed 256 MiB, WIC dimensions match stored capture dimensions, and the pixel count does not exceed the existing 64-million-pixel limit.
- WIC decodes one original into a BGRA8 SoftwareBitmap only when requested. The dialog displays at native 100% size in a scrollable viewport with a 10–300% zoom slider. It does not use thumbnails or add a persistent viewer cache.
- The input stream is disposed after decode; after the viewer dialog closes, the Image source is detached and the SoftwareBitmap is disposed. Failure paths also release any decoded bitmap and leave original/thumbnail/database data unchanged.
- Bumped the Windows test package from `0.1.14.0` to `0.1.15.0`.
- **Verification pending:** Windows CI for the stacked P5-12 branch; batched manual acceptance for P5-07 through P5-12. P5-12 remains unchecked until the combined Windows test cycle passes.


## 2026-12-28 — P5-13 gallery sorting and filtering implementation

- Started P5-13 on branch `feat/gallery-sorting-filtering`, stacked on P5-12 branch head `79ed7e59898ba0f42e9f890cc5bd9cc9b58e0620`. PR #90 remains open and unmerged.
- Added Core `CaptureGalleryView` and `CaptureGallerySortMode` as a pure presentation projection. Supported modes are persisted Manual order, Newest first, Oldest first, Largest first, and Name A to Z. Unnamed captures sort by the same automatic Capture N label shown by the UI.
- Search is case-insensitive and matches custom display name, automatic sequence label, filename, project-relative path, source application, MIME type, capture method, content hash, and dimensions. Filtering can be combined with every sort mode.
- Added a session-scoped `VisibleCaptures` collection separate from canonical `Captures`. The ItemsRepeater binds to the projection; canonical captures and persisted `Sequence` values remain untouched. Projection reconciliation reuses existing `CaptureGalleryItem` objects and preview state by stable capture ID.
- Search/sort controls live inside each session gallery. Changing the view clears selection so hidden filtered items cannot be affected by Delete/trash or bulk commands. Range selection and Ctrl+A use the visible order/results.
- Drag/drop reorder is rejected while a filter is active or any non-manual sort mode is selected; users must return to unfiltered Manual order first. This prevents a visual sort from accidentally rewriting the persisted manual sequence.
- Added Core tests for manual/newest/oldest/largest/name order, filtering across metadata, combined filter/sort, blank/no-match filters, duplicate IDs, unsupported modes, and input immutability.
- No database migration, image reads, thumbnail decode, file writes, or persisted order updates were introduced by sort/filter.
- Bumped Windows test package from `0.1.15.0` to `0.1.16.0`.
- **Verification pending:** feature-branch Windows CI. Batched manual acceptance for P5-07 through P5-13 remains pending; all those roadmap tasks stay unchecked.


## 2026-12-29 — P5-08 WinUI drag/drop acceptance fix

- The user accepted the packaged gallery features P5-07 and P5-09 through P5-13, but reported that P5-08 drag/drop did not work in the first packaged 0.1.16.0 build.
- Inspection found that the thumbnail/card content Grid was hit-testable inside the outer ToggleButton, while `CanDrag`, `AllowDrop`, and all drag/drop event handlers were attached to the outer card.
- Set the inner card content Grid to `IsHitTestVisible="False"`, routing pointer hit-testing to the card that owns drag/drop. Added log events for drag start and drop receipt to distinguish gesture initiation from target delivery if the issue recurs.
- User confirmed that drag/drop works in the corrected package. P5-08 manual acceptance is complete, and P5-07 through P5-13 are now accepted as a batch.
- The correction was integrated by PR #92 into `feature/v1-development`. Integration commit: `e9194b7389f8df455a41dd4be4a808e2a08185b9`. Windows CI run [#52454919805](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52454919805) and Windows MSIX package run [#52454919804](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52454919804) passed.
- The package is an unsigned development acceptance build, not a signed public release installer.


## 2026-12-29 — P6-01 ingest metadata verification

- Verified the ingest path persists UTC capture time, pixel width/height, saved byte size, normalized MIME type, capture method, canonical project-relative original path, and one-based session sequence.
- Strengthened `CaptureCommitServiceTests.CommitsImportedFileAsManualImportWithoutChangingSourceFile` to assert the UTC offset and persisted metadata fields alongside source-file integrity and content hash.
- Invalid and unsupported image imports continue to return a clear user-facing status instead of creating a capture record.
- PR #94 merged into `feature/v1-development` at `9c1f92fd9a110ccf45a32e2ded14a7031789b84a`. Windows CI run [#52472319647](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52472319647) passed the packaged WinUI probe, restore, formatting, Release build, and automated tests.

## 2026-12-29 — P6-02 exact saved-file fingerprints

- Verified that `CaptureCommitService` reads the canonical saved original with a sequential FileStream and 64 KiB buffer. It compares each disk chunk with the validated normalized PNG while incrementally calculating SHA-256; it does not load all project originals or entire original files into memory; only the bounded 64 KiB buffer is used for disk verification and hashing.
- The persisted fingerprint format is `sha256:` plus lowercase hexadecimal and is stored in `Captures.Hash`.
- Added `AssignsTheSameSha256FingerprintToDistinctCapturesWithIdenticalSavedBytes`, which commits distinct capture IDs/paths with identical bytes and verifies the saved originals and SQLite fingerprints match the expected SHA-256 value.
- PR #95 merged into `feature/v1-development` at `866d02a37e31dc501241e29eedf641fb792c7b40`. Windows CI run [#52473261979](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52473261979) passed the packaged WinUI probe, restore, formatting, Release build, and automated tests.


## 2026-12-29 — P6-03 exact duplicate handling implementation merged

- Added `CaptureRepository.ListByHashAsync` to find exact persisted fingerprints in the current project's `Captures` metadata without opening existing original files.
- `CaptureCommitService` now performs a project-scoped exact-hash preflight while holding the shared commit gate. The App prompts with **Skip duplicate** and **Keep another copy**. Both clipboard capture and manual image import use the same callback.
- Skip closes the candidate file handle, discards only the newly staged uncommitted candidate original, and creates no capture row. It does not delete or modify any pre-existing capture, original, or thumbnail. Keep commits a new capture ID/path with the same hash.
- Added Infrastructure integration tests for a cross-session duplicate being skipped and a same-session duplicate being kept. The tests verify matching persisted hashes, distinct IDs/paths, no new row on Skip, and byte-for-byte integrity of the pre-existing original.
- Bumped the packaged Windows test build to **0.1.17.0**. PR #96 merged into `feature/v1-development` at `aa38fc848a7b21ec619cedcbf39cd56e2a162226`.
- Windows CI [#52493489615](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52493489615) passed formatting, Release build, and automated tests. MSIX packaging [#52493489563](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52493489563) passed package inspection/hygiene and uploaded artifact [ShotBinder-Windows-x64-MSIX](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52493489563).
- **Manual acceptance is still pending:** the packaged Skip/Keep UI procedure is recorded under P6-03 in `docs/TESTING.md`. No claim is made that the user has run that Windows test yet.


## 2026-12-29 — P6-04 clipboard owner source metadata implementation

- Extended the clipboard API boundary to identify the process that owns the current clipboard. The Win32 adapter follows `GetClipboardOwner` → `GetWindowThreadProcessId` → `OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION)` → `QueryFullProcessImageNameW`.
- `FileVersionInfo.FileDescription` is preferred as the display name; the process executable name is the fallback when version metadata is missing. Generic Windows broker processes (Application Frame Host, Runtime Broker, Shell Experience Host, Start Menu Experience Host, svchost, and dwm) and inaccessible/vanished owners return no attribution.
- `ClipboardDataCopier` snapshots only the owner PID while the clipboard is open, then closes the clipboard before queueing the image. The single-reader capture worker reads the process executable metadata and carries the resolved name through `ClipboardImageData` to commit. An unavailable owner or expected lookup failure is normalized to `Unknown`; the image copy continues. `ClipboardCaptureProcessor` stores that value in `CaptureItem.SourceAppName`, which is already shown in the gallery's Source application detail.
- Source identification uses the actual clipboard owner HWND. No `GetForegroundWindow` lookup or foreground-app heuristic is present. Manual image imports leave SourceAppName NULL because they have no clipboard owner.
- Added fake-API tests for a known owner, missing owner, and owner-PID lookup failure; assertions confirm the UI-thread copier does not query executable metadata. The 20-capture clipboard pipeline integration proof asserts process-name lookup happens only after clipboard close, persists the resolved name, and maps a worker lookup exception to `Unknown`. Extended the 20-capture clipboard pipeline integration proof to assert source metadata is present on committed and reloaded SQLite records.
- Added the P6-04 manual Windows test procedure to `docs/TESTING.md` and documented the native API chain and fallback behavior in `docs/WINDOWS_INTEGRATION.md`.
- Bumped the packaged Windows test build to **0.1.18.0**. PR #97 merged into `feature/v1-development` at `ae3c68d0c8bc8ea21fc9ea47cb4e0f9bedcee904`. Final-head Windows CI [#52496593703](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52496593703) and actual ShotBinder MSIX packaging [#52496593710](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52496593710) passed. Packaged Windows manual attribution acceptance is pending; P6-04 is not marked complete yet.

## 2026-12-29 — P6-05 editable filename suggestions

- Added Core `CaptureFileNameSuggestion`, which builds a Windows-safe display-name suggestion from the stable capture sequence, local capture timestamp, and source application when known. A null or `Unknown` source is omitted; source labels are bounded so the suggestion remains within the 120-character display-name limit.
- Updated the existing F2/context-menu rename dialog to prefill the editable suggestion for captures without a custom display name. Existing custom names remain editable as before. Saving persists only `Captures.DisplayName`; Cancel does not persist anything, and blank Save restores automatic `Capture N` numbering.
- The UI explicitly states that this is a gallery display name: the original filename/path, capture ID, content hash, and image bytes are not changed. No new SQLite column/migration, OCR, or network lookup is introduced.
- Added Core tests for source/time/sequence composition, missing/Unknown source, filename sanitization, source label length bounds, and capture metadata immutability. Extended the repository display-name test to assert capture ID stability alongside original/thumbnail path, hash, and sequence.
- Bumped the packaged Windows test build to **0.1.19.0**. PR [#98](https://github.com/armanpreet-singh/ShotBinder/pull/98) merged into `feature/v1-development` at `407d0e326dec769f40f99c77ab5ae5094031e71f`. Final-head Windows CI [#52499075762](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52499075762) and actual ShotBinder MSIX packaging [#52499075631](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52499075631) passed. Packaged Windows manual suggestion/immutability acceptance is pending; P6-05 remains unchecked.


## 2026-12-29 — P6-06 Windows OCR feasibility diagnostic

- Added `WindowsOcrFeasibilityProbe` in the App layer only. It is launched explicitly from Settings and never subscribes to capture events or runs during capture, project open, startup, or idle.
- The diagnostic requires MSIX package identity, enumerates locally installed Windows OCR languages, and requests the `en-US` engine. It renders a synthetic sample with WinUI `RenderTargetBitmap`, converts the BGRA8 premultiplied pixel buffer to `SoftwareBitmap`, validates `OcrEngine.MaxImageDimension`, and calls `RecognizeAsync`.
- The test passes only when OCR recovers both `SB-2048` and `42.75`. It displays package family, available OCR languages, sample dimensions, elapsed recognition time, and text output. Recognized text is not persisted or written to logs.
- Failure modes are surfaced for absent package identity, absent OCR language pack/engine, empty or oversized bitmap, and API/runtime exceptions. The app performs no network request; the required Windows OCR language feature must already be installed before an offline test.
- No capture, Core, Infrastructure, SQLite, or dependency-manifest changes are introduced for OCR indexing. P6-07 remains blocked on a successful packaged offline test and separate approval of opt-in OCR.
- Bumped the packaged Windows test build to **0.1.20.0**. PR [#99](https://github.com/armanpreet-singh/ShotBinder/pull/99) merged into `feature/v1-development` at `995536ce5edb54b301e389be826ff023a1114f9e`. Final-head Windows CI [#52500704354](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52500704354) and actual ShotBinder MSIX packaging [#52500704346](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52500704346) passed. The unsigned MSIX artifact is available from package run #52500704346 (artifact SHA-256: `8afc98b3cc4bb9b2132d4dbfa8cc5721022b599c1ac17d0c0235dde6a3fd1c2e`). Packaged offline runtime acceptance remains pending; P6-06 is not marked complete yet.

# Development setup

## Product test baseline

- Product test and acceptance OS baseline: Windows 11 x64.
- Target architecture: x64.
- Exact minimum Windows build: to be recorded after Windows App SDK/API compatibility validation and before release.
- The user confirmed that Windows 10 Enterprise 22H2 and Windows 11 Home are dual-boot installations on the same physical x64 PC.
- The 2026-12-24 hardware inventory applies to both OS installations: AMD Ryzen 3 5425U, 4 physical / 8 logical cores, and 15.35 GiB RAM. The Windows 11 version/full build and its system-volume capacity/free space are still pending.
- Product test baseline: Windows 11 Home x64. No product launch/acceptance test is recorded yet.

## Pinned SDK baseline

The versions below were verified against Microsoft's official release pages on 24 December 2026:

| Component | Pinned version | Status |
|---|---:|---|
| .NET SDK | 10.0.405 | Exact SDK selected for builds |
| .NET runtime | 10.0.16 | Latest .NET 10 LTS servicing runtime at baseline |
| Windows App SDK | 2.7.2 | Latest Stable channel release at baseline |
| Architecture | x64 | Initial target |

.NET 10 is an active LTS release with support through 14 November 2028. The SDK version is pinned in root `global.json`; CI uses the same exact SDK. The WinUI app project references Windows App SDK version 2.7.2. Do not use Preview or Experimental builds in production projects.

Official references:
- [.NET 10 downloads and SDK versions](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy)
- [Windows App SDK downloads](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/downloads/)
- [Windows App SDK release channels](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/stable-channel)
- [Visual Studio WinUI application development workload](https://learn.microsoft.com/en-us/visualstudio/install/workload-component-id-vs-community)
- [Visual Studio workload installation guidance](https://learn.microsoft.com/en-us/visualstudio/get-started/csharp/tutorial-wasdk)

Recheck the stable servicing versions when creating the WinUI project and before release. Update `global.json`, CI, project package references, and this document together when intentionally taking a newer supported patch.

## Required toolchain

Install Visual Studio with both of these workloads in the same complete Visual Studio instance:

- **.NET desktop development** — `Microsoft.VisualStudio.Workload.ManagedDesktop`.
- **WinUI application development** — `Microsoft.VisualStudio.Workload.Universal`.

Also install .NET SDK 10.0.405 and a Windows 10/11 SDK compatible with the selected Windows App SDK and eventual minimum supported Windows build. V1 uses packaged WinUI 3 MSIX deployment, so install the Visual Studio MSIX packaging tools and Windows SDK packaging components on the development machine. The CI probe confirms the hosted runner has a usable packaged build path; it does not verify this developer machine.

### Verified CI build environment (24 December 2026)

The P0-02 check passed in GitHub Actions run [51604470102](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51604470102):

| Component | Verified value |
|---|---|
| Runner OS | Windows Server 2025, build 10.0.26100 |
| Runner image | windows-2025-vs2026, image 20261213.340.1 |
| Visual Studio | 18.13.12503.80 |
| .NET SDK | 10.0.405 |
| .NET runtime | 10.0.16 |
| Visual Studio workloads | ManagedDesktop and Universal |
| Windows SDK | 10.0.26100.0 |

This satisfies the P0-02 repository build-environment check. It does not assert that the developer's separate personal PC has the same toolchain or that the application itself has been launched on this runner.

The repository includes a read-only verifier:

~~~powershell
pwsh -NoProfile -File .\scripts\Verify-DevelopmentEnvironment.ps1
~~~

The script checks the SDK selected by root `global.json`, both Visual Studio workloads in one instance, and the presence of a Windows SDK. It does not install or modify anything. GitHub Actions runs the same check on its Windows runner before project discovery.

**Scope of verification:** A successful GitHub Actions run proves the hosted Windows build image has the required components. It does not prove the developer's personal Windows machine has them; run the script locally before beginning WinUI implementation. The user confirmed Windows 10 Enterprise 22H2 and Windows 11 Home are installed as a dual-boot configuration on the same physical x64 PC. The CPU/core/RAM values in the existing inventory apply to both installations. Capture the Windows 11 version/full build and active system-volume capacity/free space for P0-07. Display/DPI validation is deferred to P11-12.

## Deployment and packaging decision (P0-05)

V1 uses a **packaged WinUI 3 desktop app with single-project MSIX packaging**. The blank WinUI prototype was generated in packaged mode and built successfully for win-x64 in [Actions run 51606792928](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51606792928).

Windows OCR is **not part of the V1 baseline**. The package identity remains available for a later local feasibility test in P6-06. P6-07 may be considered only if that spike passes and the feature is explicitly approved. Capture, storage, image management, comparison, compression, and export must not depend on OCR. See [ADR 0002](DECISIONS/0002-deployment-packaging-and-ocr.md).

To reproduce the temporary packaged WinUI probe on Windows:

~~~powershell
pwsh -NoProfile -File .\scripts\Verify-PackagedWinUIPrototype.ps1
~~~

The script installs a pinned Microsoft WinUI template pack for scaffolding, generates a temporary packaged project outside the repository, verifies the manifest identity and package versions, restores for win-x64, and builds Release. The template pack is a tooling-only dependency and is not shipped with ShotBinder. The CI probe builds the app but does not install or interactively launch it. The real ShotBinder.App project and local launch validation remain part of P1-02.

## Test-machine profile (P0-07)

The P0-07 profile must come from the current Windows 11 x64 machine that will be used for product launch and acceptance testing, not the hosted Actions runner. From the repository root on that PC, run:

~~~powershell
pwsh -NoProfile -File .\scripts\Collect-TestEnvironment.ps1 -Force
~~~

Review the generated Windows 11 values, add them to docs/test-environment.md, and commit the completed profile through a pull request. The collector omits the computer name, account name, serial numbers, and network identifiers. The Windows 10 environment snapshot was captured on 2026-12-24 and is retained as historical data. The user confirms that other local drives have ample capacity, so the old C: free-space figure is not a project-wide storage constraint. The Windows 11 version/full build and current system-volume capacity/free space remain pending for P0-07; CPU, cores, RAM, and x64 hardware profile are carried forward from the existing inventory and confirmed by the user to be the same in both boot installations. Display resolution, DPI scaling, and multi-monitor validation are deferred to P11-12.

## Bootstrap status

The repository contains project documentation, CI configuration, development verification scripts, `ShotBinder.sln`, and the packaged WinUI 3 `src/ShotBinder.App` project. Core, Infrastructure, and test projects are scheduled for P1-03 through P1-05.

## Solution commands as projects are added (P1-02 through P1-05)

~~~powershell
dotnet --info
dotnet restore ShotBinder.sln
dotnet format ShotBinder.sln --verify-no-changes --no-restore
dotnet build ShotBinder.sln --configuration Release --no-restore
dotnet test ShotBinder.sln --configuration Release --no-build --no-restore
~~~

Use a clean clone to verify that build outputs and machine-local files are not committed.

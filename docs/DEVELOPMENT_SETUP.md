# Development setup

## Product test baseline

- Product test and acceptance OS baseline: Windows 11 x64.
- Target architecture: x64.
- Exact minimum Windows build: to be recorded after Windows App SDK/API compatibility validation and before release.
- The user confirmed that Windows 10 Enterprise 22H2 and Windows 11 Home are dual-boot installations on the same physical x64 PC.
- The Windows 11 inventory records AMD Ryzen 3 5425U, 4 physical / 8 logical cores, 15.4 GiB RAM, and C: with 335 GiB total / 221.9 GiB free. The earlier Windows 10 inventory is retained separately as a historical per-volume snapshot.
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

## Technology stack decision

The V1 application remains C#/.NET 10 with WinUI 3 and a stable Windows App SDK release. Rust is not selected as the primary application language. See [ADR 0003: Technology stack decision](DECISIONS/0003-technology-stack.md) for the rationale and the benchmark gate for any future native component.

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

**Scope of verification:** A successful GitHub Actions run proves the hosted Windows build image has the required components. It does not prove the developer's personal Windows machine has them; run the script locally before beginning WinUI implementation. The user confirmed Windows 10 Enterprise 22H2 and Windows 11 Home Single Language are installed as a dual-boot configuration on the same physical x64 PC. P0-07 now records Windows 11 Home Single Language 25H2, build 26200.8037, and C: at 335 GiB total / 221.9 GiB free. The shared CPU/core/RAM profile is documented in docs/test-environment.md. Display/DPI validation is deferred to P11-12.

## Deployment and packaging decision (P0-05)

V1 uses a **packaged WinUI 3 desktop app with single-project MSIX packaging**. The blank WinUI prototype was generated in packaged mode and built successfully for win-x64 in [Actions run 51606792928](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51606792928).

Windows OCR is **not part of the V1 baseline**. The package identity remains available for a later local feasibility test in P6-06. P6-07 may be considered only if that spike passes and the feature is explicitly approved. Capture, storage, image management, comparison, compression, and export must not depend on OCR. See [ADR 0002](DECISIONS/0002-deployment-packaging-and-ocr.md).

To reproduce the temporary packaged WinUI probe on Windows:

~~~powershell
pwsh -NoProfile -File .\scripts\Verify-PackagedWinUIPrototype.ps1
~~~

The script installs a pinned Microsoft WinUI template pack for scaffolding, generates a temporary packaged project outside the repository, verifies the manifest identity and package versions, restores for win-x64, and builds Release. The template pack is a tooling-only dependency and is not shipped with ShotBinder. The actual ShotBinder.App project now exists and passed its x64 Release CI build. The CI probe does not install or interactively launch the app; local Windows installation/launch validation remains outstanding.

## Test-machine profile (P0-07)

The Windows 11 test-machine profile is recorded in docs/test-environment.md and was collected on the actual dual-boot PC, not the hosted Actions runner. To refresh it later, boot into Windows 11 and run:

~~~powershell
pwsh -NoProfile -File .\scripts\Collect-TestEnvironment.ps1 -OutputPath $env:TEMP\ShotBinder-Windows11-Inventory.md -Force
~~~

Review the generated values before updating docs/test-environment.md through a pull request. The collector omits the computer name, account name, serial numbers, and network identifiers. Windows 10 remains documented as a historical dual-boot snapshot with its own system-volume measurement. Display resolution, DPI scaling, and multi-monitor validation are deferred to P11-12. The P0-07 baseline is recorded; local build, package installation, and interactive launch checks remain separate validation work.

## C# project defaults

The root `Directory.Build.props` enables nullable reference types for every SDK-style project in the repository:

~~~xml
<Nullable>enable</Nullable>
~~~

Do not disable nullable reference types in an individual project. New application, library, and test projects inherit this setting automatically, so the compiler checks nullable annotations and flow across the whole solution. The setting is centralized rather than repeated in each project file.

## Bootstrap status

The repository contains project documentation, CI configuration, development verification scripts, `ShotBinder.sln`, the packaged WinUI 3 `src/ShotBinder.App` project, platform-independent `src/ShotBinder.Core`, Windows-targeted `src/ShotBinder.Infrastructure`, and the Core and Infrastructure test projects. Infrastructure references Core; Core.Tests references Core only; Infrastructure.Tests references Infrastructure for Windows-side tests. P1-07 PR #9 merged at `faa486c18931bdd5279a667c8c09c27bb45ecb4d`; corrected PR-head and post-merge Windows Actions runs 51724039263 and 51724834276 both passed Release build and tests (2 passed, 0 failed, 0 skipped). Manual window acceptance remains outstanding. P1-08 PR #10 merged at `a6d53ca291da4f501c0c2a717488647ce50958a1`; PR-head run 51725303540 and post-merge integration run 51726480733 passed. Manual Dashboard, Projects, Settings, keyboard, and resize acceptance remains outstanding. P1-09 basic diagnostics logging is being implemented on `feature/p1-09-diagnostics-logging` using `Microsoft.Extensions.Logging` 10.0.16 and a bounded local log provider; Windows-specific provider tests have been added and await CI.



## Project folder layout

The canonical local project directory structure and relative-path rules are documented in [PROJECT_FOLDER_LAYOUT.md](PROJECT_FOLDER_LAYOUT.md). P2-04 defines the layout only; directory creation, descriptors, and database operations are implemented by later storage tasks.

## Solution commands (P1-04 and P1-05)

~~~powershell
dotnet --info
dotnet restore ShotBinder.sln
dotnet format ShotBinder.sln --verify-no-changes --no-restore
dotnet build ShotBinder.sln --configuration Release --no-restore
dotnet test ShotBinder.sln --configuration Release --no-build --no-restore
~~~

Use a clean clone to verify that build outputs and machine-local files are not committed.


## Lightweight CI MSIX packaging and tester setup

ShotBinder's actual WinUI 3 application is packaged on GitHub-hosted Windows runners. A tester who only wants to install and manually exercise the app does **not** need Visual Studio, the Windows SDK, or the .NET SDK locally. Those tools remain runner/build prerequisites, not end-user runtime prerequisites.

The dedicated workflow is [Package ShotBinder (Windows MSIX)](../.github/workflows/package-shotbinder.yml). It checks out `feature/v1-development`, uses the exact .NET SDK 10.0.405 pinned by `global.json`, restores `ShotBinder.sln`, and packages the real `src/ShotBinder.App/ShotBinder.App.csproj` as x64 Release MSIX. It is separate from `ci.yml`; it does not replace the repository's normal build/test workflow.

The workflow creates an ephemeral signing certificate whose subject exactly matches `CN=ShotBinder Development`. The package is signed and verified on the runner. Only `ShotBinder-Test.cer` is published. The private key and PFX remain in the runner's temporary environment and are removed before job completion. The signing certificate is self-signed and for local test sideloading only; it is not a production publisher identity.

### Run or download a package

- Run manually from GitHub Actions using **Package ShotBinder (Windows MSIX) → Run workflow**, choosing the integration branch. The workflow also runs after relevant application or packaging source changes are pushed to `feature/v1-development`.
- Download the `ShotBinder-Windows-x64-MSIX` Actions artifact from the completed run. The artifact retention is seven days.
- Extract the artifact ZIP. Open PowerShell in the extracted folder and inspect the scripts before running them.

Install:

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\Install-ShotBinder.ps1
```

Trusting this self-signed test certificate in `LocalMachine\TrustedPeople` is an explicit machine trust change and requires an elevated PowerShell session if the exact certificate is not already trusted. The installer does not enable Developer Mode or change Windows sideloading policy. Only approve the trust change after verifying that the certificate came from the intended GitHub Actions run.

Uninstall the application:

```powershell
.\Uninstall-ShotBinder.ps1
```

To remove only the exact public certificate supplied with that artifact:

```powershell
.\Uninstall-ShotBinder.ps1 -RemoveTestCertificate
```

The uninstall script does not delete ShotBinder projects, screenshots, exports, or unrelated packages/certificates.

### Windows App SDK runtime dependencies

The app references Windows App SDK 2.7.2 and uses framework-dependent deployment to avoid bundling the SDK or Visual Studio. The actual generated MSIX `AppxManifest.xml` is unpacked during the packaging job; its `PackageDependency` entries are recorded in `RUNTIME-DEPENDENCIES.json` and embedded in `README-INSTALLATION.md`. The installer checks each declared framework's exact package name, publisher, and minimum version against the installed AppX packages.

Do not assume that .NET 10 alone supplies WinUI/Windows App SDK runtime components. If the generated manifest declares a framework package which is not present on the tester's PC, the installer stops with the exact dependency and directs the tester to the official Microsoft Windows App SDK downloads. Install the Microsoft-signed x64 Windows App Runtime version satisfying the generated manifest, then rerun the installer. The workflow does not bundle a duplicate runtime or download an unverified package.

Official references:
- [Windows App SDK deployment overview](https://learn.microsoft.com/windows/apps/package-and-deploy/deploy-overview)
- [Windows App SDK downloads and runtime installers](https://learn.microsoft.com/windows/apps/windows-app-sdk/downloads)
- [Sign an MSIX package for testing](https://learn.microsoft.com/windows/msix/package/sign-msix-package-guide)

**Important validation boundary:** A green workflow proves that the actual application built, was packaged, signed, and uploaded. It does not prove that the artifact installs or launches on the tester's own PC. Record a successful local install/launch separately, followed by the P5-04, P5-05 and P5-06 manual acceptance checks.

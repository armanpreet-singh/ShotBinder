# Development setup

## Supported development baseline

- OS baseline: Windows 11 x64.
- Target architecture: x64.
- Exact minimum Windows build: to be recorded after Windows App SDK/API compatibility validation and before release.
- Tested Windows versions: none recorded yet.

## Pinned SDK baseline

The versions below were verified against Microsoft's official release pages on 24 December 2026:

| Component | Pinned version | Status |
|---|---:|---|
| .NET SDK | 10.0.405 | Exact SDK selected for builds |
| .NET runtime | 10.0.16 | Latest .NET 10 LTS servicing runtime at baseline |
| Windows App SDK | 2.7.2 | Latest Stable channel release at baseline |
| Architecture | x64 | Initial target |

.NET 10 is an active LTS release with support through 14 November 2028. The SDK version is pinned in root `global.json`; CI uses the same exact SDK. The Windows App SDK package should be referenced as version 2.7.2 when the WinUI app project is created. Do not use Preview or Experimental builds in production projects.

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

Also install .NET SDK 10.0.405 and a Windows 10/11 SDK compatible with the selected Windows App SDK and eventual minimum supported Windows build. MSIX signing/package tooling will be confirmed once P0-05 chooses a deployment mode.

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

**Scope of verification:** A successful GitHub Actions run proves the hosted Windows build image has the required components. It does not prove the developer's personal Windows machine has them; run the script locally before beginning WinUI implementation. P0-07 remains separate and requires the actual test machine's OS build, CPU, RAM, display scaling, and free disk space.

## Bootstrap status

The repository currently contains documentation and CI configuration only. `ShotBinder.sln` does not exist yet.

## Commands after P1-01 through P1-05

~~~powershell
dotnet --info
dotnet restore ShotBinder.sln
dotnet format ShotBinder.sln --verify-no-changes --no-restore
dotnet build ShotBinder.sln --configuration Release --no-restore
dotnet test ShotBinder.sln --configuration Release --no-build --no-restore
~~~

Use a clean clone to verify that build outputs and machine-local files are not committed.

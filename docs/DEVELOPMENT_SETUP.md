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

Recheck the stable servicing versions when creating the WinUI project and before release. Update `global.json`, CI, project package references, and this document together when intentionally taking a newer supported patch.

## Required toolchain

- Visual Studio with the .NET desktop and Windows app development workloads, on a version supporting .NET SDK 10.0.405 and Windows App SDK 2.7.2.
- .NET SDK 10.0.405 (installed by Visual Studio or the standalone installer).
- Windows SDK compatible with the selected stable Windows App SDK and the eventual minimum supported Windows build.
- MSIX tooling if packaged deployment is selected in P0-05.
- Git.

P0-02 remains unverified until the installed toolchain is checked on the actual Windows development machine. P0-07 remains unverified until the test machine's OS build, CPU, RAM, display scaling, and free disk space are recorded.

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

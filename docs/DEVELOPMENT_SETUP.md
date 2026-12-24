# Development setup

## Supported development baseline

- OS baseline: Windows 11 x64.
- Target architecture: x64.
- Exact minimum Windows build: to be recorded after Windows App SDK/API compatibility validation and before release.
- Tested Windows versions: none recorded yet.

## Required toolchain

- Supported Visual Studio installation with .NET desktop and Windows app development workloads.
- .NET 10 SDK.
- Windows SDK compatible with the selected stable Windows App SDK.
- MSIX tooling if packaged deployment is selected.
- Git.

P0-02 remains unverified until the installed toolchain is checked on the actual Windows development machine. P0-04 will pin exact SDK/package versions after checking current stable releases.

## Bootstrap status

The repository currently contains documentation and CI configuration only. ShotBinder.sln does not exist yet.

## Commands after P1-01 through P1-05

~~~powershell
dotnet --info
dotnet restore ShotBinder.sln
dotnet format ShotBinder.sln --verify-no-changes --no-restore
dotnet build ShotBinder.sln --configuration Release --no-restore
dotnet test ShotBinder.sln --configuration Release --no-build --no-restore
~~~

Use a clean clone to verify that build outputs and machine-local files are not committed.

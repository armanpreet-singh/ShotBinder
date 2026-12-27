# ShotBinder CI test package

This is an x64 MSIX generated from the real `feature/v1-development` application source and signed with a temporary self-signed CI certificate. It is for local testing, not production distribution.

## Requirements

- Windows 11 x64.
- No local Visual Studio, Windows SDK, or .NET SDK is required to install/run the packaged application.
- Internet access is needed only if a framework dependency declared by the generated manifest is missing.

## Build metadata

- App version: @@APP_VERSION@@
- Source commit: @@COMMIT@@
- Windows App SDK NuGet version: @@WINDOWS_APP_SDK_VERSION@@
- Package identity: `ShotBinder.App`
- Publisher: `CN=ShotBinder Development`

## Included files

- `ShotBinder.msix`: signed application package.
- `ShotBinder-Test.cer`: public-only ephemeral test certificate. No private key is included.
- `Install-ShotBinder.ps1`: verifies signature and publisher, trusts the exact certificate, checks manifest dependencies, installs and confirms registration.
- `Uninstall-ShotBinder.ps1`: removes only the ShotBinder package; certificate cleanup is optional and thumbprint-specific.
- `RUNTIME-DEPENDENCIES.json`: framework dependency nodes from the generated package manifest.

## Install

Extract the GitHub Actions artifact ZIP. Open PowerShell in the extracted folder. Review the scripts, then run:

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\Install-ShotBinder.ps1
```

Trusting the self-signed certificate in `LocalMachine\TrustedPeople` is an explicit trust-store change. The installer requires elevated PowerShell only when the exact certificate is not already trusted. It does not enable Developer Mode or change global sideloading settings.

If the installer reports a missing Windows App SDK framework dependency, install the official Microsoft-signed x64 Windows App Runtime satisfying the exact dependency in `RUNTIME-DEPENDENCIES.json`, then rerun the installer:

https://learn.microsoft.com/windows/apps/windows-app-sdk/downloads/

The installer does not guess runtime versions from the NuGet package version.

## Uninstall

Remove only ShotBinder:

```powershell
.\Uninstall-ShotBinder.ps1
```

To additionally remove the exact certificate supplied with this artifact:

```powershell
.\Uninstall-ShotBinder.ps1 -RemoveTestCertificate
```

Uninstall does not delete ShotBinder project folders, screenshots, exports, or app data.

## Official documentation

- https://learn.microsoft.com/windows/msix/package/sign-msix-package-guide
- https://learn.microsoft.com/windows/apps/package-and-deploy/deploy-overview

## Generated runtime dependency report

```json
@@RUNTIME_DEPENDENCIES@@
```

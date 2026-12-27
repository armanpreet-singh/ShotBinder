# ShotBinder CI test package

This x64 MSIX is generated from the real `feature/v1-development` application source and signed by a temporary self-signed certificate created in the GitHub Actions runner. It is for local testing, not production distribution.

## Requirements

- Windows 11 x64.
- No local Visual Studio, Windows SDK, or .NET SDK is needed to install or launch the packaged application.
- Administrator permission is required for explicit test certificate trust and runtime prerequisite installation.
- Internet access is required only when the optional .NET 10 installer or a declared Windows App SDK runtime prerequisite needs to be acquired.

## Build metadata

- Application version: @@APP_VERSION@@
- Source commit: @@COMMIT@@
- .NET SDK used by CI: 10.0.405
- Windows App SDK NuGet: @@WINDOWS_APP_SDK_VERSION@@
- Package identity: `ShotBinder.App`
- Publisher: `CN=ShotBinder Development`

## Included files

- `ShotBinder.msix`: signed x64 ShotBinder application package.
- `ShotBinder-Test.cer`: public-only test certificate. The private key/PFX is never distributed.
- `Install-ShotBinder.ps1`: verifies package signature, publisher and certificate thumbprint, installs required runtimes when present in the bundle, installs the MSIX and verifies package registration.
- `Uninstall-ShotBinder.ps1`: removes only this ShotBinder test package. Certificate cleanup is separately opt-in and thumbprint-specific.
- `RUNTIME-DEPENDENCIES.json`: exact framework dependency declarations read from the generated MSIX manifest, plus the dependency installer payloads selected by CI.
- `WindowsAppRuntimeInstall-x64.exe` and/or `Microsoft.VCLibs.x64.14.00.Desktop.appx`: included only when the generated MSIX manifest declares those dependencies.

## Install

Extract the Actions artifact ZIP and open PowerShell in that folder. Inspect the scripts and supplied certificate, then run:

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\Install-ShotBinder.ps1
```

The script requires elevated PowerShell because installing a test publisher certificate to `LocalMachine\TrustedPeople` and provisioning runtime dependencies are machine-level operations. It trusts only the public certificate included with this artifact. It does not enable Developer Mode or change Windows sideloading policy.

If the PC has no compatible .NET 10 runtime, the installer downloads Microsoft's x64 .NET Runtime 10.0.16 installer, validates its Microsoft Authenticode signature, installs it quietly and verifies it is present. .NET SDK or Visual Studio is not installed.

Windows App SDK runtime dependencies are determined by the actual generated MSIX `AppxManifest.xml`. CI includes Microsoft's official x64 Windows App Runtime 2.7.2 installer and/or the official Microsoft VCLibs x64 package only when declared by that manifest. The installer validates their signatures and confirms the exact framework package identity, publisher and minimum version after installation.

Official runtime references:
- https://learn.microsoft.com/windows/apps/windows-app-sdk/downloads/
- https://learn.microsoft.com/windows/apps/package-and-deploy/deploy-overview
- https://learn.microsoft.com/dotnet/core/install/windows

## Uninstall

Remove only ShotBinder:

```powershell
.\Uninstall-ShotBinder.ps1
```

To additionally remove only the exact test certificate supplied with this artifact:

```powershell
.\Uninstall-ShotBinder.ps1 -RemoveTestCertificate
```

Uninstall does not delete ShotBinder project folders, screenshots, exports, or app data.

## Generated dependency report

```json
@@RUNTIME_DEPENDENCIES@@
```

## Test signing notice

The package is signed using an ephemeral self-signed certificate matching the package publisher. Windows will not treat this as a production or Microsoft-trusted publisher. Only trust this certificate for this exact test build.

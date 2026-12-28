# ShotBinder Windows 11 unsigned test package

This x64 MSIX is generated from the real feature/v1-development application source. It is deliberately **unsigned** and uses Microsoft's reserved unsigned-package publisher OID for Windows 11 local testing. No signing certificate, PFX, private key, or certificate trust import is required.

This is a local test artifact only. Do not use the unsigned identity for production distribution. When ShotBinder is ready for broad distribution, restore the normal publisher identity and sign the package through an approved code-signing process.

## Requirements

- Windows 11 x64, build 22000 or later. The user's recorded test PC baseline (Windows 11 build 26200) is within this range.
- Administrator PowerShell is required because an unsigned package containing executable content must be installed for all users.
- No local Visual Studio, Windows SDK, or .NET SDK is needed.
- Internet access is needed only when the .NET 10 runtime or a declared Microsoft Windows App SDK runtime dependency is missing.

## Build metadata

- Application version: @@APP_VERSION@@
- Source commit: @@COMMIT@@
- .NET SDK used by CI: 10.0.405
- Windows App SDK NuGet: @@WINDOWS_APP_SDK_VERSION@@
- Package identity name: ShotBinder.App
- Unsigned test publisher: CN=ShotBinder Development, OID.2.25.311729368913984317654407730594956997722=1

The special OID makes the unsigned test package identity distinct from the future signed package identity.

## Included files

- ShotBinder.msix: unsigned x64 ShotBinder test package.
- Install-ShotBinder.ps1: checks Windows 11 x64, verifies the unsigned package manifest identity, installs missing runtime prerequisites, installs using Add-AppxPackage -AllowUnsigned, and confirms package registration.
- Uninstall-ShotBinder.ps1: backs up the device-local recent-project catalog outside the MSIX package container, then removes only the exact ShotBinder unsigned test package.
- RUNTIME-DEPENDENCIES.json: exact framework dependency declarations read from the generated MSIX manifest, plus the dependency installer payloads selected by CI.
- WindowsAppRuntimeInstall-x64.exe and/or Microsoft.VCLibs.x64.14.00.Desktop.appx: included only when the generated MSIX manifest declares those dependencies.

No certificate or private signing key is included or needed.

## Install

Close ShotBinder before installing or uninstalling. Extract the Actions artifact ZIP. Open PowerShell **as Administrator** in that folder, inspect the scripts, then run:

\`\`\`powershell
Set-ExecutionPolicy -Scope Process Bypass
.\\Install-ShotBinder.ps1
\`\`\`

The installer uses Windows 11's Add-AppxPackage -AllowUnsigned test-install path. It does not enable Developer Mode, change Windows sideloading policy, or import any publisher certificate.

Before replacing an installed test package, the installer backs up recent-projects.json from the package's LocalCache/Local/ShotBinder data directory to %LOCALAPPDATA%/ShotBinder/InstallBackup/recent-projects.json. A same-version reinstall is handled by backing up the catalog, removing only the existing unsigned ShotBinder package, installing the new package, and restoring the catalog. A higher package version is applied as an in-place update; an already installed version newer than the artifact is never downgraded. The installer restores the external catalog only when the installed package does not already contain a valid catalog, so a current catalog is never overwritten by an older backup. The external backup is retained after restore.

The generated MSIX manifest is checked for the reserved unsigned-package OID. Do not remove that OID while the package remains unsigned.

If the PC has no compatible .NET 10 runtime, the installer downloads Microsoft's x64 .NET Runtime 10.0.16 installer, validates its Microsoft Authenticode signature, installs it quietly, and verifies it is present. The .NET SDK and Visual Studio are not installed.

Windows App SDK dependencies are determined from the actual generated MSIX manifest. CI includes Microsoft's official x64 Windows App Runtime installer and/or Microsoft VCLibs package only when the manifest declares them. The installer validates Microsoft's signature and checks the exact framework name, publisher, and minimum version after setup.

## Uninstall

Run from elevated PowerShell:

\`\`\`powershell
.\\Uninstall-ShotBinder.ps1
\`\`\`

The uninstaller first makes a byte-for-byte backup of the device-local recent-projects.json catalog at %LOCALAPPDATA%/ShotBinder/InstallBackup/recent-projects.json, then removes only the ShotBinder package with the unsigned test publisher identity. This backup contains project IDs and root-folder paths, not project contents. It does not delete or move any project folders, databases, screenshots, thumbnails, exports, or unrelated packages. Run the supplied uninstaller rather than calling Remove-AppxPackage directly when you want the Projects list to be restored on a later install.

If the external backup exists after installation, the installer restores it to the package's per-user app-data location. If the package already has a valid catalog, that current catalog takes precedence and is not overwritten.

## Generated dependency report

\`\`\`json
@@RUNTIME_DEPENDENCIES@@
\`\`\`

## Important

Microsoft documents unsigned MSIX installation as a Windows 11 local-testing feature. Executable-content packages generally require an elevated PowerShell session and -AllowUnsigned. This is not a production or broad-distribution signing method.

Reference: https://learn.microsoft.com/windows/msix/package/unsigned-package

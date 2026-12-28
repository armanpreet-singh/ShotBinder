[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'

$PackageName = 'ShotBinder.App'
$PackagePublisher = 'CN=ShotBinder Development, OID.2.25.311729368913984317654407730594956997722=1'
$PackagePath = Join-Path $PSScriptRoot 'ShotBinder.msix'

if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT -or -not [Environment]::Is64BitOperatingSystem) {
  throw 'ShotBinder test builds require 64-bit Windows 11.'
}
$os = Get-CimInstance Win32_OperatingSystem
if ([int]$os.BuildNumber -lt 22000) {
  throw "Unsigned MSIX testing requires Windows 11 (build 22000 or later). Detected build $($os.BuildNumber)."
}
if ($os.OSArchitecture -notmatch '64') { throw 'ShotBinder test builds require x64 Windows.' }
if (-not (Test-Path -LiteralPath $PackagePath -PathType Leaf)) { throw "Missing required file: $PackagePath" }

$principal = [Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
  throw 'Unsigned MSIX packages containing executable content require elevated PowerShell. Right-click PowerShell, choose Run as administrator, and rerun this script.'
}

$temp = Join-Path ([IO.Path]::GetTempPath()) ('ShotBinder-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temp | Out-Null
try {
  $zip = Join-Path $temp 'ShotBinder.zip'
  Copy-Item -LiteralPath $PackagePath -Destination $zip
  $unpacked = Join-Path $temp 'unpacked'
  Expand-Archive -LiteralPath $zip -DestinationPath $unpacked
  $manifestPath = Join-Path $unpacked 'AppxManifest.xml'
  if (-not (Test-Path $manifestPath)) { throw 'AppxManifest.xml is missing from the MSIX.' }
  if (Test-Path (Join-Path $unpacked 'AppxSignature.p7x')) {
    throw 'This test artifact is expected to be unsigned, but contains an AppxSignature.p7x signature block.'
  }
  [xml]$manifest = Get-Content $manifestPath -Raw
  $ns = [System.Xml.XmlNamespaceManager]::new($manifest.NameTable)
  $ns.AddNamespace('f', 'http://schemas.microsoft.com/appx/manifest/foundation/windows10')
  $identity = $manifest.SelectSingleNode('/f:Package/f:Identity', $ns)
  if ($identity.Name -ne $PackageName -or $identity.Publisher -ne $PackagePublisher) {
    throw 'Unsigned package identity or reserved Windows 11 test publisher OID does not match ShotBinder.'
  }


$CatalogBackupRoot = Join-Path $env:LOCALAPPDATA 'ShotBinder\\InstallBackup'
$CatalogBackupPath = Join-Path $CatalogBackupRoot 'recent-projects.json'

function Get-PackagedRecentProjectCatalogPath {
  param([Parameter(Mandatory)][string]$PackageFamilyName)

  return Join-Path $env:LOCALAPPDATA "Packages\\$PackageFamilyName\\LocalCache\\Local\\ShotBinder\\recent-projects.json"
}

function Test-RecentProjectCatalog {
  param([Parameter(Mandatory)][string]$Path)

  if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { return $false }

  try {
    $document = Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json -ErrorAction Stop
    return ([int]$document.version -eq 1) -and ($null -ne $document.projects)
  }
  catch {
    return $false
  }
}

function Backup-RecentProjectCatalog {
  param([Parameter(Mandatory)]$Package)

  $sourcePath = Get-PackagedRecentProjectCatalogPath -PackageFamilyName $Package.PackageFamilyName
  if (-not (Test-Path -LiteralPath $sourcePath -PathType Leaf)) { return }

  New-Item -ItemType Directory -Path $CatalogBackupRoot -Force | Out-Null
  $temporaryPath = "$CatalogBackupPath.$([Guid]::NewGuid().ToString('N')).tmp"
  try {
    if (-not (Test-RecentProjectCatalog -Path $sourcePath)) {
      Write-Warning 'The existing recent-project catalog is not valid version-1 JSON. A byte-for-byte backup will still be kept for recovery.'
    }

    Copy-Item -LiteralPath $sourcePath -Destination $temporaryPath -Force
    Move-Item -LiteralPath $temporaryPath -Destination $CatalogBackupPath -Force

    $sourceHash = (Get-FileHash -LiteralPath $sourcePath -Algorithm SHA256).Hash
    $backupHash = (Get-FileHash -LiteralPath $CatalogBackupPath -Algorithm SHA256).Hash
    if ($sourceHash -ne $backupHash) {
      throw 'The recent-project catalog backup did not match the source file.'
    }

    Write-Host "Recent-project catalog backed up to $CatalogBackupPath" -ForegroundColor Green
  }
  finally {
    Remove-Item -LiteralPath $temporaryPath -Force -ErrorAction SilentlyContinue
  }
}

function Restore-RecentProjectCatalog {
  param([Parameter(Mandatory)]$Package)

  if (-not (Test-Path -LiteralPath $CatalogBackupPath -PathType Leaf)) { return }
  if (-not (Test-RecentProjectCatalog -Path $CatalogBackupPath)) {
    Write-Warning "The saved recent-project catalog is not valid version-1 JSON. It has been left untouched at $CatalogBackupPath."
    return
  }

  $destinationPath = Get-PackagedRecentProjectCatalogPath -PackageFamilyName $Package.PackageFamilyName
  if (Test-Path -LiteralPath $destinationPath -PathType Leaf) {
    if (Test-RecentProjectCatalog -Path $destinationPath) {
      Write-Host 'The installed package already has a valid recent-project catalog; it was not overwritten.'
      return
    }

    $invalidCopy = Join-Path $CatalogBackupRoot ("recent-projects-invalid-" + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.json')
    Copy-Item -LiteralPath $destinationPath -Destination $invalidCopy -Force
    Remove-Item -LiteralPath $destinationPath -Force
    Write-Warning "An invalid installed catalog was preserved at $invalidCopy before restoring the backup."
  }

  $destinationDirectory = Split-Path -Parent $destinationPath
  New-Item -ItemType Directory -Path $destinationDirectory -Force | Out-Null
  $temporaryPath = "$destinationPath.$([Guid]::NewGuid().ToString('N')).tmp"
  try {
    Copy-Item -LiteralPath $CatalogBackupPath -Destination $temporaryPath -Force
    Move-Item -LiteralPath $temporaryPath -Destination $destinationPath -Force

    if (-not (Test-RecentProjectCatalog -Path $destinationPath)) {
      throw 'The restored recent-project catalog failed JSON validation.'
    }

    $backupHash = (Get-FileHash -LiteralPath $CatalogBackupPath -Algorithm SHA256).Hash
    $restoredHash = (Get-FileHash -LiteralPath $destinationPath -Algorithm SHA256).Hash
    if ($backupHash -ne $restoredHash) {
      throw 'The restored recent-project catalog does not match its external backup.'
    }

    Write-Host 'Recent-project catalog restored successfully.' -ForegroundColor Green
  }
  finally {
    Remove-Item -LiteralPath $temporaryPath -Force -ErrorAction SilentlyContinue
  }
}

  function Test-DotNetRuntime10 {
    $dotnetPath = Join-Path $env:ProgramFiles 'dotnet\dotnet.exe'
    if (-not (Test-Path $dotnetPath)) { return $false }
    $runtimes = & $dotnetPath --list-runtimes 2>$null
    if ($LASTEXITCODE -ne 0) { return $false }
    foreach ($line in $runtimes) {
      if ($line -match '^Microsoft\.NETCore\.App\s+(10\.\d+\.\d+)\s+') {
        if ([Version]$Matches[1] -ge [Version]'10.0.0') { return $true }
      }
    }
    return $false
  }

  function Install-DotNetRuntime10 {
    if (Test-DotNetRuntime10) { Write-Host '.NET 10 x64 runtime is already installed.'; return }
    $runtimeVersion = '10.0.16'
    $installerUrl = "https://builds.dotnet.microsoft.com/dotnet/Runtime/$runtimeVersion/dotnet-runtime-$runtimeVersion-win-x64.exe"
    $installerPath = Join-Path ([IO.Path]::GetTempPath()) ("dotnet-runtime-$runtimeVersion-" + [Guid]::NewGuid().ToString('N') + '.exe')
    try {
      Write-Host "Downloading official Microsoft .NET Runtime $runtimeVersion x64 because no compatible .NET 10 runtime is installed..."
      Invoke-WebRequest -Uri $installerUrl -OutFile $installerPath -UseBasicParsing
      $runtimeSignature = Get-AuthenticodeSignature -FilePath $installerPath
      if ($runtimeSignature.Status -ne 'Valid' -or $runtimeSignature.SignerCertificate.Subject -notmatch 'Microsoft Corporation') {
        throw 'The downloaded .NET runtime installer is not signed by Microsoft or its signature is invalid.'
      }
      $process = Start-Process -FilePath $installerPath -ArgumentList '/install','/quiet','/norestart' -Wait -PassThru
      if ($process.ExitCode -notin @(0, 3010)) { throw ".NET Runtime installer returned exit code $($process.ExitCode)." }
      if (-not (Test-DotNetRuntime10)) { throw '.NET Runtime installer completed but .NET 10 x64 was not detected.' }
      Write-Host ".NET Runtime $runtimeVersion installed successfully." -ForegroundColor Green
    }
    finally { Remove-Item $installerPath -Force -ErrorAction SilentlyContinue }
  }
  Install-DotNetRuntime10

  $dependencies = @($manifest.SelectNodes('/f:Package/f:Dependencies/f:PackageDependency', $ns))
  $missing = @()
  foreach ($dependency in $dependencies) {
    $minimum = [Version]$dependency.MinVersion
    $installed = @(Get-AppxPackage -Name $dependency.Name -ErrorAction SilentlyContinue | Where-Object {
      [Version]$_.Version -ge $minimum -and $_.Publisher -eq $dependency.Publisher
    })
    if (-not $installed) { $missing += $dependency }
  }

  if ($missing | Where-Object { $_.Name -like 'Microsoft.WindowsAppRuntime*' }) {
    $runtimeInstaller = Join-Path $PSScriptRoot 'WindowsAppRuntimeInstall-x64.exe'
    if (-not (Test-Path $runtimeInstaller)) { throw 'The generated MSIX requires Windows App Runtime, but the matching Microsoft runtime installer is missing from this artifact.' }
    $runtimeSignature = Get-AuthenticodeSignature -FilePath $runtimeInstaller
    if ($runtimeSignature.Status -ne 'Valid' -or $runtimeSignature.SignerCertificate.Subject -notmatch 'Microsoft Corporation') {
      throw 'Windows App Runtime installer signature is not valid and Microsoft-signed.'
    }
    Write-Host 'Installing the Microsoft Windows App Runtime dependency...'
    $process = Start-Process -FilePath $runtimeInstaller -ArgumentList '--quiet' -Wait -PassThru
    if ($process.ExitCode -notin @(0, 3010)) { throw "Windows App Runtime installer returned exit code $($process.ExitCode)." }
  }

  if ($missing | Where-Object { $_.Name -like 'Microsoft.VCLibs*' }) {
    $vclibs = Join-Path $PSScriptRoot 'Microsoft.VCLibs.x64.14.00.Desktop.appx'
    if (-not (Test-Path $vclibs)) { throw 'The generated MSIX requires Microsoft VCLibs, but the signed x64 VCLibs package is missing from this artifact.' }
    $vclibsSignature = Get-AuthenticodeSignature -FilePath $vclibs
    if ($vclibsSignature.Status -ne 'Valid' -or $vclibsSignature.SignerCertificate.Subject -notmatch 'Microsoft Corporation') {
      throw 'Microsoft VCLibs package signature is not valid.'
    }
    Add-AppxPackage -Path $vclibs -ErrorAction Stop
  }

  foreach ($dependency in $dependencies) {
    $minimum = [Version]$dependency.MinVersion
    $installed = @(Get-AppxPackage -Name $dependency.Name -ErrorAction SilentlyContinue | Where-Object {
      [Version]$_.Version -ge $minimum -and $_.Publisher -eq $dependency.Publisher
    })
    if (-not $installed) {
      throw "Missing MSIX framework dependency $($dependency.Name), publisher $($dependency.Publisher), minimum version $minimum. Runtime setup did not provision this dependency."
    }
    Write-Host "Runtime dependency available: $($dependency.Name) $($installed[0].Version)"
  }

  $targetVersion = [Version]$identity.Version
  $existingPackages = @(Get-AppxPackage -Name $PackageName -ErrorAction SilentlyContinue |
    Where-Object Publisher -eq $PackagePublisher |
    Sort-Object Version -Descending)

  foreach ($existingPackage in $existingPackages) {
    $installedVersion = [Version]$existingPackage.Version
    if ($installedVersion -gt $targetVersion) {
      throw "ShotBinder $installedVersion is already installed and is newer than this package ($targetVersion). Refusing to downgrade."
    }

    Backup-RecentProjectCatalog -Package $existingPackage
    if ($installedVersion -ge $targetVersion) {
      Write-Host "Removing same-version ShotBinder package $($existingPackage.PackageFullName) after backing up its project catalog..."
      Remove-AppxPackage -Package $existingPackage.PackageFullName -ErrorAction Stop
    }
    else {
      Write-Host "Updating ShotBinder from $installedVersion to $targetVersion without removing its package registration."
    }
  }

  Write-Host 'Installing unsigned ShotBinder test MSIX with -AllowUnsigned...'
  Add-AppxPackage -Path $PackagePath -AllowUnsigned -ErrorAction Stop
  $registered = @(Get-AppxPackage -Name $PackageName -ErrorAction SilentlyContinue |
    Where-Object Publisher -eq $PackagePublisher |
    Sort-Object Version -Descending) | Select-Object -First 1
  if (-not $registered) { throw 'Add-AppxPackage completed but the unsigned ShotBinder package is not registered.' }

  Restore-RecentProjectCatalog -Package $registered

  Write-Host 'ShotBinder unsigned test package installed successfully.' -ForegroundColor Green
  Write-Host "Package: $($registered.PackageFullName)"
  Write-Host "Version: $($registered.Version)"
  Write-Host "Catalog backup: $CatalogBackupPath"
  Write-Host 'Launch ShotBinder from the Windows Start menu.'
}
finally {
  Remove-Item $temp -Recurse -Force -ErrorAction SilentlyContinue
}

[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'

$PackageName = 'ShotBinder.App'
$PackagePublisher = 'CN=ShotBinder Development, OID.2.25.311729368913984317654407730594956997722=1'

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

$packages = @(Get-AppxPackage -Name $PackageName -ErrorAction SilentlyContinue |
  Where-Object Publisher -eq $PackagePublisher)

if ($packages.Count -eq 0) {
  Write-Host 'No ShotBinder unsigned test package is registered for the current user.'
  Write-Host "Any existing recovery backup remains at $CatalogBackupPath"
  return
}

foreach ($package in $packages) {
  # The package manager removes package-local app data on uninstall. Preserve the
  # recent-project catalog outside the package container before removing registration.
  Backup-RecentProjectCatalog -Package $package
  Write-Host "Removing $($package.PackageFullName)"
  Remove-AppxPackage -Package $package.PackageFullName -ErrorAction Stop
}

Write-Host 'ShotBinder unsigned test package removal completed.' -ForegroundColor Green
Write-Host 'Project folders and screenshot files were not moved or deleted.'
Write-Host "Recent-project catalog backup: $CatalogBackupPath"

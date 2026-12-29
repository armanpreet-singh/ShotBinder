[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'

$PackageName = 'ShotBinder.App'
$PackagePublisher = 'CN=ShotBinder Development, OID.2.25.311729368913984317654407730594956997722=1'
$CatalogBackupRoot = Join-Path $env:LOCALAPPDATA 'ShotBinder\InstallBackup'
$CatalogBackupPath = Join-Path $CatalogBackupRoot 'recent-projects.json'

function Get-PackagedRecentProjectCatalogPath {
  param([Parameter(Mandatory)][string]$PackageFamilyName)

  $packageLocalData = Join-Path $env:LOCALAPPDATA "Packages\$PackageFamilyName\LocalCache\Local"
  return Join-Path $packageLocalData 'ShotBinder\recent-projects.json'
}

function Backup-RecentProjectCatalog {
  param([Parameter(Mandatory)]$Package)

  $sourcePath = Get-PackagedRecentProjectCatalogPath -PackageFamilyName $Package.PackageFamilyName
  if (-not (Test-Path -LiteralPath $sourcePath -PathType Leaf)) {
    Write-Host 'No recent-project catalog exists in this package installation; nothing needs backing up.'
    return
  }

  New-Item -ItemType Directory -Path $CatalogBackupRoot -Force | Out-Null
  $temporaryPath = "$CatalogBackupPath.$([Guid]::NewGuid().ToString('N')).tmp"
  try {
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

$packages = @(Get-AppxPackage -Name $PackageName -ErrorAction SilentlyContinue |
  Where-Object Publisher -eq $PackagePublisher)

if ($packages.Count -eq 0) {
  Write-Host 'No ShotBinder unsigned test package is registered for the current user.'
  Write-Host "Any existing recovery backup remains at $CatalogBackupPath"
  return
}

foreach ($package in $packages) {
  # Package removal cleans package-local app data. Preserve the recent-project
  # catalog outside that container before removing the package registration.
  Backup-RecentProjectCatalog -Package $package
  Write-Host "Removing $($package.PackageFullName)"
  Remove-AppxPackage -Package $package.PackageFullName -ErrorAction Stop
}

Write-Host 'ShotBinder unsigned test package removal completed.' -ForegroundColor Green
Write-Host 'Project folders and screenshot files were not moved or deleted.'
Write-Host "Recent-project catalog backup: $CatalogBackupPath"

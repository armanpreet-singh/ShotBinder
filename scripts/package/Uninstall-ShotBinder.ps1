[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'

$PackageName = 'ShotBinder.App'
$PackagePublisher = 'CN=ShotBinder Development, OID.2.25.311729368913984317654407730594956997722=1'

# Remove only the unsigned Windows 11 test package identity. Project files and app data are untouched.
$packages = @(Get-AppxPackage -Name $PackageName -ErrorAction SilentlyContinue |
  Where-Object Publisher -eq $PackagePublisher)
foreach ($package in $packages) {
  Write-Host "Removing $($package.PackageFullName)"
  Remove-AppxPackage -Package $package.PackageFullName -ErrorAction Stop
}

Write-Host 'ShotBinder unsigned test package removal completed.' -ForegroundColor Green

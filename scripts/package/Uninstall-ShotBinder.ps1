[CmdletBinding()]
param([switch]$RemoveTestCertificate)
$ErrorActionPreference = 'Stop'
$PackageName = 'ShotBinder.App'
$Publisher = 'CN=ShotBinder Development'
$CertificatePath = Join-Path $PSScriptRoot 'ShotBinder-Test.cer'

# Remove only this package identity and publisher. Project files are never touched.
$packages = @(Get-AppxPackage -Name $PackageName -ErrorAction SilentlyContinue | Where-Object Publisher -eq $Publisher)
foreach ($package in $packages) {
  Write-Host "Removing $($package.PackageFullName)"
  Remove-AppxPackage -Package $package.PackageFullName -ErrorAction Stop
}

if ($RemoveTestCertificate) {
  if (-not (Test-Path -LiteralPath $CertificatePath -PathType Leaf)) { throw "Cannot identify exact certificate: $CertificatePath" }
  $cert = [System.Security.Cryptography.X509Certificates.X509Certificate2]::new($CertificatePath)
  if ($cert.Subject -ne $Publisher) { throw 'Refusing cleanup: unexpected certificate subject.' }
  foreach ($store in @('Cert:\LocalMachine\TrustedPeople', 'Cert:\CurrentUser\TrustedPeople')) {
    $matches = @(Get-ChildItem $store -ErrorAction SilentlyContinue | Where-Object Thumbprint -eq $cert.Thumbprint)
    foreach ($match in $matches) {
      Remove-Item -LiteralPath "$store\$($match.Thumbprint)" -Force
      Write-Host "Removed only certificate $($match.Thumbprint) from $store"
    }
  }
}

Write-Host 'ShotBinder test package removal completed.' -ForegroundColor Green

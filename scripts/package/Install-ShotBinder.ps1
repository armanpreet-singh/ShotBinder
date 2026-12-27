[CmdletBinding()]
param([switch]$SkipRuntimeDependencyCheck)
$ErrorActionPreference = 'Stop'
$Publisher = 'CN=ShotBinder Development'
$PackageName = 'ShotBinder.App'
$PackagePath = Join-Path $PSScriptRoot 'ShotBinder.msix'
$CertificatePath = Join-Path $PSScriptRoot 'ShotBinder-Test.cer'

if (-not $IsWindows -or -not [Environment]::Is64BitOperatingSystem) { throw 'ShotBinder requires 64-bit Windows.' }
if ((Get-CimInstance Win32_OperatingSystem).OSArchitecture -notmatch '64') { throw 'Unsupported Windows architecture.' }
foreach ($path in @($PackagePath, $CertificatePath)) { if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing required file: $path" } }

$cert = [System.Security.Cryptography.X509Certificates.X509Certificate2]::new($CertificatePath)
if ($cert.Subject -ne $Publisher) { throw "Certificate subject mismatch: $($cert.Subject)" }
$signature = Get-AuthenticodeSignature -FilePath $PackagePath
if ($signature.Status -notin @('Valid', 'UnknownError')) { throw "MSIX signature invalid: $($signature.Status)" }
if ($signature.SignerCertificate.Subject -ne $Publisher) { throw 'MSIX signer publisher mismatch.' }
if ($signature.SignerCertificate.Thumbprint -ne $cert.Thumbprint) { throw 'Certificate does not match the MSIX signer.' }

$trusted = @(Get-ChildItem 'Cert:\LocalMachine\TrustedPeople' -ErrorAction SilentlyContinue | Where-Object Thumbprint -eq $cert.Thumbprint)
function Test-DotNetRuntime10 {
  $dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
  if (-not $dotnet) { return $false }

  $runtimes = & $dotnet.Source --list-runtimes 2>$null
  if ($LASTEXITCODE -ne 0) { return $false }

  foreach ($line in $runtimes) {
    if ($line -match '^Microsoft\.NETCore\.App\s+(10\.\d+\.\d+)\s+') {
      if ([Version]$Matches[1] -ge [Version]'10.0.0') { return $true }
    }
  }
  return $false
}

function Install-DotNetRuntime10 {
  if (Test-DotNetRuntime10) {
    Write-Host '.NET 10 runtime is already installed.'
    return
  }

  $runtimeVersion = '10.0.16'
  $installerUrl = "https://builds.dotnet.microsoft.com/dotnet/Runtime/$runtimeVersion/dotnet-runtime-$runtimeVersion-win-x64.exe"
  $installerPath = Join-Path ([IO.Path]::GetTempPath()) ("dotnet-runtime-$runtimeVersion-" + [Guid]::NewGuid().ToString('N') + '.exe')

  try {
    Write-Host "Downloading official Microsoft .NET Runtime $runtimeVersion x64..."
    Invoke-WebRequest -Uri $installerUrl -OutFile $installerPath -UseBasicParsing

    $signature = Get-AuthenticodeSignature -FilePath $installerPath
    if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch 'Microsoft') {
      throw 'Downloaded .NET runtime installer does not have a valid Microsoft signature.'
    }

    $process = Start-Process -FilePath $installerPath -ArgumentList '/install','/quiet','/norestart' -Wait -PassThru
    if ($process.ExitCode -notin @(0, 3010)) {
      throw ".NET Runtime installer returned exit code $($process.ExitCode)."
    }

    if (-not (Test-DotNetRuntime10)) {
      throw '.NET Runtime installer completed but .NET 10 runtime was not detected.'
    }

    Write-Host ".NET Runtime $runtimeVersion installed successfully." -ForegroundColor Green
  }
  finally {
    Remove-Item $installerPath -Force -ErrorAction SilentlyContinue
  }
}

Install-DotNetRuntime10

if (-not $trusted) {
  $principal = [Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
  if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) { throw 'Run elevated PowerShell to trust this exact test certificate in LocalMachine\TrustedPeople.' }
  Import-Certificate -FilePath $CertificatePath -CertStoreLocation 'Cert:\LocalMachine\TrustedPeople' | Out-Null
}

$temp = Join-Path ([IO.Path]::GetTempPath()) ('ShotBinder-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temp | Out-Null
try {
  $zip = Join-Path $temp 'package.zip'
  Copy-Item $PackagePath $zip
  $unpacked = Join-Path $temp 'unpacked'
  Expand-Archive -LiteralPath $zip -DestinationPath $unpacked
  $manifestPath = Join-Path $unpacked 'AppxManifest.xml'
  if (-not (Test-Path $manifestPath)) { throw 'AppxManifest.xml missing from MSIX.' }
  [xml]$manifest = Get-Content $manifestPath -Raw
  $ns = [System.Xml.XmlNamespaceManager]::new($manifest.NameTable)
  $ns.AddNamespace('f', 'http://schemas.microsoft.com/appx/manifest/foundation/windows10')
  $identity = $manifest.SelectSingleNode('/f:Package/f:Identity', $ns)
  if ($identity.Name -ne $PackageName -or $identity.Publisher -ne $Publisher) { throw 'Package identity or publisher does not match ShotBinder.' }
  if (-not $SkipRuntimeDependencyCheck) {
    $dependencies = @($manifest.SelectNodes('/f:Package/f:Dependencies/f:PackageDependency', $ns))
    foreach ($dependency in $dependencies) {
      $minimum = [Version]$dependency.MinVersion
      $installed = @(Get-AppxPackage -Name $dependency.Name -ErrorAction SilentlyContinue | Where-Object { [Version]$_.Version -ge $minimum -and $_.Publisher -eq $dependency.Publisher })
      if (-not $installed) {
        throw "Missing framework dependency $($dependency.Name) from $($dependency.Publisher), version $minimum or later. Install the official Microsoft x64 Windows App Runtime that satisfies the generated manifest, then retry: https://learn.microsoft.com/windows/apps/windows-app-sdk/downloads/"
      }
      Write-Host "Runtime dependency present: $($dependency.Name) $($installed[0].Version)"
    }
  }
  Add-AppxPackage -Path $PackagePath -ErrorAction Stop
  $registered = @(Get-AppxPackage -Name $PackageName -ErrorAction SilentlyContinue | Where-Object Publisher -eq $Publisher | Sort-Object Version -Descending) | Select-Object -First 1
  if (-not $registered) { throw 'App package was not registered for the current user.' }
  Write-Host 'ShotBinder installed successfully.' -ForegroundColor Green
  Write-Host "Package: $($registered.PackageFullName)"
  Write-Host "Version: $($registered.Version)"
  Write-Host 'Launch ShotBinder from the Windows Start menu.'
} finally { Remove-Item $temp -Recurse -Force -ErrorAction SilentlyContinue }

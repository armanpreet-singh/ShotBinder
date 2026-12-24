<#
.SYNOPSIS
  Verifies the Windows development prerequisites documented for ShotBinder.

.DESCRIPTION
  Read-only check. It does not install, update, or modify developer tools.
  Run from the repository root in an elevated or normal PowerShell session.
#>
[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"
$failures = [System.Collections.Generic.List[string]]::new()

function Write-Check {
    param(
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][bool]$Passed,
        [Parameter(Mandatory = $true)][string]$Detail
    )

    $status = if ($Passed) { "PASS" } else { "FAIL" }
    $color = if ($Passed) { "Green" } else { "Red" }
    Write-Host ("[{0}] {1}: {2}" -f $status, $Name, $Detail) -ForegroundColor $color

    if (-not $Passed) {
        $failures.Add($Name)
    }
}

Write-Host "ShotBinder Windows development environment verification"
Write-Host ("OS: {0}" -f [System.Environment]::OSVersion.VersionString)
Write-Host ""

$globalJsonPath = Join-Path (Get-Location) "global.json"
if (-not (Test-Path -LiteralPath $globalJsonPath -PathType Leaf)) {
    Write-Check -Name "global.json" -Passed $false -Detail "Run this script from the ShotBinder repository root."
    throw "Required global.json was not found."
}

$globalJson = Get-Content -LiteralPath $globalJsonPath -Raw | ConvertFrom-Json
$expectedSdk = [string]$globalJson.sdk.version
$dotnetCommand = Get-Command dotnet -ErrorAction SilentlyContinue

if ($null -eq $dotnetCommand) {
    Write-Check -Name ".NET SDK" -Passed $false -Detail "dotnet was not found on PATH."
} else {
    $sdkOutput = & dotnet --version 2>&1
    $sdkExitCode = $LASTEXITCODE
    $selectedSdk = ($sdkOutput | Out-String).Trim()
    Write-Host ""
    & dotnet --info
    Write-Host ""
    & dotnet --list-sdks
    Write-Host ""

    $sdkPassed = ($sdkExitCode -eq 0 -and $selectedSdk -eq $expectedSdk)
    Write-Check -Name ".NET SDK" -Passed $sdkPassed -Detail ("Expected {0}; selected {1}" -f $expectedSdk, $selectedSdk)
}

$vswherePath = Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio\Installer\vswhere.exe"
if (-not (Test-Path -LiteralPath $vswherePath -PathType Leaf)) {
    Write-Check -Name "Visual Studio Installer discovery" -Passed $false -Detail "vswhere.exe was not found at the standard Visual Studio Installer path."
} else {
    $desktopWorkload = @(
        & $vswherePath -all -products '*' -requires "Microsoft.VisualStudio.Workload.ManagedDesktop" -property installationPath
    ) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }

    $winUiWorkload = @(
        & $vswherePath -all -products '*' -requires "Microsoft.VisualStudio.Workload.Universal" -property installationPath
    ) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }

    $commonInstances = @($desktopWorkload | Where-Object { $winUiWorkload -contains $_ })
    $visualStudioVersion = "not detected"

    if ($commonInstances.Count -gt 0) {
        $versionOutput = & $vswherePath -latest -products '*' -property installationVersion
        if ($versionOutput) {
            $visualStudioVersion = ($versionOutput | Out-String).Trim()
        }
    }

    Write-Check -Name "Visual Studio workloads" -Passed ($commonInstances.Count -gt 0) -Detail (
        "Requires both .NET desktop development (ManagedDesktop) and WinUI application development (Universal) in one complete Visual Studio instance; version: $visualStudioVersion"
    )
}

$windowsSdkInclude = Join-Path ${env:ProgramFiles(x86)} "Windows Kits\10\Include"
$windowsSdkVersions = @()
if (Test-Path -LiteralPath $windowsSdkInclude -PathType Container) {
    $windowsSdkVersions = @(
        Get-ChildItem -LiteralPath $windowsSdkInclude -Directory -ErrorAction SilentlyContinue |
            Select-Object -ExpandProperty Name
    )
}
$windowsSdkDetail = "No Windows SDK include directory was found."
if ($windowsSdkVersions.Count -gt 0) {
    $windowsSdkDetail = $windowsSdkVersions -join ", "
}
Write-Check -Name "Windows SDK" -Passed ($windowsSdkVersions.Count -gt 0) -Detail $windowsSdkDetail

Write-Host ""
if ($failures.Count -gt 0) {
    Write-Host ("Toolchain verification failed: {0}" -f ($failures -join ", ")) -ForegroundColor Red
    Write-Host "Install the missing prerequisites with Visual Studio Installer and rerun this script." -ForegroundColor Yellow
    exit 1
}

Write-Host "Toolchain verification passed. This verifies the current Windows machine only; record its hardware/display profile separately for P0-07." -ForegroundColor Green

[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [string]$OutputPath = (Join-Path (Split-Path -Parent $PSScriptRoot) "docs/test-environment.md"),
    [switch]$Force
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

if ($env:OS -ne "Windows_NT") {
    throw "This collector must run on the Windows test machine."
}

$os = Get-CimInstance -ClassName Win32_OperatingSystem
$computer = Get-CimInstance -ClassName Win32_ComputerSystem
$processors = @(Get-CimInstance -ClassName Win32_Processor)
$systemDrive = $env:SystemDrive
$systemDisk = Get-CimInstance -ClassName Win32_LogicalDisk -Filter "DeviceID='$systemDrive'"
$windowsRegistry = Get-ItemProperty -LiteralPath "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion"

if ($null -eq $os -or $null -eq $computer -or $processors.Count -eq 0 -or $null -eq $systemDisk) {
    throw "One or more required Windows inventory sources could not be read."
}

$build = [string]$os.BuildNumber
$revision = if ($null -ne $windowsRegistry.UBR) { [string]$windowsRegistry.UBR } else { "unknown" }
$displayVersion = if ($windowsRegistry.DisplayVersion) { [string]$windowsRegistry.DisplayVersion } elseif ($windowsRegistry.ReleaseId) { [string]$windowsRegistry.ReleaseId } else { "unknown" }
$edition = if ($windowsRegistry.EditionID) { [string]$windowsRegistry.EditionID } else { [string]$os.Caption }
$windowsLabel = "$($os.Caption), $displayVersion, build $build.$revision"
$architecture = if ($os.OSArchitecture) { [string]$os.OSArchitecture } else { [string]$env:PROCESSOR_ARCHITECTURE }

$cpuNames = @($processors | ForEach-Object { ([string]$_.Name).Trim() } | Where-Object { $_ } | Select-Object -Unique)
$physicalCores = ($processors | Measure-Object -Property NumberOfCores -Sum).Sum
$logicalProcessors = ($processors | Measure-Object -Property NumberOfLogicalProcessors -Sum).Sum
$ramGb = [Math]::Round(([double]$computer.TotalPhysicalMemory / 1GB), 1)
$diskTotalGb = [Math]::Round(([double]$systemDisk.Size / 1GB), 1)
$diskFreeGb = [Math]::Round(([double]$systemDisk.FreeSpace / 1GB), 1)

$capturedAt = (Get-Date).ToString("yyyy-MM-dd HH:mm:ss zzz")
$cpuCell = ($cpuNames -join "; ").Replace("|", "\|")
$report = @"
# ShotBinder test environment

> Generated from the actual Windows test machine by scripts/Collect-TestEnvironment.ps1.
> Review this file before committing. It intentionally omits the computer name, account name, serial numbers, and network identifiers.

- **Captured:** $capturedAt
- **Windows edition:** $edition
- **Windows version:** $windowsLabel
- **Architecture:** $architecture
- **CPU:** $cpuCell
- **Physical cores:** $physicalCores
- **Logical processors:** $logicalProcessors
- **Installed RAM:** $ramGb GB
- **System drive:** $systemDrive
- **System drive capacity:** $diskTotalGb GB
- **System drive free space:** $diskFreeGb GB

## Verification notes

- Confirm the Windows edition/version/build shown above matches the machine used for local ShotBinder build and launch testing.
- Confirm CPU model and physical/logical core counts are plausible for the test machine.
- This file describes one test machine at one point in time. Update it when the test hardware, Windows build, installed memory, or available system-drive space materially changes.
- Display resolution, DPI scaling, and multi-monitor behavior are deferred to P11-12, when the application UI can be tested.
- The hosted GitHub Actions runner is not a substitute for this local test-machine profile.
"@

$fullOutputPath = [System.IO.Path]::GetFullPath($OutputPath)
if ((Test-Path -LiteralPath $fullOutputPath) -and -not $Force) {
    throw "Output already exists: $fullOutputPath. Review it first or rerun with -Force to replace it."
}

$outputDirectory = Split-Path -Parent $fullOutputPath
if (-not (Test-Path -LiteralPath $outputDirectory)) {
    New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
}

if ($PSCmdlet.ShouldProcess($fullOutputPath, "Write Windows test-machine inventory")) {
    [System.IO.File]::WriteAllText(
        $fullOutputPath,
        $report,
        [System.Text.UTF8Encoding]::new($false)
    )
    Write-Host "Test-machine report written to: $fullOutputPath"
    Write-Host "Review the report contents before committing."
}

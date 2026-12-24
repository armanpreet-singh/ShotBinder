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

# Query each monitor's effective DPI. This runs in the current process and
# does not change the user's display configuration.
$monitorInterop = @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

public static class ShotBinderMonitorDpi
{
    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MONITORINFOEX
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string szDevice;
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate bool MonitorEnumProc(
        IntPtr hMonitor,
        IntPtr hdcMonitor,
        ref RECT monitorRect,
        IntPtr userData);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EnumDisplayMonitors(
        IntPtr hdc,
        IntPtr clipRect,
        MonitorEnumProc callback,
        IntPtr userData);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool GetMonitorInfo(
        IntPtr hMonitor,
        ref MONITORINFOEX monitorInfo);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(
        IntPtr hMonitor,
        int dpiType,
        out uint dpiX,
        out uint dpiY);

    public sealed class MonitorRecord
    {
        public string Device { get; set; }
        public bool IsPrimary { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public uint DpiX { get; set; }
        public uint DpiY { get; set; }
        public double ScalePercentX { get; set; }
        public double ScalePercentY { get; set; }
    }

    public static MonitorRecord[] Get()
    {
        var records = new List<MonitorRecord>();

        MonitorEnumProc callback = delegate(
            IntPtr hMonitor,
            IntPtr hdcMonitor,
            ref RECT monitorRect,
            IntPtr userData)
        {
            var info = new MONITORINFOEX();
            info.cbSize = Marshal.SizeOf(typeof(MONITORINFOEX));
            info.szDevice = String.Empty;

            if (!GetMonitorInfo(hMonitor, ref info))
            {
                return true;
            }

            uint dpiX;
            uint dpiY;
            int hr = GetDpiForMonitor(hMonitor, 0, out dpiX, out dpiY);
            if (hr != 0)
            {
                return true;
            }

            int width = info.rcMonitor.Right - info.rcMonitor.Left;
            int height = info.rcMonitor.Bottom - info.rcMonitor.Top;

            records.Add(new MonitorRecord
            {
                Device = info.szDevice,
                IsPrimary = (info.dwFlags & 1) != 0,
                Width = width,
                Height = height,
                DpiX = dpiX,
                DpiY = dpiY,
                ScalePercentX = Math.Round((dpiX / 96.0) * 100.0, 1),
                ScalePercentY = Math.Round((dpiY / 96.0) * 100.0, 1)
            });

            return true;
        };

        if (!EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero))
        {
            throw new InvalidOperationException("EnumDisplayMonitors failed.");
        }

        GC.KeepAlive(callback);
        return records.ToArray();
    }
}
'@

$monitors = @()
$monitorCollectionWarning = $null
try {
    if (-not ("ShotBinderMonitorDpi" -as [type])) {
        Add-Type -TypeDefinition $monitorInterop -Language CSharp
    }
    $monitors = @([ShotBinderMonitorDpi]::Get())
}
catch {
    $monitorCollectionWarning = $_.Exception.Message
}

$build = [string]$os.BuildNumber
$revision = if ($null -ne $windowsRegistry.UBR) { [string]$windowsRegistry.UBR } else { "unknown" }
$displayVersion = if ($windowsRegistry.DisplayVersion) { [string]$windowsRegistry.DisplayVersion } elseif ($windowsRegistry.ReleaseId) { [string]$windowsRegistry.ReleaseId } else { "unknown" }
$edition = if ($windowsRegistry.EditionID) { [string]$windowsRegistry.EditionID } else { [string]$os.Caption }
$windowsLabel = "$($os.Caption), $displayVersion, build $build.$revision"

$cpuNames = @($processors | ForEach-Object { ([string]$_.Name).Trim() } | Where-Object { $_ } | Select-Object -Unique)
$physicalCores = ($processors | Measure-Object -Property NumberOfCores -Sum).Sum
$logicalProcessors = ($processors | Measure-Object -Property NumberOfLogicalProcessors -Sum).Sum
$ramGb = [Math]::Round(([double]$computer.TotalPhysicalMemory / 1GB), 1)
$diskTotalGb = [Math]::Round(([double]$systemDisk.Size / 1GB), 1)
$diskFreeGb = [Math]::Round(([double]$systemDisk.FreeSpace / 1GB), 1)

$monitorLines = @()
if ($monitors.Count -gt 0) {
    foreach ($monitor in $monitors) {
        $primaryLabel = if ($monitor.IsPrimary) { "primary" } else { "secondary" }
        $monitorLines += "| $($monitor.Device) | $primaryLabel | $($monitor.Width) × $($monitor.Height) | $($monitor.ScalePercentX)% | $($monitor.DpiX) |"
    }
}
else {
    $detail = if ($monitorCollectionWarning) { $monitorCollectionWarning } else { "Windows did not return monitor DPI values." }
    $monitorLines += "| Manual entry required | | | | $detail |"
}

$capturedAt = (Get-Date).ToString("yyyy-MM-dd HH:mm:ss zzz")
$cpuCell = ($cpuNames -join "; ").Replace("|", "\|")
$monitorTable = $monitorLines -join [Environment]::NewLine
$report = @"
# ShotBinder test environment

> Generated from the actual Windows test machine by scripts/Collect-TestEnvironment.ps1.
> Review this file before committing. It intentionally omits the computer name, account name, serial numbers, and network identifiers.

- **Captured:** $capturedAt
- **Windows edition:** $edition
- **Windows version:** $windowsLabel
- **Architecture:** $env:PROCESSOR_ARCHITECTURE
- **CPU:** $cpuCell
- **Physical cores:** $physicalCores
- **Logical processors:** $logicalProcessors
- **Installed RAM:** $ramGb GB
- **System drive:** $systemDrive
- **System drive capacity:** $diskTotalGb GB
- **System drive free space:** $diskFreeGb GB

## Display configuration

| Monitor | Role | Resolution | Effective scaling | Effective DPI |
|---|---|---:|---:|---:|
$monitorTable

## Verification notes

- Confirm the Windows edition/version/build shown above matches the machine used for local ShotBinder build and launch testing.
- Confirm the listed monitor scaling matches Settings → System → Display → Scale. Correct the table manually if Windows' effective-DPI API could not be queried.
- This file describes one test machine at one point in time. Update it when the test hardware, Windows build, connected monitors, display scaling, or available disk space materially changes.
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
    Write-Host "Review the display scaling values and report contents before committing."
}

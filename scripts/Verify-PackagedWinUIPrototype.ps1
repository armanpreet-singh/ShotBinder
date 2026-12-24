[CmdletBinding()]
param(
    [string]$ProbeRoot = (Join-Path $(if ($env:RUNNER_TEMP) { $env:RUNNER_TEMP } else { [System.IO.Path]::GetTempPath() }) "ShotBinder-PackagedWinUIProbe")
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$TemplatePackage = "Microsoft.WindowsAppSDK.WinUI.CSharp.Templates@0.0.8-alpha"
$WindowsAppSdkVersion = "2.7.2"
$WinAppBuildToolsVersion = "0.9.0"
$ProjectName = "ShotBinder.PackagingProbe"

function Invoke-DotNet {
    param(
        [Parameter(Mandatory = $true)]
        [string[]]$Arguments
    )

    Write-Host ([Environment]::NewLine + "> dotnet " + ($Arguments -join " "))
    & dotnet @Arguments
    $exitCode = $LASTEXITCODE
    if ($exitCode -ne 0) {
        throw "dotnet $($Arguments -join ' ') failed with exit code $exitCode."
    }
}

if (Test-Path -LiteralPath $ProbeRoot) {
    Remove-Item -LiteralPath $ProbeRoot -Recurse -Force
}

$probeParent = Split-Path -Parent $ProbeRoot
if (-not (Test-Path -LiteralPath $probeParent)) {
    New-Item -ItemType Directory -Path $probeParent -Force | Out-Null
}

# This Microsoft template pack is a scaffolding tool only. It is not a
# runtime or package dependency of ShotBinder. Pin it so the probe is repeatable.
Invoke-DotNet -Arguments @(
    "new",
    "install",
    $TemplatePackage
)

Invoke-DotNet -Arguments @(
    "new",
    "winui",
    "--name", $ProjectName,
    "--output", $ProbeRoot,
    "--force",
    "--packaging", "Packaged",
    "--dotnet-version", "net10.0",
    "--wasdk-version", $WindowsAppSdkVersion,
    "--build-tools-version", $WinAppBuildToolsVersion
)

$projects = @(Get-ChildItem -LiteralPath $ProbeRoot -Filter "*.csproj" -File -Recurse)
if ($projects.Count -ne 1) {
    throw "Expected exactly one generated WinUI project; found $($projects.Count)."
}

$projectPath = $projects[0].FullName
[xml]$projectXml = Get-Content -LiteralPath $projectPath -Raw

$targetFrameworkNode = $projectXml.SelectSingleNode("//*[local-name()='TargetFramework']")
if ($null -eq $targetFrameworkNode -or $targetFrameworkNode.InnerText -notmatch "^net10\.0-windows") {
    $actualTargetFramework = if ($null -eq $targetFrameworkNode) { "<missing>" } else { $targetFrameworkNode.InnerText }
    throw "Expected a .NET 10 Windows target framework; found '$actualTargetFramework'."
}

$packageReferences = @($projectXml.SelectNodes("//*[local-name()='PackageReference']"))
$windowsAppSdkReference = $packageReferences |
    Where-Object {
        $_.GetAttribute("Include") -in @("Microsoft.WindowsAppSDK.WinUI", "Microsoft.WindowsAppSDK")
    } |
    Select-Object -First 1

if ($null -eq $windowsAppSdkReference) {
    throw "The generated project does not contain a Windows App SDK package reference."
}

$windowsAppSdkPackageVersion = $windowsAppSdkReference.GetAttribute("Version")
if ([string]::IsNullOrWhiteSpace($windowsAppSdkPackageVersion)) {
    $windowsAppSdkPackageVersionNode = $windowsAppSdkReference.SelectSingleNode("*[local-name()='Version']")
    if ($null -ne $windowsAppSdkPackageVersionNode) {
        $windowsAppSdkPackageVersion = $windowsAppSdkPackageVersionNode.InnerText
    }
}

if ($windowsAppSdkPackageVersion -ne $WindowsAppSdkVersion) {
    throw "Expected Windows App SDK $WindowsAppSdkVersion; generated project references '$windowsAppSdkPackageVersion'."
}

$buildToolsReference = $packageReferences |
    Where-Object { $_.GetAttribute("Include") -eq "Microsoft.Windows.SDK.BuildTools.WinApp" } |
    Select-Object -First 1

if ($null -eq $buildToolsReference) {
    throw "The packaged project is missing Microsoft.Windows.SDK.BuildTools.WinApp."
}

$buildToolsPackageVersion = $buildToolsReference.GetAttribute("Version")
if ([string]::IsNullOrWhiteSpace($buildToolsPackageVersion)) {
    $buildToolsPackageVersionNode = $buildToolsReference.SelectSingleNode("*[local-name()='Version']")
    if ($null -ne $buildToolsPackageVersionNode) {
        $buildToolsPackageVersion = $buildToolsPackageVersionNode.InnerText
    }
}

if ($buildToolsPackageVersion -ne $WinAppBuildToolsVersion) {
    throw "Expected WinApp build tooling $WinAppBuildToolsVersion; generated project references '$buildToolsPackageVersion'."
}

$manifests = @(Get-ChildItem -LiteralPath $ProbeRoot -Filter "Package.appxmanifest" -File -Recurse)
if ($manifests.Count -ne 1) {
    throw "Expected exactly one MSIX package manifest; found $($manifests.Count)."
}

[xml]$manifestXml = Get-Content -LiteralPath $manifests[0].FullName -Raw
$identityNode = $manifestXml.SelectSingleNode("//*[local-name()='Identity']")
if ($null -eq $identityNode) {
    throw "The generated MSIX manifest does not contain a package Identity element."
}

$identityName = $identityNode.GetAttribute("Name")
$identityPublisher = $identityNode.GetAttribute("Publisher")
if ([string]::IsNullOrWhiteSpace($identityName) -or [string]::IsNullOrWhiteSpace($identityPublisher)) {
    throw "The generated MSIX manifest has an incomplete package identity."
}

Write-Host ([Environment]::NewLine + "Verified packaged WinUI prototype configuration:")
Write-Host "  Project: $projectPath"
Write-Host "  Target framework: $($targetFrameworkNode.InnerText)"
Write-Host "  Windows App SDK: $windowsAppSdkPackageVersion"
Write-Host "  WinApp build tools: $buildToolsPackageVersion"
Write-Host "  Package identity: $identityName"

Invoke-DotNet -Arguments @(
    "restore",
    $projectPath,
    "--verbosity", "minimal"
)

Invoke-DotNet -Arguments @(
    "build",
    $projectPath,
    "--configuration", "Release",
    "--no-restore",
    "-p:Platform=x64",
    "-verbosity:minimal"
)

Write-Host ([Environment]::NewLine + "PASS: The packaged WinUI 3 prototype restored and built for x64.")
Write-Host "The prototype was built, not installed or interactively launched by this headless CI check."

# ShotBinder development and test environments

## Physical test/development machine

The user confirmed that Windows 10 Enterprise 22H2 and Windows 11 Home are installed as a dual-boot configuration on the same physical x64 PC. The machine is not two separate hardware systems.

The Windows 11 Home Single Language installation is the official V1 product-test baseline. The user confirmed that Windows 10 Enterprise 22H2 and Windows 11 Home are dual-boot installations on the same physical x64 PC.

**Windows 11 inventory captured:** 2026-12-25 03:32:41 +05:30 (timestamp emitted by the test PC).

| Windows 11 field | Value |
|---|---|
| Edition | Microsoft Windows 11 Home Single Language (CoreSingleLanguage) |
| Display version | 25H2 |
| Full OS build/revision | 26200.8037 |
| OS architecture | AMD64 (x64) |
| CPU | AMD Ryzen 3 5425U with Radeon Graphics |
| Physical cores | 4 |
| Logical processors | 8 |
| Installed RAM | 15.4 GiB |
| Active Windows 11 system drive | C: |
| System drive total capacity | 335 GiB |
| System drive free space | 221.9 GiB |

The inventory collector labels these quantities as GB, but it divides byte counts by PowerShell's binary 1GB unit. The values are therefore recorded here as GiB. The RAM value is rounded to one decimal place and is consistent with the earlier 15.35 GiB Windows 10 inventory.

The C: figures describe only the Windows 11 installation's system volume at capture time. The user confirms that other local drives have ample free space; do not interpret this per-volume measurement as total-machine storage capacity.

To refresh this record, run the collector from the repository root while booted into Windows 11, using a separate temporary output path so the historical Windows 10 measurement is not overwritten:

~~~powershell
pwsh -NoProfile -File .\scripts\Collect-TestEnvironment.ps1 -OutputPath $env:TEMP\ShotBinder-Windows11-Inventory.md -Force
~~~

Review the generated report before updating this document. The collector omits computer/account names, serial numbers, and network identifiers.

## Historical Windows 10 Enterprise inventory

**Captured:** 2026-12-24 20:32:43 +05:30  
**Installation:** Windows 10 Enterprise 22H2 dual-boot installation on the same physical PC.

| Field | Measured value |
|---|---|
| Windows edition | Microsoft Windows 10 Enterprise |
| Edition ID | Enterprise |
| Windows version | 22H2 |
| Full OS build | 19045.6456 |
| OS architecture | 64-bit |
| CPU | AMD Ryzen 3 5425U with Radeon Graphics |
| Physical cores | 4 |
| Logical processors | 8 |
| Installed RAM | 15.35 GiB |
| Windows 10 system drive | C: |
| Windows 10 system drive total capacity | 131.27 GiB |
| Windows 10 system drive free space | 13.59 GiB |

The C: capacity/free-space figures above describe the Windows 10 installation's system volume at capture time. Do not assume the Windows 11 installation uses a volume with the same drive letter, partition size, or free space. The user previously confirmed that other local drives had ample free space; the C: measurement is not a whole-machine storage total.

## Deferred UI environment checks

Display resolution, DPI scaling, and multi-monitor behavior are deferred to P11-12, when the application UI can be exercised on Windows 11.

## Acceptance

P0-07 is complete. The Windows 11 Home Single Language edition, 25H2 display version, full build 26200.8037, x64 architecture, hardware profile, and active C: system-volume capacity/free space are recorded above. The Windows 10 OS build and system-volume measurements remain a separate historical snapshot. Display resolution, DPI scaling, and multi-monitor behavior remain deferred to P11-12; this inventory does not claim a local ShotBinder build, package installation, or interactive launch.

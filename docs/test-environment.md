# ShotBinder development and test environments

## Physical test/development machine

The user confirmed that Windows 10 Enterprise 22H2 and Windows 11 Home are installed as a dual-boot configuration on the same physical x64 PC. The machine is not two separate hardware systems.

The Windows 11 Home installation is the official V1 product-test baseline. The user confirmed that the CPU, core counts, and installed RAM are the same in both boot installations. Windows 11's exact display version/full build and its active system-volume capacity/free space have not yet been collected.

| Windows 11 field | Value |
|---|---|
| Edition | Windows 11 Home |
| OS architecture | x64 (same physical PC and hardware profile as the measured x64 installation) |
| Display version | Pending inventory |
| Full OS build/revision | Pending inventory |
| CPU | AMD Ryzen 3 5425U with Radeon Graphics |
| Physical cores | 4 |
| Logical processors | 8 |
| Installed RAM | 15.35 GiB |
| Active Windows 11 system drive | Pending inventory |
| System drive total capacity | Pending inventory |
| System drive free space | Pending inventory |

Run the collector from the repository root while booted into Windows 11. Use a separate output path so the historical Windows 10 measurement is not overwritten:

~~~powershell
pwsh -NoProfile -File .\scripts\Collect-TestEnvironment.ps1 -OutputPath .\docs\windows11-test-machine-inventory.md
~~~

Review the generated report and verify its values against Windows Settings before copying the measured Windows 11 OS build and system-volume data into this document. The collector omits computer/account names, serial numbers, and network identifiers.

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

P0-07 remains open until the current Windows 11 Home version/full build and active system-volume capacity/free space are verified and recorded. CPU, core counts, RAM, and x64 hardware details are recorded from the earlier inventory and confirmed by the user to be the same in both boot installations. The Windows 10 OS build does not substitute for Windows 11 OS-version evidence.

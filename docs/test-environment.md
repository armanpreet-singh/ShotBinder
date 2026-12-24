# ShotBinder development and test environments

## Current Windows 11 environment

The user reports that the active machine is now running Windows 11 and that it is intended for the Windows 11 x64 V1 product-test baseline. The exact edition, version, full build, CPU, core counts, installed RAM, and system-drive capacity/free space have not yet been collected.

Run the collector from the repository root on this Windows 11 machine. Use a separate output path so the historical record below is not overwritten:

~~~powershell
pwsh -NoProfile -File .\scripts\Collect-TestEnvironment.ps1 -OutputPath .\docs\windows11-test-machine-inventory.md
~~~

Review the generated file, verify the values against Windows Settings, and then copy the measured details into this document through a pull request. The collector omits computer/account names, serial numbers, and network identifiers.

## Historical Windows 10 environment snapshot

**Captured:** 2026-12-24 20:32:43 +05:30  
**Status:** Historical snapshot only. The user has since reported that the active machine runs Windows 11. It has not been established whether this is the same physical machine after an OS upgrade or a different machine.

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
| System drive | C: |
| System drive total capacity | 131.27 GiB |
| System drive free space | 13.59 GiB |

The C: free-space figure describes only that volume at the time of capture. The user confirmed that other local drives had ample free space; do not infer total-machine storage capacity from the C: figure alone.

## Deferred UI environment checks

Display resolution, DPI scaling, and multi-monitor behavior are deferred to P11-12, when the application UI can be exercised on the Windows 11 machine.

## Acceptance

P0-07 remains open until the current Windows 11 machine has a verified edition/build and hardware profile recorded. A user statement that the machine is on Windows 11 establishes the OS family only; it does not replace the requested inventory. The historical Windows 10 snapshot is not Windows 11 product validation.

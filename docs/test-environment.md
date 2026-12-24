# ShotBinder test environment

**Status:** Inventory captured from the actual developer PC on 2026-12-24.
**Role:** Development workstation profile. This machine does not meet the currently documented Windows 11 x64 product test baseline.

## Recorded machine profile

| Field | Measured value |
|---|---|
| Captured | 2026-12-24 20:32:43 +05:30 |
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

## Compatibility and capacity notes

- The agreed ShotBinder V1 baseline remains Windows 11 x64. This Windows 10 machine is recorded as the actual development workstation, but it cannot be used as evidence that the app launches or passes acceptance on the documented Windows 11 baseline.
- Microsoft's Windows App SDK support table lists Windows 10 version 22H2 among supported client releases. Separately, Microsoft's lifecycle page lists the general Windows 10 Enterprise 22H2 end-of-support date as 2025-10-14. An Enterprise Extended Security Updates (ESU) enrollment or applicable LTSC entitlement was not established by this inventory.
- The system drive has 13.59 GiB free at capture time. Keep build outputs and package caches lean and check free space before large SDK or workload installations.

References:
- [Windows App SDK supported Windows releases](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/support)
- [Windows 10 Enterprise and Education lifecycle](https://learn.microsoft.com/en-us/lifecycle/products/windows-10-enterprise-and-education)

## Scope

This profile intentionally contains no computer name, user/account name, serial numbers, or network identifiers.

Display resolution, DPI scaling, and multi-monitor behavior are deferred to P11-12, when the application UI can be exercised.

## Acceptance

P0-07's inventory requirement is complete: the actual development workstation has been identified and its OS/build, architecture, CPU, memory, and system-drive capacity have been recorded. The Windows 11 product support baseline is unchanged. A Windows 11 machine is still required for supported-OS launch validation and the M0 milestone gate.

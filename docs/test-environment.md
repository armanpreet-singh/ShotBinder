# ShotBinder development and test environments

## Environment roles

- **Development workstation:** Windows 10 Enterprise 22H2. Used to write and maintain ShotBinder code.
- **Product test environment:** Windows 11 x64. This remains the official V1 baseline and will be used for application launch, compatibility, and acceptance testing.

The Windows 10 inventory below describes the development workstation only. It is not the P0-07 test-machine profile.

## Development workstation inventory

**Captured:** 2026-12-24 20:32:43 +05:30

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

### Development storage note

The 13.59 GiB figure describes the C: volume at the time of collection. The user confirms that other local drives have ample free capacity and that storage is not a current project constraint. Build artifacts, SDK caches, and package caches may be redirected to those volumes when useful. Do not infer total-machine storage capacity from the C: figure alone.

## Product test machine inventory (P0-07)

| Field | Planned / measured value |
|---|---|
| Product test OS baseline | Windows 11 x64 |
| Test machine identity and hardware | Pending inventory from the Windows 11 test machine |
| Windows edition/version/full build | Pending |
| CPU model and physical/logical cores | Pending |
| Installed RAM | Pending |
| System drive total/free capacity | Pending |

Run the inventory PowerShell script on the Windows 11 machine that will be used for product testing, not on the Windows 10 development workstation:

~~~powershell
pwsh -NoProfile -File .\scripts\Collect-TestEnvironment.ps1 -Force
~~~

Review the generated values before committing. The collector omits computer/account names, serial numbers, and network identifiers.

## Deferred UI environment checks

Display resolution, DPI scaling, and multi-monitor behavior are deferred to P11-12, when the application UI can be exercised on the Windows 11 test machine.

## Acceptance

P0-07 remains open until the actual Windows 11 test machine has been inventoried and its profile recorded. The Windows 10 development workstation inventory is retained separately and does not count as Windows 11 product validation.

# ShotBinder test environment

**Status:** Awaiting inventory from the actual Windows development/test machine.
**Do not substitute:** GitHub Actions hosted runner details are not the developer's test-machine profile.

## Collect the profile

From the repository root on the Windows machine that will build and launch ShotBinder, run:

~~~powershell
pwsh -NoProfile -File .\scripts\Collect-TestEnvironment.ps1 -Force
~~~

The script records Windows edition/version/build, CPU model and core counts, installed RAM, per-monitor resolution and effective display scaling, and system-drive capacity/free space. It does not record the computer name, account name, serial numbers, or network identifiers.

Review the generated values, especially display scaling, before committing. Correct any missing or inaccurate value manually. Do not treat this template as complete until the actual machine has been checked.

## Required profile

| Field | Actual test-machine value |
|---|---|
| Windows edition/version/build | Pending local collection |
| Architecture | Pending local collection |
| CPU model | Pending local collection |
| Physical / logical cores | Pending local collection |
| Installed RAM | Pending local collection |
| Display resolution and scaling, each monitor | Pending local collection |
| System drive total / free space | Pending local collection |
| Captured date | Pending local collection |

## Manual verification

- [ ] Confirm Windows edition, version, and full build number on the actual test machine.
- [ ] Confirm CPU and core counts.
- [ ] Confirm installed RAM.
- [ ] Confirm every connected monitor's resolution and Scale percentage in Windows Settings.
- [ ] Confirm system-drive total and free capacity.
- [ ] Review the generated report for accuracy and remove any unintended identifying information.

**Acceptance:** P0-07 remains open until the table contains measured values from the actual test machine and the manual verification checklist is complete.
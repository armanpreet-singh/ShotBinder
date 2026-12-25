# ShotBinder Resume Checkpoint

**Last verified:** 2026-12-25  
**Product:** ShotBinder  
**Repository:** armanpreet-singh/ShotBinder (repository slug: `shotbinder`)  
**Solution:** `ShotBinder.sln`  
**Executable:** `ShotBinder.exe` (App assembly name and MSIX manifest explicitly match)  
**Development / integration branch:** `feature/v1-development`  
**Current task branch:** `feature/p3-04-open-project`

## Recovery snapshot

- **Last completed task ID meeting the documented acceptance gate:** P2-14 — storage repository tests. P3-01 through P3-03 have merged implementations and prior automated CI evidence, but their manual Windows acceptance is still outstanding. P3-03 additionally required a missing session/capture-count display follow-up, now included in draft PR #31.
- **Latest merged implementation task:** P3-03 initial project list (PR #29, merge commit `6b812feb7ce33d043b004d61902223be000aaa6d`); the follow-up count correction is in the current unmerged PR #31.
- **Current milestone:** Phase 3 — Implement projects and sessions in the UI (in progress).
- **Next dependency-ready task:** P3-04 — Open a project. The current draft PR #31 also closes the discovered P3-03 implementation gap by adding session/capture totals to the Projects list.
- **Current development branch:** `feature/v1-development`; working branch: `feature/p3-04-open-project`.
- **Latest integration commit:** `6b812feb7ce33d043b004d61902223be000aaa6d` — merge PR #29, “P3-03: show the project list”.
- **Latest task implementation commit:** `6e9c33772f8b1b7fe15179d819dae5d1405628df` — “build(app): name packaged executable ShotBinder”. The earlier aggregate-count implementation is `253360e93261feba554f0a160761e9ca27b549ff`.
- **P3-03 post-merge Windows CI:** [run #116](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51788160782) passed restore, formatting, packaged WinUI probe, Release build (0 warnings, 0 errors), and 178 tests (91 Core + 87 Infrastructure, 0 failed, 0 skipped). This run predates the P3-03 count correction.
- **P3-03 final task-branch validation:** [run #117](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51788447859) passed the same checks with 178 tests, 0 failures/skips. This also predates the count correction and is not validation of commit `253360e`.
- **P3-04 / P3-03 follow-up CI:** PR #31 is a draft. Run [#121](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51790039108) is in progress against code/config commit `6e9c33772f8b1b7fe15179d819dae5d1405628df`. An earlier run against a superseded head was cancelled. Confirm the workflow for the final PR head after this documentation sync before accepting CI.
- **GitHub Actions status:** P3-03 baseline runs #116 and #117 succeeded. PR #31 run #118 was queued for the earlier head at last check; a run for the current head is pending. Do not treat the packaged WinUI probe as an interactive app launch.
- **Roadmap progress:** 27 / 133 tasks are checked. P3-01, P3-02, and P3-03 remain unchecked pending all acceptance evidence, including manual Windows checks.
- **In progress:** P3-03 missing count display follow-up and P3-04 project opening/detail flow, together in draft PR #31. Seven Infrastructure tests are present for the new aggregate count and opening scenarios.
- **Outstanding / blocked:** Manual Dashboard acceptance for P3-01; Create Project dialog/folder-picker acceptance for P3-02; Projects list/count/refresh/persistence/stale-root acceptance for P3-03; P3-04 interactive opening/session display/back-navigation acceptance. Earlier P1-07 through P1-10 manual Windows acceptance also remains outstanding.
- **Outstanding product issues:** Project crash recovery, missing-file handling, and orphan reconciliation remain P11-01 through P11-03. The list does not scan drives or inspect screenshot pixels.

## Recent implementation details

### P3-03 — Show the project list

- Initial implementation merged as PR #29 at `6b812feb7ce33d043b004d61902223be000aaa6d`.
- Added the device-local `RecentProjectStore` catalog at `%LOCALAPPDATA%/ShotBinder/recent-projects.json`, validated against each root `project.json`; no user-drive scanning.
- Source review found the initial Projects page did not display the specified session/capture counts. Draft PR #31 adds read-only aggregate SQL counts and displays both values without opening original image files.
- If a project database is unavailable or invalid, the descriptor-backed project remains visible with an unavailable-count label and can be selected to show the actual opening error.
- Baseline runs #116 and #117 passed 178 tests before the count correction; latest PR head CI must be verified.

### P3-04 — Open a project

- Working branch: `feature/p3-04-open-project`; draft PR [#31](https://github.com/armanpreet-singh/ShotBinder/pull/31).
- Core implementation commit: `962a08d6537a01c1c2fb69b6fe82143cfdc481f7`.
- Latest follow-up implementation commit: `253360e93261feba554f0a160761e9ca27b549ff`; executable/manifest alignment commit: `6e9c33772f8b1b7fe15179d819dae5d1405628df`.
- `ProjectOpeningService` verifies the selected project against root `project.json` and the database Projects row, checks SQLite DDL `user_version`, opens the DB read-only, and loads sessions in repository order.
- Opening never initializes or migrates an existing database. It does not write project data; only the external device-local recent-project catalog may be refreshed after successful open.
- Project detail UI shows session name, state, and start time, with empty/loading/error and back-navigation states.
- New aggregate count logic supports the P3-03 list; seven Infrastructure tests cover aggregate counts and opening validation. PR #31 Windows CI and manual UI acceptance are pending.

## Important implementation decisions for resuming

1. Treat the GitHub repository as source of truth. Read this checkpoint first, then verify current branch heads, PR state, source, task history, roadmap, implementation log, and Actions before continuing.
2. Preserve official product references: `ShotBinder`, repository `shotbinder`, `ShotBinder.sln`, `ShotBinder.App`, `ShotBinder.*`, `ShotBinder.exe`, and development branch `feature/v1-development`. Do not bulk-replace historical references in records that should remain historical.
3. P3-03 is merged at PR #29 but the merged UI omitted session/capture counts. PR #31 contains the follow-up; do not mark P3-03 complete until its CI and manual list/count acceptance are recorded.
4. P3-04 opens existing project databases in SQLite read-only mode. Validate the selected identity against the root descriptor, exact supported SQLite schema version, and stored Projects row before loading sessions. Never call `ProjectDatabaseInitializer.InitializeAsync` during opening and never migrate or write to the database as part of P3-04.
5. Projects-list counts use aggregate SQL over session/capture metadata only. Do not enumerate or decode original image assets to calculate totals. If database counts fail, keep the descriptor-backed project visible and allow it to be selected.
6. The WinUI project remains `ShotBinder.App` / namespace `ShotBinder.App`, but `<AssemblyName>ShotBinder</AssemblyName>` and the MSIX manifest `Executable="ShotBinder.exe"` define the output executable name.
7. SQLite DDL versioning is native `PRAGMA user_version`; it is separate from `project.json` / Projects metadata `SchemaVersion`. Current supported database version is 1.
8. `ProjectRepository` and `SessionRepository` use caller-owned open SQLite connections. `SessionRepository.ListByProjectIdAsync` gives deterministic order. ProjectOpeningService owns/disposes the read-only connection after results have been materialized.
9. Catalog entries are local device history, not project data. The catalog uses atomic temp-file replacement; no directory/drive discovery is permitted.
10. Preserve original screenshots and project files. New code should remain local-first, bounded, cancellable, and avoid background polling.
11. Keep `ROADMAP.md`, `CHANGELOG.md`, `docs/IMPLEMENTATION_LOG.md`, `docs/ARCHITECTURE.md`, `docs/TESTING.md`, and this checkpoint synchronized after each completed implementation chunk.

## Relevant references

- [Roadmap](../ROADMAP.md)
- [Changelog](../CHANGELOG.md)
- [Implementation log](IMPLEMENTATION_LOG.md)
- [Architecture](ARCHITECTURE.md)
- [Database schema](DATABASE_SCHEMA.md)
- [Project descriptor contract](PROJECT_DESCRIPTOR.md)
- [Project folder layout](PROJECT_FOLDER_LAYOUT.md)
- [Windows testing guidance](TESTING.md)

# ShotBinder Resume Checkpoint

**Last verified:** 2026-12-25  
**Product:** ShotBinder  
**Repository:** armanpreet-singh/ShotBinder (repository slug: `shotbinder`)  
**Solution:** `ShotBinder.sln`  
**Main project:** `ShotBinder.App`  
**Namespace:** `ShotBinder.*`  
**Executable:** `ShotBinder.exe` (App assembly name and MSIX manifest explicitly match)  
**Development / integration branch:** `feature/v1-development`  
**Current task branch:** `feature/p3-04-open-project`

## Recovery snapshot

- **Last completed task ID meeting the documented acceptance gate:** P2-14 — storage repository tests. P3-01 through P3-04 implementation and CI work is in place, but the manual Windows acceptance for P3-01 through P3-04 remains outstanding, so those tasks remain unchecked in the roadmap.
- **Latest merged implementation task:** P3-03 initial project list (PR #29); PR #30 subsequently merged the P3-03 verification/documentation sync at `02407c0527f7f5deec3a8c98baa5d398f0ed12b3`. The required session/capture count correction and P3-04 opening are in PR #31.
- **Current milestone:** Phase 3 — Implement projects and sessions in the UI (in progress).
- **Next incomplete, dependency-ready task ID:** P3-03 manual list/count acceptance is the earliest outstanding acceptance gate; then complete P3-04 manual project-open acceptance. The next implementation task after those gates is P3-05 — Rename a project.
- **Development / integration branch:** `feature/v1-development`. Current working branch: `feature/p3-04-open-project`.
- **Latest integration commit:** `02407c0527f7f5deec3a8c98baa5d398f0ed12b3` — merge of PR #30, “P3-03: sync Windows verification records”. PR #29 remains the P3-03 implementation merge at `6b812feb7ce33d043b004d61902223be000aaa6d`.
- **Latest branch commit:** `4e7d63d94e5ddec9d49d873c4f23ec9c149d8793` — merge commit bringing PR #30's integration changes into the P3-04 branch and resolving PR #31 conflicts.
- **Latest code/config commit:** `6e9c33772f8b1b7fe15179d819dae5d1405628df` — “build(app): name packaged executable ShotBinder”. P3-03 count-query correction is `253360e93261feba554f0a160761e9ca27b549ff`; P3-04 service/UI implementation is `962a08d6537a01c1c2fb69b6fe82143cfdc481f7`.
- **PR #31:** [PR](https://github.com/armanpreet-singh/ShotBinder/pull/31), base `feature/v1-development`, head `feature/p3-04-open-project`; open, not merged, and now mergeable. The branch incorporates PR #30's merge commit `02407c0527f7f5deec3a8c98baa5d398f0ed12b3` via merge commit `4e7d63d94e5ddec9d49d873c4f23ec9c149d8793`; compare status is ahead 8 / behind 0. It carries the P3-03 count correction, P3-04 project opening, and executable-name alignment.
- **Latest relevant Windows CI:** [run #122](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51790235099) passed against PR head `4b8a9e3e62115a0542307ea0e9ba9393b375d593`. Packaged WinUI probe, restore, formatting, Release build, and test summary passed. Release build reported 0 warnings and 0 errors. Tests: 91 Core + 94 Infrastructure = 185 passed, 0 failed, 0 skipped.
- **Latest conflict-resolution CI:** Run [#125](${run}) is in progress against merge commit `4e7d63d94e5ddec9d49d873c4f23ec9c149d8793`. Previous run #123 passed against the pre-merge head `9047623acc8ac60f6670325a56ff86dbf65e4285`; implementation run #122 passed against code/config commit `4b8a9e3e62115a0542307ea0e9ba9393b375d593`.
- **Superseded CI:** Runs #118, #120, and #121 were cancelled after later commits superseded their heads. Do not count them as failures or as validation of the final head.
- **GitHub Actions status:** Implementation/code workflow #122 is successful; conflict-resolution workflow #125 is in progress. The workflows verify build and automated tests, not interactive app launch or manual WinUI navigation.
- **Roadmap progress:** 27 / 133 tasks remain checked. P3-01, P3-02, P3-03, and P3-04 remain unchecked until their manual acceptance gates are recorded.
- **In progress:** PR #31 is ready for review and mergeable after resolving PR #30 conflicts. P3-03 count totals and P3-04 read-only project opening are implemented; CI #122 passed and #125 is validating the conflict-resolved merge commit.
- **Outstanding / blocked:** Manual Dashboard acceptance (P3-01); Create Project dialog/folder-picker acceptance (P3-02); Projects list/count/refresh/persistence/stale-root acceptance (P3-03); project-open/session display/back-navigation and no-database-mutation acceptance (P3-04). P1-07 through P1-10 manual Windows acceptance also remains outstanding.
- **Outstanding product issues:** Project crash recovery, missing-file handling, and orphan reconciliation remain P11-01 through P11-03. The Projects list does not scan drives or inspect screenshot pixels.
- **Latest build/test status:** Green on Windows run #122 as detailed above. Manual UI status remains not yet performed.

## Recent implementation details

### P3-03 — Show the project list

- Initial implementation merged as PR #29 at `6b812feb7ce33d043b004d61902223be000aaa6d`.
- Added the device-local `RecentProjectStore` catalog at `%LOCALAPPDATA%/ShotBinder/recent-projects.json`, validated against each root `project.json`; no user-drive scanning.
- Review found the merged first pass omitted required session/capture totals. PR #31 adds read-only aggregate SQL counts and displays both values without opening original image files.
- If a project database is unavailable or invalid, the descriptor-backed project remains visible with an unavailable-count label and can be selected to show the actual opening error.
- The count correction passed Windows run #122 as part of the seven-test Infrastructure change set. Manual list/count/refresh/persistence/stale-root acceptance remains open.

### P3-04 — Open a project

- Working branch: `feature/p3-04-open-project`; draft PR [#31](https://github.com/armanpreet-singh/ShotBinder/pull/31).
- Service/UI implementation commit: `962a08d6537a01c1c2fb69b6fe82143cfdc481f7`.
- Count correction commit: `253360e93261feba554f0a160761e9ca27b549ff`.
- Executable-name alignment commit: `6e9c33772f8b1b7fe15179d819dae5d1405628df`.
- `ProjectOpeningService` verifies selected project identity against root `project.json` and the database Projects row, checks SQLite DDL `user_version`, opens the DB read-only, and loads sessions in repository order.
- Opening never initializes or migrates an existing database. It does not write project data; only the external device-local recent-project catalog may be refreshed after successful open.
- Project detail UI shows project name/root, session name/state/start time, and loading/empty/error/back-navigation states.
- Projects list shows session/capture totals from read-only metadata queries; screenshot files are not opened to calculate counts.
- Seven Infrastructure tests cover aggregate counts, ordered session loading, stale descriptor, DB metadata mismatch, missing DB, unsupported version, and unversioned DB.
- Windows run #122 passed packaged probe, restore, formatting, Release build (0 warnings/errors), and 185 automated tests. Manual interactive Windows acceptance remains outstanding.

## Important implementation decisions for resuming

1. Read this checkpoint first on every continuation, then verify GitHub branch heads, PRs, task tracker/roadmap, source files, commit history, and Actions.
2. Official names are `ShotBinder`, repository `shotbinder`, solution `ShotBinder.sln`, main project `ShotBinder.App`, namespaces `ShotBinder.*`, executable `ShotBinder.exe`, and development branch `feature/v1-development`. Do not bulk-replace historical records where preserving their original wording is appropriate.
3. P3-03 count totals are SQL metadata aggregates over Sessions and Captures. Do not enumerate, decode, or open original screenshot files for project summaries. If a project DB cannot be read, keep the descriptor-backed row visible and selectable.
4. P3-04 opens existing project databases in SQLite read-only mode. Validate selected identity against root descriptor, exact supported SQLite schema version, and stored Projects row before loading sessions. Never call `ProjectDatabaseInitializer.InitializeAsync` during opening and never migrate or write to the project database as part of P3-04.
5. The WinUI project remains `ShotBinder.App` / namespace `ShotBinder.App`, but `<AssemblyName>ShotBinder</AssemblyName>` and manifest `Executable="ShotBinder.exe"` define the output executable. Preserve package identity and entry point.
6. SQLite DDL versioning is native `PRAGMA user_version`, separate from `project.json` / Projects metadata `SchemaVersion`. Current supported database version is 1.
7. `ProjectRepository` and `SessionRepository` use caller-owned open SQLite connections. `SessionRepository.ListByProjectIdAsync` returns deterministic order. `ProjectOpeningService` owns/disposes its read-only connection after query results are materialized.
8. `RecentProjectStore` is device-local history outside project roots. It uses atomic temp-file replacement; no directory/drive discovery is permitted.
9. Preserve original screenshots and project files. New work remains local-first, bounded, cancellable, and avoids background polling.
10. Keep `ROADMAP.md`, `CHANGELOG.md`, `docs/IMPLEMENTATION_LOG.md`, architecture/testing docs, and this checkpoint synchronized after each implementation chunk.

## Relevant references

- [Roadmap](../ROADMAP.md)
- [Changelog](../CHANGELOG.md)
- [Implementation log](IMPLEMENTATION_LOG.md)
- [Architecture](ARCHITECTURE.md)
- [Database schema](DATABASE_SCHEMA.md)
- [Project descriptor contract](PROJECT_DESCRIPTOR.md)
- [Project folder layout](PROJECT_FOLDER_LAYOUT.md)
- [Windows testing guidance](TESTING.md)

# ShotBinder Resume Checkpoint

**Last verified:** 2026-12-25  
**Product:** ShotBinder  
**Repository:** armanpreet-singh/ShotBinder (repository slug: `shotbinder`)  
**Solution:** `ShotBinder.sln`  
**Executable:** `ShotBinder.exe`  
**Development / integration branch:** `feature/v1-development`  
**Current task branch:** `feature/p3-04-open-project`

## Recovery snapshot

- **Last completed task ID meeting the documented acceptance gate:** P2-14 — storage repository tests. P3-01 through P3-03 implementations are merged and their automated CI passed, but their manual Windows acceptance is still outstanding, so the roadmap intentionally keeps them unchecked.
- **Latest merged implementation task:** P3-03 — Show the project list (PR #29, merge commit `6b812feb7ce33d043b004d61902223be000aaa6d`).
- **Current milestone:** Phase 3 — Implement projects and sessions in the UI (in progress).
- **Next dependency-ready task:** P3-04 — Open a project (implementation committed; draft PR/Windows CI pending).
- **Current development branch:** `feature/v1-development`; working branch: `feature/p3-04-open-project`.
- **Latest integration commit:** `6b812feb7ce33d043b004d61902223be000aaa6d` — merge PR #29, “P3-03: show the project list”.
- **Latest task implementation commit:** `962a08d6537a01c1c2fb69b6fe82143cfdc481f7` — “feat(projects): open existing projects and list sessions”.
- **P3-03 post-merge Windows CI:** [run #116](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51788160782) passed toolchain verification, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 178 tests (91 Core + 87 Infrastructure, 0 failed, 0 skipped).
- **P3-03 final task-branch validation:** [run #117](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51788447859) passed the same checks with 178 tests (91 Core + 87 Infrastructure, 0 failed, 0 skipped). This run is on the old P3-03 task branch and is recorded as validation evidence, not as the latest integration commit.
- **P3-04 latest build/test status:** Not yet run. P3-04 commit `962a08d6537a01c1c2fb69b6fe82143cfdc481f7` is committed; Windows CI is pending draft PR creation.
- **GitHub Actions status:** P3-03 runs #116 and #117 are successful. P3-04 has no workflow result yet. Do not treat the packaged WinUI build probe as an interactive application launch.
- **Roadmap progress:** 27 / 133 tasks are checked. P3-01, P3-02, and P3-03 remain unchecked pending their recorded manual acceptance.
- **In progress:** P3-04 read-only project opening and project detail/session list; code is committed, CI and manual verification pending.
- **Blocked / outstanding:** Manual Dashboard acceptance for P3-01; Create Project dialog/folder-picker acceptance for P3-02; Projects list selection/refresh/persistence/stale-root acceptance for P3-03; P3-04 interactive opening/session display/back-navigation acceptance. Earlier P1-07 through P1-10 manual Windows acceptance also remains outstanding.
- **Outstanding product issues:** Project crash recovery, missing-file handling, and orphan reconciliation remain P11-01 through P11-03. No issue authorizes drive-wide scanning or mutation of project files during open.
  
## Recent implementation details

### P3-03 — Show the project list

- PR #29 merged at `6b812feb7ce33d043b004d61902223be000aaa6d`.
- Added the device-local `RecentProjectStore` catalog at `%LOCALAPPDATA%/ShotBinder/recent-projects.json`, validated against each root `project.json`; no user-drive scanning.
- Projects page shows project name, creation time, and root path with loading, empty, refresh, and error states.
- Post-merge run #116 and final task-branch run #117 passed Windows CI and 178 tests. Manual UI acceptance remains open.

### P3-04 — Open a project

- Working branch: `feature/p3-04-open-project`.
- Commit: `962a08d6537a01c1c2fb69b6fe82143cfdc481f7`.
- `ProjectOpeningService` verifies the selected project against root `project.json` and the database Projects row, checks the SQLite DDL `user_version`, opens the DB read-only, and loads sessions in repository order.
- Opening never initializes or migrates an existing database. It does not write project data; only the external device-local recent-project catalog may be refreshed after a successful open.
- Project detail UI shows session name, state, and start time, with empty/loading/error and back-navigation states.
- Six Infrastructure tests added. P3-04 build/tests and manual UI acceptance are pending.

## Important implementation decisions for resuming

1. Treat the GitHub repository as source of truth. Read this checkpoint first, then verify the current branch heads, PR state, source, task history, roadmap, implementation log, and Actions before continuing.
2. Preserve official product references: `ShotBinder`, repository `shotbinder`, `ShotBinder.sln`, `ShotBinder.App`, `ShotBinder.*`, `ShotBinder.exe`, and development branch `feature/v1-development`. Do not bulk-replace historical references in records that should remain historical.
3. P3-03 is merged and automated-CI-verified, but do not mark it complete until the Projects list manual Windows acceptance is recorded.
4. P3-04 opens existing project databases in SQLite read-only mode. Validate the root descriptor identity, exact supported SQLite schema version, and stored Projects row before loading sessions. Never call `ProjectDatabaseInitializer.InitializeAsync` during opening and never migrate or write to the database as part of P3-04.
5. The SQLite DDL version is native `PRAGMA user_version`; it is separate from `project.json` / Projects metadata `SchemaVersion`. Current supported database version is 1.
6. `ProjectRepository` and `SessionRepository` use caller-owned open SQLite connections. `SessionRepository.ListByProjectIdAsync` gives deterministic order. The opener owns/disposes its read-only connection after fully materializing results.
7. Catalog entries are local device history, not project data. The catalog uses atomic temp-file replacement; no directory/drive discovery is permitted.
8. Preserve original screenshots and project files. New code should remain local-first, bounded, cancellable, and avoid background polling.
9. Keep `ROADMAP.md`, `CHANGELOG.md`, `docs/IMPLEMENTATION_LOG.md`, `docs/ARCHITECTURE.md`, `docs/TESTING.md`, and this checkpoint synchronized after each completed implementation chunk.

## Relevant references

- [Roadmap](../ROADMAP.md)
- [Changelog](../CHANGELOG.md)
- [Implementation log](IMPLEMENTATION_LOG.md)
- [Architecture](ARCHITECTURE.md)
- [Database schema](DATABASE_SCHEMA.md)
- [Project descriptor contract](PROJECT_DESCRIPTOR.md)
- [Project folder layout](PROJECT_FOLDER_LAYOUT.md)
- [Windows testing guidance](TESTING.md)

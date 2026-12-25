# ShotBinder Resume Checkpoint

**Last verified:** 2026-12-25  
**Product:** ShotBinder  
**Repository:** armanpreet-singh/ShotBinder (repository slug: `shotbinder`)  
**Solution:** `ShotBinder.sln`  
**Main project:** `ShotBinder.App`  
**Namespace:** `ShotBinder.*`  
**Executable:** `ShotBinder.exe` (App assembly name and MSIX manifest match)  
**Development / integration branch:** `feature/v1-development`  
**Current task branch:** `feature/p3-05-rename-project`

## Recovery snapshot

- **Last completed task ID meeting the documented acceptance gate:** P2-14 — storage repository tests. P3-01 through P3-04 implementations are merged and automated Windows CI is green, but their interactive manual Windows acceptance remains outstanding. P3-05 has an implementation draft PR and green PR-head CI, but its manual acceptance remains outstanding.
- **Current milestone:** Phase 3 — Implement projects and sessions in the UI (in progress).
- **Current task:** P3-05 — Rename a project.
- **Next feature after P3-05 acceptance:** P3-06 — Add project deletion confirmation. The earlier P3-01 through P3-04 manual acceptance gates remain outstanding and must be scheduled as well.
- **Integration branch head:** `2cdeb03529375253b634f99bf1ed9b8be284672d` — merge commit for PR #31, “P3-03 follow-up and P3-04: project counts and opening”.
- **PR #31:** [Merged](https://github.com/armanpreet-singh/ShotBinder/pull/31) at `2cdeb03529375253b634f99bf1ed9b8be284672d`. It carries the P3-03 session/capture count correction, P3-04 read-only project opening, detail page, and executable-name alignment. PR-head run #126 passed; post-merge Windows run [#127](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51792369026) passed the packaged WinUI deployment probe, restore, formatting, Release build, and test suite.
- **Conflict resolution:** PR #30 had merged at `02407c0527f7f5deec3a8c98baa5d398f0ed12b3`. PR #31's head incorporated that commit through merge commit `4e7d63d94e5ddec9d49d873c4f23ec9c149d8793`; PR #31 then merged cleanly into the integration branch.
- **Current task PR:** [PR #32](https://github.com/armanpreet-singh/ShotBinder/pull/32), title “P3-05: rename a project”, base `feature/v1-development`, head `feature/p3-05-rename-project`. It is open, draft, and not merged.
- **P3-05 implementation commit:** `7fdac86f14ded555f76606122cf231fe03735f10` — `feat(projects): add project rename workflow`.
- **P3-05 Windows CI:** PR-head run [#128](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51792799599) passed packaged WinUI probe, dependency restore, formatting verification, Release build (0 warnings, 0 errors), and 194 tests (91 Core + 103 Infrastructure, 0 failed, 0 skipped). This verifies build and automated tests, not interactive app launch.
- **Roadmap progress:** 27 / 133 task IDs checked. P3-01 through P3-05 remain unchecked until their corresponding manual acceptance gates are recorded.
- **Manual acceptance backlog:** P3-01 Dashboard layout/theme/keyboard; P3-02 Create Project dialog/folder picker/validation/no-overwrite; P3-03 Projects list/counts/refresh/persistence/stale-root; P3-04 open/detail/session order/empty/back-navigation/error cases and no project-database mutation; P3-05 rename dialog/keyboard/cancel/save/Projects-list refresh/restart persistence/error handling. Earlier P1-07 through P1-10 manual Windows checks also remain open.
- **Outstanding product issues:** Startup crash recovery, missing-file handling, and orphan reconciliation remain P11-01 through P11-03. Projects list does not scan drives or inspect screenshot pixels.

## Recent implementation details

### P3-03 — Show the project list and summary counts

- Initial Projects list implementation merged in PR #29 at `6b812feb7ce33d043b004d61902223be000aaa6d`.
- PR #31 merged at `2cdeb03529375253b634f99bf1ed9b8be284672d` and adds read-only aggregate SQL counts for Sessions and Captures.
- The device-local `RecentProjectStore` lives at `%LOCALAPPDATA%/ShotBinder/recent-projects.json` and stores known project IDs/root paths. It does not scan drives. Root `project.json` remains the source of truth.
- Count queries read metadata only, not screenshots/thumbnails. A descriptor-backed project remains visible/selectable when its database counts cannot be read.
- Manual list/count/refresh/persistence/stale-root acceptance remains outstanding.

### P3-04 — Open a project

- Implemented and merged in PR #31 at `2cdeb03529375253b634f99bf1ed9b8be284672d`.
- `ProjectOpeningService` validates selected identity against root `project.json` and the database Projects row, checks exact supported SQLite `PRAGMA user_version`, opens the database read-only, and loads sessions in deterministic repository order.
- Opening never initializes or migrates an existing database. Only the separate device-local recent-project catalog may be refreshed after successful opening.
- Project detail UI shows project identity/root, session name/state/start time, loading/empty/error states, and Back to Projects.
- Manual Windows acceptance for selection, ordered sessions, empty state, back navigation, missing/corrupt/unsupported metadata, and no database mutation remains outstanding.

### P3-05 — Rename a project

- Working branch: `feature/p3-05-rename-project`; draft PR [#32](https://github.com/armanpreet-singh/ShotBinder/pull/32).
- Implementation commit: `7fdac86f14ded555f76606122cf231fe03735f10`.
- Added a Rename project dialog to `ProjectDetailPage` and `ProjectRenameService` to Infrastructure.
- Rename validates the selected Project against root `project.json` and the existing supported SQLite database/Projects row before mutation.
- It updates the Projects row within a SQLite transaction and atomically replaces the root descriptor. Handled failures roll back the database transaction and attempt descriptor compensation when necessary. This is not a crash-proof cross-resource transaction.
- Only the display name changes. Project ID, CreatedUtc, RootPath, SchemaVersion, sessions, captures, folder name, and original screenshot files are preserved. Nonblank names are persisted exactly.
- Nine Infrastructure tests cover successful rename/reopen, identity preservation, exact name preservation, blank input, stale selection, database mismatch, missing database, unsupported schema, same-name no-op, and database rollback when atomic descriptor replacement cannot start.
- Windows run #128 passed 194 tests (91 Core + 103 Infrastructure), with 0 failed and 0 skipped; Release build had 0 warnings and 0 errors. Manual WinUI rename acceptance remains outstanding.

## Important implementation decisions for resuming

1. Read this checkpoint first on every continuation, then verify GitHub branch heads, PRs, roadmap, source, commits, and Actions.
2. Official names are `ShotBinder`, repository `shotbinder`, solution `ShotBinder.sln`, main project `ShotBinder.App`, namespaces `ShotBinder.*`, executable `ShotBinder.exe`, and integration branch `feature/v1-development`. Do not bulk-replace historical records.
3. P3-03 count totals are SQL metadata aggregates over Sessions and Captures. Never enumerate, decode, or open original screenshot files for summary counts. Keep descriptor-backed rows visible when count data cannot be read.
4. P3-04 project opening uses SQLite read-only mode. Validate selected identity against root descriptor, exact supported schema version, and stored Projects row. Never initialize, migrate, or write to the project database during opening.
5. P3-05 rename must preserve Project ID, CreatedUtc, RootPath, SchemaVersion, sessions, captures, and original screenshot files. Do not rename or move the root directory. Validate descriptor and database metadata before changes; do not create a missing database or migrate an unsupported schema.
6. P3-05 writes the Projects row in a SQLite transaction and replaces `project.json` atomically. Roll back on handled failures and attempt to restore the descriptor if it was replaced before a later commit failure. Do not claim crash-proof atomicity across SQLite and the filesystem.
7. The WinUI project remains `ShotBinder.App` / namespace `ShotBinder.App`, but `<AssemblyName>ShotBinder</AssemblyName>` and manifest `Executable="ShotBinder.exe"` define the output executable. Preserve package identity and entry point.
8. SQLite DDL versioning is native `PRAGMA user_version`, separate from project metadata `SchemaVersion`. Current supported database version is 1.
9. `ProjectRepository` and `SessionRepository` use caller-owned open SQLite connections. The transaction passed to `ProjectRepository.UpdateAsync` must belong to that repository's connection.
10. `RecentProjectStore` is device-local history outside project roots. It uses atomic temp-file replacement; no directory/drive discovery is permitted.
11. Preserve project files and original screenshots. New work remains local-first, bounded, cancellable, and avoids background polling.
12. Keep `ROADMAP.md`, `CHANGELOG.md`, `docs/IMPLEMENTATION_LOG.md`, architecture/testing docs, and this checkpoint synchronized after each implementation chunk.

## Relevant references

- [Roadmap](../ROADMAP.md)
- [Changelog](../CHANGELOG.md)
- [Implementation log](IMPLEMENTATION_LOG.md)
- [Architecture](ARCHITECTURE.md)
- [Database schema](DATABASE_SCHEMA.md)
- [Project descriptor contract](PROJECT_DESCRIPTOR.md)
- [Project folder layout](PROJECT_FOLDER_LAYOUT.md)
- [Windows testing guidance](TESTING.md)

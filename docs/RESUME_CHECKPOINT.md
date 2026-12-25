# ShotBinder Resume Checkpoint

**Last verified:** 2026-12-25  
**Product:** ShotBinder  
**Repository:** armanpreet-singh/ShotBinder  
**Integration branch:** `feature/v1-development`  
**Current task branch:** `feature/p2-12-capture-repository`

## Recovery snapshot

- **Last completed task:** P2-11 — Add the session repository.
- **Current milestone:** Phase 2 — Build project storage and the domain model (in progress).
- **Next incomplete, dependency-ready task:** P2-12 — Add the capture repository (currently in progress).
- **Current integration branch:** `feature/v1-development`.
- **Latest integration commit:** `0f1206a1b4efcbfb4bb7e7599c5cac478ae98ae7` — merge PR #23, “P2-11: add the session repository”.
- **P2-10 PR:** [#22](https://github.com/armanpreet-singh/ShotBinder/pull/22), merged on 2026-12-25 at 09:30:20 UTC.
- **P2-10 PR-head CI:** [run #92](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51762665575) passed toolchain verification, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 122 tests (91 Core + 31 Infrastructure, 0 failed, 0 skipped).
- **P2-10 post-merge CI:** [run #93](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51763293057) passed toolchain verification, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 122 tests (91 Core + 31 Infrastructure, 0 failed, 0 skipped).
- **P2-11 PR:** [#23](https://github.com/armanpreet-singh/ShotBinder/pull/23), merged at `0f1206a1b4efcbfb4bb7e7599c5cac478ae98ae7` on 2026-12-25 at 09:45:21 UTC.
- **P2-11 CI:** PR-head run [#95](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51764319522) and post-merge run [#96](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51765195100) passed the Windows toolchain checks, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 135 tests (91 Core + 44 Infrastructure, 0 failed, 0 skipped).
- **P2-12 implementation:** On `feature/p2-12-capture-repository`. Added `ShotBinder.Infrastructure.Storage.CaptureRepository` with create, get-by-ID, list-by-session, update, and delete methods over the existing `Captures` table.
- **P2-12 PR:** Draft [#24](https://github.com/armanpreet-singh/ShotBinder/pull/24), current head `f3c6e00a1fb9c9bfbea0fac286ae205c42449b8c` before CI evidence sync; awaiting merge.
- **P2-12 data contract:** Capture and Session IDs use canonical Guid `N` strings; `CapturedUtc` uses invariant ISO-8601 round-trip UTC text; optional SourceAppName maps to SQL NULL; lists sort by Sequence then CapturedUtc and ID. Database uniqueness remains `UNIQUE (SessionId, Sequence)`.
- **P2-12 tests:** `CaptureRepositoryTests` covers metadata and nullable source-name round-trip, duplicate IDs, FK enforcement, session-scoped ordering, sequence uniqueness, update/delete, DerivedAssets and Comparisons delete restrictions, invalid stored timestamp, empty IDs, and open-connection requirement.
- **P2-12 CI:** PR-head run [#97](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51765676919) passed toolchain checks, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 150 tests (91 Core + 59 Infrastructure, 0 failed, 0 skipped). Await merge and a green post-merge run.
- **Roadmap progress:** 24 / 133 tasks complete. P2-11 is checked; P2-12 is active and unchecked.
- **In-progress / blocked tasks:** P2-12 is in progress. P1-07 through P1-10 implementations are merged but remain unchecked pending the manual Windows acceptance recorded in `ROADMAP.md` and `docs/TESTING.md`.
- **Outstanding issues:** P2-06 descriptor writes remain non-atomic by design; P2-13 owns the shared atomic writer. P2-12 owns the capture repository. P2-14 adds broader storage repository tests. `main` remains untouched.

## Resume decisions

1. Read this file first, then verify the integration branch head, current task branch, PR state, commit history, roadmap, implementation log, and Actions before coding.
2. SQLite DDL versioning uses native `PRAGMA user_version`. The initial six-table P2-08 schema is version 1; version zero is unversioned. P2-09 records version 1 only after checking the baseline table layouts and rejects newer versions.
3. Required database setup order: open the per-project database connection, call `ProjectDatabaseInitializer.InitializeAsync`, then call `ProjectDatabaseSchemaVersionManager.EnsureCurrentVersionAsync`. Ensure foreign-key enforcement is enabled on every connection used by repositories.
4. Keep SQLite DDL versioning distinct from the project metadata `schemaVersion` in `project.json` and `Projects.SchemaVersion`. Do not use one to store the other.
5. `ProjectRepository` operates on the initialized per-project database, uses a caller-owned connection, and rehydrates Project.RootPath from the configured project root.
6. `SessionRepository` also operates on the initialized per-project database and caller-owned open connection. It stores state values but does not implement transitions; P3-08 owns lifecycle rules. Deletion respects Capture-to-Session foreign-key restrictions.
7. `CaptureRepository` persists only capture metadata. It does not access originals/thumbnails or implement atomic file operations; P2-13 owns atomic file writing and P2-14 owns broader storage repository tests.
8. Keep `ROADMAP.md`, `CHANGELOG.md`, `docs/IMPLEMENTATION_LOG.md`, and this checkpoint synchronized after each implementation chunk.

## Relevant references

- [Roadmap](../ROADMAP.md)
- [Changelog](../CHANGELOG.md)
- [Implementation log](IMPLEMENTATION_LOG.md)
- [Architecture](ARCHITECTURE.md)
- [Database schema](DATABASE_SCHEMA.md)
- [Project descriptor contract](PROJECT_DESCRIPTOR.md)
- [Project folder layout](PROJECT_FOLDER_LAYOUT.md)
- [Windows testing guidance](TESTING.md)
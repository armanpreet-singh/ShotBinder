# ShotBinder Resume Checkpoint

**Last verified:** 2026-12-25  
**Product:** ShotBinder  
**Repository:** armanpreet-singh/ShotBinder  
**Integration branch:** `feature/v1-development`  
**Current task branch:** `feature/p2-10-project-repository`

## Recovery snapshot

- **Last completed task:** P2-09 — Add SQLite schema versioning.
- **Current milestone:** Phase 2 — Build project storage and the domain model (in progress).
- **Next incomplete, dependency-ready task:** P2-10 — Add the project repository (currently in progress).
- **Current integration branch:** `feature/v1-development`.
- **Latest integration commit:** `60a5c57f8055cf3bb84bcf3808bf4d3115da93e6` — merge commit for PR #21, “P2-09: add SQLite schema versioning”.
- **P2-09 PR:** [#21](https://github.com/armanpreet-singh/ShotBinder/pull/21), merged on 2026-12-25 at 09:15:37 UTC.
- **P2-09 PR-head CI:** [run #89](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51760920135) passed Windows toolchain checks, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 113 tests (91 Core + 22 Infrastructure, 0 failed, 0 skipped).
- **P2-09 post-merge CI:** [run #90](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51761408800) passed the same checks and all 113 tests (91 Core + 22 Infrastructure, 0 failed, 0 skipped).
- **P2-10 implementation:** On `feature/p2-10-project-repository`. Added `ShotBinder.Infrastructure.Storage.ProjectRepository` with create, get-by-ID, update, and delete methods over the per-project SQLite `Projects` table.
- **P2-10 initial implementation commit:** `40ba751df383d2797cb7da29a0b0616423ca9f8b`; parsing refinement commit `f101171afa2eabf6255386eff295e2081d31a72a`. Tracker/documentation synchronization commit: `019990aacb32cef772364edc9f0993fc4da0af1d`.
- **P2-10 data contract:** IDs use canonical Guid `N` text; CreatedUtc uses invariant ISO-8601 round-trip text; RootPath is not stored and is rehydrated from the repository's supplied project root. Create/update validate that the Project belongs to the bound root.
- **P2-10 tests:** `ProjectRepositoryTests` covers round-trip, duplicate create, missing lookup, empty ID, update, delete, FK restrictions, mismatched root, and open-connection precondition.
- **P2-10 CI:** Pending on the final branch head. Verify the latest run before treating the task as complete or merging.
- **Roadmap progress:** 22 / 133 tasks complete. P2-09 is checked; P2-10 is active and unchecked.
- **In-progress / blocked tasks:** P2-10 is in progress. P1-07 through P1-10 implementations are merged but remain unchecked pending the manual Windows acceptance recorded in `ROADMAP.md` and `docs/TESTING.md`.
- **Outstanding issues:** P2-06 descriptor writes remain non-atomic by design; P2-13 owns the shared atomic writer. P2-11 and P2-12 own the session and capture repositories. `main` remains untouched.

## Resume decisions

1. Read this file first, then verify the integration branch head, current task branch, PR state, commit history, roadmap, implementation log, and Actions before coding.
2. SQLite DDL versioning uses native `PRAGMA user_version`. The initial six-table P2-08 schema is version 1; version zero is unversioned. P2-09 records version 1 only after checking the baseline table layouts and rejects newer versions.
3. Required database setup order: open the per-project database connection, call `ProjectDatabaseInitializer.InitializeAsync`, then call `ProjectDatabaseSchemaVersionManager.EnsureCurrentVersionAsync`. Ensure foreign-key enforcement is enabled on every connection used by repositories.
4. Keep SQLite DDL versioning distinct from the project metadata `schemaVersion` in `project.json` and `Projects.SchemaVersion`. Do not use one to store the other.
5. `ProjectRepository` operates on the already-initialized per-project database. The caller owns the connection and supplies the project root path; repository reads rehydrate `Project.RootPath` from that path.
6. P2-10 does not create the project directory tree, database file, or descriptor, and does not initialize or migrate the schema. P2-11 and P2-12 add the session and capture repositories. P2-13 owns atomic file writing.
7. Keep `ROADMAP.md`, `CHANGELOG.md`, `docs/IMPLEMENTATION_LOG.md`, and this checkpoint synchronized after each implementation chunk.

## Relevant references

- [Roadmap](../ROADMAP.md)
- [Changelog](../CHANGELOG.md)
- [Implementation log](IMPLEMENTATION_LOG.md)
- [Architecture](ARCHITECTURE.md)
- [Database schema](DATABASE_SCHEMA.md)
- [Project descriptor contract](PROJECT_DESCRIPTOR.md)
- [Project folder layout](PROJECT_FOLDER_LAYOUT.md)
- [Windows testing guidance](TESTING.md)
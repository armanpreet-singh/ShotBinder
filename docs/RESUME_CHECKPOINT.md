# ShotBinder Resume Checkpoint

**Last verified:** 2026-12-25  
**Product:** ShotBinder  
**Repository:** armanpreet-singh/ShotBinder  
**Integration branch:** `feature/v1-development`  
**Current task branch:** `feature/p3-03-project-list`

## Recovery snapshot

- **Last merged implementation task:** P3-02 — Add Create Project dialog (PR #28 merged; manual Windows acceptance remains outstanding).
- **Current milestone:** Phase 3 — Implement projects and sessions in the UI (in progress).
- **Next dependency-ready implementation task:** P3-03 — Show the project list (currently in progress). P3-01 and P3-02 are merged; their interactive Windows acceptance remains outstanding.
- **Current integration branch:** `feature/v1-development`.
- **Latest integration commit:** `3479f340df6129b61ca000ed2e303f42d0bf1ad7` — merge PR #28, “P3-02: add the Create Project dialog”.
- **P2-10 PR:** [#22](https://github.com/armanpreet-singh/ShotBinder/pull/22), merged on 2026-12-25 at 09:30:20 UTC.
- **P2-10 PR-head CI:** [run #92](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51762665575) passed toolchain verification, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 122 tests (91 Core + 31 Infrastructure, 0 failed, 0 skipped).
- **P2-10 post-merge CI:** [run #93](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51763293057) passed toolchain verification, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 122 tests (91 Core + 31 Infrastructure, 0 failed, 0 skipped).
- **P2-11 PR:** [#23](https://github.com/armanpreet-singh/ShotBinder/pull/23), merged at `0f1206a1b4efcbfb4bb7e7599c5cac478ae98ae7` on 2026-12-25 at 09:45:21 UTC.
- **P2-11 CI:** PR-head run [#95](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51764319522) and post-merge run [#96](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51765195100) passed the Windows toolchain checks, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 135 tests (91 Core + 44 Infrastructure, 0 failed, 0 skipped).
- **P2-12 PR:** [#24](https://github.com/armanpreet-singh/ShotBinder/pull/24), merged at `2bedc603249a93bb5a2ccd2f26dde18caa03d4ae` on 2026-12-25 at 09:55:31 UTC.
- **P2-12 CI:** PR-head run [#97](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51765676919), final-head run [#98](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51766020266), and post-merge run [#99](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51766445297) passed the Windows toolchain checks, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 150 tests (91 Core + 59 Infrastructure, 0 failed, 0 skipped).
- **P2-13 PR:** [#25](https://github.com/armanpreet-singh/ShotBinder/pull/25), merged at `4fedaa799c0fea55b97b2fcf1f3531d0d71e4779` on 2026-12-25 at 11:54:20 UTC.
- **P2-13 implementation:** Added `ShotBinder.Infrastructure.Storage.AtomicFileWriter` and updated `ProjectDescriptorStore.CreateAsync` to use atomic staging and rename.
- **P2-13 commits:** Initial implementation `10e91f97b1ca55247965bacc8cf052998cedc201`; documentation/path refinement `9e96c8d65735fd55ad8a593f0de919afc6e37c87`; formatting/analyzer fix `17488a6936308389d3ddfb22a18d59968d246bfb`; CI evidence sync `1300e3945a420e020524ed43f2744374cb13cb6f`.
- **P2-13 data contract:** Project-relative destinations only. Temp files live under `.shotbinder/staging/` or a specified subdirectory beneath it. Completed writes are flushed before same-volume rename. No-overwrite is the default; replacement is explicit. Failed/cancelled writes preserve the old destination and attempt temp cleanup.
- **P2-13 tests:** `AtomicFileWriterTests` covers normal writes, custom staging directories, no-overwrite and explicit replacement, failure/cancellation cleanup, destination preservation, traversal/absolute path rejection, staging restrictions, and concurrent create-only writes.
- **P2-13 CI:** PR-head run [#101](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51767538972), final-head run [#102](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51767880628), and post-merge run [#103](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51780975128) passed toolchain checks, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 164 tests (91 Core + 73 Infrastructure, 0 failed, 0 skipped). Initial run #100 stopped at formatting only; corrected head passed #101.
- **P2-14 implementation:** On `feature/p2-14-storage-repository-tests`, initial test commit `659e152fe117e100037ac3f4f19caddb63b5c766`; documentation sync `97c0f8d828c392c45eea49db3788fc44c0c5ab84`; SQLite pooling correction `a098e0bfb03a9be9f301de356eb079bfc5e1d78e`. Added three `ProjectStorageIntegrationTests` covering on-disk project reopen, descriptor/database/original-file consistency, failed atomic replacement preservation, and independent project-root isolation. The test connection helper uses `Pooling = false` so disposed connections release the database file handle before Windows temporary-root cleanup.
- **P2-14 CI:** Initial run [#104](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51781463376) exposed the pooled SQLite handle issue during cleanup. Corrected final-head run [#106](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51782418635) and post-merge run [#107](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51782948197) passed the Windows toolchain, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 167 tests (91 Core + 76 Infrastructure, 0 failed, 0 skipped).
- **PR #26:** Merged at `e6668b3a8db74aacf10866078b864d548fd4f4ec` into `feature/v1-development`.
- **P3-01 implementation:** Branch `feature/p3-01-dashboard-empty-state` adds `DashboardPage.xaml` and code-behind, and updates `MainPage` to route Dashboard to the dedicated empty state. Code commits: initial view/navigation `d95d0944de27407367e84a24d041bf337c17dd05`; layout/XAML refinements `2f09bdf0ac894d316a7570a76b60e703e17aafe3` and `e93a9d2628adc61098e4bb4014762e6df66f82de`; icon sizing correction `f5d058862b1ed34d8691510d2f81413eac1e7817`.
- **P3-01 CI:** Initial run [#108](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51783512659) exposed unsupported `SymbolIcon.FontSize`; final-head run [#110](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51784257344) and post-merge run [#111](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51784689734) passed packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 167 tests (91 Core + 76 Infrastructure, 0 failed, 0 skipped).
- **PR #27:** Merged at `6423f7c90ad1d0473a4688fdc2d18309fd5e2a60` into `feature/v1-development`. Manual Dashboard layout/theme/keyboard acceptance remains outstanding.
- **P3-02 implementation:** PR [#28](https://github.com/armanpreet-singh/ShotBinder/pull/28) is merged at `3479f340df6129b61ca000ed2e303f42d0bf1ad7`. It adds `ProjectCreationService`, `CreateProjectDialog`, the Dashboard create action, and five Infrastructure tests.
- **P3-02 CI:** Final PR-head run [#113](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51785949160) and post-merge run [#114](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51786286953) passed the packaged WinUI probe, restore, formatting, Release build, and 172 tests (91 Core + 81 Infrastructure, 0 failed, 0 skipped). Final-head build reported one duplicate-using warning, removed on the P3-03 branch. Manual folder-picker, validation, cancellation, and no-overwrite UI acceptance remains outstanding.
- **P3-03 implementation:** Branch `feature/p3-03-project-list` adds a device-local recent-project catalog, descriptor identity validation, a Projects list page, Dashboard registration after creation, and six Infrastructure tests. Current branch base: `3479f340df6129b61ca000ed2e303f42d0bf1ad7`.
- **P3-03 CI:** PR-head Windows run [#115](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51787872360) passed packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 178 tests (91 Core + 87 Infrastructure, 0 failed, 0 skipped). Manual Projects-page acceptance is still required.
- **Roadmap progress:** 27 / 133 tasks remain checked; merged P3-01 and P3-02 are intentionally unchecked until their manual Windows acceptance is recorded.
- **In-progress / blocked tasks:** P3-03 implementation and Windows verification in progress. P3-01 Dashboard and P3-02 Create Project acceptance remain outstanding. P1-07 through P1-10 implementations are merged but remain unchecked pending manual Windows acceptance recorded in `ROADMAP.md` and `docs/TESTING.md`.
- **Outstanding issues:** Complete manual Windows acceptance for P3-01 and P3-02; validate the P3-03 Projects page manually after its CI passes. Crash recovery and orphan reconciliation remain P11-01 through P11-03. `main` remains untouched.

- **P3-02 verification:** PR-head run [#113](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51785949160) and post-merge run [#114](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51786286953) are green, each with 172 passed tests and no failures/skips. The PR-head build emitted one duplicate-using warning, removed in the P3-03 working tree.

## Resume decisions

1. Read this file first, then verify the integration branch head, current task branch, PR state, commit history, roadmap, implementation log, and Actions before coding.
2. SQLite DDL versioning uses native `PRAGMA user_version`. The initial six-table P2-08 schema is version 1; version zero is unversioned. P2-09 records version 1 only after checking the baseline table layouts and rejects newer versions.
3. Required database setup order: open the per-project database connection, call `ProjectDatabaseInitializer.InitializeAsync`, then call `ProjectDatabaseSchemaVersionManager.EnsureCurrentVersionAsync`. Ensure foreign-key enforcement is enabled on every connection used by repositories.
4. Keep SQLite DDL versioning distinct from the project metadata `schemaVersion` in `project.json` and `Projects.SchemaVersion`. Do not use one to store the other.
5. `ProjectRepository` operates on the initialized per-project database, uses a caller-owned connection, and rehydrates Project.RootPath from the configured project root.
6. `SessionRepository` also operates on the initialized per-project database and caller-owned open connection. It stores state values but does not implement transitions; P3-08 owns lifecycle rules. Deletion respects Capture-to-Session foreign-key restrictions.
7. `CaptureRepository` persists only capture metadata. It does not access originals/thumbnails. `AtomicFileWriter` is project-root-bound and provides staging/rename commits; call it with the canonical per-kind staging subdirectory for capture, derived, comparison, or export outputs. P2-14 verifies on-disk reopen, file/database consistency, failed write preservation, and project isolation; startup crash recovery remains P11-01 through P11-03.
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
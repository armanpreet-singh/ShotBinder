# ShotBinder Resume Checkpoint

**Last verified:** 2026-12-25  
**Product:** ShotBinder  
**Repository:** armanpreet-singh/ShotBinder (`shotbinder`)  
**Solution:** `ShotBinder.sln`  
**Main project:** `ShotBinder.App`  
**Namespace:** `ShotBinder.*`  
**Executable:** `ShotBinder.exe`  
**Development / integration branch:** `feature/v1-development`  
**Current task branch:** `feature/p3-09-session-controls`

## Recovery snapshot

- **Last task satisfying its documented manual acceptance gate:** P2-14 — storage repository tests. P3-01 through P3-07 implementation work is merged, but their interactive/manual Windows acceptance remains outstanding.
- **Current milestone:** Phase 3 — Implement projects and sessions in the UI (in progress).
- **Current task:** P3-09 — Add session controls.
- **Next feature task:** P3-10 — Add capture status and counter placeholders.
- **Integration branch head at P3-09 branch creation:** `2e3ed458cdbdeb848f36a019af9140f55b53bdef`, merge commit for P3-08 PR #35.
- **PR #31:** Merged at `2cdeb03529375253b634f99bf1ed9b8be284672d` with P3-03 counts and P3-04 project opening. Post-merge Windows run #127 passed.
- **PR #32:** Merged at `9d8693eeb38d50ade3a1ce34206472f18d898ac7` with P3-05 project rename. PR-head run #128 and post-merge run #131 passed.
- **PR #33:** Merged at `3560f4fdfadb57de362181b1a3d8b04c3e2a8565` with P3-06 deletion confirmation. PR-head run #135 and post-merge run #51804473684 passed.
- **PR #34:** Merged at `b7fbe209e09d38fbbadee8ebc6d852dc5b3cf266` with P3-07 Create Session dialog. Final-head run #51806440989 passed 214 tests (91 Core + 123 Infrastructure, 0 failed, 0 skipped), and post-merge run #51807044274 passed. Manual dialog/persistence acceptance remains outstanding.
- **PR #35:** Merged P3-08 at `2e3ed458cdbdeb848f36a019af9140f55b53bdef`. Final-head Windows run [#51807587628](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51807587628) and post-merge run [#51807954880](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51807954880) passed 250 tests (127 Core + 123 Infrastructure, 0 failed, 0 skipped), with 0 Release build warnings/errors.
- **Current task PR:** [PR #36](https://github.com/armanpreet-singh/ShotBinder/pull/36), title “P3-09: add session lifecycle controls”, base `feature/v1-development`, head branch `feature/p3-09-session-controls`, with implementation commit `8a3473be6cb479f2c19fad27824194d48ab1b7b8` and documentation sync commit `25a3f2e5d63a61472a1a001d0354fac3886ad86d`. It is open, draft, and unmerged. Windows CI is pending.
- **Roadmap progress:** 28 / 133 task IDs checked. Keep P3-01 through P3-07 unchecked until their manual Windows acceptance is recorded. P3-08 is checked after its final-head and post-merge Windows workflows passed.
- **Manual acceptance backlog:** P3-01 Dashboard layout/theme/keyboard; P3-02 Create Project dialog/folder-picker/validation/no-overwrite; P3-03 Projects list/counts/refresh/persistence/stale-root; P3-04 project open/session order/empty/back-navigation/error/no-database-mutation; P3-05 rename dialog/keyboard/cancel/save/Projects refresh/restart persistence; P3-06 deletion confirmation/cancel/actual Recycle Bin placement/restore/Projects refresh/error cases; P3-07 session dialog focus/edit/cancel/blank validation/create/Ready state/order/restart persistence/error cases; P3-09 Start/Pause/Resume/Complete control state, persisted transitions, terminal behavior, restart/reopen, and error-path checks. P1-07 through P1-10 manual Windows checks also remain open. P3-08 is a Core-only task validated through automated transition tests.
- **Outstanding product issues:** Startup crash recovery, missing-file handling, and orphan reconciliation remain P11-01 through P11-03.

## Recent implementation details

### P3-03 — Show the project list and summary counts

- Initial Projects list implementation merged in PR #29 at `6b812feb7ce33d043b004d61902223be000aaa6d`.
- PR #31 added read-only SQL aggregate counts for Sessions and Captures and merged at `2cdeb03529375253b634f99bf1ed9b8be284672d`.
- The device-local `RecentProjectStore` is at `%LOCALAPPDATA%/ShotBinder/recent-projects.json`. It stores known project IDs and root paths, does not scan drives, and treats root `project.json` as authoritative.
- Count queries read SQLite metadata only, not screenshots or thumbnails. Descriptor-backed entries remain visible/selectable when count data cannot be read.
- Manual list/count/refresh/persistence/stale-root acceptance remains outstanding.

### P3-04 — Open a project

- Implemented and merged in PR #31 at `2cdeb03529375253b634f99bf1ed9b8be284672d`.
- `ProjectOpeningService` validates the selected identity against root `project.json` and the database Projects row, checks exact supported SQLite `PRAGMA user_version`, opens the database read-only, and loads sessions in deterministic repository order.
- Opening never initializes, migrates, or writes to the project database. Only the separate device-local recent-project catalog may be refreshed after successful opening.
- Project detail UI shows identity/root, sessions, loading/empty/error states, and Back to Projects.
- Manual project-open/session-order/empty/back-navigation/error/no-database-mutation acceptance remains outstanding.

### P3-05 — Rename a project

- Implemented and merged in PR #32 at `9d8693eeb38d50ade3a1ce34206472f18d898ac7`.
- `ProjectRenameService` validates the selected identity against the descriptor and supported SQLite database/Projects row, then updates the database row in a transaction and atomically replaces `project.json`.
- It preserves Project ID, CreatedUtc, RootPath, SchemaVersion, sessions, captures, and original files. It changes only the display name, preserving supplied nonblank names exactly.
- Nine Infrastructure tests cover successful rename/reopen, identity preservation, exact name, invalid/stale/inconsistent metadata, no-op, and rollback on descriptor-write failure.
- PR-head run #128 passed 194 tests (91 Core + 103 Infrastructure); post-merge run #131 passed. Manual rename UI acceptance remains outstanding.

### P3-06 — Add project deletion confirmation

- Implemented and merged in PR #33 at 3560f4fdfadb57de362181b1a3d8b04c3e2a8565.
- ProjectDeletionService validates the descriptor, existing SQLite database, exact supported PRAGMA user_version, and matching Projects row before moving the complete project root through the Windows shell Recycle Bin. It rejects volume roots and root reparse points; it never permanently deletes project data.
- The recent-project catalog reference is retained while the root is unavailable, so restoring the directory makes the same project visible again. The detail back stack is cleared after deletion and overlapping project actions are prevented.
- Eight deletion-service tests plus a catalog restore test cover validation, reversible move, failure, and cancellation. PR-head run #135 and post-merge run #51804473684 passed; post-merge run passed 203 tests. Manual Windows acceptance remains outstanding.

### P3-07 — Add Create Session dialog

- Merged in PR #34 at `b7fbe209e09d38fbbadee8ebc6d852dc5b3cf266`; final-head and post-merge Windows workflows #51806440989 and #51807044274 passed. Manual dialog and persistence acceptance remains outstanding.
- SessionCreationService validates the root descriptor, existing database, exact supported SQLite DDL version, and matching Projects row before inserting a session. It never creates or migrates the project database.
- New sessions receive a stable ID, exact supplied nonblank display name, owning Project ID, UTC start time, null end time, initial Ready state, and next project-scoped SortOrder. SortOrder calculation and insert occur in one SQLite transaction.
- The WinUI dialog focuses the name field, validates blank/whitespace names without closing, supports Cancel, and displays the newly created session. Project actions remain disabled until open succeeds and while another action is running.
- SessionRepository retains the existing CreateAsync overload and adds a caller-owned transaction overload. No Sessions/Originals/Thumbnails directories are created; session metadata stays in SQLite. Lifecycle transition rules are implemented by Core SessionStateMachine in P3-08.
- Infrastructure tests cover create/persist, exact names, ordering, invalid names, stale/mismatched project data, missing DB, unsupported schema, SortOrder overflow, and cancellation. Final-head run #51806440989 passed 214 tests (91 Core + 123 Infrastructure, 0 failed, 0 skipped) with 0 Release build warnings/errors; post-merge run #51807044274 passed. Manual Windows acceptance remains outstanding.
- Manual acceptance for dialog focus/editing, Cancel, blank-name validation, persistence, Ready state, ordering, empty-state replacement, restart/reopen, and error paths remains outstanding.




### P3-08 — Implement the session state machine

- Merged in PR #35 at `2e3ed458cdbdeb848f36a019af9140f55b53bdef`.
- Core `SessionStateMachine.CanTransition` and `Transition` define the allowed state graph and return new immutable Session values.
- Allowed edges: Ready → Capturing, Ready → Completed, Capturing → Paused, Capturing → Completed, Paused → Capturing, Paused → Completed. Completed is terminal; self-transitions, skipped transitions, and undefined-state transitions are rejected.
- Completion requires an explicit UTC timestamp at or after StartedUtc. Non-completion transitions preserve null EndedUtc. Session ID, Project ID, name, start time, and SortOrder are preserved.
- Final-head Windows run #51807587628 and post-merge run #51807954880 passed 250 tests (127 Core + 123 Infrastructure, 0 failed, 0 skipped) with 0 Release build warnings/errors. No separate interactive acceptance gate applies to this Core-only task.

### P3-09 — Add session controls

- Implemented on `feature/p3-09-session-controls`; draft PR #36 is open and unmerged at head `8a3473be6cb479f2c19fad27824194d48ab1b7b8`. Windows CI is pending.
- Project detail session rows now expose Start capture for Ready, Pause for Capturing, Resume for Paused, and Complete for Ready/Capturing/Paused. Completed sessions show a terminal label with no further lifecycle controls.
- `SessionLifecycleService` validates the project descriptor, existing project database, supported DDL version, matching Projects row, and full expected session snapshot. It reloads the session and applies Core `SessionStateMachine` inside one transaction, then persists the updated session using transaction-aware SessionRepository overloads.
- Completion timestamps are generated in UTC by Infrastructure; no SQLite schema migration, clipboard listener, or capture asset directory is introduced.
- Added 11 Infrastructure tests for the persisted lifecycle path, empty-session completion, invalid/stale/cross-project transitions, project/database validation, missing/unsupported storage, missing session, and cancellation.
- Manual Windows acceptance for control visibility, state changes, persisted state/end time, terminal behavior, rapid activation, restart/reopen, and error paths remains outstanding.

## Important implementation decisions for resuming

1. Read this checkpoint first on every continuation, then verify branch heads, PRs, roadmap/task history, source, commits, and Windows Actions.
2. Official names are `ShotBinder`, repository `shotbinder`, solution `ShotBinder.sln`, main project `ShotBinder.App`, namespaces `ShotBinder.*`, executable `ShotBinder.exe`, and integration branch `feature/v1-development`. Preserve historical references where appropriate.
3. P3-03 counts are read-only metadata aggregates over Sessions and Captures. Never open image bytes to calculate the counts.
4. P3-04 opens existing project databases read-only and never initializes, migrates, or writes to the project database.
5. P3-05 rename changes only the display name; preserve Project ID, CreatedUtc, RootPath, SchemaVersion, sessions, captures, and original screenshot files.
6. P3-06 moves the complete validated project root to the Windows Recycle Bin only after descriptor and read-only SQLite identity validation. Never call permanent recursive delete for the product deletion action. Refuse volume roots and root reparse points.
7. Do not remove the recent-project catalog reference when moving a root to Recycle Bin. Listing omits unavailable roots while retaining the reference so restoring the original folder reintroduces the same project identity.
8. `ProjectDeletionService` must close its read-only SQLite connection before moving the directory. The shell operation is not cancellable once started; honor cancellation beforehand.
9. After successful deletion, clear the detail page back stack so navigation cannot return to the removed project. Prevent rename/delete overlap.
10. The packaged WinUI App stays `ShotBinder.App` / namespace `ShotBinder.App`, with assembly `ShotBinder` and manifest executable `ShotBinder.exe`. Preserve package identity and entry point.
11. Keep roadmap, changelog, implementation log, architecture/testing docs, and this checkpoint synchronized after each implementation chunk.

## Relevant references

- [Roadmap](../ROADMAP.md)
- [Changelog](../CHANGELOG.md)
- [Implementation log](IMPLEMENTATION_LOG.md)
- [Architecture](ARCHITECTURE.md)
- [Database schema](DATABASE_SCHEMA.md)
- [Project descriptor](PROJECT_DESCRIPTOR.md)
- [Project folder layout](PROJECT_FOLDER_LAYOUT.md)
- [Windows testing guidance](TESTING.md)

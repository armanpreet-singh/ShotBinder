# ShotBinder Resume Checkpoint

**Last verified:** 2026-12-25  
**Product:** ShotBinder  
**Repository:** armanpreet-singh/ShotBinder (`shotbinder`)  
**Solution:** `ShotBinder.sln`  
**Main project:** `ShotBinder.App`  
**Namespace:** `ShotBinder.*`  
**Executable:** `ShotBinder.exe`  
**Development / integration branch:** `feature/v1-development`  
**Current task branch:** `feature/p3-06-delete-project`

## Recovery snapshot

- **Last completed task ID meeting the documented acceptance gate:** P2-14 — storage repository tests. P3-01 through P3-06 implementation and automated CI work is merged or under review, but each Phase 3 task still requires its documented manual Windows acceptance before it can be checked off.
- **Current milestone:** Phase 3 — Implement projects and sessions in the UI (in progress).
- **Current task:** P3-06 — Add project deletion confirmation.
- **Next feature task:** P3-07 — Add Create Session dialog, after P3-06 implementation is accepted and the earlier Phase 3 manual acceptance backlog is planned/recorded.
- **Integration branch head:** `9d8693eeb38d50ade3a1ce34206472f18d898ac7` — merge commit for PR #32, “P3-05: rename a project”.
- **PR #31:** [Merged](https://github.com/armanpreet-singh/ShotBinder/pull/31) at `2cdeb03529375253b634f99bf1ed9b8be284672d`. It carries the P3-03 session/capture count correction, P3-04 read-only project opening/detail page, and executable-name alignment. Post-merge Windows run #127 passed.
- **PR #32:** [Merged](https://github.com/armanpreet-singh/ShotBinder/pull/32) at `9d8693eeb38d50ade3a1ce34206472f18d898ac7`. It implements P3-05 project rename. PR-head Windows run [#128](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51792799599) passed 194 tests (91 Core + 103 Infrastructure, 0 failed, 0 skipped) with 0 Release build warnings/errors. Post-merge Windows run [#131](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51793638483) passed the integration commit.
- **Current task PR:** [PR #33](https://github.com/armanpreet-singh/ShotBinder/pull/33), title “P3-06: add project deletion confirmation”, base `feature/v1-development`, head `feature/p3-06-delete-project`. It is open, draft, not merged, and mergeable.
- **Current P3-06 head:** `85e53fd15ab569ce1dedd41b18a63ebe12947881` — `fix(app): prevent overlapping project operations`. Earlier implementation/fix commits are `ba80a4da5f5877738fa4f74377fd3f9f4a559866`, `e0bd981060368b77e6099f0d776e629466d099cc`, and `f409b0187a2cabcf4cbccdaa4abe514d6f104b2c`.
- **P3-06 Windows CI:** PR-head run [#135](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51794462767) passed Windows toolchain checks, packaged WinUI deployment probe, restore, formatting verification, Release build (0 warnings, 0 errors), and 203 tests (91 Core + 112 Infrastructure, 0 failed, 0 skipped). The workflow tests packaged build capability and automated behavior, not interactive app launch or actual Windows Recycle Bin UI.
- **Roadmap progress:** 27 / 133 task IDs checked. P3-01 through P3-06 remain unchecked pending manual acceptance gates.
- **Manual acceptance backlog:** P3-01 Dashboard layout/theme/keyboard; P3-02 Create Project dialog/folder picker/validation/no-overwrite; P3-03 Projects list/counts/refresh/persistence/stale-root; P3-04 project open/session order/empty/back-navigation/error paths/no database mutation; P3-05 rename dialog/keyboard/cancel/save/Projects refresh/restart persistence; P3-06 delete confirmation/cancel/actual Recycle Bin placement/restore/Projects refresh/error cases. P1-07 through P1-10 manual Windows checks also remain open.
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

- Working branch: `feature/p3-06-delete-project`; draft PR [#33](https://github.com/armanpreet-singh/ShotBinder/pull/33).
- Current head: `85e53fd15ab569ce1dedd41b18a63ebe12947881`.
- Project detail page has a Delete project action and explicit confirmation naming the project/root and explaining the complete root contents will be moved to the Windows Recycle Bin. Cancel performs no deletion.
- `ProjectDeletionService` rejects volume roots and root reparse points; reloads/cross-checks the descriptor; opens existing SQLite metadata read-only; checks exact supported `PRAGMA user_version` and matching Projects row; closes the database; then moves the complete root using `WindowsProjectRecycleBin`.
- The default adapter uses the Windows shell file operation with `RecycleOption.SendToRecycleBin`, not permanent recursive deletion. Cancellation is honored before shell operation starts.
- The device-local recent-project catalog reference is intentionally retained while the root is unavailable. Restoring the original directory from Recycle Bin makes the same Project reappear on refresh.
- After success the detail page clears its back stack and navigates to Projects. Rename and Delete controls cannot be used concurrently.
- Eight deletion-service tests cover reversible whole-root move, stale selection, database mismatch, missing database, unsupported schema, volume-root protection, recycler failure, and pre-move cancellation. A further catalog test verifies restored-root visibility.
- PR-head Windows run #135 passed 203 tests (91 Core + 112 Infrastructure), 0 failed/skipped, Release build 0 warnings/errors, formatting, restore, and packaged WinUI probe. Manual Windows acceptance for the actual Recycle Bin, restore, confirmation, and UI flow remains outstanding.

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

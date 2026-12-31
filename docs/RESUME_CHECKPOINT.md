# ShotBinder Resume Checkpoint

**Last verified:** 2026-12-31  
**Product:** ShotBinder  
**Repository:** armanpreet-singh/ShotBinder (`shotbinder`)  
**Solution:** `ShotBinder.sln`  
**Main project:** `ShotBinder.App`  
**Namespace:** `ShotBinder.*`  
**Executable:** `ShotBinder.exe`  
**Development / integration branch:** `feature/v1-development`  
**Current task branch:** `feature/v1-development` (P7-01 merged; P7-02 next)

## Recovery snapshot

- **Current milestone:** Phase 7 — build compression and resizing is in progress.
- **Current implementation task:** P7-02 — verify built-in codec support.
- **Current integration branch:** `feature/v1-development`, head `af5034f2c7f32e1ea1402f58a3a1784eb6d4bd7c` (P7-01 documentation close-out).
- **P7-01 completed:** PR [#100](https://github.com/armanpreet-singh/ShotBinder/pull/100) merged at `c818b04fe1e23dd6458c5d9ac7f3c4d74ce5c16e`. Core defines `IImageProcessor` and image value/options types; `WindowsImageProcessor` owns WIC operations for inspect, decode, thumbnail, resize, and encode; thumbnail persistence delegates through the interface; and the Project detail page consumes BGRA8 pixel buffers without direct WIC decoder/encoder calls. PR-head Windows CI [#52914123378](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52914123378) passed formatting, Release build, and 512 tests (179 Core + 333 Infrastructure, 0 failed, 0 skipped). PR-head MSIX packaging [#52914123359](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52914123359) passed. Post-merge Windows CI [#52914493895](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52914493895) and MSIX packaging [#52914493889](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52914493889) passed.
- **P6-06 validation deferral:** The user requested postponing the packaged offline OCR test. Package `0.1.20.0` and its build/package checks remain available, but the offline runtime test has not been performed and no pass is claimed. P6-06 remains unchecked. P6-07 remains blocked because its P6-06 gate has not passed and opt-in indexing has not been approved.
- **Phase 6 integrations:** PR #94 completed P6-01 at `9c1f92fd9a110ccf45a32e2ded14a7031789b84a` (Windows CI #52472319647 passed). PR #95 completed P6-02 at `866d02a37e31dc501241e29eedf641fb792c7b40` (Windows CI #52473261979 passed). PR #96 merged P6-03 at `aa38fc848a7b21ec619cedcbf39cd56e2a162226`; Windows CI #52493489615 and MSIX packaging #52493489563 passed. PR #97 merged P6-04 at `ae3c68d0c8bc8ea21fc9ea47cb4e0f9bedcee904`; final-head Windows CI #52496593703 and MSIX packaging #52496593710 passed. PR #98 merged P6-05 at `407d0e326dec769f40f99c77ab5ae5094031e71f`; final-head Windows CI #52499075762 and MSIX packaging #52499075631 passed. PR #99 merged P6-06 at `995536ce5edb54b301e389be826ff023a1114f9e`; final-head Windows CI #52500704354 and MSIX packaging #52500704346 passed.
- **P6-03 package:** version **0.1.17.0**. The unsigned `ShotBinder-Windows-x64-MSIX` artifact is available from [package run #52493489563](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52493489563). Packaged Skip/Keep acceptance has not yet been reported.
- **P6-04 package:** version **0.1.18.0**. The unsigned test MSIX artifact is available from [package run #52496593710](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52496593710). Packaged source-attribution acceptance has not yet been reported.
- **P6-05 package:** version **0.1.19.0**. Windows CI and MSIX packaging passed; the unsigned package artifact is available from [package run #52499075631](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52499075631). Packaged suggestion/immutability acceptance has not yet been reported.
- **P6-06 package:** version **0.1.20.0**. Final-head Windows CI [#52500704354](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52500704354) and MSIX packaging [#52500704346](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52500704346) passed. The unsigned test artifact is available from the MSIX run (SHA-256: `8afc98b3cc4bb9b2132d4dbfa8cc5721022b599c1ac17d0c0235dde6a3fd1c2e`). Packaged offline OCR execution remains pending.
- **Manual acceptance:** User confirmed P4-15 and P5-04 through P5-13 passing on Windows. This includes P5-07 multi-selection, P5-08 drag/drop reorder, P5-09 rename, P5-10 project trash, P5-11 image details, P5-12 full-resolution viewer, and P5-13 sorting/filtering.
- **Next:** continue with P7-02 — verify built-in codec support. Revisit the deferred P6-06 packaged offline test in a later validation cycle; do not implement P6-07 unless P6-06 passes and opt-in indexing is approved.
- **Release state:** Continue integration work on `feature/v1-development`. Do not promote to `main` as part of an individual feature task. Existing packages are unsigned development test packages, not public release installers.

- **Integration branch head at P4-01 branch creation:** `752a8785385525d4fd3ad1208acbbb2276154f8f`, merge commit for P3-10 PR #37.
- **PR #31:** Merged at `2cdeb03529375253b634f99bf1ed9b8be284672d` with P3-03 counts and P3-04 project opening. Post-merge Windows run #127 passed.
- **PR #32:** Merged at `9d8693eeb38d50ade3a1ce34206472f18d898ac7` with P3-05 project rename. PR-head run #128 and post-merge run #131 passed.
- **PR #33:** Merged at `3560f4fdfadb57de362181b1a3d8b04c3e2a8565` with P3-06 deletion confirmation. PR-head run #135 and post-merge run #51804473684 passed.
- **PR #34:** Merged at `b7fbe209e09d38fbbadee8ebc6d852dc5b3cf266` with P3-07 Create Session dialog. Final-head run #51806440989 passed 214 tests (91 Core + 123 Infrastructure, 0 failed, 0 skipped), and post-merge run #51807044274 passed. Manual dialog/persistence acceptance remains outstanding.
- **PR #35:** Merged P3-08 at `2e3ed458cdbdeb848f36a019af9140f55b53bdef`. Final-head Windows run [#51807587628](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51807587628) and post-merge run [#51807954880](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51807954880) passed 250 tests (127 Core + 123 Infrastructure, 0 failed, 0 skipped), with 0 Release build warnings/errors.
- **PR #36:** Merged P3-09 at `d46d984c7566f251b165202fc2dddec631c50296`. Final-head Windows run [#51809138933](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51809138933) passed 261 tests (127 Core + 134 Infrastructure, 0 failed, 0 skipped) with 0 Release warnings/errors; post-merge run [#51809521788](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51809521788) passed.
- **PR #37:** Merged P3-10 at `752a8785385525d4fd3ad1208acbbb2276154f8f`. PR-head run [#51810787510](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51810787510) and post-merge integration run [#51811588964](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51811588964) passed 261 tests (127 Core + 134 Infrastructure, 0 failed, 0 skipped) with 0 Release warnings/errors. Manual Windows UI acceptance for the placeholders remains outstanding.
- **PR #38:** P4-01 merged at `ac3e8baf6fb3fcfff9eabfdae68b06b1eabbed69`. Final PR-head Windows run [#51814283844](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51814283844) and post-merge integration run [#51814684585](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51814684585) passed 267 tests (127 Core + 140 Infrastructure, 0 failed, 0 skipped) with 0 Release warnings/errors.
- **Roadmap progress:** 40 / 133 task IDs checked. P3-01 through P3-07 and P3-09 remain unchecked until their manual Windows acceptance is recorded. P3-08 is domain-only and its automated tests passed. P3-10 manual UI acceptance remains outstanding. P4-01 through P4-09 are checked after their implementation and Windows CI evidence. P4-10 is merged in PR #47; PR-head and post-merge CI passed, but interactive shortcut acceptance remains pending. P4-11 is merged in PR #48 at `8115b5ae7d194168c5846a19df598e5d9d9c2ad3`; PR-head run #51941048167 and post-merge run #51941423526 passed 393 tests and clean Release builds, but tray/taskbar acceptance remains pending. P4-12 is merged in PR #49 with 394 passing tests in both PR-head and post-merge runs; pipeline composition is now implemented in P4-15, while live notification acceptance remains outstanding. P4-13 Pause/Undo is merged in PR #50 at `953dc2d3d7124590530d53e7f0385580632b74ff`; PR-head run #51944731162 and post-merge run #51945767581 both passed 400 tests and clean Release builds. Interactive acceptance remains outstanding. P4-14 manual image import is merged in PR #51 at `0cc6f5dca0060994f53c3ef07d1376fbccb830a4`; PR-head run #51946683966 and post-merge run #51947031839 both passed 406 tests and clean Release builds. Interactive acceptance remains outstanding.
- **Manual acceptance backlog:** P1-07 main-window sizing/resize/close/relaunch; P1-08 navigation destinations/keyboard/resize; P1-09 Windows log-file inspection; P1-10 exception-boundary smoke checks; P3-01 Dashboard layout/theme/keyboard; P3-02 Create Project dialog/folder-picker/validation/no-overwrite; P3-03 Projects list/counts/refresh/persistence/stale-root; P3-04 project open/session order/empty/back-navigation/error/no-database-mutation; P3-05 rename dialog/keyboard/cancel/save/Projects refresh/restart persistence; P3-06 deletion confirmation/cancel/Recycle Bin placement/restore/Projects refresh/error cases; P3-07 session dialog focus/edit/cancel/blank validation/create/Ready state/order/restart persistence/error cases; P3-09 Start/Pause/Resume/Complete control state, persisted transitions, terminal behavior, restart/reopen, and error paths; P3-10 capture placeholder visibility/wording across all session states, relaunch, empty state; P4-10 global shortcut registration, Settings update, restart persistence, activation from another app, conflict rollback, Snipping Tool preservation, and clean shutdown; P4-11 tray icon, Open/Exit, close-to-tray, hotkey restore, Explorer restart, and clean shutdown; P4-12 post-commit app notification, privacy-safe content, failure isolation, running/cold-start activation, and graceful notification-service failure; P4-13 Pause/Resume listener gating, undo confirmation, newest-only deletion, dependent-asset rollback, paused-session undo, and restart consistency; P4-14 image-picker format filtering, PNG/JPEG/BMP/GIF/TIFF import, source-file preservation, size/pixel limits, ManualImport metadata, cancellation, and reopen consistency; P4-15 twenty real Snipping Tool screenshots, sequential capture counts, original files and SHA-256 metadata, notification submission, Pause/Resume/Complete listener behavior, tray hide, explicit Exit, relaunch, and queue-full/invalid-clipboard behavior. P3-08 is a Core-only task validated through automated transition tests; P4-01 native host creation/hidden HWND/message dispatch/owner-thread disposal are exercised by its Windows Infrastructure tests.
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

- Merged in PR #36 at `d46d984c7566f251b165202fc2dddec631c50296` on 2026-12-25.
- Project detail session rows expose Start capture for Ready, Pause for Capturing, Resume for Paused, and Complete for Ready/Capturing/Paused. Completed sessions show a terminal label with no further lifecycle controls.
- `SessionLifecycleService` validates the project descriptor, existing project database, supported DDL version, matching Projects row, and complete expected session snapshot. It reloads the session and applies Core `SessionStateMachine` inside one transaction, then persists the updated session through transaction-aware `SessionRepository` overloads.
- Completion timestamps are generated in UTC by Infrastructure. No SQLite schema migration, clipboard listener, or capture asset directory is introduced.
- Added 11 Infrastructure tests for persisted lifecycle transitions, empty-session completion, invalid/stale/cross-project transitions, project/database validation, missing/unsupported storage, missing session, and cancellation.
- Final-head Windows run [#51809138933](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51809138933) passed 261 tests (127 Core + 134 Infrastructure, 0 failed, 0 skipped) and 0 Release build warnings/errors. Post-merge run [#51809521788](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51809521788) passed.
- Manual Windows acceptance for control visibility, state changes, persisted state/end time, terminal behavior, rapid activation, restart/reopen, and error paths remains outstanding.

### P3-10 — Add capture status and counter placeholders

- Implemented in [PR #37](https://github.com/armanpreet-singh/ShotBinder/pull/37) on `feature/p3-10-capture-placeholders`.
- Each session row now includes `Capture status: Pending integration` and `Capture count: Not tracked yet`, with a note that live values will appear when screenshot capture is implemented.
- The placeholders are deliberately static. They do not claim the clipboard listener is connected, show an invented zero, or use the session lifecycle state as capture-engine status.
- No Core/Infrastructure changes, SQLite schema change, capture query, clipboard subscription, or asset writes are included. Live capture remains Phase 4 work.
- Windows PR CI and manual Windows acceptance are pending. See the P3-10 manual smoke test in `docs/TESTING.md`.



### P4-01 — Create the clipboard listener host

- Implemented on `feature/p4-01-clipboard-listener-host`.
- `ClipboardListenerHost` owns an invisible Win32 message-only window (HWND_MESSAGE), a managed `ClipboardUpdated` event for `WM_CLIPBOARDUPDATE`, and its native window class.
- The host uses the application's existing message pump. Create and dispose it on the same UI thread; it does not create a worker thread or its own message loop.
- Subscriber exceptions are contained at the WndProc boundary. Multiple host instances are independent, and disposal destroys the HWND before unregistering its window class.
- No clipboard registration or clipboard data access is performed in P4-01. P4-02 adds `AddClipboardFormatListener`; P4-03 adds clean unregistration.
- Six Windows Infrastructure tests cover creation, message dispatch, subscriber exception isolation, multiple instances, idempotent disposal, and thread-affinity enforcement. Final PR-head run [#51814283844](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51814283844) and post-merge run [#51814684585](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51814684585) passed 267 tests (127 Core + 140 Infrastructure, 0 failed, 0 skipped), with 0 Release warnings/errors.

### P4-02 — Register the clipboard format listener

- Implemented on `feature/p4-02-register-clipboard-listener`; pull request and Windows CI verification are pending.
- `ClipboardListenerHost.Register()` explicitly registers the message-only HWND through `AddClipboardFormatListener`. Construction remains inert and does not automatically subscribe to clipboard notifications.
- Registration runs only on the HWND's owning thread and is idempotent for a host. `IsRegistered` becomes true only after native success; a native failure throws `Win32Exception` with the captured error code.
- Five Windows Infrastructure tests cover successful registration, idempotence, thread affinity, disposed-host rejection, and clearing registration state on disposal.
- No clipboard data is opened or read. Explicit unregistration remains P4-03; session-state gating and format inspection remain later work.

### P4-02 — Register the clipboard format listener

- Merged in PR [#39](https://github.com/armanpreet-singh/ShotBinder/pull/39) at `0df894b5103918b65b5ab8c255b7dc0817c98142`.
- PR-head Windows CI [#51919194320](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51919194320) passed 272 tests (127 Core + 145 Infrastructure, 0 failed, 0 skipped), the packaged WinUI probe, restore, formatting, and Release build with 0 warnings/errors. Post-merge run #51919590845 is in progress.
- `ClipboardListenerHost.Register()` explicitly registers the message-only HWND through `AddClipboardFormatListener`. Registration is owner-thread-only and idempotent; construction remains inert. Five Infrastructure tests cover registration and lifecycle state.

### P4-03 — Unregister the clipboard format listener

- Merged in PR [#40](https://github.com/armanpreet-singh/ShotBinder/pull/40) at `b36c8e6f258eba878446d04062a8e96f40ad6fa0`.
- `Unregister()` explicitly calls `RemoveClipboardFormatListener`, is owner-thread-only and idempotent, and preserves registered state if native removal fails. `Dispose()` unregisters before destroying the HWND and can be retried after removal failure.
- Six Windows Infrastructure tests cover removal, idempotence, re-registration, owner-thread enforcement, disposed-host behavior, and disposal cleanup.
- PR-head run [#51919832099](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51919832099) and post-merge run [#51920098023](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51920098023) passed 278 tests (127 Core + 151 Infrastructure, 0 failed, 0 skipped) and Release build with 0 warnings/errors. No real clipboard content is opened or read.

### P4-04 — Gate clipboard intake by session state

- Merged in PR [#41](https://github.com/armanpreet-singh/ShotBinder/pull/41) at `14bb90ea47ef2cdddfa2ebdb5461450f815db076`; PR-head run [#51920857871](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51920857871) and post-merge run [#51923501609](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51923501609) both passed 290 tests (127 Core + 163 Infrastructure, 0 failed, 0 skipped) with 0 Release warnings/errors.
- `ClipboardSessionGate` binds one `ClipboardListenerHost` to one persisted session identity. Only `Capturing` registers the listener and forwards updates. `Ready`, `Paused`, and `Completed` unregister and suppress updates.
- Session updates preserve identity and immutable metadata and must satisfy `SessionStateMachine` transition rules. Pause/completion closes the managed gate before native unregistration.
- Windows Infrastructure tests use synthetic `WM_CLIPBOARDUPDATE` messages and cover initial inactive/active states, pause/resume, completion, invalid transitions, identity, thread affinity, and disposal. No real clipboard data is read or modified.
- App/UI composition and end-to-end capture pipeline wiring remain later Phase 4 work.

### P4-05 — Detect supported clipboard image formats

- Merged in PR [#42](https://github.com/armanpreet-singh/ShotBinder/pull/42) at `d710f796d4288510b61fe7d52cc9559dfad1647e`.
- `ClipboardImageFormatDetector` checks registered PNG, CF_DIBV5, CF_DIB, and CF_BITMAP in preferred order through `IsClipboardFormatAvailable` and returns native format IDs.
- Seven fake-API Windows Infrastructure tests verify ordering, filtering, no-match behavior, PNG-registration fallback, rechecking, zero-ID handling, and null validation.
- PR-head Windows run [#51924768366](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51924768366) and post-merge integration run [#51925272739](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51925272739) both passed 297 tests (127 Core + 170 Infrastructure, 0 failed, 0 skipped), with 0 Release warnings/errors.

### P4-06 — Copy clipboard data quickly

- Merged in PR [#43](https://github.com/armanpreet-singh/ShotBinder/pull/43) at `55e6923bedaebf6e03fbd803e1ec2d3eba6bd19b`.
- `ClipboardDataCopier` detects formats after opening the clipboard, retries open contention three times, copies PNG/DIB HGLOBAL bytes into process-owned memory, and closes/unlocks resources before returning. CF_BITMAP is copied to a top-down DIB with `GetDIBits`. Clipboard-owned handles are never freed.
- Thirteen fake-API Windows Infrastructure tests cover selected-format copying, fallback, no image, busy clipboard, lock/unlock/close behavior, bitmap conversion, safety limits, and thread affinity.
- PR-head run [#51926084559](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51926084559) and post-merge integration run [#51926976013](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51926976013) both passed 310 tests (127 Core + 183 Infrastructure, 0 failed, 0 skipped), with 0 Release warnings/errors.

### P4-07 — Convert clipboard image to a lossless capture file

- Merged in PR [#44](https://github.com/armanpreet-singh/ShotBinder/pull/44) at `a76ed475cfe75a69eefc3883074c77e233b91470`; PR-head run [#51931291166](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51931291166) and post-merge run [#51931911132](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51931911132) both passed 320 tests (127 Core + 193 Infrastructure, 0 failed, 0 skipped) and 0 Release warnings/errors.
- `ClipboardImagePngConverter` validates PNG signature, chunk ordering, critical chunks, IDAT/IEND structure, and per-chunk CRCs, then fully decodes pixels and preserves valid PNG bytes byte-for-byte. It normalizes DIB/DIBV5/CF_BITMAP payloads to lossless PNG using Windows Graphics Imaging.
- The converter validates DIB headers, dimensions, color tables, and pixel-array bounds before decoding. It enforces a 64-million-pixel cap and a 256 MiB input/output cap.
- Ten Windows Infrastructure tests supply bytes through a fake clipboard API and exercise the real Windows image decoder/encoder. They cover PNG pass-through and corrupted IDAT data with a stale CRC, DIB/DIBV5/bitmap conversion, malformed inputs, pixel limits, and cancellation.
- P4-07 returns PNG file contents in memory only. P4-08 stages and verifies the original PNG file under the project root before P4-09 commits capture metadata.

### P4-08 — Add capture staging and verification

- Merged in PR [#45](https://github.com/armanpreet-singh/ShotBinder/pull/45) at `2c4f80835c2198122f783ecb697e4ed7273eb49c`; PR-head run [#51932909017](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51932909017) and post-merge run [#51933785985](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51933785985) both passed 326 tests (127 Core + 199 Infrastructure, 0 failed, 0 skipped), with 0 Release warnings/errors.
- `AtomicFileWriter` accepts an optional read-only staged-file verifier that runs after flush and before the final rename. Failed verification cleans the temporary file and never creates the destination.
- `CaptureFileStager` writes validated PNG payloads through `.shotbinder/staging/captures`, verifies the staged file byte-for-byte, and atomically places it at `Originals/<session-id-N>/<capture-id-N>.png` without overwriting existing files.
- `StagedCaptureFile` exposes the stable IDs, relative path, source format, dimensions, verified size, and MIME type. It does not write capture metadata; P4-09 owns that transaction.
- Two AtomicFileWriter verifier tests and four stager tests cover verification ordering/failure cleanup, canonical path and bytes, duplicate destinations, invalid IDs, and cancellation.

### P4-09 — Commit capture metadata

- Merged in PR [#46](https://github.com/armanpreet-singh/ShotBinder/pull/46) at `abb8aac6208086bbaf3c37f4249c547fa1a3a0d0`.
- `CaptureCommitService` revalidates the project descriptor/database and current Capturing session, compares the promoted original byte-for-byte to the validated PNG while computing SHA-256, and inserts a one-based session-scoped `CaptureItem` inside one SQLite transaction.
- Thirteen Infrastructure tests cover successful metadata/hash persistence, sequence scope, stale or inactive sessions, project/session mismatch, changed/missing originals, descriptor/database mismatch, unsupported schema, timestamp validation, duplicate rollback, and cancellation.
- PR-head Windows run #51934567162 and post-merge run #51935329931 passed 339 tests (127 Core + 212 Infrastructure, 0 failed, 0 skipped), packaged WinUI probe, restore, formatting, and Release build with 0 warnings/errors.

### P4-10 — Add user-configurable ShotBinder hotkeys

- Merged in PR [#47](https://github.com/armanpreet-singh/ShotBinder/pull/47) at `9c53817ff3a10aa7dcf4434f0e279ce76d637e7c`; current integration branch includes the implementation.
- One global shortcut, default Ctrl + Alt + S, brings the ShotBinder main window to the foreground. Settings lets the user change modifier and key selections.
- `GlobalHotkeyHost` owns an invisible message-only HWND, registers through `RegisterHotKey` with `MOD_NOREPEAT`, dispatches `WM_HOTKEY`, and unregisters before destroying the window. Host operations must remain on the creating UI thread.
- `HotkeySettingsStore` persists the preference at `%LOCALAPPDATA%/ShotBinder/settings.json`, outside project folders. Failed registration or persistence attempts to restore the previous shortcut; an initial conflict does not block app launch. The service loads preferences before constructing the native message-only window, avoiding a hidden-window leak if local settings initialization fails.
- Windows-key combinations are not offered because they are reserved by the operating system; Win + Shift + S stays with Windows Snipping Tool. F12 is excluded. This task only binds the shortcut to show ShotBinder, not capture lifecycle or undo actions.
- Forty-one Windows Infrastructure test cases were added. Latest-head Windows run #51939193882 passed 380 tests (127 Core + 253 Infrastructure, 0 failed, 0 skipped), with 0 Release warnings/errors; post-merge run #51939665946 passed all Windows CI stages. Manual Windows acceptance remains pending.


### P4-11 — Add a system tray icon

- Merged in PR [#48](https://github.com/armanpreet-singh/ShotBinder/pull/48) at `8115b5ae7d194168c5846a19df598e5d9d9c2ad3`.
- The tray host uses `Shell_NotifyIcon`, a stable icon GUID, and an invisible top-level callback window on the existing UI thread. It restores the icon on the Windows `TaskbarCreated` broadcast.
- Left-click/key selection opens ShotBinder. The context menu contains Open ShotBinder and Exit ShotBinder. Closing the main window hides it to the tray when registration is healthy; explicit Exit removes the icon and disposes tray and hotkey hosts.
- Thirteen Windows Infrastructure tests were added. PR-head run [#51941048167](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51941048167) and post-merge run [#51941423526](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51941423526) both passed 393 tests (127 Core + 266 Infrastructure, 0 failed, 0 skipped), packaged WinUI probe, formatting, and Release build with 0 warnings/errors.
- Interactive acceptance is still pending. No local Windows build or shell/taskbar test is claimed.


### P4-12 — Add capture notifications

- Current branch: `feature/p4-12-capture-notifications`; pull request and Windows CI verification are pending.
- `WindowsAppNotificationHost` uses the Windows App SDK `AppNotificationManager` and `AppNotificationBuilder`. Its activation event handler is attached before registration; the host unregisters on application shutdown.
- The MSIX manifest contains the matching `windows.toastNotificationActivation` and `windows.comServer` extensions. App notification activation brings the main window forward.
- `CaptureCommitService.CaptureCommitted` is raised only after successful SQLite commit. A throwing observer is isolated and cannot prevent later observers or change the persisted result.
- The App-owned commit service dispatches a generic saved-capture notification through the main window dispatcher. Content includes the capture sequence only and omits project/session names, source application, file path, image bytes, and screenshot content.
- One new Infrastructure observer-isolation test was added, and the existing duplicate-ID rollback test was extended to verify no event is raised for the failed commit. PR-head and post-merge Windows CI both passed 394 tests and clean Release builds. Live notification activation remains part of the P4-15 interactive acceptance.


### P4-13 — Add Pause/Undo behavior

- Current branch: `feature/p4-13-pause-undo-behavior`; pull request and Windows CI verification are pending.
- The existing Pause/Resume lifecycle from P3-09 and `ClipboardSessionGate` from P4-04 provide the pause behavior: Paused unregisters clipboard intake; Resume re-registers it.
- The new `CaptureUndoService` removes only the newest capture while a session is Capturing or Paused. It validates project/session snapshots and canonical paths, moves original and optional thumbnail files to `.shotbinder/staging/undo/<undo-operation-id-N>/`, deletes metadata transactionally, and removes staging only after commit.
- A failed delete/commit restores moved files. SQLite `ON DELETE RESTRICT` references from derived assets/comparisons prevent deletion without leaving a missing original file.
- The session card shows a confirmed Undo latest capture action only in Capturing/Paused. Six Infrastructure tests cover newest-only behavior, paused undo, empty sessions, invalid session states, stale snapshots, and foreign-key rollback/file restoration.
- Hosted Windows CI and interactive Windows acceptance remain pending.


### P4-13 — Add Pause/Undo behavior

- Merged in PR [#50](https://github.com/armanpreet-singh/ShotBinder/pull/50) at `953dc2d3d7124590530d53e7f0385580632b74ff`.
- PR-head run [#51944731162](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51944731162) passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 400 tests (127 Core + 273 Infrastructure, 0 failed, 0 skipped).
- Post-merge integration run [#51945767581](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51945767581) is running.
- The session card exposes a confirmed Undo latest capture action only for Capturing/Paused sessions. The service stages original/thumbnail files to a unique operation directory, deletes newest metadata inside SQLite, restores files on failure, and preserves foreign-key restrictions.
- Six Infrastructure tests cover newest-only removal, paused undo, empty sessions, invalid states, stale snapshots, and dependency-blocked rollback.
- Interactive Pause/Undo acceptance remains outstanding; keep P4-13 unchecked until the smoke test is recorded.


### P4-14 — Add manual image import

- Current branch: feature/p4-14-manual-image-import; pull request and Windows CI verification are pending.
- Import image is available only for Capturing sessions. A WinUI file picker supports PNG, JPEG, BMP, GIF, TIFF, and passes its selected StorageFile into ImageFileImporter.
- The WIC-backed importer validates input size and decoded dimensions, normalizes the first frame to PNG, preserves the source file, and tags the image as ImportedFile.
- The normalized file uses the existing CaptureFileStager and CaptureCommitService pipeline with CaptureMethod=ManualImport.
- Five importer Infrastructure tests and one manual-import commit test are added. Windows CI and interactive acceptance remain pending.


### P4-14 — Add manual image import

- Merged in PR [#51](https://github.com/armanpreet-singh/ShotBinder/pull/51) at `0cc6f5dca0060994f53c3ef07d1376fbccb830a4`.
- PR-head Windows run [#51946683966](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51946683966) passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 406 tests (127 Core + 279 Infrastructure, 0 failed, 0 skipped).
- Post-merge integration run [#51947031839](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51947031839) also passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 406 tests (127 Core + 279 Infrastructure, 0 failed, 0 skipped).
- Manual import supports PNG, JPEG, BMP, GIF, and TIFF through a Windows picker and WIC first-frame decode to PNG. The source file remains unchanged. Imports use the verified stager and commit with `CaptureMethod=ManualImport`.
- Interactive image-picker acceptance remains outstanding; keep P4-14 unchecked until it is recorded.


### P4-15 — Run the 20-screenshot proof of concept

- Merged in PR [#52](https://github.com/armanpreet-singh/ShotBinder/pull/52) at `372c0e687f6e1c5aba5f83e792fdef72f929dd1c`.
- PR-head run [#51950658782](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51950658782) and post-merge integration run [#51951038914](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51951038914) both passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 410 tests (127 Core + 283 Infrastructure, 0 failed, 0 skipped).
- The automated test sends 20 synthetic `WM_CLIPBOARDUPDATE` messages to the actual hidden Win32 listener HWND and verifies the end-to-end WIC/staging/SQLite path, sequential capture rows, original file bytes, and SHA-256 metadata.
- This synthetic test is not a replacement for copying 20 real Snipping Tool screenshots. Pause/Resume/Complete, tray hide, explicit Exit, relaunch, and live notification acceptance also remain to be recorded.
- Keep P4-15 unchecked until the real Windows smoke test has been recorded.



### P5-01 — Implement thumbnail generation

- Current branch: `feature/p5-01-thumbnail-generation`; PR and Windows CI are pending.
- `CaptureThumbnailGenerator` reads original capture files without modifying them and uses WIC to generate bounded PNG previews.
- Maximum longest-side dimension is 320 pixels; aspect ratio is preserved, small sources are not upscaled, and encoded output is capped at 4 MiB. Source files remain bounded by the existing 256 MiB and 64-million-pixel limits.
- `GeneratedCaptureThumbnail` returns bytes and actual dimensions in memory. P5-02 owns atomic persistence to the canonical PNG path under `Thumbnails/`.
- Seven Infrastructure tests cover resize, aspect ratio, no-upscale, invalid/empty/missing source, original preservation, and cancellation.
- P4-15 real Snipping Tool and lifecycle/notification acceptance remains outstanding.


### P5-01 — Implement thumbnail generation

- Merged in PR [#54](https://github.com/armanpreet-singh/ShotBinder/pull/54) at `e0b72e186b9c1c671414711df1baeda5d8c8f671`.
- PR-head run [#51952286323](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51952286323) and post-merge run [#51952643543](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51952643543) passed 417 tests (127 Core + 290 Infrastructure, 0 failed, 0 skipped), packaged WinUI, formatting, and Release build with 0 warnings/errors.
- Generates bounded WIC PNG thumbnails in memory, longest side 320 pixels, with aspect ratio preserved and no upscaling.

### P5-02 — Persist thumbnails to disk

- Current branch: `feature/p5-02-persist-thumbnails`; PR and Windows CI pending.
- Revalidates project/session/capture metadata and the original SHA-256, then persists via AtomicFileWriter with staged byte verification and atomic promotion to the canonical PNG path.
- Shares the App-owned capture operation gate with commit and Undo. App uses a bounded background queue and drains on shutdown; failures leave originals and committed metadata unchanged.
- Four persistence tests plus one Undo/persistence serialization test have been added.
- Windows CI and interactive testing pending.


### P5-02 — Persist thumbnails to disk

- Merged in PR [#55](https://github.com/armanpreet-singh/ShotBinder/pull/55) at `a8745c29a20ad70683b4a49cff4797933309c09d`.
- PR-head run [#51953854814](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51953854814) and post-merge run [#51954231859](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51954231859) passed 422 tests (127 Core + 295 Infrastructure, 0 failed, 0 skipped), packaged WinUI, formatting, and Release build with 0 warnings/errors.
- Persists regenerated PNG thumbnails with original SHA-256 revalidation and byte-verified atomic promotion. The service uses read-only SQLite validation and does not update metadata.

### P5-03 — Add a bounded thumbnail cache

- Current branch: `feature/p5-03-thumbnail-cache`; PR and Windows CI pending.
- App owns a single LRU `ThumbnailBitmapCache` for decoded BGRA8 SoftwareBitmap previews.
- Default cache budget: 64 MiB decoded pixels, charged at four bytes per pixel. Evicts LRU entries as required, rejects a single oversized bitmap without displacing existing entries, and disposes replaced/removed/cleared entries.
- Cache hits return independent caller-owned copies. Gallery loading will populate it in P5-04/P5-05.
- Nine Infrastructure tests cover memory budget, LRU order, copy ownership, replacement, project scoping, oversize behavior, removal, validation, and disposal.
- Windows CI pending.


## 2026-12-27 resume update

- The repository has been rebranded from SnapBatch to **ShotBinder**. The verified remote is `armanpreet-singh/ShotBinder`.
- The active integration branch is `feature/v1-development`; the handoff's original `feature/snapbatch-v1` name is obsolete.
- P5-03 is merged and its post-merge Windows CI run #51965621759 succeeded.
- P5-04 work is isolated on `feature/p5-04-screenshot-gallery-grid`, beginning at integration head `f77b18e48e9b7a5303536adec9c297d6b037e5b7`. Implementation commit: `4f001956aeed450f19497165a27f0720882d0e0e`.
- P5-04 code and tests are committed; documentation records that its PR CI and manual Windows gallery checks are pending. Do not mark P5-04 complete until both required verification gates pass.
- The GitHub view cannot establish whether the user's separate local clone contains uncommitted work. No remote branches, commits, or main-branch history were reset or rewritten.


## 2026-12-27 resume update — P5-05

- P5-04 merged in PR #57 at `3706fe1e891021514d7e72b95d7d323a458ff7d4`. Its Windows Actions run #52055723914 succeeded across the packaged WinUI probe, restore, format, Release build, and automated test steps. P5-04 remains unchecked until manual Windows gallery acceptance is recorded.
- P5-05 is isolated on `feature/p5-05-gallery-virtualization`, created from integration head `3706fe1e891021514d7e72b95d7d323a458ff7d4`. Implementation commit: `7c4a7ca5ef440fb42e656aca20400b8a6cf6c5ad`.
- P5-05 removes eager decoding of every thumbnail. A bounded ScrollViewer hosts ItemsRepeater/UniformGridLayout; viewport element lifecycle events own asynchronous preview load, cancellation, and displayed bitmap disposal.
- P5-05 CI and manual 500-capture virtualization acceptance are pending. Do not mark P5-05 complete until those gates pass.

## 2026-12-27 resume update — P5-06

- P5-05 merged in PR [#58](https://github.com/armanpreet-singh/ShotBinder/pull/58) at `a1329865e0763a423b04695447b69e3babbc01df`. Windows Actions run [#52056760152](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52056760152) passed toolchain verification, packaged WinUI probe, restore, formatting, Release build, and automated tests. Manual 500-capture virtualization acceptance remains required.
- P5-06 is implemented on `feature/p5-06-single-selection` and merged through PR [#59](https://github.com/armanpreet-singh/ShotBinder/pull/59) at `ea415b9e0b05865d8d21cdbdb559b3a744863891`.
- PR-head Windows Actions run [#52058047845](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52058047845) passed the packaged WinUI 3 deployment probe, dependency restore, formatting, Release build, and automated tests. The compile failure in the earlier run was fixed by importing the WinUI ToggleButton primitives namespace; tests had not run in that failed attempt.
- Post-merge integration run [#52058423621](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52058423621) passed toolchain checks, the packaged WinUI 3 deployment probe, dependency restore, formatting, Release build (0 warnings, 0 errors), and 434 automated tests (127 Core + 307 Infrastructure, 0 failed, 0 skipped).
- Gallery cards provide accessible single selection by capture identity. Selection is reapplied during virtualization, survives refresh only when the capture remains, and clears after collapse, session switch, navigation, or Undo of the selected capture. Selection is transient and does not write to project data.
- P5-06 remains unchecked until manual Windows acceptance verifies pointer and keyboard interaction, single-selection exclusivity, virtualization recycling, refresh, lifecycle clearing, and read-only behavior. P5-04 gallery interaction and P5-05 500-capture virtualization acceptance also remain outstanding.
- **Next:** P5-07 — Add multi-selection, but begin only after the P5-06 manual Windows acceptance is recorded.


## 2026-12-27 — CI MSIX packaging workflow work (in progress)

- Feature branch: `feature/ci-msix-test-packaging`, based on `feature/v1-development`.
- Adds a dedicated GitHub Actions workflow for packaging the actual `ShotBinder.App` project as signed x64 MSIX, separate from the existing build/test CI.
- Adds an installation script that validates package/certificate publisher and thumbprint, checks package-manifest framework dependencies, installs the package, and verifies registration.
- Adds a narrowly scoped uninstaller with opt-in removal of the exact public test certificate.
- Adds installation README and runtime-dependency report generation.
- The workflow and scripts have not yet been run on a hosted Windows runner; no MSIX artifact or successful signature verification is claimed yet.
- Local tester requirements are intended to be Windows 11 x64 plus PowerShell. Visual Studio, Windows SDK and .NET SDK are required only on the hosted build runner.
- P5-04 gallery acceptance, P5-05 500-capture virtualization acceptance and P5-06 single-selection acceptance remain outstanding. P5-07 is not started.


## 2026-12-27 — Packaging workflow first-run correction

- Initial integration-triggered package run [#52101594336](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52101594336) failed at solution restore with MSB4126 because the solution does not define `Debug|x64`.
- Root cause fixed on `fix/ci-msix-package-restore`: use default solution configurations for `dotnet restore ShotBinder.sln`; keep x64 explicit for the real App MSIX build.
- No MSIX was built, signed, or uploaded in the first run. Follow-up PR Windows CI and a subsequent packaging workflow run are required before claiming completion.
- P5-04, P5-05, and P5-06 manual acceptance remain unchecked. P5-07 remains unstarted.


## 2026-12-27 — Packaging signing-chain correction pending

- Packaging run [#52102082815](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52102082815) successfully restored the solution, built the actual ShotBinder x64 MSIX (30,472,519 bytes), and inspected its generated manifest.
- The manifest has one Windows App SDK framework dependency: `Microsoft.WindowsAppRuntime.2`, Microsoft publisher, minimum version `2.7.2.0`. The official Windows App Runtime 2.7.2 x64 installer signature check passed. No VCLibs dependency was present.
- SignTool signing succeeded, but `signtool verify /pa` failed because the ephemeral self-signed root was not trusted by the hosted runner's Authenticode provider. No app package artifact was uploaded.
- Follow-up branch `fix/ci-msix-signature-chain-validation` adds temporary `CurrentUser\Root` trust on the isolated runner for SignTool verification and removes that trust in cleanup. The user's install script still trusts only the exact public certificate in `LocalMachine\TrustedPeople`.
- The installer distinguishes an untrusted-chain warning from a missing/mismatched signer, then relies on Windows `Add-AppxPackage` to validate package installation after trust is established.
- New PR and package run are pending. Do not report a downloadable MSIX or successful signature verification until the next package run uploads the artifact.
- P5-04/05/06 manual acceptance remains unchecked; P5-07 remains unstarted.


## 2026-12-27 — Switch CI test distribution to Windows 11 unsigned MSIX

- The repeated package workflow failures were isolated to runner certificate trust setup, not application compilation. Run #52106367728 built the actual x64 MSIX and SignTool signed it successfully, then timed out in Import-Certificate while importing the ephemeral certificate into Cert:\CurrentUser\Root.
- The subsequent direct .NET X509Store approach passed PR Windows CI, but the signed package path continued to depend on runner certificate-store operations.
- Microsoft documents a supported Windows 11 local-testing path for unsigned MSIX packages: add the reserved OID.2.25.311729368913984317654407730594956997722=1 value to the manifest Identity.Publisher, then install using Add-AppxPackage -AllowUnsigned. Unsigned executable-content packages generally require elevated PowerShell because installation is for all users. Reference: https://learn.microsoft.com/windows/msix/package/unsigned-package
- New packaging branch: fix/ci-unsigned-msix-windows11. It temporarily changes only the hosted-runner build copy of Package.appxmanifest; the committed production publisher remains CN=ShotBinder Development. The generated test identity is distinct from a future signed package identity.
- The new artifact contains the unsigned MSIX, installer/uninstaller scripts, README, runtime dependency JSON, and only manifest-required Microsoft-signed runtime installers. It contains no certificate or private key.
- Installation is supported on Windows 11 x64 (build 22000+); the recorded tester PC baseline is Windows 11 build 26200. This feature is for local testing, not production distribution.
- The current unsigned packaging PR and its Windows validation must pass, followed by a successful package run and artifact upload. Local installation/launch remains a separate manual acceptance gate.
- P5-04, P5-05, and P5-06 remain unchecked. P5-07 remains unstarted.

## 2026-12-28 resume update — PR #71 responsive layout visually verified

- PR [#71](https://github.com/armanpreet-singh/ShotBinder/pull/71) merged into `feature/v1-development` at `2c36ef07e0d6a1460ce15453414a7f93d35d99a1`.
- Post-merge Windows CI run [#52234522591](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52234522591) completed successfully, including the packaged WinUI probe, restore, formatting, Release build, and automated tests.
- Post-merge package run [#52234522615](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52234522615) completed successfully and uploaded the x64 unsigned test MSIX for version `0.1.3.0`.
- On 2026-12-28 the user confirmed that the responsive project/session/gallery layout works on the Windows test machine. The supplied screenshot shows the completed `test responsiveness` session with 7 captures and no status message covering the gallery.
- The responsive-layout visual check is separate from the P5-06 gallery-selection acceptance. P5-06 remains unchecked; pointer/keyboard selection, exclusivity, virtualization recycling, refresh, lifecycle clearing, and read-only behavior still need manual acceptance. Do not start P5-07 until P5-06 is accepted.
- **Next:** finish P5-06 manual gallery-selection acceptance, then proceed to P5-07.

## 2026-12-28 resume update — partial gallery visual acceptance

- User supplied Windows screenshots of a populated completed session (capture count 7; visible capture cards display sequence labels and filenames) and a separate Ready session with 0 captures (empty-state message shown).
- P5-04 partial pass: populated gallery and empty-session rendering are visually confirmed. Missing/corrupt thumbnail handling, refresh/Undo consistency, collapse/navigation resource release, and original-file/metadata integrity remain unverified. Keep P5-04 unchecked.
- P5-05 not tested: no 500-capture fixture, scroll/recycle test, realized-element count, or 64 MiB cache measurement supplied. Keep P5-05 unchecked.
- P5-06 initial-state pass only: the gallery reports "No screenshot selected" before interaction. Mouse/keyboard selection, exclusivity, virtualization recycling, refresh, Undo, lifecycle clearing, and read-only integrity remain unverified. Keep P5-06 unchecked.
- **Next:** finish P5-04 manual gallery acceptance. Then run the 500-capture P5-05 test and the 20-capture P5-06 selection test. P5-07 remains blocked until P5-06 is accepted.

## 2026-12-28 resume update — existing project folder recovery and package catalog backup

- Added **Open existing project** actions to Dashboard and Projects. The picker selects the actual project root. ProjectOpeningService.OpenAsync(string) requires root project.json and validates the existing .shotbinder/project.db, supported SQLite schema, and matching Projects row in read-only mode before catalog registration.
- Re-opening the same root is de-duplicated by RecentProjectStore; an unrelated folder is rejected and not registered.
- Updated packaged installer/uninstaller scripts to preserve only recent-projects.json outside the MSIX package container at %LOCALAPPDATA%/ShotBinder/InstallBackup/recent-projects.json. Same-version reinstall backs up, removes and reinstalls the exact test package, then restores the catalog. Newer package versions use in-place update; downgrades are refused. A valid installed catalog is never overwritten.
- The catalog backup is only an index of Project IDs and root paths. It does not copy or replace project.json, .shotbinder/project.db, Originals/, Thumbnails/, or exports.
- Added two Infrastructure tests for root-folder open and non-project-folder rejection; added manual acceptance steps to docs/TESTING.md.
- **Next:** complete Windows folder-picker/re-registration acceptance and the uninstall/reinstall catalog-restoration check. P3-04 remains unchecked until these checks and existing project-open no-mutation checks pass. P5-04/P5-05/P5-06 remain pending as previously recorded.

## 2026-12-28 resume update — issue #74 repeated Refresh process exit

- User installed package 0.1.4.0 and reproduced: first gallery Refresh flickers; second Refresh closes ShotBinder.
- Correct packaged log location is under `%LOCALAPPDATA%/Packages/ShotBinder.App_afhbsz50je2p4/LocalCache/Local/ShotBinder/Logs`.
- The latest log shows the initial gallery load and both Refresh metadata operations completed with 3 captures. Each Refresh cleared all three gallery items, re-read metadata, and repopulated the collection. The corrupt thumbnail logged a caught `COMException (0x88982F50)`; there was no managed Critical/Unhandled entry before exit.
- Branch `fix/gallery-refresh-preserve-realized-previews` changes Refresh to reconcile by capture ID without clearing retained gallery cards/previews, guards against an in-flight second Refresh, and adds preview lifecycle logs.
- New Windows test package version: `0.1.5.0`. CI and MSIX validation/manual regression pending.
- **Next:** wait for PR #77 validation, install 0.1.5.0, repeat the two-refresh test once on the disposable project, and capture the new log. Keep issue #74/P5-04 open until the process remains stable and original/database hashes are unchanged. P5-05/P5-06 remain pending.

## 2026-12-28 resume update — burst Refresh still exits on 0.1.5.0

- User confirms one Refresh now leaves the gallery open, but spamming Refresh many times still closes ShotBinder.
- Code review found that PR #77 retained inner capture items but still replaced the gallery-owning outer `SessionListItem` at Refresh start, completion, and failure. This may recreate the parent XAML subtree and its native image controls.
- Branch `fix/gallery-refresh-stable-session-viewmodel` converts `SessionListItem` to a stable `INotifyPropertyChanged` view-model and mutates its bound properties in place. No outer session-item replacement is performed during Refresh or gallery updates.
- Added a 1.5-second refresh cooldown to the existing in-flight guard. Bumped package version to `0.1.6.0`.
- Updated the roadmap, changelog, testing guide, implementation log, and checkpoint with the burst-refresh regression procedure.
- **Next:** wait for PR #78 Windows CI and MSIX checks; install 0.1.6.0; run the 10–20-click burst test and three spaced refreshes on the disposable project; capture the newest packaged log. Keep issue #74 and P5-04 open until the process remains stable and project/database/original hashes are unchanged. P5-05/P5-06 remain pending.

## 2026-12-28 resume update — issue #79 Pause after resumed capture closes app

- User reports that resuming an existing Paused session, capturing a screenshot, then clicking Pause closes ShotBinder.
- Installed package at reproduction: `0.1.6.0`.
- User-supplied packaged log shows capture notification commits for sequences 4 and 5, a pipeline stop event at 10:48:39.436, and a subsequent gallery reload of 5 captures. Existing logs do not identify the Pause action or the exact step that exits.
- Separate GitHub issue: [#79](https://github.com/armanpreet-singh/ShotBinder/issues/79). Do not conflate with gallery Refresh issue #74.
- Branch `diagnostics/session-pause-clipboard-shutdown` adds stage markers and full exception details for session state persistence, clipboard listener teardown, worker cancellation/drain, and post-pause gallery/UI cleanup. Package version advanced to `0.1.7.0`.
- **Next:** pass Windows CI and MSIX packaging, install 0.1.7.0, perform exactly one controlled Resume → one screenshot → Pause test, and capture the newest package log if the process closes. Do not repeat the test before reviewing the log. Keep issue #79 open until Pause-after-capture is stable and session state/original captures are verified.

## 2026-12-28 resume update — pause-after-capture retest successful

- PR #80 diagnostics merged as `20098150cc91dc765eda5fcfa2efffdf2f6869ae`; Windows CI and MSIX packaging both passed.
- Diagnostic release package version: `0.1.7.0`. The user's screenshot did not show the installed package version independently.
- User confirms the resumed-session screenshot capture followed by Pause now works. Screenshot shows ShotBinder remains open, the session is **Paused**, and 8 captures are present.
- Issue #79 closed as no longer reproducing in the manual retest. The native crash mechanism was not conclusively isolated; reopen if the failure returns.
- **Next:** continue the separate gallery Refresh stress acceptance under issue #74. Do not conflate that remaining gallery issue with the now-passing Pause-after-capture retest. Preserve the disposable test project and original screenshot integrity.

## 2026-12-28 resume update — gallery Refresh confirmed working

- User confirmed that gallery Refresh is working properly on the latest integrated build.
- Refresh fixes from PRs #77 and #78 are merged: retain unchanged cards/previews through capture-ID reconciliation, keep the outer SessionListItem view-model stable, update bindings in place, and apply in-flight/cooldown protection.
- Earlier, the user reported burst clicks could close the app. The latest confirmation indicates that the Refresh failure is no longer reproducing in normal manual use.
- The exact installed package version and number/timing of clicks in this final confirmation were not separately recorded; do not claim a measured 10–20-click stress test or file-hash verification.
- GitHub issue #74 has been closed based on the user's confirmation.
- **Next:** continue remaining P5-04/P5-05 acceptance separately: Undo/add/remove reconciliation, large-gallery virtualization, resource release, and project/database/original-file integrity. Do not reopen #74 unless Refresh starts closing the app again.

## 2026-12-28 resume update — Snipping Tool creates duplicate capture records

- User reports that one Print Screen -> Snipping Tool crop/confirm operation can increment ShotBinder's capture count twice.
- The capture pipeline previously enqueued every image-bearing WM_CLIPBOARDUPDATE without sequence or content deduplication. The user's screenshot showed two similar portrait-shaped captures.
- Separate GitHub issue: [#81](https://github.com/armanpreet-singh/ShotBinder/issues/81).
- Branch `fix/capture-dedupe-snipping-tool-clipboard` records Win32 `GetClipboardSequenceNumber` with each copied image and suppresses repeated sequence notifications. It also hashes payload bytes and suppresses identical content republished under a different sequence within a 1.5-second window. Different image bytes are always accepted; identical images after the window expires are accepted.
- Added seven Infrastructure tests, updated the 20-image synthetic pipeline test to advance clipboard sequence per distinct capture, and added a Windows manual Snipping Tool test.
- Bumped package version to `0.1.8.0`.
- **Next:** wait for PR validation, install 0.1.8.0, test one Print Screen -> crop -> confirm operation and confirm exactly one capture; immediately capture a different image and confirm it is accepted; check packaged duplicate-suppression log. Keep issue #81 open until manual acceptance passes.

## 2026-12-28 resume update — gallery keyboard focus and 47-capture performance test

- User confirms the gallery performance test is fine and supplied screenshot evidence showing a 47-capture session with multiple rows and Capture 4 selected. This is only the observed 47-capture fixture; keep P5-05's dedicated 500-capture virtualization acceptance pending.
- New issue: when moving between captures with Tab, focus jumps into the left Dashboard/Projects sidebar instead of remaining among gallery cards. Track in [issue #83](https://github.com/armanpreet-singh/ShotBinder/issues/83).
- Candidate fix on branch `fix/gallery-tab-focus-navigation`: set the gallery ItemsRepeater's TabFocusNavigation to Local, enable XY directional focus, explicitly make capture ToggleButtons tab stops, and explicitly keep NavigationView selection independent from focus.
- Test package version advanced to `0.1.9.0`.
- **Next:** pass Windows CI and MSIX packaging; install 0.1.9.0; run P5-06 keyboard test on 20+ captures (Tab, Shift+Tab, Space, Enter, arrow keys, single-selection exclusivity, sidebar does not navigate). Keep issue #83 and P5-06 open until manual acceptance is recorded. P5-05 500-capture stress acceptance remains separate.

## 2026-12-28 resume update — gallery keyboard navigation confirmed working

- User confirmed the Tab/keyboard focus behavior now works after PR #84.
- PR #84 merged as `3bbee4a645b23ec97157b686323ae44bd2339a60`; Windows CI #52331326743 and MSIX packaging #52331326718 both passed.
- Issue #83 closed after the user's manual confirmation.
- P5-06 is only partially accepted: keyboard focus-order symptom is resolved, but Space/Enter selection, exclusivity, recycling, refresh state, Undo, lifecycle clearing and file/database integrity checks are still pending.
- The 47-capture gallery performance result remains partial evidence; the 500-capture P5-05 test is still outstanding.
- Issue #81 remains open until the Snipping Tool one-crop/one-capture manual test passes on the packaged duplicate-suppression build.
- **Next:** continue the remaining P5-06 interaction/integrity checks, then run the 500-capture virtualization acceptance and the dedicated Snipping Tool duplicate-capture test.

## 2026-12-28 resume update — Snipping Tool duplicate capture confirmed fixed

- User confirmed that Snipping Tool duplicate capture is fixed on the latest integrated ShotBinder build.
- PR #82 merged as `62ff1f5ca23bf9013fa16db31a51ff3107dcb597`. Its Windows CI run #52298203198 and MSIX packaging run #52298203220 both passed; package artifact `ShotBinder-Windows-x64-MSIX` was produced (artifact ID 18052036023).
- PR #82 introduced Windows clipboard sequence tracking and 1.5-second identical-payload suppression; different image payloads remain accepted immediately.
- Integrated package manifest is now `0.1.9.0`. The user's exact installed version during the manual duplicate-capture retest was not separately confirmed.
- GitHub issue #81 closed based on the user's manual confirmation.
- P4-15 remains unchecked pending the full 20-real-screenshot and interactive lifecycle/notification/tray/Exit/restart acceptance. Do not infer all P4-15 checks passed from the duplicate-capture confirmation alone.
- **Next:** finish P4-15's full Snipping Tool lifecycle checklist, P5-05's 500-capture virtualization test, and the remaining P5-06 selection/recycling/Undo/integrity checks.

## 2026-12-28 resume update — all capture/gallery checks confirmed passing

- User confirmed that all remaining capture/gallery tests previously listed are now fixed and passing.
- Marked **P4-15**, **P5-04**, **P5-05**, and **P5-06** complete in ROADMAP.md.
- P4-15 confirmation includes the real Snipping Tool flow, duplicate suppression, distinct rapid captures, and interactive clipboard/session lifecycle checks.
- P5-04 confirmation includes populated/empty galleries, missing/corrupt thumbnails, Refresh, Undo/add/remove, resource cleanup, and project/original integrity.
- P5-05 confirmation includes virtualized scrolling and the 500-capture performance test.
- P5-06 confirmation includes mouse/keyboard selection, Tab/Shift+Tab, arrow focus, Space/Enter, single-selection, refresh/recycling, Undo, lifecycle, and integrity checks.
- The confirmation did not include per-step logs, exact package versions for every run, or profiling metrics; record only that the user reports all checks pass.
- Related issues #74, #79, #81, and #83 are closed. Current GitHub search returns no open repository issues.
- **Next:** proceed to the next unchecked roadmap feature after P5-06. The capture/gallery acceptance cycle discussed here is complete.

## 2026-12-28 resume update — capture/gallery acceptance complete

- User confirmed that every remaining test item previously listed for capture/gallery is fixed and passing.
- ROADMAP.md now marks P4-15, P5-04, P5-05, and P5-06 complete.
- Confirmed by user: real Snipping Tool 20-capture/lifecycle acceptance; gallery populated/empty, missing/corrupt preview, Refresh, Undo/add/remove, resource cleanup, and integrity behavior; 500-capture virtualization/performance; and the full keyboard/mouse selection/focus/recycling/lifecycle/integrity behavior.
- The final confirmation did not include per-test logs, exact build versions, memory metrics, or exact realized-element counts; no such values are asserted.
- Related issues #74, #79, #81, and #83 are closed. Repository open-issue search returned no open issues.
- **Next feature:** P5-07 — multi-selection. The capture/gallery acceptance cycle discussed in this conversation is complete.

## 2026-12-28 resume update — P5-07 multi-selection candidate

- Started P5-07 on branch `feat/gallery-multi-selection`.
- Selection behavior: click selects one; Ctrl+click toggles one; Shift+click selects a contiguous range; Ctrl+Shift+click adds a range; Ctrl+Space toggles the focused capture; Ctrl+A selects all; Escape clears.
- The selection state is stored as ordered capture IDs per session. Refresh retains IDs that still exist; Undo/removal prunes only deleted IDs; collapsing the gallery resets transient selection. Selected-count feedback and card outlines reflect the selected set.
- Added 12 Core unit tests for selection replacement, Ctrl toggling, range selection/shrink, additive ranges, select-all, clear, refresh reconciliation, anchor handling, and invalid IDs.
- Added P5-07 Windows manual test steps to `docs/TESTING.md`.
- Test package version advanced to `0.1.10.0`.
- **Next:** finish static review, open PR, pass Windows CI/MSIX, then install 0.1.10.0 and run mouse/keyboard multi-selection, refresh/Undo, recycling and file-integrity acceptance. P5-07 remains unchecked until the packaged manual test passes.


## 2026-12-28 resume update — P5-08 drag/drop capture reorder implementation

- User requested batching manual Windows tests after implementing multiple features rather than installing/testing after each feature. Keep P5-07 and P5-08 manual acceptance pending and combine their procedures in `docs/TESTING.md` when a later batch is ready.
- P5-07 remains implemented and merged in PR #85, but unchecked until the batched manual acceptance cycle.
- Started P5-08 on `feat/gallery-drag-drop-reorder`, based on integrated commit `8041014bb86e75bf367c15637bdbdae063456edb`.
- Added stable-ID ordering logic and eight Core tests; added an Infrastructure service that validates the project/session and persists reordering with collision-safe temporary sequence values in a single SQLite transaction.
- Wired WinUI card drag/drop for same-session single-capture moves. Multi-selection drag is rejected. Refresh/reorder reconcile by stable IDs and preserve gallery item models/previews as far as virtualization allows.
- Serialized reordering with commit/thumbnail/Undo through the existing shared capture-operation semaphore.
- Adjusted Undo to use capture chronology rather than visual order and compact remaining one-based sequences after deletion. Added tests for transaction rollback/session scope and for preserving originals through reorder followed by chronological Undo.
- Bumped the test package to 0.1.11.0. CI and MSIX checks are pending; no manual test has been claimed.
- **Next:** finish static review, run feature-branch Windows CI and MSIX checks, then proceed to P5-09 rename. Batch P5-07/P5-08 manual testing with later completed gallery features.


## 2026-12-28 resume update — P5-09 capture rename implementation

- User requested batching manual Windows tests after implementing multiple features. Do not stop for manual test after P5-09; combine P5-07, P5-08, P5-09 and later gallery checks into one packaged Windows test cycle.
- P5-07 multi-selection remains implemented/merged in PR #85 but manually unverified. P5-08 reorder is in PR #86, unmerged, with Windows CI and MSIX packaging passed; P5-08 manual acceptance remains pending.
- Started P5-09 on feat/gallery-capture-rename, stacked on P5-08 branch head c2bd88e3b784158e3812d9368e1319c373d52760.
- Implemented optional display-name metadata on CaptureItem (120 characters), repository persistence, F2 and context-menu rename, blank-input reset to automatic label, and a shared-gate CaptureRenameService.
- Added SQLite schema v1-to-v2 migration for nullable Captures.DisplayName, invoked on project open only after project identity validation. Project metadata schema version stays unchanged.
- Added Core, repository, migration, project-opening and original/thumbnail byte-integrity tests. Package bumped to 0.1.12.0.
- Combined P5-09 manual procedure added to docs/TESTING.md. No manual acceptance has been claimed.
- Next: static review of migration/repository/UI code, verify Windows CI and MSIX in the P5-09 PR, then proceed to P5-10 delete-to-project-trash. Keep all three manual test items pending for the combined test batch.


## 2026-12-28 resume update — P5-10 delete to project trash

- Manual Windows tests remain batched as requested. P5-07 multi-selection, P5-08 reorder, P5-09 rename, and P5-10 project trash all remain unchecked pending a combined packaged test cycle.
- P5-09 PR #87 is open on `feat/gallery-capture-rename`; Windows CI passed on head `a1b1cc37aaf36a6830bd6a45d64dac9cb848cc35`. Its MSIX workflow does not auto-trigger while stacked on another feature branch because the workflow PR base filter is `feature/v1-development`.
- P5-10 is being developed on `feat/gallery-delete-to-trash`, stacked on the P5-09 branch. Added transactional schema-v2-to-v3 migration and `CaptureTrash` metadata table.
- Implemented single/multi-capture movement into `.shotbinder/trash`, preserving complete metadata and original/thumbnail bytes, compacting active sequences, and rolling file moves back if the database transaction fails. Derived-asset/comparison FK references are explicitly protected.
- Added context-menu action and Delete-key action with confirmation. When a focused card is part of the multi-selection, the selected set is moved together; otherwise only the focused card is moved.
- Added tests for batch trash/metadata/file integrity, contiguous sequence compaction, and FK rollback; migration tests assert the trash table exists after opening a schema-v1 project.
- Package version is bumped to 0.1.13.0. Branch CI is pending.
- **Next:** static review of P5-10, fix any CI issues, open a stacked PR targeting `feat/gallery-capture-rename`, then continue P5-11 image details panel. Preserve the open PR stack and do not merge without user's instruction.


## 2026-12-28 resume update — P5-11 selected image details panel

- User requested batching manual Windows tests after multiple feature chunks. P5-07 multi-selection, P5-08 reorder, P5-09 rename, P5-10 project trash, and P5-11 image details must be checked together in one packaged Windows test cycle; do not interrupt development for feature-by-feature manual runs.
- P5-10 PR #88 is open and unmerged on `feat/gallery-delete-to-trash`, stacked on P5-09 PR #87. Windows CI run #52345593887 was still in progress at the WinUI probe when last polled; no P5-10 CI result has been claimed yet. MSIX will not auto-trigger on the stacked base.
- P5-11 is implemented on `feat/gallery-image-details`, stacked on P5-10 head `a539a87e53a12ee566984756b77a5087f4819d56`.
- Added a selected-image details panel that appears for exactly one selected capture and collapses for zero/multiple selections. It shows display name, sequence, dimensions, original size, MIME, capture method/time, source app, original filename/path and content hash.
- Details use existing CaptureItem metadata only; no original-image reads, extra thumbnail decoding, background processing, database migration, or new cache.
- Bumped package version to 0.1.14.0 and added the P5-11 manual procedure to docs/TESTING.md.
- **Next:** review the stacked UI change, wait for/inspect P5-10 CI, then create a stacked PR for P5-11 and run the Windows CI. Continue to P5-12 one-image full-resolution viewer; batch all P5-07 through P5-12 manual testing later.


## 2026-12-28 resume update — P5-12 full-resolution viewer

- Manual Windows tests remain batched per user request. P5-07 through P5-12 are to be verified together after multiple gallery features are ready.
- P5-10 PR #88 is open and unmerged. Its updated Windows CI run #52346488021 passed after correcting the FK error filter and schema-v1 migration fixture. MSIX packaging does not auto-trigger for this stacked PR base.
- P5-11 PR #89 is open and unmerged on `feat/gallery-image-details`; Windows CI run #52346561635 was still in progress the last time polled.
- Started P5-12 on `feat/gallery-full-resolution-viewer`, stacked on P5-11 head `b270e6636474b4b29c32f30edf81e56953435108`.
- Added double-click and context-menu launch to an on-demand WIC full-resolution viewer. It validates the canonical original path, byte size, dimensions, and existing 256 MiB/64-million-pixel bounds, displays native dimensions with scroll/pan and 10–300% zoom, and releases the SoftwareBitmap when closed. No thumbnail fallback, viewer cache, DB write, or original-file mutation.
- Bumped package to 0.1.15.0; P5-12 manual acceptance steps are in docs/TESTING.md.
- **Next:** static review and create the stacked PR for P5-12; validate with Windows CI, then proceed to P5-13 sorting/filtering. Preserve the PR stack and do not merge without user instruction.


## 2026-12-28 resume update — P5-13 gallery sorting and filtering

- User wants manual Windows acceptance batched after multiple features. Combine P5-07 through P5-13 in one packaged test cycle; do not interrupt implementation for per-feature manual tests.
- P5-12 PR #90 is open and unmerged on `feat/gallery-full-resolution-viewer`; its Windows CI result must be checked on the latest head before treating it as verified.
- Started P5-13 on `feat/gallery-sorting-filtering`, stacked on the P5-12 PR #90 feature branch.
- Added the pure Core `CaptureGalleryView` projection with Manual order, Newest first, Oldest first, Largest first, and Name A to Z. Search matches custom/automatic labels, filenames and paths, source app, MIME type, method, hash, and dimensions.
- Added session-scoped `VisibleCaptures` separate from persisted `Captures`. The gallery uses the visible projection while DB sequence numbers stay canonical. Projection reconciliation reuses existing gallery item models/previews by stable IDs.
- Selection is cleared whenever search/sort changes; Ctrl+A/range use visible results. Drag/drop is disabled unless view is unfiltered Manual order.
- Added Core tests and P5-13 Windows acceptance checklist. Package bumped to 0.1.16.0. No P5-13 CI result is yet available.
- **Next:** static review, run P5-13 Windows CI, fix any regressions, open stacked PR, then all Phase 5 gallery chunks P5-07 through P5-13 are ready for the single batched manual test.


## 2026-12-29 resume update — gallery acceptance and P5-08 drag/drop defect

- User completed the batched packaged Windows acceptance cycle on build 0.1.16.0.
- User-confirmed passing: P5-07 multi-selection and P5-09 through P5-13 (rename, trash, details panel, full-resolution viewer, and sorting/filtering).
- P5-08 drag/drop reorder is the sole reported failure: drag-and-drop does not work. The user did not specify whether dragging fails to start, whether the drop target rejects it, or whether persistence fails.
- Inspected the WinUI card: drag handlers and `CanDrag`/`AllowDrop` live on an outer `ToggleButton`, while pointer-hit-testable visuals are nested inside it. Microsoft documents that `AllowDrop` must be enabled on the event source and drop target for routed drag/drop events. Updated the card's content root to be non-hit-testable so pointer input resolves to the card, and added drag-start/drop-received log entries.
- Next: validate Windows CI and package the corrected 0.1.16.0 source. User must retest P5-08 in the new package; do not mark P5-08 accepted or merge PR #92 until that passes.


## 2026-12-29 resume update — P6-01/P6-02 complete; P6-03 implementation in progress

- P6-01 and P6-02 are merged to `feature/v1-development`. Their Windows CI runs #52472319647 and #52473261979 both passed.
- P6-01 verifies persisted capture/import metadata and user-visible rejection of unsupported images. P6-02 confirms identical saved files receive the same incremental SHA-256 fingerprint in `Captures.Hash`.
- P6-03 branch `feat/p6-03-duplicate-handling-ui` adds exact-hash lookup in `CaptureRepository`, project-wide duplicate preflight in `CaptureCommitService`, and a user decision with **Skip duplicate** or **Keep another copy** for clipboard captures and manual imports.
- Skip removes only the newly staged, uncommitted candidate original and creates no database record. Existing original files and records are left untouched. Keep persists a distinct capture with its own ID/path and the same content hash.
- Added Infrastructure tests for both user decisions, including cross-session duplicate lookup and preservation of the original file. A SQLite verification connection is disposed explicitly.
- **Next:** finish branch review, pass Windows CI, open/merge the P6-03 PR into `feature/v1-development`, then batch the packaged Windows duplicate-handling acceptance test in `docs/TESTING.md`. P6-03 remains unchecked until verification and the manual packaged acceptance cycle are recorded.


## 2026-12-29 resume update — P6-03 merged; P6-04 next

- P6-03 is merged to `feature/v1-development` at `aa38fc848a7b21ec619cedcbf39cd56e2a162226`. The branch's follow-up documentation commits update the integration head to `4c375532e9c1bf2100709335133ed14a22059ee5`.
- Windows CI run [#52493489615](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52493489615) and actual ShotBinder MSIX package run [#52493489563](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52493489563) passed. Package version is 0.1.17.0; its unsigned MSIX artifact is available in the package run and expires 2027-01-05.
- P6-03 automated tests prove project-wide duplicate lookup, Skip creates no row and leaves the pre-existing original unchanged, and Keep commits a separate capture with the same hash. The packaged Windows UI test remains pending; do not claim manual acceptance until user confirmation.
- Next implementation task from the handoff: P6-04 — if the clipboard owner process can be determined reliably, store its app name; otherwise store `Unknown`. The foreground app must never be labelled as the source without evidence.


## 2026-12-29 resume update — P6-04 source application metadata in progress

- Working branch: `feat/p6-04-source-application-metadata`, based on integration head `4a10e7e0adcd409c7a1dbdae955b508f1228fe35`.
- Implemented owner-process attribution using the HWND returned by Win32 `GetClipboardOwner`, mapping through `GetWindowThreadProcessId`, and querying the owning process image path with `QueryFullProcessImageNameW`. Prefer executable FileDescription; use executable name when the description is unavailable.
- Generic Windows broker hosts and inaccessible/vanished owner processes produce the literal `Unknown`. The capture operation continues. There is no foreground-window API call in the implementation.
- The copied clipboard payload carries its source app name through `ClipboardCaptureProcessor` into persisted `CaptureItem.SourceAppName`. Gallery details already display this field. Manual file import remains without a clipboard source name.
- Added fake clipboard API test coverage for known owner, missing owner, and lookup exception; extended the 20-capture pipeline integration test to verify persisted source values. Added P6-04 manual test instructions.
- Packaged Windows test version: **0.1.18.0**. P6-04 remains unchecked until latest-head Windows CI and packaged UI attribution acceptance are verified.

## 2026-12-29 resume update — P6-05 editable filename suggestions

- P6-04 PR #97 is merged into `feature/v1-development` at `ae3c68d0c8bc8ea21fc9ea47cb4e0f9bedcee904`. Final-head Windows CI [#52496593703](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52496593703) and actual ShotBinder MSIX packaging [#52496593710](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52496593710) passed on package version 0.1.18.0. Its packaged manual source-attribution acceptance remains pending.
- Started P6-05 on `feat/p6-05-editable-filename-suggestions`, based on integration head `ae3c68d0c8bc8ea21fc9ea47cb4e0f9bedcee904`.
- P6-05 adds a Core suggestion helper and pre-fills the existing F2/context-menu rename dialog with sequence, local capture time, and source app when known. The field remains editable; Save updates only `Captures.DisplayName`, Cancel leaves it unchanged, and blank Save restores automatic sequence labels. No OCR or database migration is involved.
- Automated tests cover source/time/sequence composition, missing/Unknown source, Windows filename sanitization, source label length, and stable capture/original metadata. The packaged manual checklist is in `docs/TESTING.md`.
- Package version is 0.1.19.0. Next: review the feature branch, run final-head Windows CI and actual MSIX packaging, open a PR into `feature/v1-development`, and retain P6-05 as unchecked until packaged manual acceptance is reported. `main` is not part of this task.


## 2026-12-29 resume update — P6-06 Windows OCR feasibility spike

- P6-05 PR #98 is merged into `feature/v1-development` at `407d0e326dec769f40f99c77ab5ae5094031e71f`. Final-head Windows CI [#52499075762](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52499075762) and actual ShotBinder MSIX packaging [#52499075631](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52499075631) passed on version 0.1.19.0. Packaged manual acceptance for P6-05 remains pending.
- Started P6-06 on `feat/p6-06-windows-ocr-feasibility`, based on integration head `407d0e326dec769f40f99c77ab5ae5094031e71f`.
- Added a Settings-only button-driven diagnostic using the packaged app identity and `Windows.Media.Ocr`. It checks installed `en-US` OCR language, creates a local sample bitmap, validates the API image-size limit, runs recognition, and checks for `SB-2048` / `42.75`.
- No capture processing, auto-OCR, OCR indexing, persistence, or network call was added. Recognized text is shown in Settings only. The ADR records package identity, language-pack prerequisites, offline setup, image limits, and runtime/recognition failure modes.
- Package version is 0.1.20.0. Next: static review, final-head Windows CI and actual MSIX packaging, then run the packaged offline test from the P6-06 checklist. Keep P6-06 unchecked until that test passes or OCR is explicitly deferred. Do not start P6-07 before P6-06 passes and opt-in indexing is approved. `main` is untouched.

# Testing strategy

## Test layers

- Core unit tests: domain validation, session state transitions, sequencing, path sanitization, and use cases without WinUI dependencies. The project is `tests/ShotBinder.Core.Tests`, targets platform-neutral `net10.0`, and references Core only.
- Infrastructure tests: Windows-targeted `tests/ShotBinder.Infrastructure.Tests` covers the local diagnostics file provider, SQLite repositories, atomic file writes, project reopen, storage consistency, and independent project-root behavior. Startup recovery and interrupted-operation reconciliation remain later roadmap work.
- Windows integration tests: clipboard notifications, WIC codecs, file/folder pickers, tray behavior, notifications, WebView2, and MSIX behavior.
- End-to-end/manual tests: Snipping Tool capture, 20-capture proof, gallery behavior, and the full release journey.

## Core unit-test project

P1-05 establishes the Core test project with xUnit.net v3 and its VSTest adapter. The project intentionally uses the `xunit.v3.mtp-off` package variant so the repository's pinned .NET 10 SDK continues to use the existing VSTest-based `dotnet test` workflow and TRX reporting. This avoids enabling Microsoft Testing Platform for only one test project while the solution CI and developer commands remain VSTest-based.

Pinned package versions in `ShotBinder.Core.Tests.csproj`:

| Package | Version | Purpose |
|---|---:|---|
| `xunit.v3.mtp-off` | 4.0.4 | xUnit.net v3 test framework with Microsoft Testing Platform support disabled; keeps this project on VSTest |
| `xunit.runner.visualstudio` | 4.0.2 | VSTest adapter for Visual Studio and `dotnet test` |
| `Microsoft.NET.Test.Sdk` | 18.13.0 | .NET test host and SDK integration |

The initial architecture tests assert that Core targets `.NETCoreApp,Version=v10.0` and has no direct references to the App, Infrastructure, WinUI, Windows App SDK, or Windows API assemblies. Behavioral tests will be added alongside the corresponding Core models and use cases; the empty Core assembly does not justify inventing fake domain tests.

Run the suite from the repository root:

~~~powershell
dotnet test ShotBinder.sln --configuration Release --no-build --no-restore --logger "trx;LogFileName=ShotBinder.trx" --results-directory TestResults
~~~

A successful test command is not enough by itself: confirm that TRX output exists and reports discovered tests. An empty or absent TRX file is not unit-test coverage.

## Project model unit tests (P2-01)

P2-01 adds `ProjectTests` to the platform-neutral Core test project. The tests verify:
- Construction with the complete set of Project metadata.
- Exact preservation of the supplied display name and root path, without sanitization or normalization.
- Rejection of an empty project ID, null/empty/whitespace name, and null/empty/whitespace root path.
- Rejection of a creation timestamp with a non-zero UTC offset.
- Rejection of zero or negative schema versions.

The model tests do not touch the filesystem or database. Folder creation, filename sanitization, project descriptors, schema migration, and repositories are covered by their later roadmap tasks.

## Session model unit tests (P2-02)

P2-02 adds `SessionTests` to the platform-neutral Core test project. The tests verify:
- Construction with all persisted session metadata, including parent Project ID and state.
- An open session with no end timestamp.
- Exact preservation of the supplied display name.
- Rejection of empty session and parent-project IDs, and null/empty/whitespace names.
- Rejection of undefined `SessionState` values.
- Rejection of non-UTC start/end timestamps and end timestamps earlier than the start.
- Rejection of negative sort order.

These tests validate the immutable entity only. Allowed state transitions, capture eligibility, and state-dependent lifecycle behavior remain assigned to P3-08. The model tests do not access the filesystem or database.

## Capture item model unit tests (P2-03)

P2-03 adds `CaptureItemTests` to the platform-neutral Core test project. The tests verify:
- Construction with all persisted capture metadata and session ownership.
- Optional `SourceAppName`, including a missing value.
- Exact preservation of capture method, relative path, thumbnail path, MIME type, hash, and optional source application strings.
- Rejection of empty capture/session IDs and non-positive sequence numbers.
- Rejection of a capture timestamp with a non-zero UTC offset.
- Rejection of null/empty/whitespace required metadata strings and a supplied whitespace source application name.
- Rejection of non-positive image width/height and byte size.

The hash is treated as a nonblank opaque value until P6-02 defines the fingerprint algorithm and encoding. Capture method vocabulary is likewise not fixed by this model task. These tests do not access the filesystem, decode images, calculate fingerprints, or enforce uniqueness across multiple captures; those behaviors remain assigned to later storage and capture tasks.

## Project folder layout verification (P2-04)

P2-04 defines the canonical directory structure in [docs/PROJECT_FOLDER_LAYOUT.md](PROJECT_FOLDER_LAYOUT.md). It is a documentation-only convention task: no directory creation, descriptor writes, SQLite operations, or filesystem behavior are claimed. Later storage tests must verify generated paths match the layout, paths remain contained under the selected project root, staging files are not exposed as committed assets, and missing thumbnails can be regenerated without modifying originals.

## Filename sanitizer unit tests (P2-05)

`FileNameSanitizerTests` exercise the platform-independent `ShotBinder.Core.Files.FileNameSanitizer` without filesystem access. Coverage includes null/blank fallback, Windows-invalid characters, control characters, leading/trailing trimming, dot-only fallback, leading-dot and Unicode preservation, reserved device names (including superscript COM/LPT forms and extensions), path-like input treated as a single leaf component, and preservation of Project display names. The tests do not claim uniqueness, path containment, file creation, physical filesystem support, or full-path length guarantees.

P1-09 adds `tests/ShotBinder.Infrastructure.Tests`, a Windows-targeted xUnit.net v3 project that references Infrastructure. Its initial tests cover:

- Formatted information/error entries, category and event IDs, and exception details.
- Daily file rotation, the configured per-day file count, and the per-file size limit.
- Concurrent writes without interleaving or lost entries.
- Expiration cleanup for logs older than the retention window.

The logger writes below the packaged app's Local Application Data directory in `ShotBinder/Logs`. Files are UTC-date named; retention is seven days, each file is capped at 1 MiB, and at most three files are created per UTC day. If the log directory cannot be written, the provider emits a Debug diagnostic and does not fail the application.

Current log events are deliberately limited to app initialization/launch/window close and primary navigation changes. Do not log screenshot or clipboard bytes, screenshot contents, project names, or other user content. The global exception boundary and unhandled-exception logging are assigned to P1-10.

The tests run through the same Windows CI `dotnet test ShotBinder.sln` and TRX summary as the Core architecture tests. They are Windows-targeted because Infrastructure is Windows-targeted.

## Project descriptor store tests (P2-06)

`ProjectDescriptorStoreTests` use isolated temporary directories on the Windows CI runner. Verify the camel-case descriptor fields, UTC creation time, schema version, omission of `RootPath`, and round-trip rehydration of the root path from the containing directory. Also verify that an existing descriptor is not overwritten, malformed or incomplete JSON is rejected, and invalid Project metadata is surfaced as invalid descriptor data. P2-13 integrates descriptor creation with the shared atomic writer. Tests do not create final asset folders or a SQLite database.
## Diagnostics logging manual smoke test (P1-09)

Run this check on the documented Windows 11 x64 product-test environment using the packaged app:

1. Launch ShotBinder, visit Dashboard, Projects, and Settings, then close the window normally.
2. Inspect the app's Local Application Data directory under `ShotBinder/Logs`. Confirm a UTC-date-named `shotbinder-*.log` file was created or appended.
3. Confirm the file contains Information-level entries for application initialization, launch, main-window activation, navigation changes, and normal window close.
4. Confirm the current call sites do not write screenshot/clipboard payloads, image bytes, project names, or project content.
5. Relaunch ShotBinder and confirm the same day's file is appended rather than creating unbounded log files.

Rotation, maximum daily file count, retention cleanup, exception formatting, and concurrent-write behavior are covered by `ShotBinder.Infrastructure.Tests`. Record the Windows build, app build/commit, log-file location, and outcome in the implementation log and resume checkpoint. Do not attach a log file containing user data to an issue or PR without reviewing it first.

## Main window manual smoke test (P1-07)

Run this check on the documented Windows 11 x64 product-test environment after installing/building the packaged app:

1. Launch ShotBinder and confirm that the application window opens with the title "ShotBinder".
2. Confirm the restored client area starts at 1200 × 800 logical pixels.
3. Resize the window wider and taller, then smaller. Confirm it remains resizable and the outer app-window bounds cannot be reduced below 800 × 600 effective pixels. The minimum is enforced by the default OverlappedPresenter and converted to physical pixels using the current XamlRoot rasterization scale.
4. Close the window normally and confirm the application exits without an unhandled exception.
5. Relaunch once to confirm the startup path remains healthy.

Record the Windows build, app build/commit, each result, and any observed issue in the implementation log and resume checkpoint. A successful CI compile does not satisfy this interactive acceptance test. The initial client area is 1200 × 800 effective pixels. It is applied through `AppWindow.ResizeClient` after converting to physical pixels using `XamlRoot.RasterizationScale`. The minimum outer window bounds are 800 × 600 effective pixels, enforced through `OverlappedPresenter.PreferredMinimumWidth` and `PreferredMinimumHeight`, also converted to physical pixels. The DPI-dependent setup runs from the root Frame's `Loaded` event, because `XamlRoot` can be null before the element is attached to the live visual tree. Minimum constraints are recalculated when the XamlRoot rasterization scale changes. Do not add `Window.Width`, `Height`, `MinWidth`, or `MinHeight`: these are experimental Window sizing APIs and are not part of the pinned stable production SDK.

## Primary navigation manual smoke test (P1-08)

Run this check on the documented Windows 11 x64 product-test environment:

1. Launch ShotBinder and confirm Dashboard is selected by default and its landing content is displayed.
2. Select Projects from the left navigation pane. Confirm Projects becomes the selected destination and its landing content replaces Dashboard.
3. Select Settings using the built-in Settings item at the bottom of the navigation pane. Confirm Settings becomes selected and its landing content appears.
4. Switch between all destinations repeatedly. Confirm selection stays synchronized with displayed content and no stale page or duplicate navigation/back-stack behavior appears.
5. Use keyboard navigation to reach and activate Dashboard, Projects, and Settings. Confirm the same destinations load without requiring a mouse.
6. Resize the window, including a compact width, and confirm the navigation pane and destination content remain usable.

These are navigation-shell acceptance checks only. Project creation, capture/session workflows, preferences, and other destination-specific product behavior are not claimed by the placeholder landing pages. Record the Windows build, app build/commit, each result, and any observed issue in docs/IMPLEMENTATION_LOG.md and docs/RESUME_CHECKPOINT.md.

## Global exception boundary smoke test (P1-10)

Run on a disposable Windows 11 test build. Do not add permanent fault-injection controls to production UI.

1. In a temporary local-only Debug change, throw a known exception from a WinUI event callback. Launch the app, trigger the callback, and confirm the local diagnostics file receives a Critical entry for the WinUI/XAML boundary with exception type and stack metadata.
2. Confirm the recorded entry omits the exception message and all `Exception.Data` values. Use synthetic test strings only; never use real screenshot, clipboard, or project content in an injected exception.
3. Confirm the WinUI exception is not marked handled and that the framework's default failure behavior is preserved. Do not treat a process crash as a passed recovery test.
4. In a separate disposable test, cause an unhandled background-thread exception and confirm the AppDomain boundary records its type, stack, and `IsTerminating` flag before normal runtime termination.
5. Optionally exercise an unobserved faulted Task in a controlled test harness and confirm an Error entry is written. Do not force `SetObserved`; the runtime's configured escalation policy must remain unchanged.
6. Remove all temporary fault-injection code. Record the Windows build, app commit, log path, and observed result. A green CI build is not a substitute for this interactive Windows check.

The boundary is best-effort diagnostics, not a recovery layer. It cannot recover from process-corrupting failures and must not suppress unhandled UI/AppDomain exceptions.

## CI boundaries

GitHub Actions uses a Windows runner. Automated build and test checks run when ShotBinder.sln and test projects are present. Tests requiring an interactive Windows desktop must be identified explicitly and must not be reported as passing when they were skipped.

The workflow publishes a TRX summary to the job summary and retains build/test logs when a job fails. NuGet caching remains disabled until committed package lock files are available.

## Completion evidence

For each task, record the command, environment, pass/fail/skip result, and any manual validation still required in docs/IMPLEMENTATION_LOG.md and docs/RESUME_CHECKPOINT.md.


## Atomic file writer tests (P2-13)

`AtomicFileWriterTests` use isolated temporary project roots on the Windows CI runner. Verify that:
- Complete content is written to a project-relative destination through a unique temp file below `.shotbinder/staging/`.
- A caller can select a staging subdirectory below the canonical staging root.
- Existing destination files are preserved by default and are replaced only when explicitly requested.
- Writer failure preserves an existing destination or leaves a new destination absent, and removes temporary content.
- Cancellation during content generation prevents the final rename and cleans up the temporary file.
- Rooted paths, traversal segments, staging destinations, and staging directories outside `.shotbinder/staging/` are rejected.
- Concurrent create-only operations for the same destination produce one complete file without partial writes or silent overwrite.

The writer flushes the temporary file before its same-volume rename. Cancellation is honored before the rename; the rename itself is synchronous and is not interrupted once begun. `ProjectDescriptorStoreTests` continue to verify create-new descriptor behavior and round-trip serialization after the store is refactored to use the atomic writer.


## Project storage integration tests (P2-14)

`ProjectStorageIntegrationTests` use isolated temporary project roots on the Windows CI runner and real on-disk SQLite databases at `.shotbinder/project.db`. The tests exercise the combined Infrastructure storage workflow rather than substituting in-memory SQLite connections:

- Create a root `project.json` descriptor, initialize the SQLite schema, record its `PRAGMA user_version`, and persist Project and Session records.
- Write synthetic original-file bytes through `AtomicFileWriter` to the canonical `Originals/<session-id-N>/<capture-id-N>.png` path, using `.shotbinder/staging/captures`, then persist the matching `CaptureItem` metadata.
- Dispose the database connection and reopen the project. Confirm the descriptor, Project, Session, Capture row, schema version, and exact original bytes survive. Re-running schema initialization/version validation on reopen must remain idempotent.
- Simulate a failed atomic replacement after partial staged content is written. The previously committed original bytes and corresponding database metadata must remain intact, and temporary staging content must be removed.
- Open a second project root and database. Confirm that Project/Session/Capture rows and original files from the first project are not visible under the second root.

The integration-test connection string sets `Pooling = false`. Disposing a pooled SQLite connection can retain its underlying `project.db` file handle, which prevented Windows from deleting the isolated temporary project roots. Disabling pooling in this test helper makes connection disposal release the file handle and gives the close/reopen assertions a real close boundary; it does not change production connection policy.

Payloads are synthetic test bytes; these tests do not decode images or validate PNG encoding. They verify storage composition and completed-operation failure behavior, not process-crash recovery. Startup staging scans, interrupted-operation reconciliation, orphan cleanup, and missing-file policy remain assigned to P11-01 through P11-03.


## Dashboard empty-state manual smoke test (P3-01)

Run on the documented Windows 11 x64 product-test environment after building the packaged app:

1. Launch ShotBinder and confirm the Dashboard destination is selected by default.
2. Confirm the page heading, “No projects yet” empty-state title, and explanatory text are visible and readable.
3. Confirm the empty-state card remains centered and fits at the default 1200 × 800 client area, after resizing to the minimum supported window size, and at a compact but usable window width.
4. Switch between light and dark app themes and confirm the page background, card, icon, and text retain readable contrast through the WinUI theme resources.
5. Use keyboard navigation to move between Dashboard and Projects. Confirm the Dashboard content returns correctly and Projects/Settings continue to display their existing placeholder pages.
6. Confirm the empty state does not imply that project creation or capture activity is already available. Project creation and the project list are added by P3-02 and P3-03.

Record the Windows build, app commit, each result, and any observed issue in `docs/IMPLEMENTATION_LOG.md` and `docs/RESUME_CHECKPOINT.md`. A successful CI compile does not replace this interactive acceptance check.


## Project creation service tests (P3-02)

`ProjectCreationServiceTests` use isolated temporary project roots and real on-disk SQLite databases. Verify that:

- A project is created at the exact selected root, with `project.json`, `.shotbinder/project.db`, and the matching `Projects` row.
- The project display name is preserved exactly as entered; it is not filename-sanitized or appended as an extra directory below the selected root.
- The database has foreign-key enforcement enabled, the P2-08 baseline schema, and `PRAGMA user_version = 1`.
- Existing project descriptors and existing database files are rejected without changing their contents or creating replacement metadata.
- Blank project names are rejected before the project root or any metadata files are created.
- Concurrent attempts to create a project at the same root produce one complete project and one safe rejection, without overwriting the winner.

The service creates metadata only. It does not create the final Originals, Thumbnails, Derived, Comparisons, Exports, or Trash directories. It uses create-new semantics for the descriptor and database and attempts to remove only metadata created by a failed attempt.

## Create Project dialog manual smoke test (P3-02)

Run on the documented Windows 11 x64 product-test environment using the packaged app:

1. Open Dashboard and activate **Create project**. Confirm the modal dialog contains a project-name field and a folder-selection action.
2. Enter a display name containing valid punctuation, select a dedicated folder using the Windows folder picker, and create the project.
3. Confirm the dialog closes and Dashboard displays project-created confirmation. Confirm `project.json` and `.shotbinder/project.db` exist directly in the selected folder, with no extra nested folder named after the project.
4. Inspect `project.json` and the Projects table. Confirm the entered display name is preserved exactly, the project ID matches in both stores, and the descriptor does not contain RootPath.
5. Confirm SQLite `PRAGMA user_version` is 1 and the Projects row is present. Confirm the selected folder remains the project root.
6. Attempt to create another project in the same folder. Confirm ShotBinder refuses without changing the existing descriptor or database.
7. Cancel the dialog and the folder picker. Confirm no project metadata is written for a cancelled creation.
8. Try a folder where writing is denied, if available in the test environment. Confirm the dialog remains open and presents a readable error without exposing exception details or closing unexpectedly.

Record the Windows build, app commit, selected test-folder path (use a disposable test directory only), each result, and any observed issue in `docs/IMPLEMENTATION_LOG.md` and `docs/RESUME_CHECKPOINT.md`. Delete the disposable test project after validation. Automated CI tests do not replace this interactive acceptance check.


## Recent project catalog tests (P3-03)

`RecentProjectStoreTests` use temporary catalog files and real root `project.json` descriptors. Verify that:
- A registered project is persisted and can be listed by a new store instance.
- Recently registered projects appear first and registering the same project again does not duplicate its root.
- A deleted or replaced project root is omitted when its current descriptor no longer matches the stored project ID; registering the replacement makes it visible.
- A supplied Project object cannot be registered when its ID or metadata does not match the descriptor at its root.
- A malformed catalog is rejected without being overwritten.
- A project with a malformed descriptor is omitted without removing its catalog reference; restoring the descriptor makes it visible again.

The catalog lives under the current user's Local Application Data directory in production, outside project folders. It does not search the filesystem. Unavailable project roots are omitted from the current results but their references remain stored so they can reappear when accessible again.

## Projects list manual smoke test (P3-03)

Run on the documented Windows 11 x64 product-test environment using the packaged app:

1. Create two projects from Dashboard in separate disposable folders, then create sessions and capture metadata in at least one project. Confirm both projects appear newest registration first with correct display names, creation times, root paths, session totals, and capture totals. Confirm a project with zero sessions/captures shows zero values.
2. Navigate away and back, then close and relaunch ShotBinder. Confirm the same projects remain in the list.
3. Use **Refresh** after moving one project folder. Confirm the unavailable project is omitted while the other valid project remains visible.
4. Restore the moved project folder and refresh. Confirm the original project appears again with its original identity.
5. Replace a listed folder with a different valid project descriptor. Confirm the stale catalog entry is not mistaken for the replacement project.
6. Temporarily corrupt a disposable copy of the local catalog. Confirm the Projects page shows a readable error instead of crashing or silently overwriting the catalog. Restore the catalog after the test.
7. Select a listed project and confirm navigation opens its project detail page with the expected project identity and sessions; detailed P3-04 checks follow below.

Record the Windows build, app commit, test catalog location, each result, and any observed issue in `docs/IMPLEMENTATION_LOG.md` and `docs/RESUME_CHECKPOINT.md`. Use disposable project folders and restore or delete them after validation.


## Project summary count test (P3-03 follow-up)

A new Infrastructure test verifies that the read-only project summary query reports the correct number of sessions and captures across multiple sessions. It inserts only metadata rows; count calculation does not require original image files or thumbnail files to exist. Projects-page code keeps descriptor-backed entries visible when counts cannot be read and displays an explicit unavailable-count label.

## Project opening service tests (P3-04)

The packaged project configuration must emit `ShotBinder.exe`; verify that the MSIX manifest's `Application.Executable` value exactly matches the App assembly name. The source project remains `ShotBinder.App`.


The thirteen Infrastructure tests for `ProjectOpeningService` verify:

- An existing project opens and its sessions are loaded in the repository's deterministic order.
- A stale project object is rejected when the current root descriptor no longer matches the selected identity.
- A project database whose stored Projects row differs from `project.json` is rejected.
- A missing database is rejected.
- An unversioned or unsupported SQLite DDL version is rejected; the unsupported-version test verifies the stored `user_version` remains unchanged.
- Opening does not initialize or migrate the existing database; the service uses SQLite read-only mode.

## Project opening manual Windows smoke test (P3-04)

Run on the documented Windows 11 x64 product-test environment using the packaged app and disposable project folders:

1. Create a project and at least two sessions. Return to Projects and select the project row. Confirm the detail page shows the correct project name and root path.
2. Confirm session names, states, and start times match the selected project's database and are displayed in deterministic stored order. Verify an empty project shows the no-sessions state.
3. Use **Back to projects** and the primary Projects navigation item. Confirm both routes return to the Projects list and the list remains usable.
4. Close/relaunch ShotBinder and open the project again. Confirm the same project and sessions are loaded.
5. Use disposable copies to verify missing folder, missing database, damaged database, descriptor identity mismatch, and unsupported SQLite schema show a readable error without crashing.
6. Compare the project database and descriptor before and after opening. Confirm opening did not initialize tables, migrate the schema, update Project/session rows, or alter screenshot/project files. A successful open may update only the separate device-local recent-project catalog.
7. Confirm an inaccessible project can be retried after access is restored and no original project content is moved or deleted.

Record Windows build, app commit, project fixture, each result, and any issue in `docs/IMPLEMENTATION_LOG.md` and `docs/RESUME_CHECKPOINT.md`. Do not mark P3-04 complete until these checks and the Windows CI result are recorded.



## Project rename service tests (P3-05)

Nine Infrastructure tests for `ProjectRenameService` verify:

- A successful rename updates `project.json` and the SQLite Projects row, preserves stable identity, and allows the project to be reopened.
- The supplied display name, including punctuation and leading/trailing spaces, is preserved exactly.
- Blank/whitespace-only names are rejected without changing either metadata store.
- A stale selected Project is rejected when its descriptor has changed.
- A Projects row that does not match the root descriptor is rejected without rewriting the descriptor.
- A missing project database is rejected and is not recreated.
- An unsupported SQLite DDL version is rejected without renaming the project or changing the stored version.
- A same-name rename is a no-op and does not rewrite descriptor bytes.
- Failure to start atomic descriptor replacement rolls back the preceding SQLite row update.

## Project rename manual Windows smoke test (P3-05)

Run on the documented Windows 11 x64 product-test environment using the packaged app and disposable project folders:

1. Open a project from Projects and activate **Rename project**. Confirm the dialog is prefilled with the current name and keyboard selection/editing works.
2. Choose **Cancel**. Confirm the detail page and Projects list retain the original name.
3. Enter a valid new display name with punctuation and leading/trailing spaces, then choose **Rename**. Confirm ShotBinder preserves the exact value in the detail-page heading.
4. Return to Projects and confirm the updated name is shown. Close and relaunch ShotBinder, reopen the project, and confirm the new name persists.
5. Enter whitespace-only content. Confirm a readable validation message appears and neither metadata store changes.
6. Inspect `project.json` and the Projects row. Confirm both contain the new name and retain the same Project ID, CreatedUtc, RootPath, and SchemaVersion. Confirm the folder name, session/capture rows, and original screenshot files are unchanged.
7. Using disposable copies, verify missing database, unsupported schema, stale descriptor, mismatched Projects row, and an unwritable staging location result in readable recoverable errors and no partially committed rename.

Record the Windows build, app commit, disposable project fixture, and each result in `docs/IMPLEMENTATION_LOG.md` and `docs/RESUME_CHECKPOINT.md`. Do not mark P3-05 complete until the interactive dialog, cancellation, persistence, and error-path acceptance is recorded.



## Project deletion service tests (P3-06)

Eight Infrastructure tests for `ProjectDeletionService` verify:

- A complete project root is moved through an injected reversible recycler, preserving the descriptor, database, and original screenshot bytes in the destination.
- A stale selected Project is rejected without invoking the recycler.
- A Projects row that differs from the root descriptor is rejected without moving the root.
- A missing database is rejected and is not recreated.
- An unsupported SQLite DDL version is rejected without changing the version or moving the root.
- A volume root is rejected before any filesystem operation.
- A failed Recycle Bin operation leaves the project root and descriptor in place.
- Cancellation before the move prevents the recycler from being invoked.

A recent-project catalog test confirms that an entry whose root is temporarily unavailable is omitted from listing but retained, and that restoring the original directory makes the same Project ID/name visible again. The tests use an injected temporary-directory mover rather than modifying the real Windows Recycle Bin.

## Project deletion manual Windows smoke test (P3-06)

Run on the documented Windows 11 x64 product-test environment using disposable project folders only:

1. Create a project with at least one capture. Inspect its root descriptor, database, original image, thumbnails, and exports so their presence is known.
2. Open the project detail page and choose **Delete project**. Confirm the dialog identifies the project and root and explains that its entire contents will be moved to the Windows Recycle Bin.
3. Choose **Cancel**. Confirm the detail page and Projects list remain unchanged and every project file still exists.
4. Open the dialog again and choose **Move to Recycle Bin**. Confirm ShotBinder returns to Projects and the deleted project is no longer listed.
5. Inspect the Windows Recycle Bin. Confirm the complete project directory is present, including `project.json`, `.shotbinder/project.db`, original screenshots, thumbnails, and exports. Do not empty the Recycle Bin during this test.
6. Restore that exact directory from the Recycle Bin to its original root path, refresh Projects, and confirm the project reappears with the same Project ID and display name.
7. Confirm the deleted detail page is not reachable through the page Back stack after the move.
8. Using disposable project copies, verify stale descriptor, mismatched Projects row, missing database, unsupported schema, volume-root/reparse-root protection, and locked/inaccessible folder conditions produce readable errors and do not move the project unexpectedly.

Record Windows build, app commit, disposable project fixture, Recycle Bin location/outcome, and each result in `docs/IMPLEMENTATION_LOG.md` and `docs/RESUME_CHECKPOINT.md`. Automated tests validate orchestration with a fake recycler; only this manual acceptance validates the actual Windows Recycle Bin integration. Do not mark P3-06 complete until these checks are recorded.


## Session creation service tests (P3-07)

Infrastructure tests for SessionCreationService verify:

- First-session creation with a stable ID, selected Project ID, exact display name, Ready state, UTC start timestamp, null end timestamp, and SortOrder zero.
- Next SortOrder assignment within the selected Project and deterministic repository ordering.
- Rejection of null, empty, and whitespace-only names without inserting a row.
- Rejection of stale project selection and descriptor/database Projects-row mismatch without inserting a session.
- Missing database refusal without recreating the file.
- Unsupported SQLite DDL version refusal without changing PRAGMA user_version or inserting a session.
- SortOrder overflow refusal without adding a row.
- Cancellation before database access without a write.

The tests use temporary on-disk projects and SQLite databases. They do not exercise WinUI or interactive app launch.

## Session creation manual Windows smoke test (P3-07)

Run on the documented Windows 11 x64 product-test environment using disposable project folders:

1. Open a valid project from Projects. Confirm Create session is available on its detail page only after the project has loaded successfully.
2. Activate Create session. Confirm the dialog opens, the name field receives keyboard focus, and keyboard editing works.
3. Choose Cancel. Confirm no session row is added and the displayed list/count is unchanged.
4. Submit empty and whitespace-only names. Confirm validation is shown and the dialog stays open without writing.
5. Create a session with punctuation and leading/trailing spaces. Confirm the exact display name persists, its state is Ready, start time is UTC, end time is null, and SortOrder follows existing sessions.
6. On a project with no sessions, confirm successful creation replaces the empty state with the session list. Create more sessions and confirm display order matches SortOrder.
7. Close and relaunch ShotBinder, reopen the same project, and confirm names and ordering persist.
8. Using disposable project copies, verify stale descriptor, mismatched Projects row, missing database, unsupported schema, and database-write failure produce a readable error without a partially inserted session.

Record Windows build, app commit, project fixture, and each result in docs/IMPLEMENTATION_LOG.md and docs/RESUME_CHECKPOINT.md. Do not mark P3-07 complete until Windows CI and interactive acceptance are recorded.


## Session state machine tests (P3-08)

Core tests for `SessionStateMachine` verify:

- The full 4 × 4 current/next state matrix, including rejection of self-transitions, skipped transitions, and undefined enum values.
- Ready → Capturing, Capturing → Paused, Paused → Capturing, and completion from Ready, Capturing, or Paused.
- Completed is terminal and cannot transition to any other state.
- A successful transition returns a distinct immutable Session, preserves ID, Project ID, display name, StartedUtc, and SortOrder, and leaves the original instance unchanged.
- Completion requires an explicit timestamp with a zero UTC offset that does not precede StartedUtc.
- Non-completion transitions reject completion timestamps and preserve a null EndedUtc.
- An active session that already contains EndedUtc is rejected as inconsistent.

The state machine is platform-independent Core logic. These tests do not exercise WinUI session controls or persistence. P3-09 connects the state machine to the project detail controls through SessionLifecycleService.

## Session state machine manual test boundary

P3-08 is validated by deterministic Core tests and the Windows CI build/test workflow. No separate interactive acceptance gate applies to this Core-only task.


## Session lifecycle service tests (P3-09)

Infrastructure tests for `SessionLifecycleService` use disposable on-disk projects and SQLite databases. They verify:

- Ready → Capturing → Paused → Capturing → Completed transitions persist the state and completion timestamp. Session identity, owning Project ID, name, StartedUtc, and SortOrder remain unchanged.
- A Ready session can be completed without starting capture.
- Invalid transitions are rejected without changing the stored row.
- A stale session snapshot is rejected without overwriting a more recent state.
- A session belonging to another project is rejected.
- Stale project selection and a Projects-row/descriptor mismatch are rejected.
- A missing project database is not recreated; an unsupported schema is rejected without changing its version or session row.
- A session that no longer exists is rejected, and cancellation before database access does not mutate metadata.

These tests validate the Infrastructure transaction and repository integration. They do not launch the WinUI app or prove the interactive controls work.

## Session controls manual Windows smoke test (P3-09)

Run on the documented Windows 11 x64 product-test environment using disposable project folders:

1. Open a project with at least three sessions in Ready, Capturing, and Paused states. Confirm the detail page shows Start capture for Ready, Pause for Capturing, Resume for Paused, and Complete for all three states.
2. Activate Start capture. Confirm the selected session changes to Capturing and the primary action changes to Pause. Activate Pause and confirm the state changes to Paused and the action changes to Resume. Activate Resume and confirm the state returns to Capturing.
3. Complete one Ready session, one Capturing session, and one Paused session. Confirm each displays Completed, the completion time is recorded as UTC, and no Start/Pause/Resume/Complete controls remain for completed sessions.
4. Complete an empty Ready session without starting capture. Confirm it becomes Completed with EndedUtc at or after StartedUtc.
5. Close and relaunch ShotBinder, reopen the project, and confirm every state and completion timestamp persisted. Verify session ID, Project ID, name, StartedUtc, and SortOrder remain unchanged, and unrelated sessions were not modified.
6. Rapidly activate a lifecycle action and confirm overlapping transitions are prevented and no duplicate or partial update occurs.
7. Using disposable project copies, verify stale session snapshot, missing session, another project's session, stale project descriptor, mismatched Projects row, missing database, and unsupported schema show readable errors without partially changing the Sessions row.

Record the Windows build, app commit, project fixture, each result, and any observed issue in `docs/IMPLEMENTATION_LOG.md` and `docs/RESUME_CHECKPOINT.md`. Automated CI does not replace this interactive acceptance check. Do not mark P3-09 complete until the PR-head and post-merge Windows CI results and manual Windows acceptance are recorded.


## Capture status and counter placeholders manual Windows test (P3-10)

Run on the documented Windows 11 x64 product-test environment using a disposable project:

1. Open a project containing sessions in Ready, Capturing, Paused, and Completed states.
2. Confirm every session row shows **Capture status: Pending integration** and **Capture count: Not tracked yet**, together with the explanation that live values will appear when screenshot capture is implemented.
3. Confirm the placeholder does not display a numeric zero or imply that a clipboard listener is active or that a capture count has been queried.
4. Start, pause, resume, and complete sessions. Confirm the capture placeholders remain visible and do not change based on the lifecycle state.
5. Close and relaunch ShotBinder, reopen the project, and confirm the placeholders still render for each session.
6. Confirm the no-sessions empty state is unchanged. Check light/dark themes, keyboard operation of the existing session buttons, and layout at the 800 x 600 minimum window size.

P3-10 is presentation-only. The packaged WinUI CI build validates XAML compilation; it does not prove the visual result or keyboard/resize behavior. Record the Windows build, app commit, disposable fixture, and each manual result in the implementation log and resume checkpoint. Keep P3-10 unchecked until this acceptance is recorded. Live capture status and real counters remain outside this task.


## Clipboard listener host tests (P4-01)

Windows Infrastructure tests for `ClipboardListenerHost` verify:

- The host creates a valid invisible HWND for its message-only window.
- A `WM_CLIPBOARDUPDATE` message delivered to that HWND raises the managed `ClipboardUpdated` event and returns zero.
- A throwing event subscriber does not prevent later subscribers from running and does not allow an exception to cross the native window-procedure boundary.
- Multiple host instances own independent HWNDs; disposing one leaves the other intact.
- Disposal destroys the native window, releases the window class, is idempotent, and rejects disposal from a thread other than the one that created the window.

The tests send a synthetic `WM_CLIPBOARDUPDATE` message. They do not register the HWND with the system clipboard or change/read the real clipboard. Registration is P4-02 and removal is P4-03. The host must be created and disposed on the application's UI thread so its window shares the WinUI message pump.

P4-01 has no separate interactive UI acceptance gate because the native host lifecycle and message dispatch are exercised by the Windows-targeted Infrastructure tests. The packaged WinUI app is not yet wired to this host; app lifecycle integration remains later scope.


## Clipboard format listener registration tests (P4-02)

Windows Infrastructure tests for `ClipboardListenerHost.Register()` verify:

- A valid message-only window can be registered with the Windows clipboard format listener list through `AddClipboardFormatListener`.
- Registration state changes to true only after the native API reports success.
- Repeated registration calls on the same host are idempotent.
- Registration from a thread other than the window's owning thread is rejected without changing registration state.
- Registration after disposal throws `ObjectDisposedException`, and disposal clears the host's managed registration state.

The tests register only the test window. They do not open, read, replace, or otherwise modify clipboard contents. The registration test exercises the real Windows API on the Windows CI runner. Explicit `RemoveClipboardFormatListener` handling is P4-03; image-format inspection and clipboard data access remain later tasks.


## Clipboard format listener unregistration tests (P4-03)

Windows Infrastructure tests for `ClipboardListenerHost.Unregister()` verify:

- A registered host can be removed from the Windows clipboard format listener list and reports `IsRegistered == false`.
- Unregistration is idempotent, including calls on a host that was never registered.
- A host can be registered again after successful unregistration.
- Unregistration from a thread other than the HWND's owning thread is rejected without changing registration state.
- Calling unregistration after disposal throws `ObjectDisposedException`.
- Disposing a registered host unregisters it before destroying its message-only window.

The tests use only their own message-only HWND. They do not open, read, replace, or otherwise modify clipboard contents. The native API reports failure through its Boolean return value and Win32 last-error information. On unregistration failure, `Dispose()` aborts before destroying the HWND, preserves its registered state, and can be retried. The CI runner validates the Win32 registration/removal path; app pause/finish/shutdown wiring remains later integration work.


## Session clipboard gate tests (P4-04)

Windows Infrastructure tests for `ClipboardSessionGate` verify:

- A Ready, Paused, or Completed session keeps its dedicated host unregistered and does not forward synthetic `WM_CLIPBOARDUPDATE` messages.
- A Capturing session registers its host and forwards notifications to gate subscribers.
- Pausing unregisters the host and suppresses notifications; resuming registers it again. Completing a session unregisters it and suppresses further notifications.
- Session updates preserve one session/project identity, match immutable metadata, and follow the allowed transitions defined by `SessionStateMachine`.
- A host that was already registered is disabled when a gate is created for an inactive session.
- Updating and disposing the gate are restricted to the listener-owning thread. Disposal unregisters the host, detaches subscribers, and is idempotent.

These tests deliver synthetic window messages to the test HWND; they do not open, read, replace, or modify the real clipboard. The gate consumes persisted `Session` snapshots and controls registration/notification forwarding only. It does not inspect clipboard formats or copy image bytes; P4-05 and P4-06 provide those separate Infrastructure boundaries. The App does not yet compose the gate into its UI lifecycle. The caller must update the gate only with the session snapshot returned after a successful `SessionLifecycleService` transition.


## Clipboard image format detection tests (P4-05)

Windows Infrastructure tests for `ClipboardImageFormatDetector` use a fake `IClipboardFormatApi`; they do not register clipboard formats with Windows or read/change the real clipboard. They verify:

- Registered PNG, CF_DIBV5, CF_DIB, and CF_BITMAP are returned in the preferred order.
- Only formats reported as available are returned; no supported format produces an empty list.
- The detector continues with standard bitmap formats when PNG format registration returns zero.
- The PNG format is registered once per detector, while clipboard availability is checked again on each detection call.
- The detector rejects a null API adapter and does not query a zero format ID.

The production adapter uses `RegisterClipboardFormatW("PNG")` and `IsClipboardFormatAvailable`. It does not call `OpenClipboard`, `GetClipboardData`, `GlobalLock`, or copy/decode image bytes. The registered PNG format is preferred, followed by CF_DIBV5, CF_DIB, and CF_BITMAP. P4-06 owns retrieval and prompt copying of the selected format.


## Clipboard image data copy tests (P4-06)

Windows Infrastructure tests for `ClipboardDataCopier` use a fake `IClipboardDataApi`; they do not open, read, replace, or modify the real clipboard. They verify:

- The copier detects the currently available formats after opening the clipboard and copies the highest-priority retrievable representation.
- A failed preferred handle, zero-sized or oversized global memory block, or failed global lock falls through to the next available representation. A failed CF_BITMAP conversion returns no image result.
- HGLOBAL memory is copied into process-owned bytes and unlocked. The clipboard is closed on success, no-image results, and exceptions. Clipboard-owned handles are never freed.
- Clipboard-open contention is retried a bounded three times; failure to open returns no result without calling CloseClipboard.
- CF_BITMAP uses the dedicated bitmap-to-DIB adapter path rather than GlobalLock. The returned data is a top-down, 32-bit BI_RGB DIB.
- The 256 MiB maximum payload size is enforced before allocating or copying global memory. Calls from a thread other than the copier's creating thread are rejected.

The production adapter uses OpenClipboard, GetClipboardData, GlobalSize, GlobalLock, GlobalUnlock, and CloseClipboard for HGLOBAL formats. CF_BITMAP is copied to a DIB with GetObjectW/GetDIBits while the clipboard remains open. P4-07 owns image decoding, lossless PNG normalization, and file output. No app/UI capture-flow composition is introduced by P4-06.


## Clipboard image PNG conversion tests (P4-07)

Windows Infrastructure tests for `ClipboardImagePngConverter` use a fake clipboard API to copy fixed byte arrays into process-owned memory, then exercise the actual Windows Graphics Imaging decoder and PNG encoder. They verify:

- A valid PNG clipboard payload has its chunk ordering and CRC checksums validated, is decoded for pixel validation, and is then preserved byte-for-byte, including its existing metadata.
- CF_DIB and CF_DIBV5 payloads are wrapped as BMP containers, decoded, and encoded as lossless PNG. The DIB produced by the CF_BITMAP copy adapter follows the same conversion path.
- DIB header size/version, dimensions, planes, bit depth, compression, palette bounds, V5 profile bounds, and uncompressed pixel-array length are validated before decoding.
- Truncated or unsupported DIB data, malformed PNG data, and images larger than the 64-million-pixel limit are rejected.
- Cancellation is observed before image decoding and between decode/encode stages.

These tests do not access the real clipboard or write to disk. They validate Windows' built-in bitmap and PNG codecs on the Windows test runner. The converter returns complete PNG file bytes and dimensions in memory; P4-08 owns project-local staging and verification.


The PNG tests verify that chunk integrity is checked independently of the WIC decoder: changing compressed IDAT data without updating that chunk's CRC is rejected. Full pixel decoding still occurs before preserving valid source bytes.

## Capture file staging tests (P4-08)

Windows Infrastructure tests for `CaptureFileStager` use a PNG image produced by the P4-07 converter and a temporary project root. They verify:

- The PNG is written through `.shotbinder/staging/captures`, read back byte-for-byte before promotion, and atomically placed at `Originals/<session-id-N>/<capture-id-N>.png`.
- Returned `StagedCaptureFile` metadata matches the verified path, source format, dimensions, byte size, and MIME type.
- An existing capture destination is not overwritten; invalid empty IDs are rejected before creating project files; cancellation before writing leaves the project root untouched.
- `AtomicFileWriter` invokes its read-only staged-file verifier before the final rename. If verification throws, the final destination remains absent and the temporary file is removed.

The tests use temporary project roots and do not create SQLite records or access the real clipboard. P4-09 owns capture metadata persistence.

## Capture metadata commit tests (P4-09)

Windows Infrastructure tests for `CaptureCommitService` use project roots created in temporary directories, synthetic sessions, a fake clipboard byte source, and the real Windows PNG codec. They verify:

- A validated, staged original is rechecked byte-for-byte before a `CaptureItem` is committed; its SHA-256 fingerprint, UTC timestamp, method, source application, dimensions, byte size, MIME type, and canonical paths round-trip through SQLite.
- The next sequence is allocated per session and remains one-based; different sessions each start at sequence one.
- Commits are rejected for Ready/Paused sessions, stale session snapshots, a session from another project, or stale/project-mismatched descriptor/database metadata.
- Missing originals, altered original bytes, unsupported database schema versions, non-UTC timestamps, and duplicate capture IDs are rejected. A duplicate insert leaves the previously committed row unchanged.
- Cancellation is honored before database persistence. Tests do not open the real clipboard, create thumbnails, or depend on a local interactive app session.

`CaptureRepository.CreateAsync` has a caller-transaction overload so the session-sequence read and capture insert participate in the same metadata transaction. P4-09 does not delete final original files after a metadata failure; P11-01 owns orphan recovery.


## Global shortcut tests (P4-10)

Windows Infrastructure tests cover the configurable shortcut boundary:

- `GlobalHotkeyGesture` validates supported modifier flags, requires Ctrl or Alt, rejects Windows-key modifier combinations, F12, and the Windows Snipping Tool combination, formats shortcut labels deterministically, and parses supported key labels.
- `HotkeySettingsStore` returns the default when no settings file exists, saves/reloads selections, rejects malformed JSON or invalid stored gestures, and removes temporary files after a completed save.
- `GlobalHotkeyHost` creates an invisible message-only HWND, registers one gesture with `MOD_NOREPEAT`, is idempotent for the same gesture, requires explicit unregistration before replacement, preserves state on failed unregister, routes the matching `WM_HOTKEY` ID, isolates subscriber failures, enforces owner-thread use, and unregisters before destroying the window. Native registration is supplied by a fake API in tests; HWND creation and window-procedure dispatch use Windows.
- `GlobalHotkeyService` loads/registers saved preferences, reports startup conflicts without failing service creation, persists updates, restores the previous registration when a new registration or settings save fails, and forwards the event that requests main-window activation.

## Global shortcut manual Windows smoke test (P4-10)

Run on the documented Windows 11 x64 product-test environment:

1. Launch ShotBinder with no existing `%LOCALAPPDATA%/ShotBinder/settings.json`. Confirm the default **Ctrl + Alt + S** registration succeeds and the app remains open.
2. Open Settings. Confirm the current shortcut is shown and the modifier/key selectors reflect it. Confirm only Ctrl/Alt/Shift modifier combinations are offered and no Windows-key combination is selectable.
3. Change the shortcut to a different unused combination, save it, and confirm the success status and updated current-shortcut label. Confirm the preference file is created outside all project roots.
4. Switch to another application and press the configured shortcut. Confirm the ShotBinder window is activated. Hold the combination briefly and confirm it does not repeatedly trigger.
5. Restart ShotBinder. Confirm the saved combination is loaded and registered without requiring the user to open Settings.
6. Arrange for another application or test utility to own a candidate combination. Confirm ShotBinder still launches, reports that the shortcut is unavailable, and remains usable. Attempt to change to a conflicting combination and confirm the previous shortcut remains active after the failed change.
7. Verify Win + Shift + S continues to open Windows Snipping Tool and no Windows-key combination is offered in ShotBinder. Verify F12 is not offered.
8. Close ShotBinder and confirm the global shortcut is unregistered so another process can claim it.

Record the Windows build, app commit, shortcut tested, conflict fixture, and each result in `docs/IMPLEMENTATION_LOG.md` and `docs/RESUME_CHECKPOINT.md`. Packaged WinUI CI verifies compilation and automated Infrastructure tests exercise the native window/adapter boundary, but neither replaces the interactive test. PR-head Windows run [#51937185753](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51937185753) passed 380 tests (127 Core + 253 Infrastructure, 0 failed, 0 skipped) and the Release build with 0 warnings/errors. Keep P4-10 unchecked until the interactive manual acceptance above is recorded.


## System tray manual Windows smoke test (P4-11)

Run on the documented Windows 11 x64 product-test environment:

1. Launch ShotBinder and confirm a single ShotBinder icon appears in the Windows notification area. Confirm startup succeeds if tray registration is unavailable and that the application logs the failure.
2. Left-click the tray icon and confirm the main window is visible and activated. Confirm keyboard selection of the icon's default action also opens the window when supported by Windows.
3. Right-click the tray icon and confirm the menu contains **Open ShotBinder** and **Exit ShotBinder**. Select Open and confirm the window is restored and activated.
4. Close the main window with its title-bar close button. Confirm the process remains available and the tray icon remains present. Use the tray icon to restore the window.
5. Trigger the configured global hotkey while the window is hidden. Confirm ShotBinder is shown and activated.
6. Select Exit from the tray menu. Confirm the icon is removed, the process exits, and the global shortcut is released so another process can register it.
7. Restart ShotBinder and confirm exactly one tray icon is created. Restart Windows Explorer while ShotBinder is running and confirm the icon is re-added without creating duplicates.
8. Confirm no tray icon remains after normal process exit or failed tray initialization.

Record the Windows build, app commit, each action, and result in `docs/IMPLEMENTATION_LOG.md` and `docs/RESUME_CHECKPOINT.md`. Hosted Windows CI verifies compilation and automated native-boundary tests but does not replace the interactive shell/taskbar check. Keep P4-11 unchecked until this smoke test is recorded.


## Capture notification manual Windows smoke test (P4-12)

Run on the documented Windows 11 x64 test machine with ShotBinder installed as its packaged MSIX. Run as a standard, non-elevated user. Complete this test after P4-15 connects clipboard intake to the App-owned `CaptureCommitService`.

1. Launch ShotBinder, open a project, create or select a session, and start capture.
2. Commit one valid screenshot through the active capture pipeline. Confirm one Windows app notification appears with the generic **Screenshot captured** title and the session-local capture sequence.
3. Confirm the notification does not expose the project name, session name, source application name, full file path, image bytes, or screenshot content.
4. Commit a second screenshot and confirm its notification sequence increments once. Confirm there is no notification before a successful metadata commit.
5. Use a disposable test fixture to cause metadata commit to fail after staging. Confirm no success notification appears and no capture metadata row is inserted.
6. Click a notification while ShotBinder is running. Confirm the main window is shown and activated. Then close the app, click a retained notification, and confirm Windows launches ShotBinder through the packaged notification activation path and the main window is shown.
7. Confirm capture remains usable when notifications cannot be registered or shown. Optionally repeat under elevated/admin execution only to confirm a missing toast does not fail the capture operation. Windows may suppress notifications silently in this unsupported mode, so do not require a diagnostic log for that absence and do not use elevated execution as the acceptance baseline.
8. Exit ShotBinder and confirm notification activation registration is removed during shutdown and a later fresh notification can launch the app again.

Record the Windows build, package/app version, app commit, each action, and result in `docs/IMPLEMENTATION_LOG.md` and `docs/RESUME_CHECKPOINT.md`. Hosted Windows CI can verify compilation and the post-commit event tests, but it does not replace the interactive notification test. Keep P4-12 unchecked until the end-to-end smoke test is recorded.


## Pause and undo latest capture manual Windows smoke test (P4-13)

Run on the documented Windows 11 x64 test machine with a packaged ShotBinder build and a disposable test project.

1. Create a Ready session. Confirm the Undo latest capture action is not shown. Start capture and confirm the action appears.
2. Capture at least three screenshots. Undo once and confirm only the newest capture metadata and original image are removed; earlier captures remain byte-for-byte intact. Repeat and confirm one capture is removed per invocation.
3. Pause the session. Confirm the clipboard intake path stops accepting new captures while Paused, but Undo latest capture remains available. Undo the latest saved capture and confirm the session remains Paused.
4. Resume the session. Confirm clipboard intake resumes and a new capture can be committed and undone.
5. Complete the session. Confirm Undo latest capture is hidden. Invoke the service-level test for Ready/Completed rejection as part of the test suite.
6. Add a disposable derived-asset or comparison reference to a capture, then attempt to undo that capture. Confirm the database rejects deletion and ShotBinder restores the original file and leaves capture metadata intact.
7. Open the project again and confirm the remaining capture rows and original files agree. Confirm the private undo staging directory is empty after successful operations.
8. Repeat with no captures. Confirm the action reports that there is nothing to undo and changes no project data.

Record the Windows build, app commit, each action, and result in `docs/IMPLEMENTATION_LOG.md` and `docs/RESUME_CHECKPOINT.md`. Hosted Windows CI verifies transactional service behavior and rollback; it does not replace the interactive Pause/Resume and confirmation-dialog test. Keep P4-13 unchecked until this acceptance is recorded.


## Manual image import manual Windows smoke test (P4-14)

Run on the documented Windows 11 x64 test machine with a packaged ShotBinder build and a disposable project.

1. Open a project with Ready, Capturing, Paused, and Completed sessions. Confirm **Import image** is visible only on the Capturing session.
2. Start with a valid PNG file. Choose Import image, select the file in the Windows picker, and confirm the capture appears as the next session sequence. Confirm the source file remains at its original path with identical bytes.
3. Repeat with JPEG, BMP, GIF, and TIFF images. Confirm each accepted image is normalized to a PNG in the project's canonical Originals path and its capture metadata uses ManualImport.
4. Confirm GIF import uses the first frame. Confirm large images above the documented 64-million-pixel limit are rejected without committing a capture.
5. Select a corrupt or non-image file with an image extension. Confirm import fails with a clear error and no capture metadata row or final original file is created.
6. Open the picker and cancel. Confirm no capture or metadata change occurs. Confirm an import attempt cannot proceed when the session is Paused or Completed.
7. After a successful import, reopen the project and confirm capture metadata and original bytes remain consistent. Confirm the generic post-commit capture notification follows the normal notification path.
8. Confirm the selected source file remains unchanged after both successful and failed imports.

Record the Windows build, app commit, selected formats, each action, and result in docs/IMPLEMENTATION_LOG.md and docs/RESUME_CHECKPOINT.md. Hosted Windows CI verifies WIC decoding, staging/commit integration, formatting, and XAML compilation; it does not replace the interactive file-picker and session-state test. Keep P4-14 unchecked until this smoke test is recorded.


## Twenty-screenshot clipboard proof manual Windows smoke test (P4-15)

Run on the documented Windows 11 x64 test machine using the installed packaged ShotBinder build and Snipping Tool. Use a disposable project and a standard, non-elevated user account.

1. Open a project and create a new session. Start capture and confirm the card reports **Listening for screenshots**, shows a zero capture count, and exposes the Pause and Import image actions.
2. Open Snipping Tool. Copy one new screenshot and wait until the session count increments to one. Repeat with 19 additional distinct screenshots, waiting for each count increment before copying the next. Confirm sequences progress from 1 through 20.
3. Confirm the project contains 20 canonical PNG originals under `Originals/<session-id-N>/`. Compare the metadata count to the number of files. Verify all 20 database records have positive dimensions/byte sizes, `Clipboard` capture method, and SHA-256 hashes. Open a sample of the originals and compare them to the screenshots copied.
4. Confirm one generic Windows app notification is submitted after each successful metadata commit. Check that notification content does not expose project names, source application names, file paths, or screenshot contents.
5. Pause the session. Confirm the card reports Paused and a new clipboard screenshot does not change the count. Resume and confirm the listener resumes and the next copied screenshot increments the count.
6. Complete the session. Confirm the listener stops and the count remains unchanged after subsequent clipboard changes. Confirm the Import image, Pause/Resume, and Undo controls follow their documented state rules.
7. Start a fresh Capturing session, hide ShotBinder to the system tray, and copy another screenshot. Confirm the count and notification update while the window is hidden. Reopen from the tray.
8. Exit from the tray menu. Confirm the active session is persisted as Paused before the listener is released. Relaunch ShotBinder, reopen the project, and confirm the persisted count and session state are correct.
9. Copy an unsupported clipboard payload and a corrupt image payload. Confirm no capture row or original file is created and the failure is reported. Exercise queue-full behavior by copying several screenshots faster than the application can process them; confirm the queue stays bounded and the UI reports that processing is still in progress instead of growing without limit.

Record the Windows version/build, packaged app version, integration commit, the 20 screenshot sequence, file/metadata checks, notification behavior, Pause/Resume/Complete behavior, tray behavior, Exit/relaunch state, and failures in `docs/IMPLEMENTATION_LOG.md` and `docs/RESUME_CHECKPOINT.md`. The hosted CI test `ProcessesTwentyClipboardUpdatesIntoTwentyVerifiedCaptureRecords` uses synthetic clipboard data and proves the native-window-to-database pipeline; it does not replace this real Snipping Tool acceptance.

**Manual acceptance complete (2026-12-28):** the user confirmed the real Snipping Tool capture and lifecycle checks described above pass. The duplicate-capture issue is tracked separately and closed in issue #81.


## Thumbnail generation Infrastructure tests (P5-01)

The Windows Infrastructure suite exercises `CaptureThumbnailGenerator` through the shared `IImageProcessor` contract and its `WindowsImageProcessor` WIC adapter:

- A 1280 × 640 PNG becomes a 320 × 160 PNG, keeps its aspect ratio, returns the expected MIME type/extension and a bounded encoded size, and leaves the original bytes unchanged.
- An 80 × 50 PNG remains 80 × 50; the generator never enlarges a small original.
- A 1000 × 333 source produces dimensions rounded to 320 × 107, with neither side exceeding 320 pixels.
- Corrupt image content and empty files are rejected.
- A missing original file is rejected and a pre-cancelled operation honors cancellation before opening the source.
- The P5-01 generator returns only in-memory PNG data. These tests do not write into the project's `Thumbnails/` directory or update capture metadata; those behaviors belong to P5-02.



## Image-processing contract tests (P7-01)

- Core tests verify that `ImagePixelBuffer` copies its input, exposes the expected BGRA8 stride, and rejects inconsistent dimensions/buffer lengths.
- Core tests verify bounded thumbnail options, JPEG-only quality settings, and the MIME type/extension metadata returned by encoded-image values.
- Windows Infrastructure tests exercise metadata inspection, pixel decode, bounded no-upscale PNG thumbnails, aspect-ratio-preserving resize, JPEG encoding, and cancellation through `WindowsImageProcessor`.
- Existing P5-01 thumbnail-generation tests continue to verify that the adapter preserves the original file and returns bounded PNG bytes for the persistence workflow.
- Windows CI PR-head run [#52914123378](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52914123378) and post-merge run [#52914493895](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52914493895) each passed 179 Core tests and 333 Infrastructure tests (512 total, 0 failed, 0 skipped), along with formatting and Release build.

## Thumbnail persistence Infrastructure tests (P5-02)

The Windows Infrastructure suite verifies the thumbnail persistence service against a real project database and filesystem:

- A committed capture receives a PNG at the exact `CaptureItem.ThumbnailPath`. The stored file has a valid PNG signature and bounded output size; the original file bytes and the complete capture metadata row remain unchanged.
- An existing stale/corrupt thumbnail is atomically replaced by a regenerated PNG.
- If the original file bytes no longer match the SHA-256 recorded in capture metadata, generation is rejected and no thumbnail is created.
- If the capture has already been undone, persistence is rejected and no thumbnail is recreated.
- A concurrent thumbnail generation and Undo operation share the capture-operation gate. When Undo completes, neither the original nor thumbnail remains and the capture row is absent.
- Atomic writer verification reads the fully flushed staging file before promotion. A failed verification or write must not replace the existing thumbnail.


## Bounded thumbnail cache Infrastructure tests (P5-03)

The Windows Infrastructure suite exercises `ThumbnailBitmapCache` with decoded BGRA8 `SoftwareBitmap` instances:

- The default capacity is 64 MiB and the initial count/decoded-byte usage is zero.
- Adding a bitmap stores an independent cache-owned copy. Disposing the input or a caller-owned cache-hit copy does not invalidate the resident entry.
- A cache hit promotes an entry to most-recently-used. Adding another bitmap when the byte budget is full evicts the least-recently-used entry and disposes it.
- Replacing an existing project/capture key updates the decoded byte accounting and keeps the entry count stable.
- An individual bitmap larger than the cache capacity is rejected without evicting entries already resident.
- Project ID and capture ID are both part of the key.
- Remove and Clear dispose cached bitmaps and reset the byte count.
- Empty IDs, null inputs, non-BGRA8 formats, and invalid capacities are rejected.
- Dispose is idempotent, resets memory accounting, and rejects future cache operations.

The cache accounts each resident BGRA8 bitmap as width × height × four bytes. Caller-owned copies returned by `TryGetCopy` are separate allocations and must be disposed by the caller.


## Screenshot gallery manual Windows smoke test (P5-04)

Run the packaged app on the documented Windows 11 x64 test machine using a disposable project. P5-04's manual acceptance is now recorded as complete based on the user's confirmation that all visible behaviors below pass:

1. Open a project with at least two sessions and several committed captures in one session. Activate **View screenshots** for that session. Confirm the cards appear in persisted sequence order, with the sequence label and stored filename for each capture.
2. Confirm previews are sourced from the persisted PNG files under the project's `Thumbnails/` directory. Confirm the gallery does not open or alter the original images under `Originals/`.
3. Open an empty session. Confirm a readable empty-state message appears and no image controls are shown.
4. Using a disposable project copy, remove one thumbnail and corrupt another. Confirm those cards show preview placeholders while the remaining valid thumbnails still render and the project remains open.
5. While a session is Capturing, add a screenshot and open or refresh the gallery. Confirm the committed capture appears in sequence order. If thumbnail generation is still pending, confirm the placeholder is replaced after **Refresh**.
6. Use **Undo latest capture** for the selected session. Confirm the newest gallery item disappears after refresh and the project's cache entry is not reused.
7. Collapse the gallery and navigate away from the project. Confirm displayed preview resources are released and reopening the session can reload its persisted thumbnails.
8. Confirm gallery operations remain read-only with respect to capture metadata and never modify original screenshot bytes. Record any missing/corrupt preview as a preview issue, not as a failed original capture.

**Manual acceptance complete (2026-12-28):** the user confirmed the full gallery checklist, including missing/corrupt placeholders, live additions, Undo, collapse/navigation resource cleanup, and project/original integrity, is passing.

P5-04 uses a non-virtualized grid. Do not use a 500-capture stress result to claim the P5-05 virtualization acceptance; that task owns visible-item virtualization and the large-gallery test.


## Virtualized gallery manual Windows smoke test (P5-05)

Run the packaged app on Windows 11 x64 with a disposable project containing at least 500 committed captures and valid persisted thumbnails:

1. Open the session gallery. Confirm capture metadata appears in sequence order and the nested gallery viewport scrolls independently without expanding the entire outer project page.
2. Use the WinUI Live Visual Tree/debugger to inspect the `ItemsRepeater`. Confirm only a bounded set of viewport/near-viewport item elements are realized at once; the number of realized elements must not grow to 500 merely because the metadata collection has 500 entries.
3. Scroll from the first captures to the last captures and back. Confirm cards are recycled, visible previews match their sequence and filename, and no previously visible image remains attached to a different capture after recycling.
4. Scroll rapidly while previews are decoding. Confirm clearing an element cancels its outstanding request, stale requests cannot assign their result to a recycled element, and no unhandled XAML/WinRT exception occurs.
5. Collapse the gallery during thumbnail decode, reopen it, use Refresh, and navigate away. Confirm pending requests stop, displayed `SoftwareBitmapSource` objects are released, and reopening safely reloads the visible previews.
6. Inspect the App-owned `ThumbnailBitmapCache.CachedBytes` and `Count` while scrolling. Confirm resident decoded bytes never exceed the 64 MiB capacity, and that the cache evicts least-recently-used entries as new visible thumbnails are loaded.
7. Use a disposable copy with missing/corrupt thumbnail files. Confirm only those cards show **Preview unavailable** and other visible images continue loading.
8. Record Windows build, app commit, fixture size, peak realized element count, maximum `CachedBytes`, and any scrolling/recycling issue in the implementation log and resume checkpoint.

Do not use this manual test to claim a measured process-RAM bound. The 64 MiB figure is the resident decoded-bitmap cache budget; UI framework objects and temporary decode/display copies are separate allocations.

**Manual acceptance complete (2026-12-28):** the user confirmed the large-gallery performance test, including the 500-capture virtualization scenario, is passing. No precise peak process-RAM or realized-element measurement was supplied, so no such metric is claimed.

## Single-selection gallery manual Windows smoke test (P5-06)

Run the packaged app on Windows 11 x64 with a disposable project containing one session and at least 20 committed captures with valid persisted thumbnails.

1. Open **View screenshots**. Confirm the gallery initially reports **No screenshot selected** and no card has the selected outline.
2. Use the mouse to select one card. Confirm the card shows the accent selection outline, its toggle state is checked, and the gallery status reports the selected capture sequence.
3. Select a different card. Confirm only the new card remains checked/outlined and the previous card returns to its unselected appearance. Click the selected card again and confirm it remains the single selection rather than clearing to an ambiguous multi-selection state.
4. Click the first capture card to give the gallery keyboard focus. Press **Tab** repeatedly. Confirm focus advances through capture cards in gallery data/reading order and does not jump to Dashboard or Projects while there are more cards in the repeater. Press **Shift+Tab** and confirm focus moves to the previous capture card.
5. With a card focused, press **Space** or **Enter**. Confirm that focused card becomes the selected capture, with the accent outline and status label. Move focus to another card with Tab and press Space/Enter; confirm only that card is selected. Focusing a card must not activate the primary sidebar.
6. Use the **Left**, **Right**, **Up**, and **Down** arrow keys to move focus directionally between cards in the grid. Confirm focus remains within the gallery and selection changes only when Space/Enter is pressed.
7. After the final capture card, press Tab. Confirm focus leaves the gallery normally; the app must not change page merely because a sidebar item receives focus. Press Shift+Tab to return into the gallery.
8. Scroll the selected card out of the realized viewport and back. Confirm the same capture remains selected. Scroll through enough items to cause card recycling and confirm no other capture inherits the selected outline or checked state.
9. Select a capture and press **Refresh**. Confirm selection is preserved when that capture still exists in the refreshed metadata. Remove the selected capture from a disposable copy before refresh and confirm the selection resets when the capture is no longer present.
10. In a Capturing or Paused session, select the newest capture and use **Undo latest capture**. Confirm the removed card disappears, the selection label resets, and no stale selected outline remains. Repeat with a different selected capture to confirm removing an unselected latest capture does not transfer selection to another item.
11. Collapse the gallery and reopen it. Confirm selection starts empty. Open a different session and return, then navigate away and reopen the project; confirm selection remains transient and is not restored across these gallery lifetimes.
12. Verify selection and refresh do not change capture metadata, sequence order, original screenshot bytes, or thumbnail files. Confirm no full-resolution original is opened when selecting a card.

Record the Windows build, app commit, fixture size, pointer/keyboard results, selected-capture sequence, refresh/recycle/Undo behavior, and database/original-file integrity in `docs/IMPLEMENTATION_LOG.md` and `docs/RESUME_CHECKPOINT.md`.

**Manual acceptance complete (2026-12-28):** the user confirmed the full P5-06 interaction and integrity checklist passes, including mouse/keyboard selection, Tab/Shift+Tab, arrows, Space/Enter, exclusive selection, refresh/recycling, Undo, lifecycle clearing, and no mutation of capture/original data.

**Manual keyboard-focus result (2026-12-28):** The user confirmed that gallery keyboard navigation now works after PR #84. The merged change sets `ItemsRepeater.TabFocusNavigation=Local`, enables XY focus navigation, makes each capture card a tab stop, and disables NavigationView selection-following-focus. PR #84 merged as `3bbee4a645b23ec97157b686323ae44bd2339a60`; Windows CI run [#52331326743](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52331326743) and MSIX packaging run [#52331326718](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52331326718) passed. The user subsequently confirmed the remaining P5-06 selection, recycling, Undo, lifecycle, and integrity checks also pass.




## Multi-selection gallery manual Windows smoke test (P5-07)

Run the packaged app on Windows 11 x64 with a disposable project containing one session and at least 20 committed captures with valid persisted thumbnails.

1. Open the gallery. Confirm the status says **No screenshot selected**.
2. Click Capture 2 normally. Confirm only Capture 2 is selected and the status says **Selected: Capture 2**.
3. Hold **Ctrl** and click Capture 5. Confirm Capture 2 and Capture 5 are both selected and the status reports **2 captures selected**.
4. Hold **Ctrl** and click Capture 5 again. Confirm Capture 5 is removed from the selection while Capture 2 remains selected.
5. Click Capture 3 normally to establish a new range anchor. Hold **Shift** and click Capture 7. Confirm Captures 3 through 7 are selected in sequence.
6. With Capture 3 still the anchor, Shift-click Capture 5. Confirm the range shrinks to Captures 3 through 5 rather than leaving Captures 6 and 7 selected.
7. Hold **Ctrl+Shift** and click Capture 9. Confirm the range 3 through 9 is added to the current selection rather than replacing it.
8. Focus any capture card and press **Ctrl+Space**. Confirm the focused capture is toggled into/out of the selection without changing other selected captures. Press **Ctrl+A** and confirm every capture in the gallery becomes selected and the count equals the gallery capture count.
9. Press **Escape**. Confirm all selection outlines clear and the status returns to **No screenshot selected**.
10. Select at least three non-adjacent captures with Ctrl+click, then press **Refresh**. Confirm every still-existing selected capture remains selected. Remove one selected capture from a disposable copy and refresh; confirm only the removed ID is dropped from selection.
11. In a Capturing or Paused session, select multiple captures including the newest, then use **Undo latest capture**. Confirm only the newest capture is removed; all other selected captures remain selected. Repeat with the newest capture unselected and confirm selection is unchanged.
12. Collapse and reopen the gallery. Confirm the selection resets to empty. Recycle cards by scrolling and confirm selected state stays attached to the correct capture IDs.
13. Verify that multi-selection is transient UI state only: it must not alter capture metadata, order, original screenshots, or thumbnail bytes. Confirm no bulk action is accidentally invoked by Ctrl/Shift selection.
14. Use Tab/Shift+Tab and arrow keys after multi-selecting. Confirm keyboard focus navigation from P5-06 remains functional and focus alone does not alter selection.

**Expected behavior:** a plain click replaces selection; Ctrl toggles individual membership; Shift creates a contiguous range from the anchor; Ctrl+Shift adds a range; Ctrl+A selects all; Escape clears. Refresh preserves IDs that still exist, Undo removes only the deleted capture from the selection, and collapsing the gallery clears the transient selection.

Record Windows build, app package version, app commit, fixture size, selected capture sequences for each operation, keyboard/mouse results, refresh/Undo behavior, and integrity checks in the implementation log and resume checkpoint. Keep P5-07 unchecked until this packaged manual test passes.

## Drag/drop gallery reorder manual Windows test (P5-08)

Run this procedure in the same packaged Windows test cycle as the P5-07 multi-selection test, using a disposable project with one session and at least 20 committed captures and valid thumbnails. The expected package for this implementation is **0.1.11.0 or later**.

1. Expand the gallery and confirm capture cards are in their persisted sequence order.
2. Drag a card from an earlier sequence onto a later card. Confirm it is placed immediately before the target and all visible sequence labels update to contiguous one-based positions.
3. Drag a later card onto an earlier card. Confirm the reverse-direction move persists and no duplicate or missing capture appears.
4. Refresh the gallery. Confirm the manually chosen order remains unchanged.
5. Collapse the gallery, reopen it, and navigate away/back to the project. Confirm the persisted order remains unchanged after reloading metadata.
6. Select multiple captures using P5-07 Ctrl/Shift selection and attempt to start a drag from the multi-selection. Confirm the drag is rejected with a clear message; no second capture is moved implicitly. Clear the multi-selection and confirm single-card drag/drop works.
7. Confirm a capture cannot be dropped into a different session and dropping a card onto itself makes no change.
8. Verify that drag/drop changes only the persisted display sequence. Capture IDs, timestamps, original-file paths, thumbnail paths, hashes, original bytes, and thumbnail bytes must remain unchanged.
9. In a Capturing or Paused session, create at least one new screenshot after reordering. Confirm the new capture is appended after the current gallery order.
10. Reorder the chronologically newest capture to the beginning of the gallery, then use Undo latest capture. Confirm Undo removes that newest capture by capture time rather than whichever capture appears last visually. Confirm the remaining cards are renumbered contiguously and their files remain intact.
11. Repeat after Refresh and check that selection remains attached to stable capture IDs rather than visual positions.

**Expected behavior:** a valid same-session drop moves one capture immediately before the target. Reorder persists to SQLite, survives Refresh and project reopen, does not move or rewrite image files, and is serialized with capture commit/thumbnail/Undo. Multi-selection is not treated as a bulk move. Undo remains chronological and compacts remaining display sequence numbers.

Record package version, Windows build, app commit, fixture capture count, source/target capture IDs, final ordered IDs, Refresh/reopen result, new-capture append result, Undo result, and original/thumbnail hash checks in the implementation log and resume checkpoint. P5-07 and P5-08 remain unchecked until the combined batched manual acceptance passes.

## Capture rename manual Windows test (P5-09)

Run this procedure together with the P5-07 multi-selection and P5-08 drag/drop reorder tests on the packaged Windows test build 0.1.12.0 or later, using a disposable project with at least 20 captures and valid thumbnails.

1. Open the gallery and note a capture's automatic label, sequence, original filename, and thumbnail preview.
2. Focus the capture and press F2. Confirm the Rename screenshot dialog opens with the current display name (blank for an automatically named capture).
3. Enter a descriptive name with leading/trailing spaces and save. Confirm the name is trimmed and displayed on that card while the sequence label and filename remain separately visible.
4. Right-click the same card and choose Rename screenshot. Change the name again and confirm the menu command targets the correct capture after scrolling/recycling.
5. Rename a different capture to a distinct name. Confirm each name remains attached to its capture ID when the gallery is scrolled and virtualized cards are recycled.
6. Open Rename screenshot and erase the name, then save. Confirm the card returns to the automatic Capture N label. Repeat with whitespace-only input.
7. Enter a name at the 120-character limit and confirm it saves. Attempt to exceed the limit and confirm the editor prevents additional input or the service rejects it without changing the previous name.
8. Refresh the gallery, collapse/reopen it, and navigate away/back to the project. Confirm custom names remain persisted and order/selection still follow stable capture IDs.
9. Attempt rename while more than one capture is selected. Confirm ShotBinder asks you to clear multi-selection and does not modify either capture.
10. Verify that renaming and restoring automatic names change only the DisplayName metadata: capture IDs, sequence, timestamps, original/thumbnail paths, stored hashes, original bytes, and thumbnail bytes must remain unchanged.
11. Open a copy of a pre-v2 project database, or a disposable project fixture set to SQLite schema v1. Confirm opening the project upgrades it to schema v2, preserves prior capture metadata, and does not rewrite original or thumbnail files. Current-schema-v2 project opening should not modify the database unnecessarily.

Expected behavior: F2 and the context menu rename a single capture by ID. Blank input clears the optional name. Display names persist across refresh/reopen and do not change file paths, metadata identity, ordering, image content, or thumbnails. Existing supported v1 projects are upgraded transactionally when opened.

Record package version, Windows build, app commit, capture IDs, rename/reset results, refresh/reopen results, migration version before/after, and original/thumbnail hash checks in the implementation log and resume checkpoint. P5-07, P5-08, and P5-09 remain unchecked until the combined batched manual acceptance passes.

## Delete-to-project-trash manual Windows test (P5-10)

Run this procedure together with the P5-07 multi-selection, P5-08 drag/drop reorder, and P5-09 capture rename procedures on packaged test build **0.1.13.0 or later**. Use a disposable project with at least 20 committed captures, persisted thumbnails, and one session.

1. Select a single capture and use its context menu's **Move to project trash** command. Confirm the confirmation dialog explains that original and thumbnail files are retained in the project trash.
2. Confirm the capture disappears from the active gallery and the visible sequences become contiguous. Refresh and reopen the gallery; the trashed capture must stay absent.
3. Select multiple non-adjacent captures with Ctrl+click, focus one of the selected cards, and press **Delete**. Confirm the dialog reports the selected count and all selected captures move in one operation.
4. Select several captures, focus a card that is not in the selection, and press Delete. Confirm only the focused card moves to trash and the unrelated selection remains.
5. Reorder and rename captures before moving them to trash. Confirm the trash record retains their stable IDs, previous sequence numbers, timestamps, custom display names, original paths, thumbnail paths, content hashes, and source metadata.
6. Inspect `.shotbinder/trash` for the operation and capture directories. Confirm each original and available thumbnail exists there with the same SHA-256 hash as before the move. Confirm the canonical `Originals` and `Thumbnails` paths no longer contain those moved files.
7. Attempt to trash a capture referenced by a derived asset or comparison, where such data exists. Confirm the operation is rejected, the original/thumbnail files are restored to their original paths with unchanged hashes, and no trash record or gallery row is lost.
8. Capture a new screenshot after trashing captures. Confirm it is appended after the remaining active gallery sequence. Use Undo latest capture and confirm it still targets the newest actual capture, not a trashed item.
9. Confirm selecting a capture from one session cannot trash a capture in another session and that no permanent deletion occurs.
10. Verify project trash metadata persists after closing and reopening ShotBinder. This P5-10 chunk retains recovery metadata but does not yet expose a restore UI; do not remove trash files during the test.
11. Open a disposable project with a schema-v2 database and confirm opening it upgrades the SQLite DDL schema to v3, creates `CaptureTrash`, preserves all active captures, and does not rewrite any original or thumbnail files.

**Expected behavior:** deleting one or more captures moves their files into the project-local trash and preserves a complete recovery record. Active gallery rows are removed and remaining sequences are compacted transactionally. File/metadata failures restore moved files. Foreign-key dependencies are respected. No original or thumbnail bytes are destroyed, and the operation is not a permanent delete.

Record package version, Windows build, app commit, selected IDs, operation ID, trash paths, remaining sequence order, original/thumbnail hashes, rollback results, and schema migration version in the implementation log and resume checkpoint. P5-07 through P5-10 remain unchecked until the combined batched manual test cycle passes.

## Selected image details panel manual Windows test (P5-11)

Run this procedure with the P5-07 through P5-10 gallery acceptance tests on packaged build **0.1.14.0 or later**, using a disposable project with at least 20 captures containing valid and representative metadata.

1. Open the gallery with no capture selected. Confirm the selection status says no screenshot is selected and the Image details panel is hidden.
2. Select one capture. Confirm the panel appears and its sequence, custom display name (when present), dimensions, original file size, MIME type, capture method, captured time, source application, original filename/path, and content hash match the capture's persisted metadata.
3. Select a different capture normally. Confirm all panel fields update to the newly selected capture, including filename, dimensions, size, timestamp, source app and hash.
4. Select a second capture using Ctrl+click. Confirm the panel collapses while the multi-selection summary remains visible. Ctrl-click back to a single selected capture and confirm the panel reappears for that capture.
5. Use Shift+click to select a range and confirm the details panel remains hidden for multiple selected captures. Press Escape and confirm the panel is hidden again.
6. Rename a capture, then select it. Confirm its custom display name appears in the panel. Clear the name and confirm the automatic Capture N label is shown. The sequence label must remain distinct from a custom name.
7. Reorder a selected capture and confirm the panel keeps referring to the same stable capture ID while the sequence label updates.
8. Scroll until the selected card is virtualized/recycled. Confirm the details panel still shows the selected capture's metadata rather than metadata from a recycled card.
9. Move a selected capture to project trash. Confirm selection reconciliation hides the details panel if no single capture remains selected, or shows the remaining single selected capture when applicable.
10. Compare the displayed fields to the persisted capture record. Confirm the panel does not modify capture metadata, read the full-resolution original, alter thumbnails, or add observable image-processing work while selection changes.
11. Repeat at a narrower supported app width and verify labels/long paths wrap without horizontal scrolling or clipped values.

**Expected behavior:** details appear for one selected capture, disappear for zero or multiple selected captures, and remain attached to the selected capture ID through rename, reorder, refresh and virtualization. Displayed information comes only from existing persisted metadata. The panel must not open originals, trigger thumbnail decoding, alter image content, or write to SQLite.

Record package version, Windows build, app commit, tested capture IDs, metadata matches, selection states, virtualization result, and narrower-window layout result in the implementation log and resume checkpoint. P5-07 through P5-11 remain unchecked until the combined batched manual acceptance passes.

## One-image full-resolution viewer manual Windows test (P5-12)

Run this procedure together with the P5-07 through P5-11 gallery acceptance tests on packaged build **0.1.15.0 or later**, using a disposable project with varied screenshot sizes and valid originals/thumbnails.

1. Double-click one gallery card. Confirm the original image opens in the full-resolution viewer, not the 320 × 320 thumbnail. Confirm the viewer reports the persisted native dimensions.
2. Close the viewer, then open the same capture using the card context menu's **View full resolution** command. Confirm it opens the same original image.
3. At 100% zoom, confirm the image is displayed at native pixel dimensions. Use horizontal and vertical scrollbars to pan across large images.
4. Move the zoom slider through its 10%, intermediate, 100%, and 300% values. Confirm displayed size changes smoothly while the original file remains unchanged.
5. Open a second capture after closing the first viewer. Confirm only the requested image is displayed and no stale image from the previous capture remains.
6. Repeat with a very large but supported image near the existing 64-million-pixel boundary. Confirm it opens as one viewer image. A source exceeding 64 million pixels or 256 MiB must be rejected with a clear status message before full decode.
7. In a disposable copy, temporarily remove or rename an original file, then try to open that card. Confirm the viewer reports the missing original and does not fall back silently to the thumbnail as though it were full resolution. Restore the test file afterwards.
8. In a disposable copy, corrupt an original or make its byte size/dimensions disagree with persisted metadata. Confirm the viewer refuses to display it and leaves the file and capture metadata untouched.
9. Open and close the viewer repeatedly. Confirm the app remains responsive, no viewer stays open after closing, and no thumbnail cache entries or session captures are changed.
10. While the viewer is open, close it using the Close button and the dialog dismissal gesture. Confirm the viewer releases its SoftwareBitmap and can immediately open another capture.
11. Compare original file SHA-256 and database rows before and after viewing. Confirm viewing is read-only and never rewrites or moves original files or thumbnails.

**Expected behavior:** the full-resolution viewer loads the immutable original on demand, displays native-size pixels with scroll/pan and a 10–300% zoom range, validates project path and stored image metadata, enforces the established source-size/pixel limits, and disposes the one decoded bitmap on close. It must not silently use a thumbnail as a full-resolution fallback or change any project data.

Record package version, Windows build, app commit, capture IDs/dimensions/file sizes, zoom behavior, open/close repetitions, rejected-file cases, and before/after original/database integrity checks in the implementation log and resume checkpoint. P5-07 through P5-12 remain unchecked until the combined batched manual acceptance passes.

## Gallery sorting and filtering manual Windows test (P5-13)

Run this procedure together with the P5-07 through P5-12 checks on packaged build **0.1.16.0 or later**, using a disposable project with one session containing at least 20 captures, including renamed and automatically named captures, different file sizes, capture times, MIME/method/source metadata, and varied dimensions.

1. Open the gallery in its default state. Confirm the view summary shows all captures in Manual order and the visible card sequence matches persisted one-based sequence numbers.
2. Select Manual order, Newest first, Oldest first, Largest first, and Name A to Z. Confirm each order matches the capture metadata. Unnamed captures should sort by their visible automatic `Capture N` label.
3. Confirm the sort mode is scoped to its session: change one session's sort mode, then open another session and confirm the second session remains in Manual order until changed independently.
4. Filter by a custom display name, filename, capture sequence, source application, MIME type, capture method, content hash, and dimensions. Confirm matching is case-insensitive and the summary reports visible versus total captures.
5. Combine a filter with each sort mode. Confirm only matching cards appear and the resulting order follows the selected sort mode. Try an unmatched query and confirm the empty result does not show stale cards.
6. Clear the filter. Confirm all captures return in the selected sort mode; choose Manual order and confirm the original persisted order returns unchanged.
7. Multi-select several captures, then change the filter or sort mode. Confirm selection is cleared and no hidden selection remains. With an active filter, press Ctrl+A and confirm only currently visible matching cards are selected. Confirm Shift range selection follows the visible order.
8. With Newest first or another non-manual sort selected, attempt drag/drop reorder. Confirm it is rejected with a clear message. Repeat with a non-empty filter while Manual order is selected; drag must also be rejected. Clear the filter and select Manual order, then confirm drag/drop is enabled again.
9. Refresh the gallery while a filter/sort is active. Confirm the view remains applied, the result count updates, and the persisted order is not changed. Collapse/reopen the gallery and confirm the session view settings remain consistent while the page/session view model is retained.
10. Rename and trash captures while a filter is active. Confirm matching results update appropriately, the selected/visible collections reconcile by stable capture ID, and no unrelated capture is modified.
11. Reopen the project and confirm its persisted sequence numbers still match the order chosen before view sorting. No sort mode should become a persisted reorder.
12. Compare database capture sequences, original/thumbnail paths, and file SHA-256 values before and after sorting/filtering. Confirm no database order update or image file read/write is caused by simply changing the view.

**Expected behavior:** sort/filter controls only change the visible projection. Manual order remains the persisted capture sequence. Search is case-insensitive over the documented metadata fields. Selection is cleared when the view changes; Ctrl+A and range selection operate on visible results. Drag reorder is only available in unfiltered Manual order. Existing gallery item instances/previews remain attached to stable capture IDs.

Record package version, Windows build, app commit, fixture size, selected sort modes, sample filter terms/results, refresh/reopen behavior, drag gating, and before/after database/file hashes in the implementation log and resume checkpoint. P5-07 through P5-13 remain unchecked until the combined batched manual acceptance passes.

## CI-generated ShotBinder MSIX for manual Windows acceptance

Manual acceptance testers do not need Visual Studio, the Windows SDK, or the .NET SDK installed locally. Use the GitHub Actions workflow **Package ShotBinder (Windows MSIX)** to obtain an x64 test build produced by a hosted Windows runner. The deliverable is the actual ShotBinder application, not the separate temporary packaged WinUI CI probe.

1. Run the dedicated package workflow manually from the integration branch, or use the artifact created by an automatic run after relevant app/package changes.
2. Download and extract the ShotBinder-Windows-x64-MSIX Actions artifact (retained for seven days).
3. Inspect README-INSTALLATION.md and RUNTIME-DEPENDENCIES.json. These describe the generated app package and exact framework dependencies found in its embedded manifest.
4. Open PowerShell **as Administrator** in the extracted directory and run:

\`\`\`powershell
Set-ExecutionPolicy -Scope Process Bypass
.\\Install-ShotBinder.ps1
\`\`\`

This is an unsigned Windows 11 test MSIX. CI adds Microsoft's reserved unsigned-package publisher OID to its generated manifest, and the installer calls Add-AppxPackage -AllowUnsigned. Microsoft documents this workflow as a local-testing feature. Executable-content packages generally require elevated PowerShell because they are installed for all users. No signing certificate is created, imported, or distributed. The workflow does not change Developer Mode or sideloading policy.

The app uses Windows App SDK 2.7.2. Do not assume .NET 10 by itself supplies the Windows App Runtime. The generated MSIX manifest is inspected by CI and the installer checks the exact framework dependencies declared there. Missing Windows App SDK runtime dependencies are provisioned from Microsoft-signed x64 installers included only when required by the manifest. Visual Studio and the Windows SDK are build tools and are not needed to launch the packaged app.

Uninstall the test app with:

\`\`\`powershell
.\\Uninstall-ShotBinder.ps1
\`\`\`

A successful CI package job does not mean local installation or launch has passed. Record those checks on the target Windows PC before using the package for manual P5 acceptance.

Microsoft reference: https://learn.microsoft.com/windows/msix/package/unsigned-package

## Responsive project/session/gallery layout manual smoke test (PR #71)

Run this check on the Windows 11 x64 product-test environment with a packaged build containing PR #71:

1. Open a project with at least one session and several captures.
2. Confirm the project heading, session name/state/start details, capture status, capture count, and helper text remain readable and wrap within the available card width.
3. Confirm the session action buttons use the two-row, three-column arrangement and that labels such as **Undo latest capture** wrap without clipping.
4. Confirm clipboard/status feedback is displayed in its dedicated row below the project heading and does not cover screenshot thumbnails.
5. Confirm long project/session names and gallery filenames wrap within their cards; filename captions may occupy up to two lines.
6. Resize the app to a narrower usable width and back to a wider width. Check for clipped labels, overlapping controls, and horizontal overflow.

**Manual result recorded 2026-12-28:** The user confirmed that the responsive layout is working on the Windows test machine. The supplied screenshot shows a completed `test responsiveness` session, a capture count of 7, and gallery content without a status message over the thumbnails. This is user-reported visual confirmation; an exhaustive window-size/DPI matrix is not recorded. The PR #71 post-merge Windows CI and MSIX packaging workflows both passed (runs [#52234522591](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52234522591) and [#52234522615](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52234522615)).

This visual check does not replace P5-06's separate pointer/keyboard selection, single-selection, virtualization, refresh, lifecycle, and read-only acceptance tests.

## 2026-12-28 — Partial manual gallery evidence

User-provided Windows screenshots show:
- **P5-04 populated gallery:** a completed session reports 7 captures; visible cards show capture sequence labels and stored filenames.
- **P5-04 empty state:** a Ready session reports 0 captures and displays "No screenshots have been saved to this session yet."
- **P5-06 initial selection state:** the gallery reports "No screenshot selected" before any selection is made.

These are visual checks only. They do not verify corrupt/missing thumbnail placeholders, original-file or database integrity, refresh/Undo behavior, resource release, 500-capture virtualization, pointer/keyboard selection, selection exclusivity, or recycling behavior. Keep P5-04, P5-05, and P5-06 unchecked until the remaining manual procedures above are completed and recorded.

## Open existing project folder manual Windows smoke test (P3-04 extension)

Run the packaged app on Windows 11 x64 with at least one existing disposable ShotBinder project whose root contains project.json and .shotbinder/project.db.

1. Start from an empty Projects list, as occurs after a fresh package registration or when the device-local recent-project catalog is absent.
2. From Dashboard, activate **Open existing project**. Select the project root folder itself, not its parent. Confirm the picker closes and the project detail page opens with the correct name, root path, and sessions.
3. Return to Projects. Confirm the selected project is listed with the expected session/capture counts. Activate **Open existing project** again and select the same root. Confirm the project is moved to the top of the recent list rather than duplicated.
4. Repeat from the Projects page's **Open existing project** action. Confirm it opens the same project and remains in the list after returning.
5. Cancel the folder picker. Confirm no catalog entry is added and the current Projects list is unchanged.
6. Select an ordinary folder without project.json. Confirm a readable error is shown and the folder is not registered.
7. In a disposable copy only, remove .shotbinder/project.db or alter the descriptor identity. Confirm the folder is rejected with a readable error and is not added to the catalog.
8. Compare hashes of project.json, .shotbinder/project.db, and a sample file under Originals/ before and after opening. Confirm opening did not modify any of them. Only the device-local recent-project catalog may be updated.

Do not mark P3-04 complete until both the existing list-selection flow and the folder-picker/re-registration flow pass, including the no-database-mutation check. Record the Windows build, package version, app commit, selected root, and outcomes in the implementation log and resume checkpoint.

## MSIX project catalog preservation manual Windows smoke test

Use the supplied unsigned test package on Windows 11 x64. Close ShotBinder before installing or uninstalling.

1. Create or open at least two disposable projects and confirm both appear in Projects.
2. Run Uninstall-ShotBinder.ps1 from an elevated PowerShell window in the extracted package folder.
3. Confirm the uninstaller reports a catalog backup at %LOCALAPPDATA%/ShotBinder/InstallBackup/recent-projects.json. Confirm the backup file exists and contains version 1 with the expected project IDs and root paths.
4. Run Install-ShotBinder.ps1 from the package folder. For a same-version reinstall, confirm the installer backs up the existing catalog before removing the package, installs the MSIX, then reports that the catalog was restored.
5. Launch ShotBinder. Confirm the same projects appear, open successfully, and show their existing sessions and captures.
6. Repeat with a package whose version is higher than the installed version. Confirm the installer applies the package update without explicitly removing the current registration. Confirm the existing valid catalog is retained rather than overwritten by the external backup.
7. Run the uninstaller once more. Confirm the project root folders, project.json, .shotbinder/project.db, Originals/, Thumbnails/, and exports are still present and unchanged. The external catalog backup contains only IDs and folder paths, not project data.

The backup path is deliberately outside the MSIX package container because removing a package normally removes its package-local app data. The installer never restores over an already-valid catalog. Keep the external backup until a later installation has successfully restored and verified the project list.

## Repeated gallery Refresh regression test (issue #74)

Run on Windows 11 x64 with the test package containing the capture-ID reconciliation change. Use a disposable project with at least three captures: one healthy thumbnail, one missing thumbnail, and one corrupt thumbnail. Keep a backup of the project's Thumbnails directory. Do not modify Originals or project.db.

1. Open the test project and expand the session gallery. Confirm the healthy preview appears and missing/corrupt previews show `Preview unavailable`. Record the selected capture ID if one is selected.
2. Click **Refresh** once. Confirm the gallery does not blank/rebuild all cards. Existing healthy previews should remain visible while metadata is read.
3. Click **Refresh** again after the first request completes. Confirm the application remains open, the existing healthy preview remains visible, and missing/corrupt items continue to show placeholders. Confirm no full-gallery flicker or process exit.
4. Click Refresh repeatedly while a refresh is in progress. Confirm the second in-flight request is ignored/disabled and only one metadata refresh runs at a time.
5. In a Capturing disposable session, import or capture one additional screenshot. Click Refresh. Confirm only the new capture is inserted in sequence order and existing card previews are retained.
6. Use **Undo latest capture** in a disposable session, then Refresh. Confirm only the removed capture's card disappears; existing cards stay in place. If the selected capture was removed, selection resets; otherwise it remains selected.
7. Review the packaged diagnostic log. Expected entries include `Refreshing gallery metadata without clearing existing preview elements`, `Gallery refresh reconciliation completed without resetting retained cards`, and card prepared/clearing/preview attached events as applicable. There must be no `Critical`, `Unhandled`, or process termination during the two-refresh sequence.
8. Compare original screenshot hashes and project database hash before and after the test. Confirm no original, database, or unrelated thumbnail bytes were changed.

Record exact package version, Windows build, test project/session, number of captures, two-refresh outcome, log path, and original/database hash verification in the implementation log and resume checkpoint. The later manual confirmation recorded below closes the Refresh crash report only; it does not by itself complete every P5-04 gallery acceptance check.

## Gallery burst-Refresh regression test (issue #74 follow-up)

Run on Windows 11 x64 with package **0.1.6.0** and a disposable gallery containing one healthy thumbnail plus at least one missing and one corrupt thumbnail. Preserve a backup of the Thumbnails folder. Do not alter Originals or project.db.

1. Open the gallery and wait until all preview statuses settle. Confirm the healthy thumbnail is visible and damaged thumbnails show `Preview unavailable`.
2. Click Refresh once. Confirm the Refresh button disables while metadata is loading, the existing preview cards remain present, and the button re-enables after the operation completes.
3. After the first refresh completes, rapidly click Refresh 10–20 times over a short burst. Confirm ShotBinder remains open, the button/cooldown prevents repeated reloads, and the gallery cards do not blink out or rebuild.
4. Review the packaged log. Confirm accepted refreshes log one start/completion pair each; blocked clicks log the rapid-click cooldown message or are not raised because the button is disabled. Confirm no burst of queued refresh operations is started after the first one.
5. Wait at least two seconds, then perform three separate Refresh operations with a pause between each. Confirm ShotBinder remains open and the healthy and unavailable previews remain correct.
6. In a disposable Capturing session, add one capture, refresh, and confirm only the new card is inserted. Undo that capture and refresh; confirm only the removed card disappears.
7. Compare hashes of `project.json`, `.shotbinder/project.db`, and all files under `Originals/` before and after. Confirm none changed. Restore the backed-up `Thumbnails/` folder after the test if the fixture was intentionally damaged.

Record package version, Windows build, test project/session, number/timing of clicks, last refresh log timestamp, and integrity hashes in the implementation log and resume checkpoint.

**Manual result (2026-12-28):** The user subsequently confirmed that gallery Refresh is working properly on the latest integrated build after PRs #77 and #78. This closes the previously reported Refresh-triggered process exit for the user's manual scenario. The exact package version and number of rapid clicks in this final confirmation were not separately recorded, so this entry does not claim a measured 10–20-click stress count or the independent database/original-file hash checks. Issue #74 was closed based on the user's confirmation. The remaining Undo, large-gallery, resource-release, and file-integrity acceptance tests remain separate P5-04/P5-05 checks.

## Resumed-session Pause after capture regression test (issue #79)

Run with the packaged Windows build containing the pause/pipeline diagnostics. Use a disposable project and session; preserve a copy of the project folder before testing. Do not repeat the pause operation until the current diagnostic log has been collected.

1. Open the project and verify the session is Paused.
2. Resume the session once. Confirm the UI reports Capturing and the application log records `Session transition requested`, `Session lifecycle transition persisted`, and `Clipboard capture pipeline started`.
3. Copy exactly one harmless test screenshot. Wait until the log reports a committed capture sequence and the gallery count reflects it.
4. Click Pause once. Confirm the UI reports Paused and ShotBinder remains open.
5. Inspect the log in order. The expected checkpoints are `Session transition requested`, `Session lifecycle transition persisted` with `PersistedState=Paused`, `Clipboard capture stop requested`, `Clipboard session gate disposed`, `Native clipboard listener window destroyed`, `Clipboard processing cancellation requested`, `Clipboard worker shutdown completed`, `Clipboard capture pipeline DisposeAsync returned`, `Gallery resources disposed after session transition`, `Session view model replaced after transition`, and `Session transition handler finished`.
6. If ShotBinder exits, do not repeat the sequence. Save the newest packaged log immediately. The last checkpoint written identifies the operation in progress; if a managed failure occurs, the full exception and stack should now be present.
7. Reopen the project without resuming. Confirm the session is Paused and the newly committed original screenshot and capture metadata remain present.
8. Compare the project database and original screenshot hashes with the expected pre-test state, allowing only the one intentionally committed new capture. No unrelated original or database content should change.

Record package version, Windows build, project/session IDs, capture sequence/ID, pause time, last log checkpoint, and whether the session remained Paused after reopening.

**Manual result (2026-12-28):** The user confirmed the app remained open after the resumed-session capture was paused. The supplied screenshot shows the session state as Paused and 8 captures visible in the gallery. PR #80's Windows CI and MSIX packaging both passed; the diagnostic package is 0.1.7.0. The screenshot did not display the installed package version, so the version is recorded as the associated diagnostic release rather than independently verified from the screenshot. Issue #79 was closed as no longer reproducing in this manual retest; reopen if the Pause-after-capture process exit returns.

## Snipping Tool duplicate-capture suppression manual Windows test (P4-15 follow-up, issue #81)

Run on Windows 11 x64 with test package **0.1.9.0 or later** and a disposable project/session in the **Capturing** state. Clipboard sequence/payload deduplication was introduced in 0.1.8.0 and is included in the integrated 0.1.9.0 build.

1. Note the current capture count.
2. Press **Print Screen** to open Snipping Tool. Select one rectangular crop and confirm/copy the crop once.
3. Wait for ShotBinder's capture notification and gallery counter to settle. Confirm the count increased by exactly **1**, and exactly one new original PNG/capture card was added for that snip.
4. Check the packaged log for a line similar to `Duplicate clipboard image ignored`. A duplicate event can be suppressed by the same Windows clipboard sequence number or by an identical payload received within 1.5 seconds.
5. Immediately take a *different* screenshot crop. Confirm it is accepted as a second capture even though it occurs inside the 1.5-second interval; different image bytes must never be suppressed merely because they are close together in time.
6. Copy the same exact image payload again with a new clipboard sequence within 1.5 seconds. Confirm it is ignored as a duplicate. Wait longer than 1.5 seconds, copy that same image again, and confirm it is accepted as a new intentional capture.
7. Pause the session and reopen the project. Confirm the capture count, sequence order, and original files agree. No capture should be removed or overwritten by duplicate suppression.
8. Repeat with the same cropped image copied from Snipping Tool if the first attempt did not produce multiple clipboard notifications. Do not manufacture multiple captures by manually editing `project.db`.

**Expected behavior:** one Print Screen -> one Snipping Tool crop -> one user confirmation creates exactly one ShotBinder capture. Distinct images captured close together are both retained. An identical image copied again within the 1.5-second duplicate window is treated as the same clipboard operation; an identical copy after the window expires is accepted.

Record package version, Windows build, session ID, starting/final capture counts, capture sequence IDs, log evidence, and whether the duplicate was correctly suppressed in the implementation log and resume checkpoint.

**Manual result (2026-12-28):** The user subsequently confirmed that Snipping Tool duplicate captures are fixed on the latest integrated ShotBinder build. PR #82 merged as `62ff1f5ca23bf9013fa16db31a51ff3107dcb597`; its Windows CI run [#52298203198](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52298203198) and MSIX packaging run [#52298203220](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52298203220) both passed. The current integrated package manifest is 0.1.9.0. The user subsequently confirmed that the complete 20-real-screenshot, notification, lifecycle, tray, Exit, and restart acceptance is passing. Issue #81 was closed based on this confirmation. The exact package version used for that manual retest was not independently recorded.

## 2026-12-28 — 47-capture gallery and keyboard-focus issue

The user supplied a Windows screenshot of the `Gallery performance` session with **47 captures**. The gallery rendered multiple rows, Capture 4 was selected, and the user reported that the performance test was fine. The user subsequently confirmed the separate 500-capture virtualization test also passes. P5-05 manual acceptance is complete.

The user also reported that pressing Tab while selecting/navigating between capture cards moves focus to the left primary navigation menu. Issue [#83](https://github.com/armanpreet-singh/ShotBinder/issues/83) tracked this separately and is now closed after PR #84 and successful manual retest.

## 2026-12-28 — Full capture and gallery manual acceptance confirmed

The user has confirmed that **all remaining capture/gallery acceptance items discussed in this testing cycle are now working**, including:

- P4-15: 20 real Snipping Tool captures, one operation producing one capture, distinct rapid captures retained, clipboard notifications, and Pause/Resume/Complete/tray/Exit/restart lifecycle checks.
- P5-04: populated and empty gallery rendering, missing/corrupt preview placeholders, Refresh, Undo/add/remove, resource cleanup, and source/project integrity.
- P5-05: virtualized gallery scrolling and the 500-capture performance test.
- P5-06: mouse and keyboard selection, Tab/Shift+Tab, directional focus, Space/Enter, single-selection exclusivity, refresh/recycling behavior, Undo, lifecycle clearing, and read-only integrity.

This is recorded as a user-confirmed manual acceptance result. The user did not provide a per-step metric sheet, exact package version for every check, or detailed memory/latency measurements, so no such measurements are asserted here. The related GitHub bug reports #74, #79, #81, and #83 are closed. Repository open-issue search returned no currently open issues.


## 2026-12-29 — Batched P5-07 through P5-13 Windows acceptance

- The user tested the packaged Windows x64 build **0.1.16.0** produced from gallery source commit `5e91142dcefdfae6bd69535d71363b515aaf1985`.
- The user reports that P5-07 multi-selection and P5-09 through P5-13 (rename, project trash, image details, full-resolution viewer, and sorting/filtering) all work as expected.
- **P5-08 drag/drop reorder failed:** the user reports that drag-and-drop is not working. The exact failure point (drag initiation, drag-over feedback, or drop/persistence) was not specified.
- Keep P5-08 unchecked. The fix now routes pointer hit-testing to the outer gallery card, which owns `CanDrag`, `AllowDrop`, and the drag/drop handlers. Drag-start and drop-received events are also logged for diagnosis if the issue persists.
- After the corrected package is built, repeat P5-08 in both directions, refresh/reopen persistence, same-session restrictions, single-selection restrictions, and original/thumbnail integrity checks. Do not mark P5-08 complete until this retest passes.
- Exact Windows build number and per-step diagnostic evidence were not supplied.


## 2026-12-29 — P5-08 drag/drop retest passed

- The user reported that drag/drop was not working in the first 0.1.16.0 acceptance package; all other P5-07 and P5-09 through P5-13 checks passed.
- The gallery card's inner content Grid was intercepting pointer hit-testing before events reached the outer ToggleButton, which owns `CanDrag`, `AllowDrop`, and the drag/drop handlers.
- Updated the inner Grid to `IsHitTestVisible="False"` so the outer capture card receives pointer input. Added diagnostic log entries for drag-start and drop-received events.
- The user retested the corrected packaged build and confirmed drag/drop now works. P5-08 is accepted; the user confirms the complete P5-07 through P5-13 gallery batch works.
- Corrected source was included in the gallery integration PR #92, merged into `feature/v1-development`. Post-merge Windows CI run [#52454919805](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52454919805) and Windows MSIX packaging run [#52454919804](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52454919804) passed.
- No claim is made about automated UI drag simulation; the drag/drop result is the user's manual Windows confirmation.


## Exact duplicate screenshot handling manual Windows test (P6-03)

Run this procedure on packaged Windows x64 build **0.1.17.0 or later** containing P6-03. Use a disposable project, at least two sessions, and a supported image whose exact bytes can be copied or imported repeatedly. Keep an independent copy of the source image for repeat attempts.

1. Open the disposable project and start a session. Capture/import the chosen image once. Confirm it is saved as a normal capture and appears in the gallery.
2. Copy or import the exact same image bytes again. Confirm a **Duplicate screenshot detected** dialog appears and identifies the existing capture(s). The dialog must offer **Skip duplicate** and **Keep another copy**.
3. Choose **Skip duplicate**. Confirm the capture count and gallery remain unchanged, no new capture record or thumbnail is created, and the existing original file remains present and byte-for-byte unchanged.
4. Repeat the same exact image and choose **Keep another copy**. Confirm the new capture is saved with a distinct capture ID and canonical original path, while both records have the same persisted `sha256:` hash. Confirm the first capture's original and metadata remain unchanged.
5. Repeat the duplicate test from another session in the same project. Confirm matching hashes from other sessions in the same project are detected, and Skip/Keep has the same behavior. Use a separate project and confirm duplicates in the first project do not trigger a prompt in the second project.
6. Repeat once through clipboard capture and once through the **Import image** picker. Confirm both entry points use the same duplicate decision behavior.
7. Capture/import a different image and confirm it is saved without a duplicate prompt. Close the duplicate dialog without choosing Keep and confirm the safe default is Skip.
8. Refresh and reopen the project. Confirm only kept captures have database rows and gallery cards. Confirm their originals are present, hashes remain stable, and skipped candidates did not replace or delete any existing capture.
9. Compare the original files and capture rows for all existing matches before and after the test. Confirm no existing capture, original file, thumbnail, or trash entry was automatically deleted or changed by duplicate handling.

**Expected behavior:** exact SHA-256 equality within the current project triggers a decision before a new capture record is committed. Skip leaves existing captures untouched and discards only the newly staged candidate. Keep stores another independent capture. Different content is accepted normally. A duplicate in another project is not considered a match.

Record packaged version, Windows build, source commit, project/session IDs, before/after capture counts, duplicate hashes, selected decision for each attempt, original-file integrity, and any dialog/status or log failures in the implementation log and resume checkpoint. P6-03 remains unchecked until the packaged manual acceptance result is recorded.


## Clipboard owner source application attribution manual Windows test (P6-04)

Run on packaged Windows x64 build **0.1.18.0 or later** with a disposable project and a session in Capturing state. Use two applications that can copy an image to the clipboard, such as Snipping Tool and Paint.

1. Start the ShotBinder session and confirm clipboard capture is armed.
2. Copy an image from Snipping Tool. Immediately switch focus to a different foreground application (for example, Notepad) while ShotBinder processes the clipboard update. Confirm the gallery's **Source application** field shows the clipboard owner's display name (Snipping Tool or its executable name when Snipping Tool owns the data directly), or **Unknown** if Windows reports a generic broker/unavailable owner. It must never show the newly foregrounded application.
3. Repeat from Paint or another known clipboard source. Confirm the source label identifies that clipboard owner, and the value remains the same after Refresh, page navigation, and project reopen.
4. Confirm that the gallery detail panel displays the persisted source value, not a value recomputed from whichever application is currently in the foreground.
5. Copy from a source whose owner process cannot be queried reliably, if one is available in the test environment. Confirm the stored/displayed label is **Unknown**, not the foreground application's name. The automated fake-API test covers a missing owner and an owner-lookup exception when this manual case cannot be reproduced.
6. Use **Import image** to import a file. Confirm no clipboard source is fabricated for a manual import; its source application remains **Not recorded**.
7. Compare the capture rows before and after Refresh/reopen. Confirm the `SourceAppName` value is persisted and no original image, thumbnail, hash, or capture sequence is changed by attribution.

**Expected behavior:** clipboard source attribution is based only on the HWND returned by Windows `GetClipboardOwner` and its process ID. The executable file description is preferred; the executable name is a fallback. If attribution is unavailable or identifies a generic Windows broker, the saved value is `Unknown`. Foreground focus is never used as evidence. A source metadata failure must not block image capture.

Record package version, Windows build, source commit, source and foreground application names for each test, displayed/persisted source values, and any unknown/failure cases in the implementation log and resume checkpoint.


## Editable screenshot filename suggestions manual Windows test (P6-05)

Run on packaged Windows x64 build **0.1.19.0 or later** with a disposable project. Use at least one clipboard capture with a known source application and one manual image import.

1. Open the project and select the clipboard capture. Open **Rename screenshot** from the card context menu or press **F2**. Confirm the editable text field is prefilled with a suggestion containing the capture sequence, local capture timestamp, and source application name when available.
2. Edit the suggestion, save it, and confirm the gallery card and image details show the edited display name. Refresh the gallery, navigate away and back, then close and reopen the project. Confirm the saved display name persists.
3. Open the dialog for the manual import. Confirm its suggestion does not invent a source application name. The text remains fully editable.
4. Open the dialog again, change the text, then choose **Cancel**. Confirm the existing display name remains unchanged.
5. Open the dialog again, clear the text, and choose **Save**. Confirm the gallery returns to its automatic `Capture N` label.
6. Before and after these operations, compare the capture ID, original relative path, thumbnail relative path, sequence, hash, and original/thumbnail file bytes. Confirm they are unchanged; no original or thumbnail file is renamed, moved, overwritten, or deleted.

**Expected behavior:** suggestions are based only on known capture metadata (sequence, local capture time, and source application when available), can be edited before saving, and never mutate the original file or its path. Saving changes only the existing display-name field; cancelling has no effect, and saving a blank value restores automatic numbering. No OCR is run.

Record package version, Windows build, source commit, project/session/capture IDs, the generated and edited values, the persisted display name, and file/path/hash integrity results in the implementation log and resume checkpoint. P6-05 remains unchecked until final-head CI/package verification and packaged manual acceptance are recorded.


## Windows OCR feasibility manual test (P6-06)

Run on packaged Windows x64 build **0.1.20.0 or later**. The test uses a synthetic sample rendered inside Settings; it does not need a project or captured screenshots.

1. Before disconnecting from the internet, install the **English (United States) OCR** language feature in Windows Settings if it is not already installed. The diagnostic reports installed OCR language tags and does not download language packs itself.
2. Install and launch the packaged MSIX build. Open **Settings**, scroll to **Windows OCR feasibility test**, and confirm the sample visibly contains `CASE ID: SB-2048` and `TOTAL: $42.75`.
3. Disconnect the PC from the internet after the language pack is installed. Click **Run local OCR sample**.
4. Confirm the result reports the ShotBinder package family identity, `en-US` as the requested OCR language, `en-US` among the available languages, and a non-empty rendered bitmap size. The status must report **PASS** and the recognized text must include `SB-2048` and `42.75`.
5. Record the reported recognition time. Re-run the test and confirm it works without network access. Reconnect only after recording the offline result.
6. If `en-US` is missing, confirm the diagnostic names the missing language pack and lists the available tags. Install the language feature and retry. If package identity is unavailable, confirm the diagnostic instructs the tester to install/run the MSIX build. Record any other failure stage and exception type.
7. Confirm the OCR test runs only after the button is pressed. Capture an image in a separate session and leave ShotBinder idle; confirm no automatic OCR activity, capture mutation, database write, or indexing occurs. The recognized sample text must not appear in application logs or project metadata.

**Expected behavior:** the packaged WinUI 3 desktop app can use `Windows.Media.Ocr` when it has package identity and the requested OCR language pack is installed. The app makes no network request for recognition; the OS language feature must already be installed for the offline test. The diagnostic only displays the sample result and never stores it.

Record package version, Windows build, source commit, package family name, available OCR language tags, sample dimensions, recognition time, recognized markers, network state, and any failure mode in the implementation log and resume checkpoint. P6-06 remains unchecked until the packaged offline test passes or the decision record explicitly defers OCR from V1. Do not start P6-07 unless P6-06 passes and opt-in indexing is approved.

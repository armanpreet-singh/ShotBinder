# Architecture

## Product constraints

ShotBinder V1 is a single-process, local-first Windows desktop application. It has no account, cloud-sync, local-server, or separate-worker-service requirement. Keep the solution small and add assemblies only when a real dependency boundary justifies them.

## Intended solution layout

~~~text
ShotBinder.sln
src/
  ShotBinder.App/             WinUI 3 views, navigation, application lifecycle
  ShotBinder.Core/            Domain models, use cases, validation, interfaces
  ShotBinder.Infrastructure/  SQLite, files, Win32 interop, WIC, WebView2, Open XML
tests/
  ShotBinder.Core.Tests/      Domain and use-case unit tests
  ShotBinder.Infrastructure.Tests/ Windows-side infrastructure tests
  ShotBinder.IntegrationTests/Clipboard, storage, export integration tests
~~~

Use ShotBinder.* namespaces. Core must not reference WinUI, Windows App SDK, or Infrastructure. Infrastructure is Windows-targeted, references Core, and implements its interfaces with platform adapters. App may compose Infrastructure at the application boundary but must not own Windows platform adapters. The V1 language/framework decision is recorded in [ADR 0003](DECISIONS/0003-technology-stack.md): retain C#/.NET 10 and WinUI 3; consider a native Rust component only if later benchmarks establish a material, isolated performance bottleneck. The WinUI App project remains `ShotBinder.App`, while its assembly output and MSIX executable mapping are explicitly named `ShotBinder.exe`.

## Module boundaries

| Module | Responsibility |
|---|---|
| App/UI | Dashboard, project/session views, gallery, comparison, compression, document builder, settings |
| Core | Project/session state machine, use cases, validation, interfaces; platform-independent `net10.0` |
| Infrastructure | Windows-specific implementations of Core interfaces: clipboard/Win32, WIC, SQLite/file storage, WebView2, Open XML, and ZIP adapters |
| Core.Tests | Platform-neutral unit and architecture tests for Core; references Core, never App or Infrastructure |
| Capture adapter | Clipboard listener, format inspection, prompt data copy, capture event delivery |
| Windows adapter | Hotkeys, tray icon, notifications, pickers, application lifecycle |
| Storage | Project folders, SQLite repositories, atomic file writes, recovery scan |
| Imaging | Decode, thumbnail, resize, encode, hash, compression |
| Comparison | Side-by-side, overlay, optional pixel-difference calculations |
| Documents | HTML templates, WebView2 PDF, Open XML DOCX |
| Packaging | ZIP manifest, archive creation, integrity verification |
| Diagnostics | Low-volume local file logs, timing, memory and error instrumentation |

## Runtime and data flow

- One desktop process and a bounded in-process job queue.
- Clipboard intake is event-driven and active only while a selected session is in the Capturing state.
- Clipboard data is copied promptly; decoding, hashing, and disk writes happen after clipboard access is released.
- Capture files are staged, validated, and moved into Originals before their metadata transaction is committed.
- Thumbnails are generated on demand or through a bounded queue.
- WebView2 is initialized only for PDF export and released when no export remains.
- P4-10 hosts one user-configurable global ShotBinder shortcut behind an Infrastructure Win32 adapter; Settings persists the preference in the user's Local Application Data, never inside a project.

## Global shortcut integration (P4-10)

`GlobalHotkeyService` owns a single `GlobalHotkeyHost` for the lifetime of the main window. The host uses a hidden message-only HWND on the existing WinUI UI thread and the Win32 `RegisterHotKey` / `UnregisterHotKey` APIs with `MOD_NOREPEAT`. It forwards `WM_HOTKEY` notifications through a managed event; the App uses that event to activate the main window. The default gesture is Ctrl + Alt + S. The Settings page changes modifier/key combinations, and `HotkeySettingsStore` atomically saves the selection under `%LOCALAPPDATA%/ShotBinder/settings.json`. Windows-key combinations are unavailable in Settings because Windows reserves them; this includes Win + Shift + S for Snipping Tool. F12 is also excluded. A registration conflict is reported to the user but does not prevent app startup.

## Preservation and privacy

Original capture files are immutable after commit. Processing writes derived files under Derived/. Normal V1 workflows must not require network access, and clipboard contents are not collected outside an explicitly active capture session.

Implementation status: P1-01 created the root solution; P1-02 added the packaged WinUI 3 App shell; P1-03 added platform-independent Core targeting `net10.0`; P1-04 added the Windows-targeted Infrastructure class library referencing Core; P1-05 added `ShotBinder.Core.Tests` targeting `net10.0` with xUnit.net v3; P1-06 centralizes `<Nullable>enable</Nullable>` in the root `Directory.Build.props`, inherited by App, Core, Infrastructure, and Core.Tests. P1-07 retains the main-window title bar, Mica backdrop, and root content frame. The 1200 × 800 effective-pixel initial client area uses `AppWindow.ResizeClient`; the 800 × 600 effective-pixel minimum outer bounds use `OverlappedPresenter` minimum dimensions, converted through `XamlRoot.RasterizationScale`. Windows Actions run 51724039263 passed the Release build (0 warnings, 0 errors) and two Core tests (2 passed, 0 failed, 0 skipped); interactive launch/resize/close acceptance remains pending. P1-08 adds the app-wide WinUI `NavigationView` shell with Dashboard and Projects destinations and the built-in Settings destination. Selection updates a content Frame with distinct placeholder landing content; Projects and Settings workflows remain assigned to later tasks. PR #10 merged at `a6d53ca291da4f501c0c2a717488647ce50958a1`; PR-head run 51725303540 and post-merge integration run 51726480733 passed. Manual navigation/keyboard/resize acceptance remains pending. P1-09 adds a low-volume `ILogger` file provider in Infrastructure and configures it in the App composition root. The provider writes UTC-dated logs under local application data, retains seven days, caps each file at 1 MiB, and limits each day to three files. Current call sites log application lifecycle and navigation only; they must not log clipboard/screenshot payloads or project content. Windows provider tests cover file output, rotation, retention, and concurrent writes. Core.Tests verifies Core's platform-neutral target framework and direct assembly-reference boundary. Infrastructure is the boundary for Windows APIs and infrastructure dependencies; concrete adapters are introduced by feature tasks.


## Project domain model (P2-01)

The platform-independent `ShotBinder.Core.Projects.Project` entity stores the Project metadata identified in the database plan: `Id` (non-empty `Guid`), `Name`, `CreatedUtc` (zero-offset `DateTimeOffset`), `RootPath`, and positive `SchemaVersion`. Constructor validation rejects missing identity/name/root path, non-UTC timestamps, and non-positive schema versions. Properties are read-only after construction. The model deliberately preserves the supplied display name and path without filename sanitization or path normalization. P2-05 adds a separate helper for deriving safe filename components; it does not mutate domain names or establish filesystem path safety. Core remains platform-independent and has no persistence dependency.

## Project descriptor persistence (P2-06)

`ShotBinder.Infrastructure.Projects.ProjectDescriptorStore` owns JSON serialization and filesystem access for the root `project.json` descriptor. It stores only Project ID, display name, UTC creation time, and schema version. `RootPath` is inferred from the directory used to load the descriptor and is never persisted in the JSON. The store creates the root directory when creating a new descriptor and uses create-new semantics so it cannot silently overwrite an existing descriptor. It delegates writes to `AtomicFileWriter` and retains the no-overwrite contract. Core remains free of JSON and filesystem dependencies.
## Filename component sanitization (P2-05)

`ShotBinder.Core.Files.FileNameSanitizer` converts a display-derived filename into one Windows-safe filename component. It replaces invalid Windows filename characters and control characters, trims disallowed trailing spaces/periods and leading ASCII spaces, falls back to `Untitled` for unusable input, and prefixes reserved device names. It treats input as a leaf name, not a path. Project/session display names and `RootPath` remain unchanged. Sanitized names are not unique identifiers and must not replace GUID-based internal paths. The helper does not create files, enforce path containment, or guarantee full-path length compliance. See [docs/FILE_NAME_SANITIZATION.md](FILE_NAME_SANITIZATION.md).

## Session domain model (P2-02)

The platform-independent `ShotBinder.Core.Sessions.Session` entity stores the planned session metadata: `Id`, `ProjectId`, `Name`, `State`, `StartedUtc`, optional `EndedUtc`, and `SortOrder`. A `SessionState` enum provides the persisted vocabulary `Ready`, `Capturing`, `Paused`, and `Completed`. The constructor rejects empty session/project IDs, blank names, undefined enum values, timestamps with non-zero UTC offsets, an end timestamp earlier than the start, and negative sort order. The model is immutable and does not implement state transitions; the session state machine and transition rules belong to P3-08. Session names are preserved as supplied. No filesystem, persistence, or Infrastructure behavior is introduced.

## Capture item domain model (P2-03)

The platform-independent `ShotBinder.Core.Captures.CaptureItem` entity stores the planned capture metadata: `Id`, `SessionId`, `Sequence`, `CapturedUtc`, `CaptureMethod`, `RelativePath`, `ThumbnailPath`, `Width`, `Height`, `ByteSize`, `MimeType`, `Hash`, and optional `SourceAppName`. The constructor validates non-empty identifiers, a positive one-based sequence, a zero-offset UTC timestamp, non-whitespace required metadata strings, positive pixel dimensions, and positive byte size. A supplied source application name must be non-whitespace. Values are immutable after construction.

Capture method and hash remain opaque nonblank strings because the approved schema does not yet define a persisted method vocabulary or fingerprint algorithm/encoding. Relative paths and all other metadata strings are preserved as supplied. The model does not normalize or verify filesystem paths, require files to exist, calculate fingerprints, decode images, or enforce sequence uniqueness across records. Folder layout, safe path handling, image/hash processing, and repository constraints remain with their later tasks. Core stays platform-independent and persistence-free.

## Project folder layout (P2-04)

Project data is rooted at `Project.RootPath`. The canonical directory tree and path-field mapping are specified in [docs/PROJECT_FOLDER_LAYOUT.md](PROJECT_FOLDER_LAYOUT.md). The root contains `project.json`; `.shotbinder/project.db` stores SQLite metadata and `.shotbinder/staging/` holds temporary writes. `Originals/`, `Thumbnails/`, `Derived/`, `Comparisons/`, `Exports/`, and `Trash/` have separate responsibilities. Original and thumbnail directories are grouped by stable Session ID; derived assets are grouped by Capture ID. Internal paths use stable GUID components rather than mutable display names. Persisted paths are project-relative with forward slashes. Infrastructure must resolve paths within the project root and reject traversal; Core models only preserve path metadata and do not make filesystem-safety guarantees. The layout defines a convention only; directory creation, sanitization, descriptor serialization, database, and atomic storage remain later tasks.

## Initial SQLite schema (P2-08)

Infrastructure references `Microsoft.Data.Sqlite` directly; Core remains independent of database packages. `ShotBinder.Infrastructure.Storage.ProjectDatabaseInitializer` creates the initial per-project relational schema on an open SQLite connection. It enables foreign keys on that connection and applies the DDL in one transaction. The initial schema contains the planned Projects, Sessions, Captures, DerivedAssets, Comparisons, and ExportRecords metadata tables. It stores metadata and project-relative asset paths only, never image bytes. The project root path is derived from the selected directory and is not stored in the Projects row.

The initializer is deliberately not a database migration mechanism. P2-09 adds schema-version tracking and migrations; P2-10 through P2-12 add repositories. The initializer does not create directories or open database files, and callers remain responsible for creating/opening the project database connection with foreign-key enforcement enabled on every connection they use.

## SQLite schema versioning (P2-09)

`ProjectDatabaseSchemaVersionManager` uses SQLite's native `PRAGMA user_version` to track the database DDL version. The initial six-table P2-08 schema is version 1. After `ProjectDatabaseInitializer.InitializeAsync` creates the baseline schema, callers run `EnsureCurrentVersionAsync`, which validates the six required tables and transactionally records version 1. It is idempotent for version-1 databases, rejects incomplete unversioned schemas, and refuses databases created by a newer app version. This version is distinct from the project metadata `SchemaVersion` field stored in `project.json` and the Projects table. Future DDL changes must add explicit sequential migrations and tests before incrementing the supported version.

## Project repository (P2-10)

`ShotBinder.Infrastructure.Storage.ProjectRepository` persists the Project metadata row in the per-project SQLite database. It provides create, lookup by ID, update, and delete operations using parameterized SQL. IDs use the canonical Guid `N` representation; creation timestamps use invariant round-trip UTC text. `RootPath` is not persisted and is rehydrated from the project root supplied when the repository is constructed. Create and update reject a Project whose root does not match the database's bound project directory. The repository requires an open caller-owned connection and does not create the database, initialize the schema, or own connection disposal. SQLite `ON DELETE RESTRICT` prevents deleting a project while dependent session metadata remains.

## Session repository (P2-11)

`ShotBinder.Infrastructure.Storage.SessionRepository` persists Core `Session` metadata in the per-project SQLite `Sessions` table. It provides create, lookup by ID, project-scoped listing, update, and delete operations with parameterized SQL. Session and Project IDs use canonical Guid `N` text; `StartedUtc` and optional `EndedUtc` use invariant ISO-8601 round-trip text. The four defined `SessionState` names are persisted exactly. Project-scoped listing orders by `SortOrder`, then `StartedUtc`, then session ID for deterministic results. The repository uses an already-open caller-owned connection and does not initialize the schema or own connection disposal. SQLite `ON DELETE RESTRICT` prevents deleting a session while captures reference it. Session lifecycle transitions remain the responsibility of P3-08; the repository stores state and does not implement or enforce transition rules.

## Global exception boundary (P1-10)

The App composition root registers three last-resort diagnostic boundaries: WinUI/XAML `Application.UnhandledException`, `AppDomain.CurrentDomain.UnhandledException`, and `TaskScheduler.UnobservedTaskException`. Fatal/unhandled UI and AppDomain exceptions are logged at Critical; unobserved task failures are logged at Error. The UI exception is deliberately left unhandled, and the task event does not call `SetObserved`, so diagnostics do not silently recover an unknown application state or change the runtime's configured escalation policy. Exception diagnostics include exception type names and the outer stack trace only. Exception messages and `Data` values are omitted because they may contain user-provided content. If logging is not yet initialized or logging itself fails, the boundary falls back to a minimal Debug message and never throws while reporting another exception.

## Deployment baseline

V1 uses packaged WinUI 3 with single-project MSIX packaging. Windows OCR is deferred from the V1 baseline to the P6-06 feasibility spike; no core capture or storage component may depend on OCR. See `docs/DECISIONS/0002-deployment-packaging-and-ocr.md`.


## Capture repository (P2-12)

`ShotBinder.Infrastructure.Storage.CaptureRepository` persists Core `CaptureItem` metadata in the per-project SQLite `Captures` table. It provides create, lookup by ID, session-scoped listing, update, and delete operations using parameterized SQL. Capture and Session IDs use canonical Guid `N` text; capture timestamps use invariant ISO-8601 round-trip UTC text; a missing source application name is stored as SQL NULL. Session-scoped listings are ordered by sequence with deterministic tie-breakers, while the database enforces `UNIQUE (SessionId, Sequence)`.

The repository requires an open caller-owned connection and does not initialize the schema, access image files, or own connection disposal. Deleting a capture remains subject to the schema's `ON DELETE RESTRICT` links from DerivedAssets and Comparisons. Atomic image/file writing remains P2-13; broader storage repository integration coverage remains P2-14.


## Atomic file writer (P2-13)

`ShotBinder.Infrastructure.Storage.AtomicFileWriter` provides a project-root-bound primitive for atomic file creation and replacement. Callers supply a project-relative destination and a callback that writes the complete content. The writer rejects rooted and traversal paths, places a uniquely named temporary file below `.shotbinder/staging/` (optionally in a caller-selected subdirectory), flushes the completed temp file, closes it, and commits it using a same-volume rename. It does not expose partial content at the final path.

Existing destinations are preserved unless the caller explicitly enables replacement. Cancellation is honored during content generation and flush, but not once the synchronous commit rename begins. Failure or cancellation removes the temporary file where possible. The default staging root is shared; file-producing tasks should pass their canonical staging category (captures, derived, comparisons, or exports) where required by the project folder layout. ProjectDescriptorStore now uses this writer for atomic create-new descriptor writes.


## Dashboard empty state (P3-01)

The App shell routes its default Dashboard destination to `DashboardPage`, which presents the first-run no-project state with theme-aware WinUI resources and a responsive centered information card. It is presentation-only: it does not enumerate project storage, create a project, or display capture activity before those workflows exist. Projects and Settings retain their placeholder pages. Project creation and the visible project list remain P3-02 and P3-03.


## Project creation (P3-02)

The Dashboard's Create Project dialog collects a user-visible project name and a directory selected with the Windows folder picker. The selected directory is the project root; the implementation does not append a name-derived child directory or sanitize the display name.

`ShotBinder.Infrastructure.Projects.ProjectCreationService` coordinates first-time metadata creation: write root `project.json` through `ProjectDescriptorStore`, exclusively create `.shotbinder/project.db`, initialize the P2-08 schema, stamp SQLite `PRAGMA user_version` through the P2-09 version manager, and insert the matching Project row through `ProjectRepository`. Existing descriptors/databases are not overwritten. If creation fails after writing metadata, the service attempts to remove only files/directories created by that attempt. The project metadata schema version is 1; SQLite DDL versioning remains a separate version value.

This task does not create final asset directories, enumerate projects, open a project, or list recent activity. Project listing and opening remain P3-03 and P3-04.


## Recent project catalog (P3-03)

ShotBinder remembers projects that the user has recently created or selected on the current device. In the packaged MSIX app, the catalog resolves under `%LOCALAPPDATA%/Packages/<PackageFamilyName>/LocalCache/Local/ShotBinder/recent-projects.json` through `Environment.SpecialFolder.LocalApplicationData`; an unpackaged test host uses `%LOCALAPPDATA%/ShotBinder/recent-projects.json`. The catalog is outside project roots and stores each stable Project ID and canonical root path, plus registration time. It does not scan drives or treat arbitrary folders as projects. `project.json` remains the source of truth: listing reloads the descriptor and includes an entry only when its ID still matches the catalog. Missing, inaccessible, malformed, or replaced roots are omitted from the current list while their references remain available if the original project becomes available again. Catalog writes use a flushed temporary file and same-directory replacement. Opening a listed project uses the read-only validation flow described below. The Projects list uses aggregate SQLite metadata counts for Sessions and Captures; it does not decode or open original screenshot files.


## Project opening (P3-04)

Selecting a project from the Projects page passes its descriptor-backed identity to `ProjectOpeningService`. The service reloads the root `project.json` and verifies that the selected identity still matches, then opens `.shotbinder/project.db` in SQLite read-only mode. It checks `PRAGMA user_version` against the exact supported DDL version, reads the Project row, and verifies that its identity and metadata match the descriptor before loading Sessions in repository-defined deterministic order.

Opening an existing project never calls the schema initializer, stamps a version, applies a migration, or writes into the project database. A missing root/database, stale descriptor, missing or mismatched Project row, malformed database, or unsupported/unversioned schema fails as a recoverable open error. The read-only connection is disposed after session metadata has been materialized. The detail page displays project identity and sessions; only the device-local recent-project catalog may be refreshed after a successful open, and that catalog remains outside project roots.

The Dashboard and Projects page also expose **Open existing project**. ExistingProjectFolderPicker uses the Windows App SDK FolderPicker with the host window ID. The selected root is passed to ProjectOpeningService.OpenAsync(string), which loads project.json and follows the same read-only database/schema/Project-row validation path before the recent-project catalog is updated. Invalid folders are not registered, and selecting a folder never moves or modifies project contents.

The recent-project catalog is a device-local index, not the project itself. Packaged MSIX installation scripts preserve this index across explicit uninstall and same-version reinstall by copying the package-local LocalCache/Local/ShotBinder/recent-projects.json byte-for-byte to %LOCALAPPDATA%/ShotBinder/InstallBackup/recent-projects.json before package removal. The installer restores the backup only when the newly installed package has no valid catalog; an already valid catalog takes precedence. The backup contains only project IDs and root paths. Project databases, originals, thumbnails, and exports remain in their project folders and are not copied by this mechanism.


## Project list summaries (P3-03 follow-up)

The Projects destination displays project name, creation time, session count, capture count, and root path. Session and capture totals are computed with read-only SQL aggregate queries against the selected project's existing database. Capture totals join Captures to Sessions so only captures owned by the selected project are counted. The list does not enumerate, decode, hash, or open original screenshot files to calculate these totals. If a database is unavailable, malformed, or at an unsupported schema version, the descriptor-backed project remains in the list with a counts-unavailable label and can still be selected to receive the normal project-opening error.



## Project rename (P3-05)

`ProjectRenameService` changes only the project's display name. It validates the selected Project against the current root `project.json` descriptor, verifies that the existing `.shotbinder/project.db` is present and at the supported SQLite DDL version, and confirms that its Projects row matches the descriptor. The database is opened read-write without create semantics; rename never initializes or migrates the database.

The service preserves Project ID, CreatedUtc, RootPath, and SchemaVersion. It writes the Projects row in a caller-owned SQLite transaction and atomically replaces the root descriptor with `AtomicFileWriter`. A same-name request is a no-op. Handled descriptor-write failures roll back the database transaction; if a descriptor replacement has already completed but the database commit fails, the service attempts to restore the previous descriptor. A process crash between the two stores is not guaranteed to be transactionally recoverable. Rename does not rename/move the project directory, change Sessions or Captures, or open/modify original screenshot files.



## Project deletion confirmation (P3-06)

The project detail page requires explicit confirmation before deleting a project. The chosen action moves the complete selected project root, including `project.json`, `.shotbinder/project.db`, original captures, thumbnails, derived assets, exports, and other root contents, to the current user's Windows Recycle Bin through the Windows shell. It does not permanently erase files or delete individual SQLite rows. The project-local `Trash/` directory remains reserved for P5-10 capture-level reversible deletion and is not used for whole-project deletion.

Before invoking the shell operation, `ProjectDeletionService` verifies the root is not a volume root or a reparse-point directory, reloads and cross-checks the descriptor, opens the existing SQLite database in read-only mode, checks the exact supported DDL version, and validates the Projects row. It does not initialize, migrate, or modify the database. The connection is closed before moving the directory.

The device-local recent-project catalog intentionally retains a deleted project's ID/root reference while that path is unavailable. Listing omits the missing root but does not discard its reference. Restoring the original folder from the Recycle Bin makes the same project visible again. The detail page clears its navigation back stack after successful deletion so the removed project cannot be reopened through Back.


## Session creation (P3-07)

The project detail page creates sessions through SessionCreationService. Before writing, the service reloads and compares the root descriptor, opens the already-existing project database without create semantics, checks the exact supported SQLite DDL version, and verifies that the Projects row still matches the descriptor. It does not initialize or migrate the database.

Session insertion and project-scoped SortOrder allocation run in one SQLite transaction. A new session receives a stable ID, the validated Project ID, the exact supplied nonblank display name, a UTC start timestamp, no end timestamp, and the initial Ready state. SortOrder is assigned after the current maximum within that Project, with overflow rejected. The repository supports a caller-owned transaction while retaining its original create method.

Session metadata is stored only in SQLite. Session creation does not create a Sessions directory or pre-create capture asset directories; those remain part of later capture-storage work. Lifecycle transition rules are implemented by the Core SessionStateMachine in P3-08. WinUI controls and persistence integration remain P3-09 scope.


## Session lifecycle state machine (P3-08)

The immutable Core Session model records one of four persisted states: Ready, Capturing, Paused, or Completed. \`SessionStateMachine.CanTransition\` defines the supported directed edges:

| Current | Next | Allowed |
|---|---|---|
| Ready | Capturing | Yes |
| Ready | Completed | Yes, including an empty session |
| Capturing | Paused | Yes |
| Capturing | Completed | Yes |
| Paused | Capturing | Yes |
| Paused | Completed | Yes |
| Completed | Any state | No |
| Any state | Same state | No |
| Other combinations | | No |

\`SessionStateMachine.Transition\` validates the requested edge and returns a new Session value. It preserves the stable session/project IDs, display name, original StartedUtc, and project SortOrder. It never mutates the source Session or reads the clock.

Completion requires an explicit caller-supplied UTC timestamp at or after StartedUtc and writes that value to EndedUtc. Non-completion transitions require EndedUtc to remain null and reject a supplied completion timestamp. Completed is terminal. The Core state machine has no WinUI, Infrastructure, SQLite, or Windows dependencies. P3-09 provides the WinUI controls and the Infrastructure persistence boundary described below.



## Session lifecycle controls and persistence (P3-09)

The project detail page exposes a state-dependent primary action for each session: Start capture for Ready, Pause for Capturing, and Resume for Paused. Complete is available for Ready, Capturing, and Paused. Completed sessions display a terminal label and no further lifecycle controls. These controls change session metadata only; they do not subscribe to the clipboard or ingest screenshots.

`SessionLifecycleService` is the Infrastructure boundary between the UI and the Core `SessionStateMachine`. It reloads the root project descriptor, opens the existing database read-write without create semantics, checks the supported SQLite DDL version, and validates the Projects row. It then starts a transaction, reloads the session, and compares the complete stored value with the session snapshot supplied by the UI. A stale snapshot is rejected instead of overwriting a newer state.

For a valid transition, the service supplies the current UTC time only when completing the session, applies the Core state machine, and updates the Sessions row in the same transaction. The service returns the updated immutable Session; the UI replaces the corresponding list item only after commit succeeds. A failed transition leaves the displayed list unchanged and reports a recoverable status message. SessionRepository transaction-aware read/update overloads retain the original method signatures for existing callers. This task does not change the SQLite schema.

## Capture status and counter placeholders (P3-10)

The project detail page reserves a compact capture summary area on each session row. Until the Phase 4 capture pipeline is implemented, the capture status is shown as **Pending integration** and the capture count as **Not tracked yet**. Supporting text explains that live values will appear when screenshot capture is implemented.

These values are intentionally static presentation placeholders. They are not derived from the session lifecycle state, do not claim that a clipboard listener is connected, and do not represent a measured zero count. P3-10 adds no Core model, Infrastructure service, repository query, asset file, or SQLite schema change. Clipboard intake and capture persistence remain Phase 4 responsibilities.



## Clipboard listener host (P4-01)

`ShotBinder.Infrastructure.Capture.ClipboardListenerHost` owns a per-instance, invisible Win32 message-only window created with `HWND_MESSAGE`. It is created on the caller's UI/message-pump thread and must be disposed on that same thread. The host registers a unique window class, roots its native window-procedure callback while the HWND exists, and destroys the HWND and unregisters the class during disposal.

The window procedure translates `WM_CLIPBOARDUPDATE` into the managed `ClipboardUpdated` event. Subscribers run on the window's owning thread; exceptions from one subscriber are isolated so they do not escape across the unmanaged window-procedure boundary or prevent later subscribers from running.

P4-01 creates the window host only. It does not call `AddClipboardFormatListener`, so no system clipboard notifications are subscribed yet, and it does not open or read clipboard data. P4-02 adds registration; P4-03 owns clean unregistration. Application lifecycle composition and session-state gating remain later tasks.

## Capture file staging and verification (P4-08)

`CaptureFileStager` accepts the validated `LosslessCaptureImage` produced by P4-07 after clipboard access has ended. It writes the PNG to a unique temporary file below `.shotbinder/staging/captures` using the shared `AtomicFileWriter`. The writer flushes the temporary file, then invokes the optional caller-supplied verifier over a read-only stream before the final rename. The capture verifier checks file length and compares every byte against the validated in-memory PNG. A failed verification or cancellation removes the temporary file and never exposes a final asset path.

A successful verification atomically moves the file to `Originals/<session-id-N>/<capture-id-N>.png`. Existing destinations are not overwritten. The immutable `StagedCaptureFile` result contains the stable session/capture IDs, canonical project-relative path, source clipboard format, dimensions, verified byte size, and MIME type. P4-08 does not update SQLite or commit a `CaptureItem`; P4-09 owns the metadata transaction after the original file exists.

## Capture metadata commit (P4-09)

`CaptureCommitService` commits metadata only for a staged original whose owning session still exists in the selected project and remains in the Capturing state. It revalidates the root descriptor, existing SQLite database, supported DDL version, matching Projects row, and complete session snapshot. The session is re-read inside the insert transaction so a concurrent Pause or Complete transition prevents a stale capture from being recorded.

Before opening the metadata transaction, the service resolves only the canonical `Originals/<session-id-N>/<capture-id-N>.png` path, opens the final file without write/delete sharing, and compares every byte against the exact `LosslessCaptureImage` passed to P4-08. It computes the lowercase SHA-256 fingerprint during that streaming comparison and keeps the file handle open through the metadata commit. The capture sequence is allocated as the next one-based value scoped to the session inside the same SQLite transaction as the insert.

The persisted `CaptureItem` contains UTC time, capture method, original path, reserved canonical thumbnail path, image dimensions, verified file size, MIME type, SHA-256 fingerprint, and optional source application name. The thumbnail path is reserved metadata only; P5-01 owns thumbnail generation. If metadata commit fails after the original file has been placed, the file is left intact for the recovery behavior defined in P11-01. The service does not change session state or create derived assets. The App-owned `CaptureCommitService` serializes commit requests with a single asynchronous operation gate, so clipboard captures and manual imports cannot allocate the same next sequence concurrently. Its paired `CaptureUndoService` uses the same gate, preventing latest-capture removal from racing an in-flight metadata commit.


## System tray integration (P4-11)

The notification-area icon is owned by an Infrastructure Win32 host and is registered with `Shell_NotifyIcon`. Its callback window is created and destroyed on the existing WinUI UI thread; no polling loop or worker thread is introduced. The icon is removed on explicit application exit and the host releases its native window resources deterministically. The host re-adds the icon when the Windows taskbar is recreated.

The tray icon exposes two actions: **Open ShotBinder** and **Exit ShotBinder**. A left click/key selection opens and activates the main window. Closing the main window through its system affordance hides it rather than terminating the process while tray registration is healthy. Explicit Exit bypasses close-to-tray, removes the icon, disposes the tray host and global hotkey service, and lets the application terminate. If tray initialization fails, the application remains usable and window closing falls back to the normal close behavior.

P4-11 does not add startup-on-login, capture controls, or project/session behavior. Tray and window lifecycle actions execute on the UI thread. Capture notifications are implemented separately in P4-12.


## Capture notifications (P4-12)

The packaged WinUI 3 app uses the Windows App SDK `AppNotificationManager` and `AppNotificationBuilder`. `WindowsAppNotificationHost` subscribes to `NotificationInvoked` before calling `Register()`, unregisters during application shutdown, and returns the main window to the foreground when a notification is activated. The package manifest declares the matching toast-activation CLSID and out-of-process COM executable registration required for MSIX notification activation.

`CaptureCommitService` raises `CaptureCommitted` only after the SQLite metadata transaction succeeds. Event subscribers are isolated individually; a subscriber exception cannot undo a committed capture or turn a successful commit into a reported failure. The App marshals notification display to the WinUI window dispatcher. Exceptions from notification registration, dispatch, or display are logged and never affect a successful capture. Windows may silently suppress app notifications in elevated/admin execution, so the absence of a toast in that unsupported mode is not guaranteed to produce a diagnostic.

Notification content is deliberately generic: it identifies a screenshot capture and its session-local sequence only. It does not include project names, source application names, filesystem paths, image bytes, or other screenshot content. The host is connected to the App-owned capture commit service. P4-15 now composes the clipboard intake, staging, and commit pipeline; the real notification and Snipping Tool acceptance remains an interactive Windows check. Elevated/admin execution does not provide the supported app-notification experience, so notification absence must not block capture.


## Pause and undo latest capture (P4-13)

Pause/Resume remains a persisted session lifecycle transition from P3-09. P4-04's `ClipboardSessionGate` registers the clipboard listener only while the session is Capturing, so a successful Pause closes intake and Resume re-enables it. A Paused session can still remove the most recent persisted capture without reopening clipboard intake.

`CaptureUndoService` accepts only a current Capturing or Paused session snapshot, revalidates the selected project descriptor and database, then reads the latest session capture inside a SQLite transaction. It validates canonical original/thumbnail paths, moves the original and any existing thumbnail to `.shotbinder/staging/undo/<undo-operation-id-N>/`, deletes exactly that newest capture row in the same transaction, and removes the staged files only after commit. If the database operation fails, including an `ON DELETE RESTRICT` reference from a derived asset or comparison, the transaction is rolled back and the files are restored to their original paths. A stale session snapshot, Ready/Completed session, missing original, or non-canonical path is rejected without deleting metadata. A failed staging cleanup is left for the P11 recovery work rather than reporting an already-committed undo as failed.

The session card shows **Undo latest capture** only for Capturing and Paused states and requires explicit confirmation. Undo removes one newest capture per invocation; it does not cascade-delete derived assets or comparisons and does not change the session state.


## Manual image import (P4-14)

Manual import is available only for sessions in the persisted Capturing state. The WinUI session card opens the Windows FileOpenPicker for one image file, initializes the picker with the main window HWND, and filters common raster formats: PNG, JPEG, BMP, GIF, and TIFF. Paused, Ready, and Completed sessions do not expose the action.

ImageFileImporter receives the StorageFile selected by the picker so it retains the user's picker-granted file access. It opens the source read-only, checks the encoded input size against the 256 MiB capture limit, decodes the first frame through Windows Imaging Component, and materializes BGRA pixels before encoding a lossless PNG. Images above 64 million pixels and normalized outputs above 256 MiB are rejected. GIF imports use the first frame. The original selected file is not renamed, overwritten, moved, or deleted.

The normalized image is tagged with CaptureImageSourceFormat.ImportedFile, staged through the existing CaptureFileStager byte-verification and atomic promotion boundary, then committed through the existing CaptureCommitService with CaptureMethod=ManualImport. The source application remains null. The commit service still revalidates that the selected session is Capturing inside the SQLite transaction, so a stale UI snapshot cannot bypass Pause or Complete. The ordinary capture-committed event and notification path run only after commit.


## End-to-end clipboard capture composition (P4-15)

The WinUI App owns the active `ClipboardCapturePipeline`, not the project detail page. The pipeline is created on the existing UI thread for the one session in Capturing state. It owns the native `ClipboardListenerHost`, `ClipboardSessionGate`, and `ClipboardDataCopier`. The clipboard callback copies the supported clipboard image bytes synchronously while the clipboard is open, then closes the clipboard before returning to the native message loop. During that same clipboard-open window, the copier snapshots only the clipboard owner PID from its owner HWND. After the clipboard has closed, the bounded capture worker reads that process's executable file description (falling back to its executable name). It never uses the foreground window; unavailable owners and generic Windows brokers become the literal source label `Unknown`. The UI callback does not read executable metadata, decode images, write files, or access SQLite.

Copied images enter a bounded channel with capacity two and a single reader. A worker processes images sequentially through `ClipboardCaptureProcessor`: WIC normalization to lossless PNG, `CaptureFileStager` exact-byte verification and atomic promotion to the canonical Originals path, and `CaptureCommitService` transactionally inserting the metadata and session-scoped sequence. The normal post-commit App event updates the UI count and submits the privacy-preserving Windows notification. A full queue rejects the newest copied update and reports that the app is still processing prior screenshots; it does not accumulate an unbounded memory backlog.

`SessionLifecycleService` permits only one Capturing session per project, preventing a single clipboard update from being ambiguously recorded in multiple sessions. Pause closes the persisted state gate and the App unregisters/disposes the listener. Resume creates a fresh pipeline. Complete also stops intake. Hiding the main window to the tray does not stop capture. Switching projects pauses the previous project's active session before the listener is retargeted. Explicit Exit and a real window close when the tray is unavailable persist Pause and release the native listener before closing the window.

The project detail page obtains per-session capture counts from SQLite when a project opens and updates the displayed count after each committed clipboard or manual import capture. Returning to the page reloads authoritative counts from metadata.

The automated 20-update proof uses the actual hidden Win32 listener window and sends synthetic `WM_CLIPBOARDUPDATE` messages. An injected clipboard API supplies a deterministic validated PNG. The real WIC conversion, file stager, project database, capture sequence, and SHA-256 verification path are exercised. This verifies pipeline composition and repeated commits on the Windows CI machine; it does not claim that 20 real Snipping Tool screenshots have been manually copied and inspected.


## Image-processing boundary (P7-01)

`ShotBinder.Core.Imaging.IImageProcessor` is the platform-independent boundary for image inspection, pixel decoding, bounded PNG thumbnail creation, resizing, and encoding. Its value objects describe image metadata, tightly packed premultiplied BGRA8 pixels, resize/encoding options, and encoded output without referencing WinUI, Windows App SDK, or WIC.

`ShotBinder.Infrastructure.Imaging.WindowsImageProcessor` implements the boundary with Windows Imaging Component. It owns decoder/encoder creation, EXIF-aware decode, pixel-buffer copying, dimension and source-size validation, thumbnail output bounds, JPEG quality configuration, and PNG/JPEG/BMP encoding. Source files are opened read-only; operations return in-memory outputs and honor cancellation between processing stages.

The App composes the Windows implementation once and passes the interface to the Project detail page. The gallery and full-resolution viewer no longer create `BitmapDecoder` or `BitmapEncoder` objects. They receive a Core pixel buffer and perform only the WinUI-specific conversion needed to display a `SoftwareBitmap`. The existing `CaptureThumbnailGenerator` remains as a compatibility adapter for the P5-02 persistence workflow and delegates actual codec work to `IImageProcessor`.

## Thumbnail generation (P5-01)

`CaptureThumbnailGenerator` delegates image decoding and thumbnail encoding to `IImageProcessor`. It retains the P5-01 256 MiB source-file and 64-million-pixel limits and returns the resulting PNG in memory. It does not alter the original file on disk.

The output is a PNG preview. The longest side is at most 320 pixels, the shorter side is calculated from the source aspect ratio and rounded to the nearest pixel, and images already within the bounds are not upscaled. WIC uses Fant interpolation. Encoded output is limited to 4 MiB. The generator returns `GeneratedCaptureThumbnail` containing PNG bytes, actual output dimensions, MIME type, extension, and byte size.

P5-01 owns in-memory generation. P5-02 owns byte verification and atomic persistence to the canonical `Thumbnails/<session-id-N>/<capture-id-N>.png` path. The path is already reserved in `CaptureItem.ThumbnailPath` by P4-09, so persisting a preview does not modify SQLite. A missing thumbnail remains a recoverable preview condition and never makes the original unavailable.


## Thumbnail persistence (P5-02)

`CaptureThumbnailPersistenceService` receives the selected project and committed capture snapshot. It revalidates the project descriptor, SQLite schema and stored Project row, the owning session, and the current capture row. It requires the exact canonical `Originals/<session-id-N>/<capture-id-N>.png` and `Thumbnails/<session-id-N>/<capture-id-N>.png` paths. It opens the original read-only without write/delete sharing, verifies the recorded byte size and SHA-256, then asks `CaptureThumbnailGenerator` to obtain a bounded in-memory PNG through the shared `IImageProcessor` implementation.

The PNG is written through `AtomicFileWriter` using the private `.shotbinder/staging/thumbnails/` category. The fully flushed temporary file is reopened read-only and compared byte-for-byte against the generated result before a same-volume rename to the canonical thumbnail destination. Existing thumbnails may be atomically replaced, allowing damaged or stale previews to be regenerated. A failed or cancelled write leaves the previous thumbnail intact and never modifies the original capture or SQLite metadata.

The service shares the App-owned `CaptureCommitService` operation gate with `CaptureUndoService`. This serializes thumbnail work against commit and latest-capture removal so Undo cannot move the original or thumbnail while generation/persistence is in progress. The App submits committed clipboard and manual-import captures to a bounded single-reader queue (32 requests). Thumbnail work does not block the clipboard callback, capture notification, or UI count update. Queue overflow or generation failure is logged and drops only the regenerable preview; the original and capture metadata remain committed. The queue drains on application exit.


## Bounded thumbnail bitmap cache (P5-03)

`ThumbnailBitmapCache` is an App-owned Infrastructure resource for decoded previews. It stores independent `SoftwareBitmap` copies in BGRA8 format, keyed by the pair (Project ID, Capture ID). The default resident decoded-memory budget is 64 MiB. Each entry is charged as `PixelWidth × PixelHeight × 4` bytes. The cache's byte count is the decoded pixel payload budget, not encoded PNG size.

The linked-list head is most recently used and the tail is least recently used. A successful lookup moves the entry to the head. An insertion that exceeds the available budget disposes tail entries until the new entry fits. An individual image larger than the entire capacity is rejected without evicting existing entries. Replacing an existing key removes and disposes the prior bitmap before accounting the new copy. Remove, Clear, and Dispose release resident `SoftwareBitmap` resources and update the byte count.

The cache copies inputs so callers retain their own bitmap lifetime. Cache hits return a separate caller-owned bitmap copy; the caller must dispose that copy. The copy returned to a gallery view is not included in the resident cache budget, so later gallery/virtualization code must keep outstanding display copies bounded and short-lived. The App owns one cache for its lifetime and disposes it during native-host/application shutdown. P5-03 provides the bounded cache service; P5-04/P5-05 connect visible gallery items to cache lookup/population and virtualization.


## Session screenshot gallery (P5-04)

The Project detail page loads a gallery only after the user opens a session's **View screenshots** action. It does not enumerate or decode every project's captures when a project first opens. `ProjectOpeningService.GetCapturesBySessionAsync` revalidates the project descriptor, SQLite schema version, and stored Project row using the existing read-only project-opening path. It verifies the session belongs to that project, then reads capture metadata from `CaptureRepository.ListBySessionIdAsync`, which orders by the stable session sequence. No image bytes are stored in SQLite or read by this metadata query.

Each gallery item displays its persisted sequence number and the filename from `CaptureItem.RelativePath`. Preview decoding uses only `CaptureItem.ThumbnailPath`; the resolved path must remain beneath `Project.RootPath`. The stored preview is checked against the P5-01 4 MiB and 320-pixel bounds before it is decoded to BGRA8 with premultiplied alpha through `IImageProcessor`; WIC remains inside Infrastructure. A missing, corrupt, oversized, or out-of-root preview produces a placeholder for that item and does not prevent other cards from rendering. The gallery never opens the full-resolution original.

The App-owned `ThumbnailBitmapCache` supplies cached copies or receives a newly decoded preview. Its resident decoded-pixel accounting remains capped at 64 MiB. A gallery item owns its `SoftwareBitmapSource`; those displayed sources are disposed when the gallery collapses, another session is opened, or the page navigates away. Cache-hit copies and decoded temporary bitmaps are disposed after setting the XAML image source.

P5-04 introduced the first on-demand gallery grid. P5-05 replaced its non-virtualized `ItemsControl` surface with `ItemsRepeater` and a bounded `ScrollViewer`, so large sessions do not materialize every thumbnail control or decode every preview at once.


## Virtualized screenshot gallery (P5-05)

P5-05 replaces the gallery `ItemsControl` with a WinUI `ItemsRepeater` using `UniformGridLayout`. It is hosted by a fixed-height vertical `ScrollViewer`, which provides a finite viewport and user scrolling. The layout wraps items horizontally and sizes each card from the responsive available width. Unlike `ItemsControl`, `ItemsRepeater` virtualizes its UI layout; its `ElementPrepared` and `ElementClearing` lifecycle events are used instead of relying on Loaded/Unloaded events for recycled elements. See [Microsoft's ItemsRepeater guidance](https://learn.microsoft.com/en-us/windows/apps/develop/ui/controls/items-repeater).

The gallery query still reads all capture metadata for the selected session in persisted sequence order. Those data objects are lightweight and do not contain decoded images. A thumbnail decode starts only after the repeater realizes its card. Cache hits return caller-owned bitmap copies; cache misses read only the project-contained persisted thumbnail PNG, check its size and dimensions, decode to BGRA8, and populate the App-owned 64 MiB LRU cache.

Each realized card receives a unique preview request token. When the repeater clears/recycles that element, the handler cancels the request, detaches the Image.Source, and disposes its `SoftwareBitmapSource`. If a decode completes after an element has been recycled, the request-token and project-identity checks prevent the stale result from being assigned; the unused source is disposed. Clearing the gallery's ObservableCollection on collapse, refresh, Undo, or page navigation also clears realized elements through the repeater lifecycle.

Virtualization bounds realized UI and display bitmap sources, while the shared LRU cache bounds resident decoded pixel memory. The complete capture metadata list and project database query remain materialized for the selected session; this task does not add incremental database paging. A 500-capture Windows UI test and measured peak-realized-item/cache evidence remain required before P5-05 is checked.

## Single-selection gallery state (P5-06)

P5-06 adds one transient selection to the virtualized session gallery. Each card is an accessible WinUI `ToggleButton`; its checked state is synchronized with a lightweight `CaptureGalleryItem.IsSelected` flag, and a theme-aware accent outline provides the visible selection cue. The page permits only one selected capture in the one expanded session gallery. The gallery header reports the selected sequence.

Selection belongs to capture identity rather than the realized visual element. When an `ItemsRepeater` prepares a card, it reapplies that item's selected state to the newly realized ToggleButton and outline. Clearing/recycling an element removes its control reference, so selection cannot be carried by a recycled card into a different capture. Refresh preserves the selected capture ID only when the capture is still present. Collapse, session switching, page navigation, and Undo of the selected capture clear selection.

This is presentation state only. Selecting or clearing a capture does not update SQLite, change capture sequence/order, read the original screenshot, or modify thumbnail files. Future gallery actions can consume the one selected CaptureGalleryItem without inventing a separate persisted selection model.


## Capture gallery ordering (P5-08)

The persisted `Captures.Sequence` value is the display order within a session. Manual reorder operations are expressed in stable capture IDs through Core `CaptureSequenceOrder`; Infrastructure `CaptureReorderService` validates project/session identity and updates sequence values in one SQLite transaction. To satisfy the unique `(SessionId, Sequence)` constraint during a reorder, rows are temporarily moved above the current maximum before final one-based values are assigned. Reorder shares the App's capture-operation semaphore with capture commit, thumbnail persistence, and Undo. It changes metadata only; original and thumbnail files remain at their canonical ID-based paths. Undo uses `CapturedUtc` to identify the newest capture independently of visual order, then compacts display sequences after deletion.


## Capture display names (P5-09)

A capture's optional DisplayName is user-facing metadata, not a storage identifier. The null value falls back to the automatic sequence label. Rename is persisted by CaptureRenameService in SQLite, scoped to the stable capture and owning session IDs, and serialized with capture commit, thumbnail persistence, reorder, and Undo through the shared capture-operation semaphore. Original and thumbnail files stay at their canonical ID-based paths and their bytes are not opened or rewritten. Schema-v1 projects are upgraded by the sequential v1-to-v2 migration during project opening after descriptor/database project identity validation; schema-v2 opens do not issue schema writes.


## Project-local capture trash (P5-10)

Capture deletion is a reversible project-local file move, not permanent deletion. `CaptureTrashService` shares the capture-operation semaphore with capture commit, thumbnail persistence, reorder, rename, and Undo. It validates the selected project/session, moves the original and available thumbnail to `.shotbinder/trash/{operationId}/{captureId}`, and inserts the complete recovery metadata row in `CaptureTrash` while deleting the active `Captures` row and compacting visible sequence values in one SQLite transaction. File moves are reversed if the metadata transaction fails. Derived-asset or comparison foreign keys reject the operation and the source files are restored. The recovery row retains the canonical original/thumbnail relative paths and all capture metadata for a later restore implementation; P5-10 does not permanently delete trash.


## Selected capture details panel (P5-11)

The expanded gallery projects selected `CaptureItem` metadata into a lightweight inline details panel. It appears only for exactly one selected stable capture ID and collapses when the selection is empty or contains multiple captures. Dimensions, byte size, media type, capture method/time, source app, original path/name and content hash are already persisted fields; no additional database lookup, original image read, decode, cache, or schema migration is required. Rename/reorder updates flow through the retained `CaptureGalleryItem` notification model, so the panel remains attached to capture identity through virtualization and sequence changes.


## On-demand full-resolution viewer (P5-12)

The gallery full-resolution viewer opens one capture's immutable ID-based original PNG only after a double-click or explicit context-menu command. Before decode it validates the canonical `Originals/{sessionId}/{captureId}.png` path, project containment, recorded file size and image dimensions, the existing 256 MiB source limit, and the established 64-million-pixel bound. WIC decodes a single BGRA8 SoftwareBitmap. The modal viewer renders at native size in a scrollable viewport and changes layout size for 10–300% zoom; it adds no persistent cache and does not use thumbnail files as a fallback. The input stream is closed after decode, then the image source is detached and bitmap disposed when the dialog closes or fails. Viewing is read-only and does not update SQLite or image files.


## Gallery sorting and filtering (P5-13)

The session view model keeps `Captures` as the canonical collection in persisted manual sequence and exposes a separate `VisibleCaptures` projection for filtering and display sorting. Core `CaptureGalleryView` computes this projection from existing metadata only. Supported modes are Manual order, Newest first, Oldest first, Largest first, and Name A to Z. Search includes custom/automatic labels, filenames/paths, source application, MIME type, capture method, content hash, and dimensions. Projection reconciliation reuses existing `CaptureGalleryItem` instances by stable capture ID to preserve selection identity and any realized preview state. Changing a view clears current selection to avoid acting on filtered-out items. Drag/drop reorder is gated to unfiltered Manual order, so display sorting never changes persistent `Captures.Sequence`. The feature introduces no database writes, migrations, original-image access, thumbnail decode, or file I/O.

# Database schema

## Storage strategy

The canonical directory tree, responsibilities, relative-path format, staging rules, and archive boundaries are defined in [docs/PROJECT_FOLDER_LAYOUT.md](PROJECT_FOLDER_LAYOUT.md). This document defines the metadata schema, not filesystem creation behavior.

- One SQLite database per project at .shotbinder/project.db.
- project.json stores the project ID, display name, creation date, and schema version.
- SQLite stores metadata and project-relative paths, not image BLOBs.
- Use Microsoft.Data.Sqlite directly with SQL/repository classes initially; do not add EF Core for V1.
- Keep schema changes versioned and tested.

## Planned entities

| Entity | Key fields |
|---|---|
| Project | Id, Name, CreatedUtc, RootPath, SchemaVersion |
| Session | Id, ProjectId, Name, State, StartedUtc, EndedUtc, SortOrder |
| CaptureItem | Id, SessionId, Sequence, CapturedUtc, CaptureMethod, RelativePath, ThumbnailPath, Width, Height, ByteSize, MimeType, Hash, SourceAppName?, DisplayName? (SQLite v2) |
| DerivedAsset | Id, CaptureId, Kind, Format, RelativePath, Width, Height, ByteSize, CreatedUtc, SettingsJson |
| Comparison | Id, Name, CaptureAId, CaptureBId, Mode, Opacity, RelativeOutputPath?, CreatedUtc |
| ExportRecord | Id, Type, RelativePath, Status, SettingsJson, CreatedUtc |


## Initial SQLite schema (P2-08)

Each project stores one SQLite database at `.shotbinder/project.db`. The initial schema is created by `ShotBinder.Infrastructure.Storage.ProjectDatabaseInitializer.InitializeAsync` on an already-open `Microsoft.Data.Sqlite.SqliteConnection`. The initializer enables and verifies foreign-key enforcement on that connection, then creates the tables and indexes in one transaction. It does not create the project directory or database file.

The initial schema creates the six metadata tables from the planned entity list:

| Table | Columns and constraints |
|---|---|
| `Projects` | `Id` (TEXT primary key), `Name`, `CreatedUtc`, and positive `SchemaVersion`. |
| `Sessions` | `Id`, `ProjectId` (foreign key to Projects), `Name`, `State`, `StartedUtc`, optional `EndedUtc`, and non-negative `SortOrder`. State is limited to the persisted `Ready`, `Capturing`, `Paused`, and `Completed` values; Core `SessionStateMachine` enforces the lifecycle transition graph. |
| `Captures` | `Id`, `SessionId` (foreign key to Sessions), positive `Sequence`, `CapturedUtc`, `CaptureMethod`, `RelativePath`, `ThumbnailPath`, positive `Width`, `Height`, and `ByteSize`, `MimeType`, `Hash`, and optional `SourceAppName`. `(SessionId, Sequence)` is unique. |
| `DerivedAssets` | `Id`, `CaptureId` (foreign key to Captures), `Kind`, `Format`, `RelativePath`, positive `Width`, `Height`, and `ByteSize`, `CreatedUtc`, and `SettingsJson`. |
| `Comparisons` | `Id`, `Name`, `CaptureAId` and `CaptureBId` (foreign keys to Captures), `Mode`, `Opacity`, optional `RelativeOutputPath`, and `CreatedUtc`. |
| `ExportRecords` | `Id`, `Type`, `RelativePath`, `Status`, `SettingsJson`, and `CreatedUtc`. |

All identifiers are stored as TEXT values; the storage adapters use the canonical Guid `N` representation. Timestamps are TEXT values and the storage adapters must serialize UTC values in an invariant ISO-8601 representation. The schema does not attempt to parse timestamp text or define a timestamp conversion policy.

The `Projects` row mirrors project identity and descriptor metadata, but deliberately has no `RootPath` column. A project database moves with its project directory; the root path is derived from the selected directory and is not persisted in `project.json` or SQLite. `Projects.SchemaVersion` is the project metadata field from the Core `Project` model. It is not the SQLite DDL version.

Foreign keys use `ON DELETE RESTRICT`, avoiding implicit cascading deletion of project, session, capture, derived, and comparison metadata. The schema includes indexes for project session ordering, derived assets by capture, comparisons by either capture, and exports by creation time. Capture sequence uniqueness is enforced by a table constraint.

**Task boundary:** P2-08 creates the initial tables and indexes only. It does not add a schema-history table, migration runner, or `PRAGMA user_version` management; P2-09 owns SQLite schema versioning. Project/session/capture repositories remain P2-10 through P2-12. The initializer is idempotent for a database with this initial schema because it uses `CREATE TABLE IF NOT EXISTS` and `CREATE INDEX IF NOT EXISTS`; it is not a migration system and does not rewrite an existing schema.

## SQLite schema versioning (P2-09)

SQLite's native PRAGMA user_version is the authoritative version for the database DDL. The original P2-08 six-table baseline is schema version 1. The current schema version is 3, which adds the optional Captures.DisplayName column for P5-09 and the CaptureTrash recovery metadata table for P5-10. Version zero means an otherwise-baseline database has not yet been version-stamped. This integer is separate from both the root project.json schemaVersion and Projects.SchemaVersion, which describe project metadata/format rather than SQLite DDL.

New project initialization calls ProjectDatabaseInitializer.InitializeAsync to create the unchanged schema-v1 baseline, then ProjectDatabaseSchemaVersionManager.EnsureCurrentVersionAsync to validate and stamp version 1 before applying sequential migrations through version 3. The v1-to-v2 migration adds nullable Captures.DisplayName with a check rejecting empty/whitespace values. Version stamping and each migration are transactional. Existing version-1 projects are upgraded when opened, but only after the project descriptor and stored Project row have been validated against the selected project. Current version-3 projects are not rewritten merely by opening them. Original and thumbnail files are not part of a database schema migration.

A database reporting a version newer than the application supports is rejected without being downgraded or modified. A failed migration rolls back the DDL and version stamp so the prior version is available for a safe retry. Continue adding sequential migrations and tests before increasing ProjectDatabaseSchemaVersionManager.CurrentVersion; do not use project metadata SchemaVersion for SQLite DDL changes.
## Project model (P2-01)

The Core `Project` entity represents the planned Project fields above:
- `Id`: non-empty `Guid`.
- `Name`: non-whitespace display name, preserved exactly as supplied.
- `CreatedUtc`: `DateTimeOffset` with a zero UTC offset.
- `RootPath`: non-whitespace path string, preserved without normalization.
- `SchemaVersion`: positive integer.

The model is immutable after construction. It preserves display names exactly and does not create folders, validate filesystem existence, or read/write `project.json`. P2-05 provides a separate helper for deriving safe filename components; it does not mutate `Project.Name` or normalize `RootPath`. Folder creation, descriptor serialization, and repository behavior remain later tasks. No SQLite schema or migration is introduced by P2-01.

## Project descriptor (P2-06)

The root `project.json` file stores `id`, `name`, `createdUtc`, and `schemaVersion` using UTF-8 JSON with camel-case property names. `id` is a non-empty Guid; `name` is preserved as entered; `createdUtc` must have a zero UTC offset; and `schemaVersion` must be positive. `RootPath` is not stored: `ProjectDescriptorStore.LoadAsync` derives it from the directory containing `project.json`. Missing required properties, malformed JSON, or invalid metadata are reported as invalid descriptor data. Unknown JSON properties are ignored for additive evolution; schema migration behavior belongs to P2-09. Creation refuses to overwrite an existing descriptor and is not atomic; P2-13 introduces the shared atomic file writer.
## Filename sanitization (P2-05)

Filename sanitization is a boundary helper, not a domain-model invariant. Callers may derive one safe filename component from a display label when a generated file needs a human-readable name. Persisted Project and Session display names remain as entered. Internal project files continue to use stable GUID-based names from `docs/PROJECT_FOLDER_LAYOUT.md`; sanitized display labels must not become identity or path-containment controls. See `docs/FILE_NAME_SANITIZATION.md` for invalid characters, reserved device names, and limitations.

## Session model (P2-02)

The Core `Session` entity represents the planned Session fields above:
- `Id`: non-empty `Guid`.
- `ProjectId`: non-empty `Guid` identifying the owning project.
- `Name`: non-whitespace display name, preserved exactly as supplied.
- `State`: defined `SessionState` value: `Ready`, `Capturing`, `Paused`, or `Completed`.
- `StartedUtc`: `DateTimeOffset` with a zero UTC offset.
- `EndedUtc`: optional `DateTimeOffset` with a zero UTC offset; when supplied it cannot precede `StartedUtc`.
- `SortOrder`: non-negative integer within the owning project.

The entity is immutable after construction. The enum defines the persisted state values; Core `SessionStateMachine` (P3-08) defines allowed transitions and the EndedUtc completion rule. The model does not access the Project instance, create folders, or persist data.

## Capture item model (P2-03)

The Core `CaptureItem` entity represents the planned CaptureItem fields above:
- `Id`: non-empty `Guid`.
- `SessionId`: non-empty `Guid` identifying the owning session.
- `Sequence`: positive, one-based integer within the session. Uniqueness across a session is enforced by the later persistence layer.
- `CapturedUtc`: `DateTimeOffset` with a zero UTC offset.
- `CaptureMethod`: non-whitespace string. The persisted method vocabulary is intentionally not fixed in this task.
- `RelativePath` and `ThumbnailPath`: non-whitespace project-relative path strings, preserved exactly as supplied.
- `Width` and `Height`: positive pixel dimensions.
- `ByteSize`: positive image size in bytes.
- `MimeType`: non-whitespace media type string.
- `Hash`: exact-file fingerprint in the form `sha256:` followed by a lowercase hexadecimal SHA-256 digest. `CaptureCommitService` computes it incrementally from the canonical saved original using a 64 KiB buffer while verifying those bytes against the validated normalized PNG, then persists it in `Captures.Hash`.
- `SourceAppName`: optional non-whitespace source application name, preserved as supplied when present. Clipboard captures store the application name resolved from the clipboard owner process, or the literal `Unknown` when attribution is unavailable or only a generic Windows broker can be identified. Non-clipboard imports may leave this field NULL.

The entity is immutable after construction. It does not validate path roots or existence, create files, normalize paths, decode images, compute hashes, enforce per-session sequence uniqueness, or add persistence. Those concerns belong to the folder-layout, image-processing, and repository tasks.

## Consistency rules

- Capture sequence numbers are unique within a session.
- Persist relative paths wherever practical.
- Use transactions for metadata changes and ordering.
- Write captures to staging, validate them, then move them to their final path.
- On project open, detect missing and orphaned files and offer repair/re-index rather than crashing.
- Before ZIP export, close/checkpoint the database and include the data needed to preserve project structure.

Implementation status: P2-08 adds the initial six-table schema and transactional initializer in Infrastructure. Schema version tracking/migrations remain P2-09; project, session, and capture repositories remain P2-10 through P2-12. P2-04 separately defines the canonical project directory layout.

## Project repository (P2-10)

The Infrastructure `ProjectRepository` maps the `Projects` table to the Core `Project` model. It inserts, reads by ID, updates, and deletes rows with parameterized SQLite commands. The `Id` value is stored as a lowercase canonical Guid `N` string. `CreatedUtc` is stored as invariant ISO-8601 round-trip text with a zero UTC offset. `RootPath` remains derived from the selected project directory and is not stored in the database; repository reads receive it from the repository's constructor argument. The repository does not create the database or initialize its schema. Callers open the project database, initialize the schema, record/validate the SQLite DDL version, and enable foreign-key enforcement on every connection before using storage repositories. Deletion honors the schema's `ON DELETE RESTRICT` relationship to Sessions.
## Session repository (P2-11)

The Infrastructure `SessionRepository` maps the `Sessions` table to the Core `Session` model. It inserts, reads by ID, lists sessions by owning Project ID, updates, and deletes rows with parameterized SQLite commands. Session and Project identifiers are stored as canonical Guid `N` strings. `State` is stored using the defined `SessionState` enum names (`Ready`, `Capturing`, `Paused`, `Completed`), without implementing lifecycle transitions. `StartedUtc` and optional `EndedUtc` use invariant ISO-8601 round-trip text with a zero UTC offset. The project-scoped listing is deterministic: rows are ordered by `SortOrder`, then `StartedUtc`, then `Id`. The repository does not create the database or initialize/version its schema; callers provide an open connection with foreign-key enforcement enabled. Caller-owned transaction overloads support atomic multi-step operations such as P3-09 lifecycle transitions. Deletion honors the schema's `ON DELETE RESTRICT` relationship from Captures to Sessions.

## Capture repository (P2-12)

The Infrastructure `CaptureRepository` maps Core `CaptureItem` metadata to the existing `Captures` table. It provides parameterized create, lookup by capture ID, session-scoped listing, update, and delete operations. Capture and Session IDs use canonical Guid `N` strings. `CapturedUtc` uses invariant ISO-8601 round-trip text with a zero UTC offset; optional `SourceAppName` is stored as SQL NULL when absent. Session-scoped listings are ordered by `Sequence` (with timestamp and ID as deterministic tie-breakers). The schema's `UNIQUE (SessionId, Sequence)` constraint remains authoritative for per-session sequence uniqueness.

The repository uses an already-open caller-owned SQLite connection and does not initialize/version the schema, access image files, normalize paths, or calculate image metadata. Callers remain responsible for connection setup and foreign-key enforcement. SQLite `ON DELETE RESTRICT` prevents capture deletion while `DerivedAssets` or `Comparisons` rows reference it. P2-13 owns atomic file writing; P2-14 owns broader storage repository integration tests.


## Session lifecycle persistence (P3-09)

P3-09 persists lifecycle changes in the existing `Sessions` table without changing its columns or the SQLite DDL version. The state remains one of `Ready`, `Capturing`, `Paused`, or `Completed`. Non-completion transitions preserve `EndedUtc` as SQL NULL. A Completed transition writes the UTC completion timestamp to `EndedUtc`.

`SessionLifecycleService` validates the selected project and reloads the current session before updating. It compares the stored session to the caller's expected snapshot to reject stale UI state, then applies Core `SessionStateMachine` and updates the state and optional end timestamp inside a single SQLite transaction. No new table, column, index, migration, or filesystem asset is introduced.


## Capture display name (P5-09, SQLite schema v2)

P5-09 adds nullable Captures.DisplayName as a user-facing label. The value is independent from the stable capture ID and from the canonical GUID-based original/thumbnail file paths. A null value means the gallery should display its automatic sequence label (for example, Capture 4). Non-null values are trimmed by CaptureRenameService, must contain non-whitespace text, and cannot exceed 120 characters. Clearing the field restores automatic numbering.

Rename updates only this column in a transaction scoped by both capture ID and owning session ID. It does not change capture sequence, capture time, content hash, file metadata, original bytes, or thumbnail bytes. Schema-v1 databases receive the additive migration when opened after project identity validation.

P6-05 derives an editable initial suggestion from the capture sequence, local capture timestamp, and source application when that source is known. An unavailable or `Unknown` source is omitted rather than inferred. The suggestion is prefilled in the existing rename dialog; only an explicit Save writes the edited value to `Captures.DisplayName`. No schema migration or new metadata column is required. Capture ID, original and thumbnail relative paths, content hash, and file bytes remain unchanged. The generated text is a gallery display name, not a filesystem rename, and does not use OCR or network services.

## Capture trash metadata (P5-10, SQLite schema v3)

Schema v3 adds `CaptureTrash`, a recovery metadata table for captures moved out of the active gallery. It retains the original capture ID, owning session ID, pre-delete display sequence, capture timestamp/method, canonical original and thumbnail relative paths, dimensions, byte size, MIME type, content hash, source application, optional display name, deletion timestamp, operation ID, and project-relative trash directory. A session foreign key prevents trash metadata from becoming detached from its owning project/session. Indexes on deletion time and session ID support future trash browsing and restoration.

The files are moved into `.shotbinder/trash/{operationId}/{captureId}/original.png` and, when present, `thumbnail.png`. The active `Captures` row is removed only inside the same SQLite transaction that inserts the recovery record and compacts remaining active display sequences. Existing derived-asset and comparison foreign keys intentionally block deletion of referenced captures; the service rolls the file moves back when the transaction is rejected. The trash data is not permanently deleted by P5-10. Restore UI and permanent-trash cleanup are separate future work.

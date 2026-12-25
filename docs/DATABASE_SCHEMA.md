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
| CaptureItem | Id, SessionId, Sequence, CapturedUtc, CaptureMethod, RelativePath, ThumbnailPath, Width, Height, ByteSize, MimeType, Hash, SourceAppName? |
| DerivedAsset | Id, CaptureId, Kind, Format, RelativePath, Width, Height, ByteSize, CreatedUtc, SettingsJson |
| Comparison | Id, Name, CaptureAId, CaptureBId, Mode, Opacity, RelativeOutputPath?, CreatedUtc |
| ExportRecord | Id, Type, RelativePath, Status, SettingsJson, CreatedUtc |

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

The entity is immutable after construction. The enum defines persisted state values only; transition rules and state-dependent lifecycle behavior are reserved for P3-08. The model does not access the Project instance, create folders, persist data, or implement transitions.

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
- `Hash`: non-whitespace fingerprint string. Its algorithm and encoding remain to be defined by P6-02.
- `SourceAppName`: optional non-whitespace source application name, preserved as supplied when present.

The entity is immutable after construction. It does not validate path roots or existence, create files, normalize paths, decode images, compute hashes, enforce per-session sequence uniqueness, or add persistence. Those concerns belong to the folder-layout, image-processing, and repository tasks.

## Consistency rules

- Capture sequence numbers are unique within a session.
- Persist relative paths wherever practical.
- Use transactions for metadata changes and ordering.
- Write captures to staging, validate them, then move them to their final path.
- On project open, detect missing and orphaned files and offer repair/re-index rather than crashing.
- Before ZIP export, close/checkpoint the database and include the data needed to preserve project structure.

Implementation status: schema is planned; no database project or migrations exist yet. P2-04 separately defines the canonical project directory layout; P2-06 through P2-14 implement descriptor and storage behavior.

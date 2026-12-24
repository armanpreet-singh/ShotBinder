# Database schema

## Storage strategy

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

## Consistency rules

- Capture sequence numbers are unique within a session.
- Persist relative paths wherever practical.
- Use transactions for metadata changes and ordering.
- Write captures to staging, validate them, then move them to their final path.
- On project open, detect missing and orphaned files and offer repair/re-index rather than crashing.
- Before ZIP export, close/checkpoint the database and include the data needed to preserve project structure.

Implementation status: schema is planned; no database project or migrations exist yet.

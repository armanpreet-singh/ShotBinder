# Project descriptor

## Location and contract

Every ShotBinder project has one UTF-8 JSON descriptor at the project root:

```text
<ProjectRoot>/project.json
```

The descriptor contains exactly the metadata needed to identify the project and its data format:

```json
{
  "id": "f7ca0d3f-92e6-4bd0-99d5-2b462a9d2c39",
  "name": "Website Redesign",
  "createdUtc": "2026-12-25T10:30:00+00:00",
  "schemaVersion": 1
}
```

- `id`: non-empty Guid in the standard dashed JSON string representation.
- `name`: non-whitespace display name, preserved exactly as supplied. It is not filename-sanitized.
- `createdUtc`: timestamp with a zero UTC offset.
- `schemaVersion`: positive project data schema version. Migrations and compatibility rules are assigned to P2-09.

Property names are camel-case. JSON is indented for human inspection. Unknown properties are ignored by the current reader so additive metadata can be introduced later; required fields and Project invariants are still validated.

## Root path behavior

`Project.RootPath` is deliberately not serialized. The descriptor lives in the project root already, so its containing directory is the authoritative root location. Loading accepts the root directory as an input and supplies that value to the Core `Project` model. This avoids persisting a machine-specific absolute path inside a project that may be moved or copied to another drive or computer.

## Infrastructure API

`ShotBinder.Infrastructure.Projects.ProjectDescriptorStore` provides:

- `CreateAsync(Project)`: creates the project root directory if needed and writes a new `project.json` file.
- `LoadAsync(projectRootPath)`: reads and validates `project.json`, then rehydrates Project.RootPath from the caller-supplied root.

Creation uses create-new semantics. An existing descriptor is never silently overwritten. Malformed JSON, missing required fields, and metadata rejected by the Core Project constructor are surfaced as `InvalidDataException`. Ordinary filesystem access errors, such as a missing file or denied access, retain their filesystem exception types.

Project descriptor creation creates the project root and uses `AtomicFileWriter`, which creates `.shotbinder/staging/` for its temporary write. It does not create the SQLite database, Originals, Thumbnails, or other final asset directories.

## Project creation workflow (P3-02)

The Dashboard Create Project dialog calls `ShotBinder.Infrastructure.Projects.ProjectCreationService.CreateAsync(name, projectRootPath)`. The selected directory is the project root; no name-derived child folder is added. The service preserves the display name exactly as supplied and creates metadata in this order: atomically create the root descriptor, create the SQLite database exclusively at `.shotbinder/project.db`, initialize the initial six-table schema, record SQLite `PRAGMA user_version = 1`, and insert the corresponding row in `Projects`. The project metadata `schemaVersion` is also initialized to 1 but remains distinct from the SQLite DDL version.

Existing descriptors, database files, and SQLite sidecar files are rejected without overwrite. If a later creation step fails, the service attempts to remove only metadata created by that operation. It does not create final asset directories.

## Atomicity and future evolution

`ProjectDescriptorStore.CreateAsync` now delegates to the P2-13 `AtomicFileWriter`. The JSON is serialized into a unique temporary file below `.shotbinder/staging/`, flushed to disk, and committed to the root descriptor path with a same-volume rename. The default create-new behavior is retained: an existing `project.json` is not overwritten. If serialization, flushing, or the commit fails, the destination remains unchanged and the temporary file is cleaned up where possible.

The positive `schemaVersion` is stored now, while schema migration and unknown-version handling remain P2-09. The descriptor is a small metadata file; screenshot/image bytes and database content do not belong in it.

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

This task creates the root directory and descriptor only. It does not create `.shotbinder/`, staging, Originals, Thumbnails, or other project subdirectories, and it does not create the SQLite database.

## Atomicity and future evolution

The initial descriptor write is a direct file write. If serialization or flushing fails after the file is created, the store attempts to remove the incomplete descriptor while preserving the original exception. This is not an atomic replacement operation. P2-13 introduces the reusable atomic file writer; do not treat this task as satisfying that requirement.

The positive `schemaVersion` is stored now, while schema migration and unknown-version handling remain P2-09. The descriptor is a small metadata file; screenshot/image bytes and database content do not belong in it.

# Project folder layout

## Scope

A ShotBinder project is rooted at the directory represented by `Project.RootPath`. The user chooses that directory when creating a project; ShotBinder does not silently add another project-name directory below it.

This specification defines the canonical layout only. P2-04 does not create directories, write descriptors, add SQLite, sanitize names, or validate physical paths. Those behaviors remain assigned to P2-05 through P2-14.

## Canonical layout

```text
<ProjectRoot>/
├── project.json
├── .shotbinder/
│   ├── project.db
│   └── staging/
│       ├── captures/
│       ├── derived/
│       ├── comparisons/
│       └── exports/
├── Originals/
│   └── <session-id-N>/
│       └── <capture-id-N>.png
├── Thumbnails/
│   └── <session-id-N>/
│       └── <capture-id-N>.png
├── Derived/
│   └── <capture-id-N>/
│       └── <derived-asset-id-N>.<format>
├── Comparisons/
│   └── <comparison-id-N>.<format>
├── Exports/
│   └── <export-id-N>.<format>
└── Trash/
```

`<id-N>` means the corresponding Guid in .NET `N` format: 32 lowercase hexadecimal characters without separators. The exact directory names and casing above are canonical.

## Directory responsibilities

| Path | Responsibility |
|---|---|
| `project.json` | Human-readable project descriptor containing the project identity, display name, creation time, and schema version. Its serialization contract is P2-06. |
| `.shotbinder/project.db` | The project's single SQLite metadata database. Schema and repositories are defined by P2-07 through P2-12. |
| `.shotbinder/staging/` | Temporary, uncommitted files. Keep it under the project root so staging and final paths stay on the same volume for rename-based commits. |
| `Originals/` | Immutable, normalized source captures grouped by owning session ID. Clipboard captures are normalized to lossless PNG by the capture pipeline. |
| `Thumbnails/` | Regenerable preview images grouped by session ID. A missing thumbnail must not make the original capture unavailable. |
| `Derived/` | Resized, compressed, or otherwise processed copies. Originals are never overwritten. Each capture has a directory for its derived assets. |
| `Comparisons/` | Persisted comparison outputs, identified by Comparison ID. |
| `Exports/` | Generated project deliverables such as PDF, DOCX, and ZIP outputs. Each output is identified by Export ID. |
| `Trash/` | Reserved project-local area for reversible deletion. P5-10 defines its item layout and retention/restore behavior. |

Session metadata remains in SQLite. There is deliberately no `Sessions/` directory: stable Session IDs are used as path components under `Originals/` and `Thumbnails/`, so changing a session's display name does not move its files.

Application diagnostics remain in the user's Local Application Data `ShotBinder/Logs` directory, not in the project. User preferences also remain outside project content. P4-10 stores the global shortcut preference at `%LOCALAPPDATA%/ShotBinder/settings.json`; this device-level settings file is not copied into projects or exports. The device-local recent-project catalog is also outside project roots. **Open existing project** selects a root folder containing project.json and .shotbinder/project.db; it validates the existing database read-only and registers the root without moving, copying, or rewriting project files. The MSIX install/uninstall scripts back up only the catalog index outside the package container; all project content remains in its selected root.

## Canonical relative paths

Database path fields store project-relative paths using forward slashes, regardless of the host path separator. They do not include a drive letter, UNC prefix, leading slash, or project-root prefix. Convert to native path separators only at the filesystem boundary.

| Metadata field | Canonical relative path |
|---|---|
| `CaptureItem.RelativePath` | `Originals/<session-id-N>/<capture-id-N>.png` |
| `CaptureItem.ThumbnailPath` | `Thumbnails/<session-id-N>/<capture-id-N>.png` |
| `DerivedAsset.RelativePath` | `Derived/<capture-id-N>/<derived-asset-id-N>.<format>` |
| `Comparison.RelativeOutputPath` | `Comparisons/<comparison-id-N>.<format>` |
| `ExportRecord.RelativePath` | `Exports/<export-id-N>.<format>` |

The `<format>` suffix for derived assets, comparisons, and exports is the actual encoded output format selected by the corresponding processing/export task. P5-01 selects PNG for thumbnails. Internal ID-based names do not use project, session, or capture display names.

These patterns define the paths that storage adapters generate. Existing Core models preserve path strings as supplied and do not establish that a path is safe, relative, contained within the project root, or backed by an existing file. Path containment and traversal protection must be enforced when infrastructure resolves or writes a path; do not treat a Core metadata string as a trusted filesystem path.

## Staging and commit rules

- Write new capture, derived, comparison, and export output below the matching `.shotbinder/staging/<kind>/` directory.
- Use a unique operation identifier or temporary suffix for in-progress files. Partial files must not appear in the final asset directories or in gallery queries.
- Validate the staged file before moving it to its canonical final path. P2-13 provides `AtomicFileWriter` for project-relative writes; pass the corresponding `.shotbinder/staging/<kind>/` directory for capture, derived, comparison, or export operations.
- Staging and final directories are descendants of the same project root so a same-volume move/rename can be used where the filesystem supports it.
- Commit metadata only after the final file has been placed, following the transaction/recovery behavior defined by the storage tasks.
- Staging cleanup and interrupted-operation recovery are handled by P11-01, not by this layout definition.

## Archive and deletion boundaries

- The `.shotbinder/` directory is application metadata and is not copied as ordinary screenshot content into a handoff package.
- Temporary staging files are never exported.
- `Trash/` is not treated as active gallery content. Its concrete structure and restore/delete behavior belong to P5-10.
- Export selection and archive membership remain controlled by P10-01 through P10-09; the existence of `Exports/` does not mean prior exports are automatically included in a new export.

## Implementation status

P2-04 defines the convention only. P2-05 provides a safe filename-component helper for display-derived filenames, but internal storage paths continue to use GUID components. P2-06 implements root `project.json` creation and loading; P2-13 writes the descriptor through `AtomicFileWriter`. P4-08 uses its caller-supplied pre-rename verifier and the `.shotbinder/staging/captures/` category to verify complete PNG bytes before atomically placing them under the canonical `Originals/<session-id-N>/<capture-id-N>.png` path. P4-09 then inserts the corresponding `CaptureItem` in a session-scoped SQLite transaction after revalidating the final file and active session; it reserves the canonical PNG thumbnail path. P5-01 generates bounded in-memory PNG previews, and P5-02 verifies and atomically persists them under `Thumbnails/` without changing SQLite metadata. P2-07 through P2-14 implement database and storage behavior. P3-02 adds `ProjectCreationService`, which creates the descriptor and initial SQLite database at the selected project root without creating the final asset directories.


## Device-local recent-project catalog (P3-03)

The recent-project catalog is stored outside all project roots at `%LOCALAPPDATA%/ShotBinder/recent-projects.json`. It records project IDs and root paths only; the root `project.json` descriptor remains authoritative. Catalog entries are revalidated on listing, and a folder reused by another project is not mistaken for the originally registered project. The catalog does not scan arbitrary disk locations and is not part of project exports or backups.

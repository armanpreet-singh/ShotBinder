# Filename sanitization policy

## Scope

FileNameSanitizer converts a proposed user-facing filename into one Windows filename component. It is a pure transformation: it does not create directories or files, inspect the filesystem, parse paths, choose a destination directory, or enforce path containment.

Project and session names remain display metadata. Project.Name and Session.Name preserve exactly what the user entered. The selected Project.RootPath is not sanitized or rewritten. Internal project files continue to use the stable GUID-based layout in PROJECT_FOLDER_LAYOUT.md.

## Transformation rules

1. Return Untitled for null, empty, or whitespace-only input.
2. Replace Windows-invalid filename characters (< > : " / \ | ? *) and control characters U+0000 through U+001F with underscores.
3. Trim leading ASCII spaces and trailing ASCII spaces or periods.
4. Return Untitled if the transformed component is empty, including values consisting only of periods.
5. Prefix an underscore when the component's name before its first extension period is a reserved Windows device name. This includes CON, PRN, AUX, NUL, COM1 through COM9, LPT1 through LPT9, and the documented superscript forms COM¹–COM³ and LPT¹–LPT³. The check is case-insensitive and applies when an extension follows the device name.
6. Preserve valid Unicode characters and leading dots. No Unicode normalization or transliteration is performed.
7. Treat all input as one leaf component. Separators are replaced; input is not accepted as a directory path or combined with the project root.

## Limits and caller responsibilities

- Sanitized names are not unique. Different source strings can produce the same output; callers that create user-named files must resolve collisions explicitly.
- The helper is not a path-traversal or containment check. Infrastructure must still resolve generated paths under the selected project root and reject escapes.
- The helper does not guarantee that the full path is valid or within the current filesystem's component/path length limits. Filesystem limits vary; do not impose an arbitrary global truncation here.
- The helper does not modify display names, identity values, canonical GUID-based internal paths, or project-relative metadata paths.
- A successful sanitization result is not evidence that a file can be created at a destination. Handle actual filesystem errors at the storage boundary.

## Implementation

The helper is ShotBinder.Core.Files.FileNameSanitizer in the platform-independent ShotBinder.Core assembly. It has no Windows SDK, WinUI, filesystem, SQLite, or Infrastructure dependency.

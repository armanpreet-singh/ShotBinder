# Windows integration

## Screenshot intake

V1 uses Windows Snipping Tool plus event-driven clipboard image intake:

1. The user explicitly starts a ShotBinder session.
2. A per-session `ClipboardSessionGate` receives the persisted session snapshot and registers its dedicated HWND only while the session state is `Capturing`.
3. Windows posts `WM_CLIPBOARDUPDATE` when clipboard contents change. The gate forwards the notification only while the current session remains `Capturing` and the host is registered.
4. The capture intake checks for a supported image format.
5. Image bytes are copied promptly; clipboard access is released before decoding, hashing, or disk I/O.
6. The image is normalized to PNG, staged below `.shotbinder/staging/captures/`, verified, moved to `Originals/<session-id-N>/<capture-id-N>.png`, and committed with metadata. Store the corresponding thumbnail at `Thumbnails/<session-id-N>/<capture-id-N>.<format>` when it is generated.

The listener is removed on pause, finish, and application shutdown. Text and non-image clipboard updates are ignored. The UI must show a visible capture-armed state and provide pause, undo, and manual import.

Capture staging and canonical project-relative paths follow [docs/PROJECT_FOLDER_LAYOUT.md](PROJECT_FOLDER_LAYOUT.md). Temporary files remain under the project-local `.shotbinder/staging/` directory so finalization can use same-volume moves; do not expose staging files to the gallery or exports.

## Clipboard listener host and session gate (P4-01 through P4-04)

- `ClipboardListenerHost` owns an invisible message-only HWND and dispatches `WM_CLIPBOARDUPDATE` to its managed event on the window's owning thread.
- Construction creates the host window but does not register it with Windows. The explicit `Register()` method calls `AddClipboardFormatListener`; repeated calls on the same host are idempotent.
- Registration is restricted to the owning thread and reports native failure through `Win32Exception`. The host does not open or read clipboard contents.
- `Unregister()` calls `RemoveClipboardFormatListener` on the owning thread, is idempotent, and clears `IsRegistered` only after native success. A registered host is unregistered before `Dispose()` destroys its HWND; native removal failure aborts disposal so the caller can retry.
- `ClipboardSessionGate` binds one host to one session identity. It registers only when the authoritative session snapshot is `Capturing`; `Ready`, `Paused`, and `Completed` snapshots unregister the listener. It validates state changes through `SessionStateMachine` and forwards clipboard notifications only while intake is enabled. The host must be dedicated to the gate and all gate operations run on the host's owning thread.
- `ClipboardImageFormatDetector` checks registered `PNG`, `CF_DIBV5`, `CF_DIB`, and `CF_BITMAP` in that preference order using `IsClipboardFormatAvailable`. It reports all available supported formats so the later copy step can select the best representation.
- Format detection does not call `OpenClipboard` or `GetClipboardData`, lock clipboard memory, or copy image bytes. P4-06 owns prompt retrieval/copying; P4-07 owns conversion and file output.

## Explicit exclusions and safeguards

- Do not register or override Win + Shift + S; it belongs to Windows Snipping Tool.
- Do not attempt to enumerate Windows Clipboard History.
- Do not collect clipboard images when no session is actively capturing.
- Do not guess the browser URL, foreground application, or source application. Store Unknown unless the source can be identified reliably.
- Do not require administrator privileges.

## Other Windows APIs

- Tray integration may use Shell_NotifyIcon.
- Notifications may use Windows App SDK AppNotificationManager.
- WIC codecs must be verified for each supported format.
- V1 uses packaged MSIX, which provides package identity for APIs that require it. Windows OCR is deferred from the V1 baseline to P6-06; do not make core capture or storage depend on OCR.
- WebView2 is initialized lazily for PDF output only.

## Diagnostics logging (P1-09)

- The WinUI app configures `Microsoft.Extensions.Logging` at Information level and writes to a file provider hosted in Infrastructure.
- Logs are stored under the app's Local Application Data directory in `ShotBinder/Logs`, using UTC date-based filenames.
- Retention is seven days, with a 1 MiB per-file limit and no more than three files per UTC day. Entries are synchronously appended under a provider lock; this task is for low-volume lifecycle/navigation diagnostics, not high-throughput telemetry.
- File-system failures fall back to `System.Diagnostics.Debug.WriteLine` and do not crash the app.
- Never log screenshot/clipboard payloads, image bytes, project content, or sensitive user data. P1-10's exception formatter also omits exception messages and Data values.

## Global exception boundary (P1-10)

- Register the WinUI/XAML `Application.UnhandledException` event, `AppDomain.CurrentDomain.UnhandledException`, and `TaskScheduler.UnobservedTaskException` before application XAML initialization where possible.
- Log unhandled WinUI/AppDomain failures at Critical and unobserved task failures at Error through the existing local logger.
- Keep the WinUI exception unhandled and do not call `UnobservedTaskExceptionEventArgs.SetObserved`; this boundary records failures without pretending recovery is safe or overriding runtime policy.
- Log exception type names and stack trace only. Do not persist exception messages or `Exception.Data`, which may contain screenshot, clipboard, project, or other user content.
- If the logger is unavailable during early startup or fails while handling an exception, emit only a minimal Debug fallback. Do not throw from a global exception callback.

## Current status

The WinUI 3 main window and primary navigation shell are present. The App now owns a user-configurable global hotkey service for the lifetime of its main window; Settings exposes the shortcut preference. Infrastructure provides the clipboard listener host, explicit registration/removal, and a per-session state gate, but the App does not yet compose this gate into its UI lifecycle. Supported-format inspection, clipboard byte copying, image codecs, tray integration, and document integration remain future tasks. Interactive Windows installation/launch checks remain outstanding.


## Clipboard image format detection (P4-05)

The current supported representations are:

1. Registered `PNG` clipboard format, preferred because the image is already losslessly encoded.
2. `CF_DIBV5`, preserving the version-5 device-independent bitmap header and color-space metadata.
3. `CF_DIB`, the device-independent bitmap fallback.
4. `CF_BITMAP`, the device-dependent bitmap fallback.

The detector registers the named `PNG` format once per detector instance and checks availability for each notification. A zero PNG registration ID disables only the PNG candidate; the standard bitmap formats are still checked. Results are returned in preference order and include the native format ID required by the later copy step.

The detector uses `IsClipboardFormatAvailable` and does not open the clipboard or retrieve data. Windows may synthesize some standard bitmap representations from another available bitmap format; detection reports the formats Windows says are available, not necessarily only the formats explicitly placed by the originating application. See the Microsoft references for [IsClipboardFormatAvailable](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-isclipboardformatavailable), [standard clipboard formats](https://learn.microsoft.com/en-us/windows/win32/dataxchg/standard-clipboard-formats), and [clipboard format conversions](https://learn.microsoft.com/en-us/windows/desktop/dataxchg/clipboard-formats).

## Clipboard image data copying (P4-06)

- `ClipboardDataCopier` is created and called on the clipboard listener's owning thread. It receives the listener's HWND as the `OpenClipboard` owner window.
- Clipboard open contention is retried up to three times with a short delay. If all attempts fail, the copier returns no image and does not call `CloseClipboard`.
- Once open, the copier rechecks available formats and attempts registered PNG, CF_DIBV5, CF_DIB, then CF_BITMAP. A null handle or unusable representation falls through to the next candidate.
- PNG, CF_DIBV5, and CF_DIB use clipboard-owned HGLOBAL handles. The copier checks `GlobalSize`, enforces a 256 MiB maximum, locks only while copying into a new managed byte array, and always unlocks before closing the clipboard.
- While the clipboard is open, the UI-thread copier snapshots only the owner PID from `GetClipboardOwner` and `GetWindowThreadProcessId`. It closes the clipboard and queues the copied image. The bounded capture worker then calls `OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION)` and `QueryFullProcessImageNameW` to resolve the executable display name. The executable's `FileDescription` is preferred; the executable name is used when version metadata is missing. If the owner cannot be queried or is a generic Windows broker (for example, Application Frame Host or Runtime Broker), store `Unknown`.
- Do not call `GetForegroundWindow` for source attribution. Foreground focus can change after the copy and is not evidence of which process owns the clipboard data.
- CF_BITMAP is an HBITMAP, not an HGLOBAL. The adapter copies it to a top-down 32-bit BI_RGB DIB with `GetObjectW` and `GetDIBits` while the clipboard is open. The clipboard-owned HBITMAP is not deleted or retained.
- Every successful open is paired with `CloseClipboard` in a `finally` block. Returned `ClipboardImageData` owns its byte buffer and carries the source clipboard format and native format ID.
- The copier returns process-owned image bytes, clipboard format metadata, and the clipboard owner PID. The single-reader capture worker resolves the application name and persists it with the capture. The UI-thread copier does not read executable metadata. It does not decode the image, encode PNG, hash, stage, persist, or update capture metadata. P4-07 owns image decoding and lossless file output.


## Clipboard image normalization (P4-07)

- `ClipboardImagePngConverter` receives a process-owned `ClipboardImageData` buffer after P4-06 has closed the clipboard.
- Registered PNG payloads first pass explicit PNG signature, chunk ordering, critical-chunk, and per-chunk CRC validation. Windows Graphics Imaging then opens the container and materializes pixel data before the original bytes are preserved byte-for-byte. No encode/decode rewrite is used for an already encoded PNG, so its original PNG chunks, color profile, and metadata are retained.
- CF_DIB, CF_DIBV5, and the DIB payload returned by the CF_BITMAP adapter are wrapped with a 14-byte BMP file header. The converter validates the DIB header, supported header sizes, planes, bit depth, compression, color table, V5 profile bounds, and uncompressed pixel data before creating the BMP stream.
- Windows Graphics Imaging decodes the BMP container to a BGRA8 straight-alpha `SoftwareBitmap`. The built-in PNG `BitmapEncoder` encodes the bitmap with lossless PNG compression. Supported DIB headers are BITMAPINFOHEADER, BITMAPV2INFOHEADER, BITMAPV3INFOHEADER, BITMAPV4HEADER, and BITMAPV5HEADER.
- The converter accepts at most 64 million decoded pixels and 256 MiB of input or encoded output. Its result, `LosslessCaptureImage`, contains the complete PNG file bytes, source format, width, height, byte size, MIME type, and `.png` extension.
- P4-07 returns the PNG file payload in memory only. It does not create a project directory, write into staging, move files to Originals, hash the data, or commit capture metadata. P4-08 owns staging and file verification; P4-09 owns capture metadata.

The implementation uses the Windows SDK's C#/WinRT projections for `Windows.Graphics.Imaging` and the Windows bitmap/PNG codecs. The Windows SDK-targeted TFM supplies the SDK projections and runtime assemblies. See Microsoft's [C#/WinRT projection guidance](https://learn.microsoft.com/en-us/windows/apps/develop/platform/csharp-winrt/), [BitmapDecoder](https://learn.microsoft.com/en-us/uwp/api/windows.graphics.imaging.bitmapdecoder), and [BitmapEncoder](https://learn.microsoft.com/en-us/uwp/api/windows.graphics.imaging.bitmapencoder) documentation. The decoder supports BMP and PNG, and the encoder provides a built-in PNG encoder.

## Capture file staging and verification (P4-08)

- `CaptureFileStager` accepts only the validated `LosslessCaptureImage` abstraction from P4-07, after clipboard closure and PNG normalization.
- The canonical final path is `Originals/<session-id-N>/<capture-id-N>.png`; path components are stable GUIDs in lowercase .NET `N` format, not display names.
- The shared `AtomicFileWriter` places its unique temporary file below `.shotbinder/staging/captures`, flushes it, and invokes the caller's read-only staged-content verifier before moving it to Originals.
- Verification checks exact file length and compares the staged bytes to the complete validated PNG. Verification failure or cancellation removes the temporary file; the final path is not created. Existing final files are never overwritten.
- `StagedCaptureFile` reports the verified relative path, IDs, source format, dimensions, byte size, and media type. The service does not write SQLite metadata; P4-09 owns the metadata transaction.

## Capture metadata commit (P4-09)

- Call `CaptureCommitService.CommitAsync` only after P4-08 has returned a `StagedCaptureFile` for the final canonical Originals path. Supply the same `LosslessCaptureImage` used to stage the file and the UTC instant at which the clipboard update was observed.
- The service validates selected project identity, the project descriptor and database schema, the stored Projects row, and the complete current session snapshot. The session must still be Capturing when re-read inside the insert transaction.
- The final PNG is opened read-only without write/delete sharing and compared byte-for-byte against the validated in-memory payload while computing `sha256:<lowercase-hex>`. The file handle remains open until the SQLite metadata transaction commits.
- The service assigns the next one-based sequence per session and inserts the `CaptureItem` through `CaptureRepository` in the same SQLite transaction. It records the canonical original path and reserves `Thumbnails/<session-id-N>/<capture-id-N>.png` as metadata; thumbnail generation is P5-01 scope.
- A failed metadata insert does not delete the already-placed original. Interrupted-operation recovery and orphan handling remain P11-01 scope.


## Global ShotBinder keyboard shortcut (P4-10)

- `GlobalHotkeyHost` owns an invisible message-only HWND created on the WinUI UI thread. The hidden window shares the existing application message pump; no worker thread or separate message loop is created.
- The host calls Win32 `RegisterHotKey` using the HWND and a stable message ID. It passes `MOD_NOREPEAT` to avoid repeated activation when the user holds the key combination.
- `WM_HOTKEY` messages are dispatched to the host's managed event. Subscriber exceptions are contained at the native window-procedure boundary.
- Register, unregister, and dispose operations must occur on the creating thread. Disposal unregisters the hotkey before destroying the HWND and unregistering its window class.
- The default shortcut is **Ctrl + Alt + S**. Settings allows a user to choose Ctrl/Alt/Shift combinations (Ctrl or Alt is required) and an A-Z, 0-9, or supported F-key. Windows-key combinations are not offered because Windows reserves those combinations for the operating system.
- A shortcut must include Ctrl or Alt. No Windows-key combinations are exposed in Settings; **Win + Shift + S remains assigned to Windows Snipping Tool**. F12 is excluded because it is reserved for debugging. Other combinations already registered by the OS or an application are reported as conflicts by the native API.
- The shortcut brings the ShotBinder main window to the foreground. It does not start or pause a capture session and does not invoke undo.
- The chosen preference is atomically saved outside project data at `%LOCALAPPDATA%/ShotBinder/settings.json`. It is not part of a project, export, or project backup.
- If the saved shortcut is unavailable at startup, ShotBinder remains usable and Settings displays the registration problem. If a shortcut change fails to register or persist, the service attempts to restore the prior registered shortcut.

See Microsoft's [RegisterHotKey](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-registerhotkey), [UnregisterHotKey](https://learn.microsoft.com/en-us/windows/desktop/api/winuser/nf-winuser-unregisterhotkey), and [WM_HOTKEY](https://learn.microsoft.com/en-us/windows/desktop/inputdev/wm-hotkey) API references.

PR-head Windows run [#51937185753](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51937185753) passed the packaged WinUI probe, formatting, Release build (0 warnings/errors), and 380 tests. Interactive shortcut, conflict, restart, and shutdown checks remain required.



## System tray icon (P4-11)

The tray host uses Win32 `Shell_NotifyIcon` with a stable icon GUID, tooltip, and callback message. It owns an invisible top-level window on the application's UI thread so it can receive the registered `TaskbarCreated` broadcast and restore the icon after Windows Explorer restarts. It does not create a message loop or polling thread. The host handles left-click/key selection and right-click context-menu requests; the menu is implemented with native popup-menu APIs and contains Open ShotBinder and Exit ShotBinder.

A healthy tray host allows the main window's `AppWindow.Closing` event to cancel a system close and hide the window. Explicit Exit is the only tray action that permits the main window to close. Before termination, the application deletes its notification-area icon and disposes the tray host and global hotkey service on the creating UI thread. If tray creation fails, the application logs the failure and allows normal window-close behavior.

The icon handle is borrowed from the running application's main window (with a shared system-application icon fallback); it is not destroyed by the tray host. The host owns only its notification-area registration and native callback window.


## Capture completion notifications (P4-12)

- The packaged WinUI 3 app uses Windows App SDK `Microsoft.Windows.AppNotifications` and `AppNotificationManager.Default`, not the legacy UWP `ToastNotificationManager`.
- `WindowsAppNotificationHost` subscribes to `NotificationInvoked` before calling `Register()`. It unregisters the manager during app shutdown. The packaged `Package.appxmanifest` declares `windows.toastNotificationActivation` and the matching `windows.comServer` executable activation entry using the same CLSID.
- `CaptureCommitService` raises its managed `CaptureCommitted` event only after the SQLite transaction commits. Observer exceptions are isolated one by one and cannot affect persisted metadata.
- The App dispatches display requests to the main WinUI window's `DispatcherQueue`. Notification invocation restores and activates the main window, including when Windows starts the packaged app for an app-notification activation.
- The message is intentionally generic: **Screenshot captured** and the capture sequence in the active session. It never includes project/session names, source application names, file paths, image bytes, or screenshot contents.
- Exceptions from notification registration or display are logged and are non-fatal. The capture commit remains successful even if the UI dispatcher or Windows notification service is unavailable. Windows App Notifications are unsupported while the application is running elevated as administrator; Windows may suppress the toast silently, so the absence of a notification in that mode is not guaranteed to produce a log entry.
- The App-owned commit service is ready for the capture intake composition planned in P4-15. Until that composition is exercised, the end-to-end toast flow and notification activation require interactive Windows acceptance.

See Microsoft's [Windows notifications overview](https://learn.microsoft.com/en-us/windows/apps/develop/notifications/), [App notifications quickstart](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/notifications/app-notifications/app-notifications-quickstart), and [AppNotificationManager.Register](https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.windows.appnotifications.appnotificationmanager.register).


## Pause and undo latest capture (P4-13)

- The session lifecycle remains persisted by `SessionLifecycleService`. Capturing → Paused unregisters the clipboard listener through `ClipboardSessionGate`; Paused → Capturing registers it again. Undo does not alter the session state and is permitted for Capturing and Paused only.
- The session card exposes **Undo latest capture** only for Capturing/Paused sessions and asks for confirmation before removing anything.
- `CaptureUndoService` revalidates the project descriptor, database schema version, Projects row, and full session snapshot. It reads the newest capture inside a SQLite transaction and accepts only the canonical `Originals/<session-id-N>/<capture-id-N>.png` and `Thumbnails/<session-id-N>/<capture-id-N>.png` paths.
- The original and any existing thumbnail are moved to `.shotbinder/staging/undo/<undo-operation-id-N>/` before the capture metadata row is deleted. Successful commit is followed by staging cleanup. If deletion or commit fails, the files are moved back; foreign-key references from `DerivedAssets` or `Comparisons` therefore prevent destructive partial undo.
- Undo never cascades into derived assets or comparisons. It removes one newest capture per invocation. An empty session returns a no-op result. Ready/Completed sessions, stale snapshots, non-canonical paths, and missing original files are rejected.
- If staging cleanup fails after a successful metadata commit, the entry is left for the P11 startup-recovery work; the undo is not falsely reported as failed.



## Manual image import (P4-14)

- The session card exposes Import image only while the session is Capturing. The action is disabled with other session controls while the picker or import pipeline is active.
- The legacy WinRT Windows.Storage.Pickers.FileOpenPicker is initialized using WinRT.Interop.InitializeWithWindow.Initialize and the main window HWND before PickSingleFileAsync. The picker is filtered to .png, .jpg, .jpeg, .bmp, .gif, .tif, and .tiff.
- The selected StorageFile is passed to ImageFileImporter, retaining the access granted by the picker. The importer reads the source only; it never modifies or moves it.
- Windows Imaging Component decodes the first frame and materializes its pixels. Inputs over 256 MiB, decoded dimensions over 64 million pixels, corrupt images, and normalized PNG outputs over 256 MiB are rejected. GIF imports use the first frame.
- The normalized PNG is tagged CaptureImageSourceFormat.ImportedFile, passed to CaptureFileStager, then committed by CaptureCommitService using CaptureMethod=ManualImport. The original source application's name is null.
- The existing commit transaction revalidates the session's Capturing state. A stale UI snapshot cannot commit an import after another actor pauses or completes the session. The normal post-commit notification event runs after successful persistence.



## End-to-end clipboard capture composition (P4-15)

- The App owns one active `ClipboardCapturePipeline` per process. The pipeline creates its native listener on the UI thread and forwards clipboard notifications only when the persisted session is Capturing.
- The native callback copies supported clipboard bytes and closes the clipboard before queueing. It never performs WIC decoding, filesystem writes, or SQLite work.
- A bounded channel holds at most two copied image payloads waiting for conversion. A single worker processes them sequentially through WIC PNG conversion, `CaptureFileStager` byte verification/atomic Originals promotion, and `CaptureCommitService` metadata commit. Queue-full and capture-failure signals are surfaced in the UI and logs.
- Only one session per project may be Capturing. Pause/Complete persists state before the listener is stopped. Resume creates a new pipeline. Switching projects pauses and stops the prior project's active session before retargeting. Hiding the main window to the tray leaves capture active. Explicit Exit and a real close without a working tray pause the session and release the listener before closing.
- The UI loads per-session capture counts from SQLite on project open, then increments them after each committed capture. Manual imports and clipboard captures use the same post-commit count/notification event.
- Automated proof: `ClipboardCapturePipelineTests.ProcessesTwentyClipboardUpdatesIntoTwentyVerifiedCaptureRecords` sends 20 synthetic `WM_CLIPBOARDUPDATE` messages to the real hidden Win32 listener window while an injected clipboard API supplies deterministic PNG data. It verifies 20 original files, 20 sequential metadata rows, and SHA-256 hashes. This is not manual Snipping Tool acceptance.



## Capture sequence and undo serialization (P4-15)

The App uses one `CaptureCommitService` instance for clipboard captures and manual image imports. Its asynchronous operation gate serializes file verification and SQLite sequence allocation for these in-process calls. The App creates its `CaptureUndoService` through `CaptureCommitService.CreateUndoService()`, so latest-capture removal shares the same gate. This prevents a manual import, clipboard commit, and Undo operation from racing the session-scoped next-sequence calculation or deleting a capture while its commit is in progress. The database's unique `(SessionId, Sequence)` constraint remains the final integrity boundary.


## Image processing boundary (P7-01)

- Core exposes `IImageProcessor` for metadata inspection, BGRA8 pixel decoding, bounded thumbnail creation, resizing, and encoding. Core contract types contain no Windows-specific types.
- `WindowsImageProcessor` is the Infrastructure WIC adapter. It validates the 256 MiB source-file limit and 64-million-pixel decode limit, observes cancellation, and returns in-memory output without changing the source.
- The App receives an `IImageProcessor` instance from its composition root. Project detail gallery and full-resolution display code do not create WIC decoders or encoders; they only adapt returned BGRA8 pixels to WinUI display objects.
- `CaptureThumbnailGenerator` preserves the P5-01 result type consumed by thumbnail persistence, but delegates image decoding/encoding to `IImageProcessor`.

## Thumbnail generation (P5-01)

- `CaptureThumbnailGenerator.GenerateAsync` delegates to `IImageProcessor.CreateThumbnailAsync`; `WindowsImageProcessor` reads the committed original through a read-only `StorageFile` stream and WIC. It never modifies or replaces the original.
- Source files are bounded by the 256 MiB capture limit and 64-million-pixel decode limit.
- PNG is the selected thumbnail format. Fant interpolation resizes the longest side to no more than 320 pixels, preserves aspect ratio, and does not upscale smaller captures.
- The generated PNG result is limited to 4 MiB and returned as `GeneratedCaptureThumbnail` in memory. `CaptureThumbnailGenerator` is a compatibility adapter; codec implementation lives in `WindowsImageProcessor`.
- P5-01 does not persist thumbnails or update SQLite. P5-02 owns the staged verification and atomic rename to `Thumbnails/<session-id-N>/<capture-id-N>.png`.



## Thumbnail persistence (P5-02)

- The App submits each committed clipboard or manual-import capture to a bounded single-reader thumbnail queue with capacity 32. WIC generation and disk persistence run off the clipboard callback and UI notification path.
- `CaptureThumbnailPersistenceService` revalidates the project descriptor, database version, Project row, owning session, capture row, canonical paths, original byte size, and original SHA-256.
- It generates the PNG from the read-only original and writes it through `AtomicFileWriter` using `.shotbinder/staging/thumbnails/`. The temporary file is fully flushed and verified byte-for-byte before atomic promotion to the reserved `Thumbnails/<session-id-N>/<capture-id-N>.png` path.
- Existing preview files can be regenerated through atomic replacement. SQLite is not modified because P4-09 already stores the canonical thumbnail path. Original capture bytes are never changed.
- The App-owned capture-operation gate is shared with commit and Undo; thumbnail work cannot race latest-capture removal. Thumbnail errors or queue overflow are logged and do not invalidate a committed original. The queue is drained on explicit application shutdown.


## Bounded thumbnail bitmap cache (P5-03)

- The App owns one `ThumbnailBitmapCache` and disposes it during application shutdown.
- Cache entries are independent BGRA8 `SoftwareBitmap` copies, keyed by Project ID and Capture ID.
- The default decoded-pixel budget is 64 MiB; an entry costs `PixelWidth × PixelHeight × 4` bytes.
- The cache uses LRU ordering. Cache hits promote the entry. Inserts evict least-recently-used resident bitmaps until the new item fits. Items larger than the full capacity are rejected without evicting existing entries.
- Replacement, explicit removal, Clear, and App Dispose dispose resident bitmap resources. `TryGetCopy` returns a caller-owned copy which must be disposed by its consumer.
- P5-03 provides cache storage and lifetime management. P5-04/P5-05 will populate the cache on demand for visible/near-visible gallery items and connect it to virtualization.

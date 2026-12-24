# Windows integration

## Screenshot intake

V1 uses Windows Snipping Tool plus event-driven clipboard image intake:

1. The user explicitly starts a ShotBinder session.
2. ShotBinder registers an HWND with AddClipboardFormatListener.
3. Windows posts WM_CLIPBOARDUPDATE when clipboard contents change.
4. ShotBinder verifies that a session is still Capturing and that a supported image format exists.
5. Image bytes are copied promptly; clipboard access is released before decoding, hashing, or disk I/O.
6. The image is normalized to PNG, staged, verified, moved to Originals, and committed with metadata.

The listener is removed on pause, finish, and application shutdown. Text and non-image clipboard updates are ignored. The UI must show a visible capture-armed state and provide pause, undo, and manual import.

## Explicit exclusions and safeguards

- Do not register or override Win + Shift + S; it belongs to Windows Snipping Tool.
- Do not attempt to enumerate Windows Clipboard History.
- Do not collect clipboard images when no session is actively capturing.
- Do not guess the browser URL, foreground application, or source application. Store Unknown unless the source can be identified reliably.
- Do not require administrator privileges.

## Other Windows APIs

- User-configurable ShotBinder shortcuts may use RegisterHotKey; detect conflicts and unregister on exit.
- Tray integration may use Shell_NotifyIcon.
- Notifications may use Windows App SDK AppNotificationManager.
- WIC codecs must be verified for each supported format.
- V1 uses packaged MSIX, which provides package identity for APIs that require it. Windows OCR is deferred from the V1 baseline to P6-06; do not make core capture or storage depend on OCR.
- WebView2 is initialized lazily for PDF output only.

## Current status

No native listener, WinUI window, tray icon, image codec, or document integration has been implemented.

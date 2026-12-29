# ADR 0002: MSIX deployment and V1 OCR scope

- Status: Accepted
- Date: 2026-12-24
- Related task: P0-05

## Context

ShotBinder is a WinUI 3 Windows desktop application. The deployment model must support the chosen Windows APIs without adding avoidable dependencies to the screenshot capture and storage foundation. The handoff identifies package identity as a prerequisite for Windows desktop OCR and directs the project to defer OCR rather than compromise core capture and storage if packaging becomes a blocker.

## Decision

1. Ship V1 as a **packaged WinUI 3 desktop application using single-project MSIX packaging**. Do not add a separate packaging project unless a concrete future requirement needs one.
2. **Windows OCR is not part of the V1 baseline.** Defer the API and product feasibility decision to P6-06. Consider opt-in OCR indexing in P6-07 only if P6-06 passes and the capability is explicitly approved.
3. Keep capture intake, project/session storage, image organization, comparison, compression, PDF/DOCX generation, and ZIP export fully usable without OCR.
4. Keep MSIX signing, certificate ownership, update distribution, and installer release validation for the later release-hardening task P11-14.

## Prototype and verification

A temporary blank WinUI 3 project was generated in packaged mode using Microsoft's WinUI C# template pack. It was not added to the product source tree. The prototype verified a .NET 10 Windows target, Windows App SDK 2.7.2, Windows SDK Build Tools 10.0.26100.9457, the WinApp helper 0.9.0, and a non-empty MSIX manifest identity.

GitHub Actions run [51606792928](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51606792928) restored and built the generated project for `win-x64` with zero warnings and zero errors. This was a compile check only: CI did not install or interactively launch the package. The real `ShotBinder.App` project and local launch check belong to P1-02.

## Consequences

- The app project will include package identity and an MSIX manifest.
- Windows APIs that require package identity remain available for later feasibility work.
- OCR is not a dependency, automatic background process, or release blocker for V1.
- The development machine needs MSIX packaging tools.
- MSIX signing and distribution decisions remain open until release hardening.

## P6-06 feasibility spike — packaged Windows OCR

The selected deployment model already supplies the required package identity: the production app project is a single-project MSIX WinUI 3 desktop app. Microsoft documents the `Windows.Media.Ocr` namespace as supported for desktop apps with package identity. See [Windows.Media.Ocr](https://learn.microsoft.com/en-us/uwp/api/windows.media.ocr) and [Features that require package identity](https://learn.microsoft.com/en-us/windows/apps/desktop/modernize/modernize-packaged-apps).

The diagnostic added for P6-06 is deliberately isolated in the App layer and reachable from **Settings → Windows OCR feasibility test**. It:

1. verifies that `Package.Current` exposes an MSIX package family identity;
2. enumerates `OcrEngine.AvailableRecognizerLanguages` and requires the installed `en-US` language;
3. creates an engine with `OcrEngine.TryCreateFromLanguage`;
4. renders a synthetic text sample through WinUI `RenderTargetBitmap`, whose `GetPixelsAsync` output is BGRA8, then wraps it as a premultiplied BGRA8 `SoftwareBitmap`;
5. checks `OcrEngine.MaxImageDimension` and invokes `RecognizeAsync`;
6. reports whether the output contains the expected case ID `SB-2048` and amount `42.75`, together with package identity, available languages, dimensions, and elapsed recognition time.

References: [OcrEngine](https://learn.microsoft.com/en-us/uwp/api/windows.media.ocr.ocrengine), [AvailableRecognizerLanguages](https://learn.microsoft.com/en-us/uwp/api/windows.media.ocr.ocrengine.availablerecognizerlanguages), [TryCreateFromLanguage](https://learn.microsoft.com/en-us/uwp/api/windows.media.ocr.ocrengine.trycreatefromlanguage), [RecognizeAsync](https://learn.microsoft.com/en-us/uwp/api/windows.media.ocr.ocrengine.recognizeasync), and [RenderTargetBitmap.GetPixelsAsync](https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.media.imaging.rendertargetbitmap.getpixelsasync?view=windows-app-sdk-2.0).

### Prerequisites and known failure modes

- **Package identity:** running an unpackaged executable is not a valid desktop OCR test. Install and launch the MSIX package.
- **OCR language feature:** available OCR languages depend on Windows OCR language packs installed on the PC. `TryCreateFromLanguage` can return null when the requested language cannot be created. The diagnostic reports available tags and never downloads a pack.
- **Offline behavior:** the app invokes the Windows OCR API locally and performs no network requests. The required Windows OCR language feature must be installed before disconnecting; installing language features may require a prior download through Windows Settings.
- **Input limits:** `OcrEngine.MaxImageDimension` limits the sample dimensions. The diagnostic checks the limit before recognition.
- **Runtime/API failures:** package activation, bitmap rendering/format conversion, language setup, or recognition may fail at runtime. The diagnostic contains the exception and reports its type without logging screenshot text.
- **Recognition quality:** non-empty recognition does not guarantee correct text. The sample passes only when both known markers are recovered. Real-world screenshots may contain small, low-contrast, rotated, or non-English text and are not covered by this synthetic test.

### Current scope decision

Windows OCR remains **deferred from automatic capture and indexing**. The P6-06 UI is a manual feasibility diagnostic only: it does not read captured originals, create a database record, persist OCR text, or run in the background. The packaged offline test must pass on the Windows product-test machine before P6-06 can be accepted. P6-07 must not start unless that test passes and a separate product decision approves opt-in indexing.

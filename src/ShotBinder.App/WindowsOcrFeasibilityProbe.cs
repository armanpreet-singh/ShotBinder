using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.ApplicationModel;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace ShotBinder.App;

/// <summary>
/// Runs a user-triggered, local OCR diagnostic against the sample visual on Settings.
/// This spike is deliberately separate from the capture and ingest pipelines.
/// </summary>
internal static class WindowsOcrFeasibilityProbe
{
    private const string RequiredLanguageTag = "en-US";
    private const string ExpectedCaseIdentifier = "SB2048";
    private const string ExpectedAmount = "4275";
    private const int SampleRenderWidth = 1600;

    public static async Task<WindowsOcrFeasibilityResult> RunAsync(UIElement sampleVisual)
    {
        ArgumentNullException.ThrowIfNull(sampleVisual);

        string packageFamilyName;
        try
        {
            packageFamilyName = Package.Current.Id.FamilyName;
        }
        catch (Exception exception) when (
            exception is InvalidOperationException
            or COMException
            or UnauthorizedAccessException)
        {
            return WindowsOcrFeasibilityResult.Failure(
                "Package identity is unavailable. Install and launch the MSIX build before running this test.",
                "Unavailable");
        }

        try
        {
            var availableLanguages = OcrEngine.AvailableRecognizerLanguages
                .Select(language => language.LanguageTag)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(language => language, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var englishLanguage = OcrEngine.AvailableRecognizerLanguages
                .FirstOrDefault(language => string.Equals(
                    language.LanguageTag,
                    RequiredLanguageTag,
                    StringComparison.OrdinalIgnoreCase));

            if (englishLanguage is null)
            {
                return WindowsOcrFeasibilityResult.Failure(
                    $"The {RequiredLanguageTag} OCR language pack is not installed. Install it in Windows Settings, then run this test again.",
                    packageFamilyName,
                    availableLanguages);
            }

            var engine = OcrEngine.TryCreateFromLanguage(englishLanguage);
            if (engine is null)
            {
                return WindowsOcrFeasibilityResult.Failure(
                    $"Windows could not create an OCR engine for {RequiredLanguageTag}. Check the installed Windows OCR language features.",
                    packageFamilyName,
                    availableLanguages);
            }

            var renderTarget = new RenderTargetBitmap();
            await renderTarget.RenderAsync(sampleVisual, SampleRenderWidth, 0);

            var width = checked((int)renderTarget.PixelWidth);
            var height = checked((int)renderTarget.PixelHeight);
            if (width <= 0 || height <= 0)
            {
                return WindowsOcrFeasibilityResult.Failure(
                    "The sample visual produced an empty bitmap.",
                    packageFamilyName,
                    availableLanguages);
            }

            var maximumDimension = checked((int)OcrEngine.MaxImageDimension);
            if (width > maximumDimension || height > maximumDimension)
            {
                return WindowsOcrFeasibilityResult.Failure(
                    $"The rendered sample is {width} × {height}px, above the Windows OCR limit of {maximumDimension}px per dimension.",
                    packageFamilyName,
                    availableLanguages,
                    width,
                    height);
            }

            var pixels = await renderTarget.GetPixelsAsync();
            using var bitmap = SoftwareBitmap.CreateCopyFromBuffer(
                pixels,
                BitmapPixelFormat.Bgra8,
                width,
                height,
                BitmapAlphaMode.Premultiplied);

            var stopwatch = Stopwatch.StartNew();
            var ocrResult = await engine.RecognizeAsync(bitmap);
            stopwatch.Stop();

            var recognizedText = string.Join(
                Environment.NewLine,
                ocrResult.Lines.Select(line => line.Text));
            var normalizedText = new string(
                recognizedText
                    .Where(char.IsLetterOrDigit)
                    .Select(char.ToUpperInvariant)
                    .ToArray());
            var expectedMarkersFound = normalizedText.Contains(
                    ExpectedCaseIdentifier,
                    StringComparison.Ordinal)
                && normalizedText.Contains(ExpectedAmount, StringComparison.Ordinal);

            var summary = expectedMarkersFound
                ? "PASS: Windows OCR extracted both expected markers from the local sample."
                : "OCR ran, but it did not recognize both expected markers. Review the text result and test another screenshot.";

            return new WindowsOcrFeasibilityResult(
                expectedMarkersFound,
                summary,
                packageFamilyName,
                RequiredLanguageTag,
                availableLanguages,
                checked((uint)width),
                checked((uint)height),
                stopwatch.ElapsedMilliseconds,
                recognizedText);
        }
        catch (Exception exception)
        {
            return WindowsOcrFeasibilityResult.Failure(
                $"The Windows OCR probe failed at runtime ({exception.GetType().Name}).",
                packageFamilyName);
        }
    }
}

/// <summary>
/// Contains diagnostic output only. Recognized text is displayed to the user and is not persisted.
/// </summary>
internal sealed record WindowsOcrFeasibilityResult(
    bool Passed,
    string Summary,
    string PackageFamilyName,
    string RequestedLanguage,
    IReadOnlyList<string> AvailableLanguages,
    uint PixelWidth,
    uint PixelHeight,
    long ElapsedMilliseconds,
    string RecognizedText)
{
    public static WindowsOcrFeasibilityResult Failure(
        string summary,
        string packageFamilyName = "Unavailable",
        IReadOnlyList<string>? availableLanguages = null,
        int pixelWidth = 0,
        int pixelHeight = 0)
    {
        return new WindowsOcrFeasibilityResult(
            false,
            summary,
            packageFamilyName,
            "en-US",
            availableLanguages ?? Array.Empty<string>(),
            checked((uint)Math.Max(0, pixelWidth)),
            checked((uint)Math.Max(0, pixelHeight)),
            0,
            string.Empty);
    }
}

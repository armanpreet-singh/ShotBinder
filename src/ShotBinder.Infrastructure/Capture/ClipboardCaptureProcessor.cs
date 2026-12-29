using ShotBinder.Core.Captures;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Projects;

namespace ShotBinder.Infrastructure.Capture;

/// <summary>
/// Converts one copied clipboard image into a verified original file and committed capture record.
/// </summary>
/// <remarks>
/// The clipboard is already closed before this processor is invoked. Conversion, file staging,
/// and metadata persistence are performed asynchronously. The commit service rechecks the
/// persisted session state before inserting a capture.
/// </remarks>
public sealed class ClipboardCaptureProcessor
{
    private readonly Project _project;
    private readonly Session _session;
    private readonly ClipboardImagePngConverter _converter;
    private readonly CaptureFileStager _stager;
    private readonly CaptureCommitService _commitService;
    private readonly IClipboardDataApi _clipboardApi;
    private readonly Func<IReadOnlyList<CaptureItem>, CancellationToken, Task<bool>>? _duplicateApprovalCallback;

    /// <summary>
    /// Creates a clipboard capture processor for one Capturing session.
    /// </summary>
    public ClipboardCaptureProcessor(
        Project project,
        Session session,
        CaptureCommitService? commitService = null,
        ClipboardImagePngConverter? converter = null,
        IClipboardDataApi? clipboardApi = null,
        Func<IReadOnlyList<CaptureItem>, CancellationToken, Task<bool>>? duplicateApprovalCallback = null)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(session);
        if (session.ProjectId != project.Id)
        {
            throw new InvalidDataException("The capture session does not belong to the selected project.");
        }

        if (session.State != SessionState.Capturing)
        {
            throw new InvalidOperationException("Clipboard capture requires a session in the Capturing state.");
        }

        _project = project;
        _session = session;
        _converter = converter ?? new ClipboardImagePngConverter();
        _stager = new CaptureFileStager(project.RootPath);
        _commitService = commitService ?? new CaptureCommitService();
        _clipboardApi = clipboardApi ?? new Win32ClipboardDataApi();
        _duplicateApprovalCallback = duplicateApprovalCallback;
    }

    /// <summary>
    /// Converts, stages, and commits one process-owned clipboard image copy.
    /// </summary>
    /// <param name="clipboardImage">The copied image data, independent of the live clipboard.</param>
    /// <param name="capturedUtc">The UTC instant when the clipboard bytes were copied.</param>
    /// <param name="cancellationToken">Token used to cancel conversion and persistence.</param>
    /// <returns>The committed capture metadata.</returns>
    public async Task<CaptureItem> ProcessAsync(
        ClipboardImageData clipboardImage,
        DateTimeOffset capturedUtc,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(clipboardImage);
        if (capturedUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException(
                "The clipboard capture timestamp must use the UTC offset.",
                nameof(capturedUtc));
        }

        cancellationToken.ThrowIfCancellationRequested();

        var image = await _converter.ConvertToPngAsync(
                clipboardImage,
                cancellationToken)
            .ConfigureAwait(false);
        var sourceAppName = ResolveSourceAppName(clipboardImage.SourceProcessId);
        var stagedCapture = await _stager.StageAsync(
                _session.Id,
                Guid.NewGuid(),
                image,
                cancellationToken)
            .ConfigureAwait(false);

        return await _commitService.CommitAsync(
                _project,
                _session,
                stagedCapture,
                image,
                capturedUtc,
                captureMethod: "Clipboard",
                sourceAppName: sourceAppName,
                cancellationToken: cancellationToken,
                duplicateApprovalCallback: _duplicateApprovalCallback)
            .ConfigureAwait(false);
    }

    private string ResolveSourceAppName(uint? sourceProcessId)
    {
        if (sourceProcessId is not { } processId || processId == 0)
        {
            return "Unknown";
        }

        try
        {
            var displayName = _clipboardApi.GetProcessDisplayName(processId);
            return string.IsNullOrWhiteSpace(displayName)
                ? "Unknown"
                : displayName.Trim();
        }
        catch (Exception exception) when (
            exception is System.ComponentModel.Win32Exception
                or UnauthorizedAccessException
                or IOException
                or InvalidOperationException
                or ArgumentException)
        {
            // Attribution is best-effort and must never prevent a valid image from being saved.
            return "Unknown";
        }
    }
}

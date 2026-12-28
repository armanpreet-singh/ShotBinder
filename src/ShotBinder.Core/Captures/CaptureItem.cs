namespace ShotBinder.Core.Captures;

/// <summary>
/// Represents the immutable metadata for an original image captured into a session.
/// </summary>
public sealed class CaptureItem
{
    /// <summary>Maximum supported user-facing capture display-name length.</summary>
    public const int MaximumDisplayNameLength = 120;

    /// <summary>
    /// Creates a capture item with validated identity and image metadata.
    /// </summary>
    /// <param name="id">Stable, non-empty capture identifier.</param>
    /// <param name="sessionId">Non-empty identifier of the owning session.</param>
    /// <param name="sequence">Positive, one-based sequence number within the session.</param>
    /// <param name="capturedUtc">Capture timestamp with a zero UTC offset.</param>
    /// <param name="captureMethod">Non-whitespace capture method value.</param>
    /// <param name="relativePath">Non-whitespace project-relative original-image path.</param>
    /// <param name="thumbnailPath">Non-whitespace project-relative thumbnail path.</param>
    /// <param name="width">Positive original-image width in pixels.</param>
    /// <param name="height">Positive original-image height in pixels.</param>
    /// <param name="byteSize">Positive original-image size in bytes.</param>
    /// <param name="mimeType">Non-whitespace media type value.</param>
    /// <param name="hash">Non-whitespace content fingerprint value.</param>
    /// <param name="sourceAppName">Optional source application name.</param>
    /// <param name="displayName">Optional user-facing display name, limited to 120 characters.</param>
    public CaptureItem(
        Guid id,
        Guid sessionId,
        int sequence,
        DateTimeOffset capturedUtc,
        string captureMethod,
        string relativePath,
        string thumbnailPath,
        int width,
        int height,
        long byteSize,
        string mimeType,
        string hash,
        string? sourceAppName = null,
        string? displayName = null)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A capture ID cannot be empty.", nameof(id));
        }

        if (sessionId == Guid.Empty)
        {
            throw new ArgumentException("A session ID cannot be empty.", nameof(sessionId));
        }

        if (sequence <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(sequence),
                sequence,
                "A capture sequence number must be positive.");
        }

        if (capturedUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException(
                "The capture timestamp must use the UTC offset.",
                nameof(capturedUtc));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(captureMethod);
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(thumbnailPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(mimeType);
        ArgumentException.ThrowIfNullOrWhiteSpace(hash);

        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(width),
                width,
                "The capture width must be positive.");
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(height),
                height,
                "The capture height must be positive.");
        }

        if (byteSize <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(byteSize),
                byteSize,
                "The capture byte size must be positive.");
        }

        if (sourceAppName is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(sourceAppName);
        }

        if (displayName is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
            if (displayName.Length > MaximumDisplayNameLength)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(displayName),
                    displayName.Length,
                    $"A capture display name cannot exceed {MaximumDisplayNameLength} characters.");
            }
        }

        Id = id;
        SessionId = sessionId;
        Sequence = sequence;
        CapturedUtc = capturedUtc;
        CaptureMethod = captureMethod;
        RelativePath = relativePath;
        ThumbnailPath = thumbnailPath;
        Width = width;
        Height = height;
        ByteSize = byteSize;
        MimeType = mimeType;
        Hash = hash;
        SourceAppName = sourceAppName;
        DisplayName = displayName;
    }

    /// <summary>Gets the stable capture identifier.</summary>
    public Guid Id { get; }

    /// <summary>Gets the identifier of the owning session.</summary>
    public Guid SessionId { get; }

    /// <summary>
    /// Gets the positive, one-based sequence number within the session.
    /// Uniqueness is enforced by the persistence layer.
    /// </summary>
    public int Sequence { get; }

    /// <summary>Gets the UTC capture timestamp.</summary>
    public DateTimeOffset CapturedUtc { get; }

    /// <summary>
    /// Gets the capture method value without imposing an unapproved vocabulary.
    /// </summary>
    public string CaptureMethod { get; }

    /// <summary>Gets the project-relative original-image path as supplied.</summary>
    public string RelativePath { get; }

    /// <summary>Gets the project-relative thumbnail path as supplied.</summary>
    public string ThumbnailPath { get; }

    /// <summary>Gets the positive original-image width in pixels.</summary>
    public int Width { get; }

    /// <summary>Gets the positive original-image height in pixels.</summary>
    public int Height { get; }

    /// <summary>Gets the positive original-image size in bytes.</summary>
    public long ByteSize { get; }

    /// <summary>Gets the media type value as supplied.</summary>
    public string MimeType { get; }

    /// <summary>
    /// Gets the content fingerprint value without imposing an algorithm or encoding.
    /// </summary>
    public string Hash { get; }

    /// <summary>Gets the optional source application name.</summary>
    public string? SourceAppName { get; }

    /// <summary>Gets the optional user-facing name. Null means use the automatic capture label.</summary>
    public string? DisplayName { get; }
}

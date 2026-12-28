using System.Globalization;
using Microsoft.Data.Sqlite;
using ShotBinder.Core.Captures;

namespace ShotBinder.Infrastructure.Storage;

/// <summary>
/// Persists the original metadata for captures moved into the project trash.
/// </summary>
/// <remarks>
/// The row is a recovery record, not a gallery capture. Original and thumbnail bytes are stored
/// under the matching TrashRelativeDirectory with the fixed names original.png and thumbnail.png.
/// </remarks>
public sealed class CaptureTrashRepository
{
    private readonly SqliteConnection _connection;

    public CaptureTrashRepository(SqliteConnection connection)
    {
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
    }

    public async Task CreateAsync(
        CaptureItem capture,
        Guid operationId,
        string trashRelativeDirectory,
        DateTimeOffset deletedUtc,
        SqliteTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(capture);
        ArgumentNullException.ThrowIfNull(transaction);
        if (operationId == Guid.Empty)
        {
            throw new ArgumentException("A trash operation ID cannot be empty.", nameof(operationId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(trashRelativeDirectory);
        if (deletedUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("The deletion timestamp must use the UTC offset.", nameof(deletedUtc));
        }

        if (_connection.State != System.Data.ConnectionState.Open)
        {
            throw new InvalidOperationException("The project database connection must be open before using the capture trash repository.");
        }

        await using var command = _connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO CaptureTrash (
                CaptureId,
                OperationId,
                SessionId,
                Sequence,
                CapturedUtc,
                CaptureMethod,
                RelativePath,
                ThumbnailPath,
                TrashRelativeDirectory,
                Width,
                Height,
                ByteSize,
                MimeType,
                Hash,
                SourceAppName,
                DisplayName,
                DeletedUtc)
            VALUES (
                $captureId,
                $operationId,
                $sessionId,
                $sequence,
                $capturedUtc,
                $captureMethod,
                $relativePath,
                $thumbnailPath,
                $trashRelativeDirectory,
                $width,
                $height,
                $byteSize,
                $mimeType,
                $hash,
                $sourceAppName,
                $displayName,
                $deletedUtc);
            """;
        command.Parameters.AddWithValue("$captureId", capture.Id.ToString("N"));
        command.Parameters.AddWithValue("$operationId", operationId.ToString("N"));
        command.Parameters.AddWithValue("$sessionId", capture.SessionId.ToString("N"));
        command.Parameters.AddWithValue("$sequence", capture.Sequence);
        command.Parameters.AddWithValue("$capturedUtc", capture.CapturedUtc.ToString("O", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$captureMethod", capture.CaptureMethod);
        command.Parameters.AddWithValue("$relativePath", capture.RelativePath);
        command.Parameters.AddWithValue("$thumbnailPath", capture.ThumbnailPath);
        command.Parameters.AddWithValue("$trashRelativeDirectory", trashRelativeDirectory);
        command.Parameters.AddWithValue("$width", capture.Width);
        command.Parameters.AddWithValue("$height", capture.Height);
        command.Parameters.AddWithValue("$byteSize", capture.ByteSize);
        command.Parameters.AddWithValue("$mimeType", capture.MimeType);
        command.Parameters.AddWithValue("$hash", capture.Hash);
        command.Parameters.AddWithValue("$sourceAppName", capture.SourceAppName is null ? DBNull.Value : capture.SourceAppName);
        command.Parameters.AddWithValue("$displayName", capture.DisplayName is null ? DBNull.Value : capture.DisplayName);
        command.Parameters.AddWithValue("$deletedUtc", deletedUtc.ToString("O", CultureInfo.InvariantCulture));
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}

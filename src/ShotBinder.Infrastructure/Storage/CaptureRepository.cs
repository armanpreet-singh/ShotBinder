using System.Data;
using System.Globalization;
using Microsoft.Data.Sqlite;
using ShotBinder.Core.Captures;

namespace ShotBinder.Infrastructure.Storage;

/// <summary>
/// Persists original capture metadata in the Captures table of a project's SQLite database.
/// </summary>
/// <remarks>
/// The repository stores project-relative path metadata only; it does not read, write, or delete
/// image files. It uses but does not own or dispose the supplied SQLite connection.
/// Capture lists are ordered by their unique, one-based sequence within the owning session.
/// </remarks>
public sealed class CaptureRepository
{
    private readonly SqliteConnection _connection;

    /// <summary>
    /// Creates a capture repository over a caller-owned project database connection.
    /// </summary>
    /// <param name="connection">The caller-owned SQLite connection.</param>
    public CaptureRepository(SqliteConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        _connection = connection;
    }

    /// <summary>
    /// Inserts a capture without replacing an existing row.
    /// </summary>
    /// <param name="capture">Capture metadata to persist.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public Task CreateAsync(CaptureItem capture, CancellationToken cancellationToken = default)
    {
        return CreateAsync(capture, transaction: null, cancellationToken);
    }

    /// <summary>
    /// Inserts capture metadata without replacing an existing row, optionally inside a caller-owned transaction.
    /// </summary>
    /// <param name="capture">Capture metadata to persist.</param>
    /// <param name="transaction">Optional transaction created by this repository's connection.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task CreateAsync(
        CaptureItem capture,
        SqliteTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(capture);
        EnsureConnectionIsOpen();

        await using var command = _connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO Captures (
                Id,
                SessionId,
                Sequence,
                CapturedUtc,
                CaptureMethod,
                RelativePath,
                ThumbnailPath,
                Width,
                Height,
                ByteSize,
                MimeType,
                Hash,
                SourceAppName,
                DisplayName)
            VALUES (
                $id,
                $sessionId,
                $sequence,
                $capturedUtc,
                $captureMethod,
                $relativePath,
                $thumbnailPath,
                $width,
                $height,
                $byteSize,
                $mimeType,
                $hash,
                $sourceAppName,
                $displayName);
            """;
        AddCaptureParameters(command, capture);

        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds a capture by its stable identifier.
    /// </summary>
    /// <param name="captureId">Capture identifier to find.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The capture, or <see langword="null"/> when no row matches.</returns>
    public async Task<CaptureItem?> GetByIdAsync(
        Guid captureId,
        CancellationToken cancellationToken = default)
    {
        EnsureIdentifierIsValid(captureId, nameof(captureId));
        EnsureConnectionIsOpen();

        await using var command = _connection.CreateCommand();
        command.CommandText = """
            SELECT
                Id,
                SessionId,
                Sequence,
                CapturedUtc,
                CaptureMethod,
                RelativePath,
                ThumbnailPath,
                Width,
                Height,
                ByteSize,
                MimeType,
                Hash,
                SourceAppName,
                DisplayName
            FROM Captures
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$id", captureId.ToString("N"));

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        return ReadCapture(reader);
    }

    /// <summary>
    /// Finds project captures with an exact persisted content fingerprint.
    /// This query reads capture metadata only and never opens original image files.
    /// </summary>
    /// <param name="hash">The exact stored fingerprint to find.</param>
    /// <param name="cancellationToken">Token used to cancel the query.</param>
    /// <returns>All captures in this project database with the exact fingerprint.</returns>
    public async Task<IReadOnlyList<CaptureItem>> ListByHashAsync(
        string hash,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hash);
        EnsureConnectionIsOpen();

        await using var command = _connection.CreateCommand();
        command.CommandText = """
            SELECT
                Id,
                SessionId,
                Sequence,
                CapturedUtc,
                CaptureMethod,
                RelativePath,
                ThumbnailPath,
                Width,
                Height,
                ByteSize,
                MimeType,
                Hash,
                SourceAppName,
                DisplayName
            FROM Captures
            WHERE Hash = $hash
            ORDER BY CapturedUtc DESC, Id ASC;
            """;
        command.Parameters.AddWithValue("$hash", hash);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var captures = new List<CaptureItem>();

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            captures.Add(ReadCapture(reader));
        }

        return captures;
    }

    /// <summary>
    /// Lists captures belonging to one session in sequence order.
    /// </summary>
    /// <param name="sessionId">Owning session identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>Captures ordered by their session-scoped sequence number.</returns>
    public Task<IReadOnlyList<CaptureItem>> ListBySessionIdAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        return ListBySessionIdAsync(sessionId, transaction: null, cancellationToken);
    }

    /// <summary>
    /// Lists captures belonging to one session in sequence order, optionally inside a caller-owned transaction.
    /// </summary>
    /// <param name="sessionId">Owning session identifier.</param>
    /// <param name="transaction">Optional transaction created by this repository's connection.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>Captures ordered by their session-scoped sequence number.</returns>
    public async Task<IReadOnlyList<CaptureItem>> ListBySessionIdAsync(
        Guid sessionId,
        SqliteTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        EnsureIdentifierIsValid(sessionId, nameof(sessionId));
        EnsureConnectionIsOpen();

        await using var command = _connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT
                Id,
                SessionId,
                Sequence,
                CapturedUtc,
                CaptureMethod,
                RelativePath,
                ThumbnailPath,
                Width,
                Height,
                ByteSize,
                MimeType,
                Hash,
                SourceAppName,
                DisplayName
            FROM Captures
            WHERE SessionId = $sessionId
            ORDER BY Sequence ASC, CapturedUtc ASC, Id ASC;
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId.ToString("N"));

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var captures = new List<CaptureItem>();

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            captures.Add(ReadCapture(reader));
        }

        return captures;
    }

    /// <summary>
    /// Changes only the persisted gallery sequence for a capture in the expected session.
    /// </summary>
    /// <param name="captureId">Stable capture identifier.</param>
    /// <param name="sessionId">Expected owning session identifier.</param>
    /// <param name="sequence">New positive one-based display sequence.</param>
    /// <param name="transaction">Caller-owned transaction for the reorder operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>Whether the capture row was updated.</returns>
    public async Task<bool> UpdateSequenceAsync(
        Guid captureId,
        Guid sessionId,
        int sequence,
        SqliteTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        EnsureIdentifierIsValid(captureId, nameof(captureId));
        EnsureIdentifierIsValid(sessionId, nameof(sessionId));
        ArgumentNullException.ThrowIfNull(transaction);
        if (sequence <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(sequence),
                sequence,
                "A capture sequence number must be positive.");
        }

        EnsureConnectionIsOpen();

        await using var command = _connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE Captures
            SET Sequence = $sequence
            WHERE Id = $id AND SessionId = $sessionId;
            """;
        command.Parameters.AddWithValue("$sequence", sequence);
        command.Parameters.AddWithValue("$id", captureId.ToString("N"));
        command.Parameters.AddWithValue("$sessionId", sessionId.ToString("N"));

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return affectedRows == 1;
    }

    /// <summary>
    /// Updates only the optional user-facing display name for a capture in the expected session.
    /// </summary>
    /// <param name="captureId">Stable capture identifier.</param>
    /// <param name="sessionId">Expected owning session identifier.</param>
    /// <param name="displayName">New display name, or null to restore the automatic label.</param>
    /// <param name="transaction">Caller-owned transaction for the rename operation.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>Whether the expected capture row was updated.</returns>
    public async Task<bool> UpdateDisplayNameAsync(
        Guid captureId,
        Guid sessionId,
        string? displayName,
        SqliteTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        EnsureIdentifierIsValid(captureId, nameof(captureId));
        EnsureIdentifierIsValid(sessionId, nameof(sessionId));
        ArgumentNullException.ThrowIfNull(transaction);

        if (displayName is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
            if (displayName.Length > CaptureItem.MaximumDisplayNameLength)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(displayName),
                    displayName.Length,
                    $"A capture display name cannot exceed {CaptureItem.MaximumDisplayNameLength} characters.");
            }
        }

        EnsureConnectionIsOpen();

        await using var command = _connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE Captures
            SET DisplayName = $displayName
            WHERE Id = $id AND SessionId = $sessionId;
            """;
        var displayNameParameter = command.Parameters.Add("$displayName", SqliteType.Text);
        displayNameParameter.Value = displayName is null ? DBNull.Value : displayName;
        command.Parameters.AddWithValue("$id", captureId.ToString("N"));
        command.Parameters.AddWithValue("$sessionId", sessionId.ToString("N"));

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return affectedRows == 1;
    }

    /// <summary>
    /// Updates all persisted metadata for an existing capture.
    /// </summary>
    /// <param name="capture">Updated capture metadata.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns><see langword="true"/> when a row was updated; otherwise, <see langword="false"/>.</returns>
    public async Task<bool> UpdateAsync(
        CaptureItem capture,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(capture);
        EnsureConnectionIsOpen();

        await using var command = _connection.CreateCommand();
        command.CommandText = """
            UPDATE Captures
            SET SessionId = $sessionId,
                Sequence = $sequence,
                CapturedUtc = $capturedUtc,
                CaptureMethod = $captureMethod,
                RelativePath = $relativePath,
                ThumbnailPath = $thumbnailPath,
                Width = $width,
                Height = $height,
                ByteSize = $byteSize,
                MimeType = $mimeType,
                Hash = $hash,
                SourceAppName = $sourceAppName,
                DisplayName = $displayName
            WHERE Id = $id;
            """;
        AddCaptureParameters(command, capture);

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return affectedRows == 1;
    }

    /// <summary>
    /// Deletes a capture. SQLite foreign-key restrictions prevent deletion while derived assets
    /// or comparison records still reference it.
    /// </summary>
    /// <param name="captureId">Capture identifier to delete.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns><see langword="true"/> when a row was deleted; otherwise, <see langword="false"/>.</returns>
    public Task<bool> DeleteAsync(
        Guid captureId,
        CancellationToken cancellationToken = default)
    {
        return DeleteAsync(captureId, transaction: null, cancellationToken);
    }

    /// <summary>
    /// Deletes a capture, optionally inside a caller-owned transaction. SQLite foreign-key restrictions
    /// prevent deletion while derived assets or comparison records still reference it.
    /// </summary>
    /// <param name="captureId">Capture identifier to delete.</param>
    /// <param name="transaction">Optional transaction created by this repository's connection.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns><see langword="true"/> when a row was deleted; otherwise, <see langword="false"/>.</returns>
    public async Task<bool> DeleteAsync(
        Guid captureId,
        SqliteTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        EnsureIdentifierIsValid(captureId, nameof(captureId));
        EnsureConnectionIsOpen();

        await using var command = _connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "DELETE FROM Captures WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", captureId.ToString("N"));

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return affectedRows == 1;
    }

    private void EnsureConnectionIsOpen()
    {
        if (_connection.State != ConnectionState.Open)
        {
            throw new InvalidOperationException(
                "The project database connection must be open before using the capture repository.");
        }
    }

    private static void EnsureIdentifierIsValid(Guid captureId, string parameterName)
    {
        if (captureId == Guid.Empty)
        {
            throw new ArgumentException("A capture ID cannot be empty.", parameterName);
        }
    }

    private static void AddCaptureParameters(SqliteCommand command, CaptureItem capture)
    {
        command.Parameters.AddWithValue("$id", capture.Id.ToString("N"));
        command.Parameters.AddWithValue("$sessionId", capture.SessionId.ToString("N"));
        command.Parameters.AddWithValue("$sequence", capture.Sequence);
        command.Parameters.AddWithValue(
            "$capturedUtc",
            capture.CapturedUtc.ToString("O", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$captureMethod", capture.CaptureMethod);
        command.Parameters.AddWithValue("$relativePath", capture.RelativePath);
        command.Parameters.AddWithValue("$thumbnailPath", capture.ThumbnailPath);
        command.Parameters.AddWithValue("$width", capture.Width);
        command.Parameters.AddWithValue("$height", capture.Height);
        command.Parameters.AddWithValue("$byteSize", capture.ByteSize);
        command.Parameters.AddWithValue("$mimeType", capture.MimeType);
        command.Parameters.AddWithValue("$hash", capture.Hash);

        var sourceAppNameParameter = command.Parameters.Add("$sourceAppName", SqliteType.Text);
        sourceAppNameParameter.Value = capture.SourceAppName is null
            ? DBNull.Value
            : capture.SourceAppName;

        var displayNameParameter = command.Parameters.Add("$displayName", SqliteType.Text);
        displayNameParameter.Value = capture.DisplayName is null
            ? DBNull.Value
            : capture.DisplayName;
    }

    private static CaptureItem ReadCapture(SqliteDataReader reader)
    {
        try
        {
            var id = Guid.ParseExact(reader.GetString(0), "N");
            var sessionId = Guid.ParseExact(reader.GetString(1), "N");
            var sequence = reader.GetInt32(2);
            var capturedUtc = DateTimeOffset.Parse(
                reader.GetString(3),
                CultureInfo.InvariantCulture,
                DateTimeStyles.None);
            var captureMethod = reader.GetString(4);
            var relativePath = reader.GetString(5);
            var thumbnailPath = reader.GetString(6);
            var width = reader.GetInt32(7);
            var height = reader.GetInt32(8);
            var byteSize = reader.GetInt64(9);
            var mimeType = reader.GetString(10);
            var hash = reader.GetString(11);
            var sourceAppName = reader.IsDBNull(12) ? null : reader.GetString(12);
            var displayName = reader.IsDBNull(13) ? null : reader.GetString(13);

            return new CaptureItem(
                id,
                sessionId,
                sequence,
                capturedUtc,
                captureMethod,
                relativePath,
                thumbnailPath,
                width,
                height,
                byteSize,
                mimeType,
                hash,
                sourceAppName,
                displayName);
        }
        catch (Exception exception) when (
            exception is ArgumentException
                or FormatException
                or InvalidCastException
                or OverflowException)
        {
            throw new InvalidDataException(
                "The project database contains invalid capture metadata.",
                exception);
        }
    }
}

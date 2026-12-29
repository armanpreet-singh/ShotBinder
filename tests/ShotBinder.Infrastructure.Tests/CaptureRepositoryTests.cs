using System.Globalization;
using Microsoft.Data.Sqlite;
using ShotBinder.Core.Captures;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Storage;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class CaptureRepositoryTests
{
    [Fact]
    public async Task CreatesAndLoadsCaptureMetadataRoundTrip()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var sessionId = await CreateSessionAsync(connection, cancellationToken);
        var capture = CreateCapture(sessionId);
        var repository = new CaptureRepository(connection);

        await repository.CreateAsync(capture, cancellationToken);

        var loadedCapture = await repository.GetByIdAsync(capture.Id, cancellationToken);
        AssertCaptureEqual(capture, loadedCapture);

        var storedId = await ExecuteScalarAsync(
            connection,
            "SELECT Id FROM Captures WHERE Id = $id;",
            cancellationToken,
            ("$id", capture.Id.ToString("N")));
        var storedCapturedUtc = await ExecuteScalarAsync(
            connection,
            "SELECT CapturedUtc FROM Captures WHERE Id = $id;",
            cancellationToken,
            ("$id", capture.Id.ToString("N")));

        Assert.Equal(capture.Id.ToString("N"), storedId);
        Assert.Equal(capture.CapturedUtc.ToString("O", CultureInfo.InvariantCulture), storedCapturedUtc);
    }

    [Fact]
    public async Task SupportsANullSourceApplicationName()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var sessionId = await CreateSessionAsync(connection, cancellationToken);
        var capture = CreateCapture(sessionId, sourceAppName: null);
        var repository = new CaptureRepository(connection);

        await repository.CreateAsync(capture, cancellationToken);

        var loadedCapture = await repository.GetByIdAsync(capture.Id, cancellationToken);

        AssertCaptureEqual(capture, loadedCapture);
        Assert.Null(loadedCapture!.SourceAppName);
    }

    [Fact]
    public async Task CreateDoesNotOverwriteAnExistingCapture()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var sessionId = await CreateSessionAsync(connection, cancellationToken);
        var captureId = Guid.NewGuid();
        var repository = new CaptureRepository(connection);
        var original = CreateCapture(sessionId, captureId, relativePath: "Originals/original.png");

        await repository.CreateAsync(original, cancellationToken);

        var exception = await Assert.ThrowsAsync<SqliteException>(
            () => repository.CreateAsync(
                CreateCapture(sessionId, captureId, relativePath: "Originals/replacement.png"),
                cancellationToken));

        Assert.Contains("UNIQUE", exception.Message, StringComparison.OrdinalIgnoreCase);
        var loadedCapture = await repository.GetByIdAsync(captureId, cancellationToken);
        Assert.NotNull(loadedCapture);
        Assert.Equal("Originals/original.png", loadedCapture.RelativePath);
    }

    [Fact]
    public async Task CreateRequiresAnExistingSession()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var repository = new CaptureRepository(connection);

        var exception = await Assert.ThrowsAsync<SqliteException>(
            () => repository.CreateAsync(CreateCapture(Guid.NewGuid()), cancellationToken));

        Assert.Contains("FOREIGN KEY", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetByIdReturnsNullWhenCaptureDoesNotExist()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var repository = new CaptureRepository(connection);

        var capture = await repository.GetByIdAsync(Guid.NewGuid(), cancellationToken);

        Assert.Null(capture);
    }

    [Fact]
    public async Task ListsCapturesForOneSessionInSequenceOrder()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var sessionId = await CreateSessionAsync(connection, cancellationToken);
        var otherSessionId = await CreateSessionAsync(connection, cancellationToken);
        var repository = new CaptureRepository(connection);
        var third = CreateCapture(sessionId, sequence: 3);
        var first = CreateCapture(sessionId, sequence: 1);
        var second = CreateCapture(sessionId, sequence: 2);
        var unrelated = CreateCapture(otherSessionId, sequence: 1);

        await repository.CreateAsync(third, cancellationToken);
        await repository.CreateAsync(first, cancellationToken);
        await repository.CreateAsync(unrelated, cancellationToken);
        await repository.CreateAsync(second, cancellationToken);

        var captures = await repository.ListBySessionIdAsync(sessionId, cancellationToken);

        Assert.Collection(
            captures,
            capture => Assert.Equal(first.Id, capture.Id),
            capture => Assert.Equal(second.Id, capture.Id),
            capture => Assert.Equal(third.Id, capture.Id));
    }

    [Fact]
    public async Task ListsAnEmptyCollectionWhenSessionHasNoCaptures()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var sessionId = await CreateSessionAsync(connection, cancellationToken);
        var repository = new CaptureRepository(connection);

        var captures = await repository.ListBySessionIdAsync(sessionId, cancellationToken);

        Assert.Empty(captures);
    }

    [Fact]
    public async Task EnforcesSequenceUniquenessWithinEachSession()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var firstSessionId = await CreateSessionAsync(connection, cancellationToken);
        var secondSessionId = await CreateSessionAsync(connection, cancellationToken);
        var repository = new CaptureRepository(connection);
        var firstCapture = CreateCapture(firstSessionId, sequence: 1);

        await repository.CreateAsync(firstCapture, cancellationToken);

        var duplicateSequenceException = await Assert.ThrowsAsync<SqliteException>(
            () => repository.CreateAsync(CreateCapture(firstSessionId, sequence: 1), cancellationToken));
        Assert.Contains("UNIQUE", duplicateSequenceException.Message, StringComparison.OrdinalIgnoreCase);

        var otherSessionCapture = CreateCapture(secondSessionId, sequence: 1);
        await repository.CreateAsync(otherSessionCapture, cancellationToken);

        Assert.NotNull(await repository.GetByIdAsync(otherSessionCapture.Id, cancellationToken));
    }

    [Fact]
    public async Task UpdateChangesCaptureMetadataAndReturnsFalseForAnUnknownId()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var sessionId = await CreateSessionAsync(connection, cancellationToken);
        var repository = new CaptureRepository(connection);
        var captureId = Guid.NewGuid();
        var original = CreateCapture(sessionId, captureId, sequence: 1);

        await repository.CreateAsync(original, cancellationToken);

        var updatedCapturedUtc = new DateTimeOffset(2026, 12, 25, 12, 15, 0, TimeSpan.Zero);
        var updated = CreateCapture(
            sessionId,
            captureId,
            sequence: 2,
            capturedUtc: updatedCapturedUtc,
            captureMethod: "ManualImport",
            relativePath: "Originals/updated.png",
            thumbnailPath: "Thumbnails/updated.png",
            width: 2560,
            height: 1440,
            byteSize: 8192,
            mimeType: "image/jpeg",
            hash: "sha256:updated",
            sourceAppName: "Paint");

        Assert.True(await repository.UpdateAsync(updated, cancellationToken));

        var loadedCapture = await repository.GetByIdAsync(captureId, cancellationToken);
        AssertCaptureEqual(updated, loadedCapture);
        Assert.False(await repository.UpdateAsync(
            CreateCapture(sessionId, Guid.NewGuid()),
            cancellationToken));
    }

    [Fact]
    public async Task DeleteRemovesAnExistingCaptureAndReturnsFalseWhenMissing()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var sessionId = await CreateSessionAsync(connection, cancellationToken);
        var repository = new CaptureRepository(connection);
        var capture = CreateCapture(sessionId);

        await repository.CreateAsync(capture, cancellationToken);

        Assert.True(await repository.DeleteAsync(capture.Id, cancellationToken));
        Assert.False(await repository.DeleteAsync(capture.Id, cancellationToken));
        Assert.Null(await repository.GetByIdAsync(capture.Id, cancellationToken));
    }

    [Fact]
    public async Task DeleteHonorsDerivedAssetForeignKeyRestriction()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var sessionId = await CreateSessionAsync(connection, cancellationToken);
        var repository = new CaptureRepository(connection);
        var capture = CreateCapture(sessionId);

        await repository.CreateAsync(capture, cancellationToken);
        await ExecuteNonQueryAsync(
            connection,
            """
            INSERT INTO DerivedAssets (
                Id, CaptureId, Kind, Format, RelativePath, Width, Height, ByteSize, CreatedUtc, SettingsJson)
            VALUES (
                $id, $captureId, 'Resize', 'png', 'Derived/capture.png',
                1280, 720, 2048, '2026-12-25T10:30:00.0000000+00:00', '{}');
            """,
            cancellationToken,
            ("$id", Guid.NewGuid().ToString("N")),
            ("$captureId", capture.Id.ToString("N")));

        var exception = await Assert.ThrowsAsync<SqliteException>(
            () => repository.DeleteAsync(capture.Id, cancellationToken));

        Assert.Contains("FOREIGN KEY", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DeleteHonorsComparisonForeignKeyRestriction()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var sessionId = await CreateSessionAsync(connection, cancellationToken);
        var repository = new CaptureRepository(connection);
        var capture = CreateCapture(sessionId);

        await repository.CreateAsync(capture, cancellationToken);
        await ExecuteNonQueryAsync(
            connection,
            """
            INSERT INTO Comparisons (
                Id, Name, CaptureAId, CaptureBId, Mode, Opacity, RelativeOutputPath, CreatedUtc)
            VALUES (
                $id, 'Capture comparison', $captureId, $captureId,
                'Overlay', 0.5, NULL, '2026-12-25T10:30:00.0000000+00:00');
            """,
            cancellationToken,
            ("$id", Guid.NewGuid().ToString("N")),
            ("$captureId", capture.Id.ToString("N")));

        var exception = await Assert.ThrowsAsync<SqliteException>(
            () => repository.DeleteAsync(capture.Id, cancellationToken));

        Assert.Contains("FOREIGN KEY", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RejectsEmptyIdentifiers()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var repository = new CaptureRepository(connection);

        var getException = await Assert.ThrowsAsync<ArgumentException>(
            () => repository.GetByIdAsync(Guid.Empty, cancellationToken));
        var listException = await Assert.ThrowsAsync<ArgumentException>(
            () => repository.ListBySessionIdAsync(Guid.Empty, cancellationToken));
        var deleteException = await Assert.ThrowsAsync<ArgumentException>(
            () => repository.DeleteAsync(Guid.Empty, cancellationToken));

        Assert.Equal("captureId", getException.ParamName);
        Assert.Equal("sessionId", listException.ParamName);
        Assert.Equal("captureId", deleteException.ParamName);
    }

    [Fact]
    public async Task PersistsUpdatesAndClearsCaptureDisplayName()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var sessionId = await CreateSessionAsync(connection, cancellationToken);
        var capture = CreateCapture(
            sessionId,
            displayName: "Checkout proof");
        var repository = new CaptureRepository(connection);

        await repository.CreateAsync(capture, cancellationToken);
        Assert.Equal("Checkout proof", (await repository.GetByIdAsync(capture.Id, cancellationToken))?.DisplayName);

        await using (var transaction = connection.BeginTransaction())
        {
            Assert.True(await repository.UpdateDisplayNameAsync(
                capture.Id,
                sessionId,
                "Payment confirmation",
                transaction,
                cancellationToken));
            await transaction.CommitAsync(cancellationToken);
        }

        var renamed = await repository.GetByIdAsync(capture.Id, cancellationToken);
        Assert.Equal("Payment confirmation", renamed?.DisplayName);
        Assert.Equal(capture.Id, renamed?.Id);
        Assert.Equal(capture.RelativePath, renamed?.RelativePath);
        Assert.Equal(capture.ThumbnailPath, renamed?.ThumbnailPath);
        Assert.Equal(capture.Hash, renamed?.Hash);
        Assert.Equal(capture.Sequence, renamed?.Sequence);

        await using (var transaction = connection.BeginTransaction())
        {
            Assert.True(await repository.UpdateDisplayNameAsync(
                capture.Id,
                sessionId,
                null,
                transaction,
                cancellationToken));
            await transaction.CommitAsync(cancellationToken);
        }

        Assert.Null((await repository.GetByIdAsync(capture.Id, cancellationToken))?.DisplayName);
    }

    [Fact]
    public async Task UpdateSequenceChangesOnlyTheTargetSessionCaptureSequence()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var sessionId = await CreateSessionAsync(connection, cancellationToken);
        var otherSessionId = await CreateSessionAsync(connection, cancellationToken);
        var first = CreateCapture(sessionId, sequence: 1);
        var second = CreateCapture(sessionId, sequence: 2);
        var other = CreateCapture(otherSessionId, sequence: 1);
        var repository = new CaptureRepository(connection);

        await repository.CreateAsync(first, cancellationToken);
        await repository.CreateAsync(second, cancellationToken);
        await repository.CreateAsync(other, cancellationToken);

        await using (var transaction = connection.BeginTransaction())
        {
            Assert.True(await repository.UpdateSequenceAsync(
                second.Id,
                sessionId,
                3,
                transaction,
                cancellationToken));
            await transaction.RollbackAsync(cancellationToken);
        }

        var rolledBack = await repository.ListBySessionIdAsync(sessionId, cancellationToken);
        Assert.Equal(new[] { first.Id, second.Id }, rolledBack.Select(capture => capture.Id));
        Assert.Equal(new[] { 1, 2 }, rolledBack.Select(capture => capture.Sequence));

        await using (var transaction = connection.BeginTransaction())
        {
            Assert.True(await repository.UpdateSequenceAsync(
                second.Id,
                sessionId,
                3,
                transaction,
                cancellationToken));
            await transaction.CommitAsync(cancellationToken);
        }

        var updated = await repository.ListBySessionIdAsync(sessionId, cancellationToken);
        Assert.Equal(new[] { first.Id, second.Id }, updated.Select(capture => capture.Id));
        Assert.Equal(new[] { 1, 3 }, updated.Select(capture => capture.Sequence));

        var unaffected = await repository.ListBySessionIdAsync(otherSessionId, cancellationToken);
        var otherCapture = Assert.Single(unaffected);
        Assert.Equal(other.Id, otherCapture.Id);
        Assert.Equal(1, otherCapture.Sequence);
    }

    [Fact]
    public async Task RejectsInvalidStoredCaptureMetadata()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var sessionId = await CreateSessionAsync(connection, cancellationToken);
        var repository = new CaptureRepository(connection);
        var capture = CreateCapture(sessionId);

        await repository.CreateAsync(capture, cancellationToken);
        await ExecuteNonQueryAsync(
            connection,
            "UPDATE Captures SET CapturedUtc = 'not-a-timestamp' WHERE Id = $id;",
            cancellationToken,
            ("$id", capture.Id.ToString("N")));

        var exception = await Assert.ThrowsAsync<InvalidDataException>(
            () => repository.GetByIdAsync(capture.Id, cancellationToken));

        Assert.Contains("invalid capture metadata", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RepositoryRequiresAnOpenConnection()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");
        var repository = new CaptureRepository(connection);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => repository.GetByIdAsync(Guid.NewGuid(), cancellationToken));

        Assert.Contains("must be open", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static CaptureItem CreateCapture(
        Guid sessionId,
        Guid? id = null,
        int sequence = 1,
        DateTimeOffset? capturedUtc = null,
        string captureMethod = "Clipboard",
        string relativePath = "Originals/session/capture.png",
        string thumbnailPath = "Thumbnails/session/capture.png",
        int width = 1920,
        int height = 1080,
        long byteSize = 4096,
        string mimeType = "image/png",
        string hash = "sha256:abc123",
        string? sourceAppName = "Snipping Tool",
        string? displayName = null)
    {
        return new CaptureItem(
            id ?? Guid.NewGuid(),
            sessionId,
            sequence,
            capturedUtc ?? new DateTimeOffset(2026, 12, 25, 10, 30, 0, TimeSpan.Zero),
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

    private static async Task<Guid> CreateSessionAsync(
        SqliteConnection connection,
        CancellationToken cancellationToken)
    {
        var projectRootPath = Path.Combine(Path.GetTempPath(), $"ShotBinder-Project-{Guid.NewGuid():N}");
        var project = new Project(
            Guid.NewGuid(),
            "Capture repository project",
            new DateTimeOffset(2026, 12, 25, 9, 0, 0, TimeSpan.Zero),
            projectRootPath,
            schemaVersion: 1);
        await new ProjectRepository(connection, projectRootPath)
            .CreateAsync(project, cancellationToken)
            .ConfigureAwait(false);

        var session = new Session(
            Guid.NewGuid(),
            project.Id,
            "Capture repository session",
            SessionState.Ready,
            new DateTimeOffset(2026, 12, 25, 10, 0, 0, TimeSpan.Zero),
            endedUtc: null,
            sortOrder: 0);
        await new SessionRepository(connection).CreateAsync(session, cancellationToken).ConfigureAwait(false);
        return session.Id;
    }

    private static async Task<SqliteConnection> CreateInitializedConnectionAsync(
        CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await ProjectDatabaseInitializer.InitializeAsync(connection, cancellationToken).ConfigureAwait(false);
        await ProjectDatabaseSchemaVersionManager.EnsureCurrentVersionAsync(connection, cancellationToken)
            .ConfigureAwait(false);
        return connection;
    }

    private static async Task<object?> ExecuteScalarAsync(
        SqliteConnection connection,
        string commandText,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = commandText;

        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task ExecuteNonQueryAsync(
        SqliteConnection connection,
        string commandText,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = commandText;

        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static void AssertCaptureEqual(CaptureItem expected, CaptureItem? actual)
    {
        Assert.NotNull(actual);
        Assert.Equal(expected.Id, actual.Id);
        Assert.Equal(expected.SessionId, actual.SessionId);
        Assert.Equal(expected.Sequence, actual.Sequence);
        Assert.Equal(expected.CapturedUtc, actual.CapturedUtc);
        Assert.Equal(expected.CaptureMethod, actual.CaptureMethod);
        Assert.Equal(expected.RelativePath, actual.RelativePath);
        Assert.Equal(expected.ThumbnailPath, actual.ThumbnailPath);
        Assert.Equal(expected.Width, actual.Width);
        Assert.Equal(expected.Height, actual.Height);
        Assert.Equal(expected.ByteSize, actual.ByteSize);
        Assert.Equal(expected.MimeType, actual.MimeType);
        Assert.Equal(expected.Hash, actual.Hash);
        Assert.Equal(expected.SourceAppName, actual.SourceAppName);
        Assert.Equal(expected.DisplayName, actual.DisplayName);
    }
}

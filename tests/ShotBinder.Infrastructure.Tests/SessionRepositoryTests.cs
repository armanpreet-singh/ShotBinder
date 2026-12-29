using System.Globalization;
using Microsoft.Data.Sqlite;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Storage;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class SessionRepositoryTests
{
    [Fact]
    public async Task CreatesAndLoadsSessionWithAllPersistedMetadata()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var project = await CreateProjectAsync(connection, cancellationToken);
        var repository = new SessionRepository(connection);
        var startedUtc = new DateTimeOffset(2026, 12, 25, 10, 30, 0, TimeSpan.Zero);
        var endedUtc = startedUtc.AddHours(1);
        var session = new Session(
            Guid.NewGuid(),
            project.Id,
            "Checkout: Mobile / Tablet",
            SessionState.Completed,
            startedUtc,
            endedUtc,
            sortOrder: 4);

        await repository.CreateAsync(session, cancellationToken);

        var loadedSession = await repository.GetByIdAsync(session.Id, cancellationToken);

        Assert.NotNull(loadedSession);
        Assert.Equal(session.Id, loadedSession.Id);
        Assert.Equal(session.ProjectId, loadedSession.ProjectId);
        Assert.Equal(session.Name, loadedSession.Name);
        Assert.Equal(session.State, loadedSession.State);
        Assert.Equal(startedUtc, loadedSession.StartedUtc);
        Assert.Equal(TimeSpan.Zero, loadedSession.StartedUtc.Offset);
        Assert.Equal(endedUtc, loadedSession.EndedUtc);
        Assert.Equal(TimeSpan.Zero, loadedSession.EndedUtc!.Value.Offset);
        Assert.Equal(session.SortOrder, loadedSession.SortOrder);

        var storedId = await ExecuteScalarAsync(
            connection,
            "SELECT Id FROM Sessions WHERE Id = $id;",
            cancellationToken,
            ("$id", session.Id.ToString("N")));
        var storedStartedUtc = await ExecuteScalarAsync(
            connection,
            "SELECT StartedUtc FROM Sessions WHERE Id = $id;",
            cancellationToken,
            ("$id", session.Id.ToString("N")));

        Assert.Equal(session.Id.ToString("N"), storedId);
        Assert.Equal(startedUtc.ToString("O", CultureInfo.InvariantCulture), storedStartedUtc);
    }

    [Fact]
    public async Task SupportsOpenSessionWithoutEndTimestamp()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var project = await CreateProjectAsync(connection, cancellationToken);
        var repository = new SessionRepository(connection);
        var session = CreateSession(project.Id);

        await repository.CreateAsync(session, cancellationToken);

        var loadedSession = await repository.GetByIdAsync(session.Id, cancellationToken);

        Assert.NotNull(loadedSession);
        Assert.Null(loadedSession.EndedUtc);
    }

    [Fact]
    public async Task CreateDoesNotOverwriteAnExistingSession()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var project = await CreateProjectAsync(connection, cancellationToken);
        var repository = new SessionRepository(connection);
        var sessionId = Guid.NewGuid();

        await repository.CreateAsync(CreateSession(project.Id, sessionId, "Original"), cancellationToken);

        var exception = await Assert.ThrowsAsync<SqliteException>(
            () => repository.CreateAsync(
                CreateSession(project.Id, sessionId, "Replacement"),
                cancellationToken));

        Assert.Contains("UNIQUE", exception.Message, StringComparison.OrdinalIgnoreCase);
        var loadedSession = await repository.GetByIdAsync(sessionId, cancellationToken);
        Assert.NotNull(loadedSession);
        Assert.Equal("Original", loadedSession.Name);
    }

    [Fact]
    public async Task CreateRequiresAnExistingProject()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var repository = new SessionRepository(connection);

        var exception = await Assert.ThrowsAsync<SqliteException>(
            () => repository.CreateAsync(CreateSession(Guid.NewGuid()), cancellationToken));

        Assert.Contains("FOREIGN KEY", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetByIdReturnsNullWhenSessionDoesNotExist()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var repository = new SessionRepository(connection);

        var session = await repository.GetByIdAsync(Guid.NewGuid(), cancellationToken);

        Assert.Null(session);
    }

    [Fact]
    public async Task ListsSessionsForOneProjectInDeterministicSortOrder()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var project = await CreateProjectAsync(connection, cancellationToken);
        var otherProject = await CreateProjectAsync(connection, cancellationToken);
        var repository = new SessionRepository(connection);
        var first = CreateSession(project.Id, name: "Second by name", sortOrder: 2);
        var second = CreateSession(project.Id, name: "First by name", sortOrder: 1);
        var third = CreateSession(project.Id, name: "Third", sortOrder: 3);
        var unrelated = CreateSession(otherProject.Id, name: "Other project", sortOrder: 0);

        await repository.CreateAsync(first, cancellationToken);
        await repository.CreateAsync(second, cancellationToken);
        await repository.CreateAsync(third, cancellationToken);
        await repository.CreateAsync(unrelated, cancellationToken);

        var sessions = await repository.ListByProjectIdAsync(project.Id, cancellationToken);

        Assert.Collection(
            sessions,
            session => Assert.Equal(second.Id, session.Id),
            session => Assert.Equal(first.Id, session.Id),
            session => Assert.Equal(third.Id, session.Id));
    }

    [Fact]
    public async Task ListsAnEmptyCollectionWhenProjectHasNoSessions()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var project = await CreateProjectAsync(connection, cancellationToken);
        var repository = new SessionRepository(connection);

        var sessions = await repository.ListByProjectIdAsync(project.Id, cancellationToken);

        Assert.Empty(sessions);
    }

    [Fact]
    public async Task UpdateChangesPersistedSessionMetadataAndReturnsFalseForAnUnknownId()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var project = await CreateProjectAsync(connection, cancellationToken);
        var repository = new SessionRepository(connection);
        var sessionId = Guid.NewGuid();
        var original = CreateSession(project.Id, sessionId, "Original");

        await repository.CreateAsync(original, cancellationToken);

        var updatedStartedUtc = new DateTimeOffset(2026, 12, 26, 11, 45, 0, TimeSpan.Zero);
        var updated = new Session(
            sessionId,
            project.Id,
            "Updated session",
            SessionState.Paused,
            updatedStartedUtc,
            updatedStartedUtc.AddMinutes(30),
            sortOrder: 8);

        Assert.True(await repository.UpdateAsync(updated, cancellationToken));

        var loadedSession = await repository.GetByIdAsync(sessionId, cancellationToken);
        Assert.NotNull(loadedSession);
        Assert.Equal("Updated session", loadedSession.Name);
        Assert.Equal(SessionState.Paused, loadedSession.State);
        Assert.Equal(updatedStartedUtc, loadedSession.StartedUtc);
        Assert.Equal(updated.EndedUtc, loadedSession.EndedUtc);
        Assert.Equal(8, loadedSession.SortOrder);

        Assert.False(await repository.UpdateAsync(
            CreateSession(project.Id, Guid.NewGuid(), "Missing"),
            cancellationToken));
    }

    [Fact]
    public async Task DeleteRemovesAnExistingSessionAndReturnsFalseWhenMissing()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var project = await CreateProjectAsync(connection, cancellationToken);
        var repository = new SessionRepository(connection);
        var session = CreateSession(project.Id);

        await repository.CreateAsync(session, cancellationToken);

        Assert.True(await repository.DeleteAsync(session.Id, cancellationToken));
        Assert.False(await repository.DeleteAsync(session.Id, cancellationToken));
        Assert.Null(await repository.GetByIdAsync(session.Id, cancellationToken));
    }

    [Fact]
    public async Task DeleteHonorsCaptureForeignKeyRestriction()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var project = await CreateProjectAsync(connection, cancellationToken);
        var repository = new SessionRepository(connection);
        var session = CreateSession(project.Id);

        await repository.CreateAsync(session, cancellationToken);
        await ExecuteNonQueryAsync(
            connection,
            """
            INSERT INTO Captures (
                Id, SessionId, Sequence, CapturedUtc, CaptureMethod, RelativePath,
                ThumbnailPath, Width, Height, ByteSize, MimeType, Hash, SourceAppName)
            VALUES (
                $id, $sessionId, 1, '2026-12-25T10:30:00.0000000+00:00', 'Clipboard',
                'Originals/session/capture.png', 'Thumbnails/session/capture.png',
                1920, 1080, 4096, 'image/png', 'abc123', NULL);
            """,
            cancellationToken,
            ("$id", Guid.NewGuid().ToString("N")),
            ("$sessionId", session.Id.ToString("N")));

        var exception = await Assert.ThrowsAsync<SqliteException>(
            () => repository.DeleteAsync(session.Id, cancellationToken));

        Assert.Contains("FOREIGN KEY", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RejectsEmptyIdentifiers()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var repository = new SessionRepository(connection);

        var getException = await Assert.ThrowsAsync<ArgumentException>(
            () => repository.GetByIdAsync(Guid.Empty, cancellationToken));
        var listException = await Assert.ThrowsAsync<ArgumentException>(
            () => repository.ListByProjectIdAsync(Guid.Empty, cancellationToken));
        var deleteException = await Assert.ThrowsAsync<ArgumentException>(
            () => repository.DeleteAsync(Guid.Empty, cancellationToken));

        Assert.Equal("sessionId", getException.ParamName);
        Assert.Equal("projectId", listException.ParamName);
        Assert.Equal("sessionId", deleteException.ParamName);
    }

    [Fact]
    public async Task RejectsUnknownStateInStoredRow()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var project = await CreateProjectAsync(connection, cancellationToken);
        var repository = new SessionRepository(connection);
        var session = CreateSession(project.Id);

        await repository.CreateAsync(session, cancellationToken);
        await ExecuteNonQueryAsync(
            connection,
            "PRAGMA ignore_check_constraints = ON;",
            cancellationToken);
        await ExecuteNonQueryAsync(
            connection,
            "UPDATE Sessions SET State = 'FutureState' WHERE Id = $id;",
            cancellationToken,
            ("$id", session.Id.ToString("N")));

        var exception = await Assert.ThrowsAsync<InvalidDataException>(
            () => repository.GetByIdAsync(session.Id, cancellationToken));

        Assert.Contains("unknown session state", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RepositoryRequiresAnOpenConnection()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");
        var repository = new SessionRepository(connection);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => repository.GetByIdAsync(Guid.NewGuid(), cancellationToken));

        Assert.Contains("must be open", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static Session CreateSession(
        Guid projectId,
        Guid? id = null,
        string name = "Test session",
        int sortOrder = 0)
    {
        return new Session(
            id ?? Guid.NewGuid(),
            projectId,
            name,
            SessionState.Ready,
            new DateTimeOffset(2026, 12, 25, 10, 30, 0, TimeSpan.Zero),
            endedUtc: null,
            sortOrder);
    }

    private static async Task<Project> CreateProjectAsync(
        SqliteConnection connection,
        CancellationToken cancellationToken)
    {
        var projectRootPath = Path.Combine(Path.GetTempPath(), $"ShotBinder-Project-{Guid.NewGuid():N}");
        var project = new Project(
            Guid.NewGuid(),
            "Session repository project",
            new DateTimeOffset(2026, 12, 25, 9, 0, 0, TimeSpan.Zero),
            projectRootPath,
            schemaVersion: 1);
        var projectRepository = new ProjectRepository(connection, projectRootPath);
        await projectRepository.CreateAsync(project, cancellationToken).ConfigureAwait(false);
        return project;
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
}

using Microsoft.Data.Sqlite;
using ShotBinder.Infrastructure.Storage;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class ProjectDatabaseInitializerTests
{
    [Fact]
    public async Task CreatesAllPlannedMetadataTablesAndKeepsRootPathOutOfProjectRow()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateOpenConnectionAsync(cancellationToken);

        await ProjectDatabaseInitializer.InitializeAsync(connection, cancellationToken);

        var tableNames = await ReadColumnAsync(
            connection,
            "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name;",
            cancellationToken);

        Assert.Equal(
            new[]
            {
                "Captures",
                "Comparisons",
                "DerivedAssets",
                "ExportRecords",
                "Projects",
                "Sessions",
            },
            tableNames);

        var projectColumns = await ReadColumnAsync(
            connection,
            "PRAGMA table_info(Projects);",
            cancellationToken,
            columnIndex: 1);

        Assert.Equal(
            new[]
            {
                "Id",
                "Name",
                "CreatedUtc",
                "SchemaVersion",
            },
            projectColumns);
        Assert.DoesNotContain("RootPath", projectColumns);

        var foreignKeysEnabled = await ExecuteScalarAsync(
            connection,
            "PRAGMA foreign_keys;",
            cancellationToken);

        Assert.Equal(1L, Convert.ToInt64(foreignKeysEnabled, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task InitializationIsIdempotent()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateOpenConnectionAsync(cancellationToken);

        await ProjectDatabaseInitializer.InitializeAsync(connection, cancellationToken);
        await ProjectDatabaseInitializer.InitializeAsync(connection, cancellationToken);

        var tableCount = await ExecuteScalarAsync(
            connection,
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%';",
            cancellationToken);

        Assert.Equal(6L, Convert.ToInt64(tableCount, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task EnforcesRelationshipsAndCaptureSequenceUniquenessWithoutCascadingDeletes()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateOpenConnectionAsync(cancellationToken);
        await ProjectDatabaseInitializer.InitializeAsync(connection, cancellationToken);

        var projectId = Guid.NewGuid().ToString("N");
        var sessionId = Guid.NewGuid().ToString("N");
        var captureId = Guid.NewGuid().ToString("N");
        var createdUtc = "2026-12-25T10:30:00.0000000+00:00";

        await ExecuteNonQueryAsync(
            connection,
            $"""
            INSERT INTO Projects (Id, Name, CreatedUtc, SchemaVersion)
            VALUES ('{projectId}', 'Project', '{createdUtc}', 1);
            """,
            cancellationToken);

        await ExecuteNonQueryAsync(
            connection,
            $"""
            INSERT INTO Sessions (Id, ProjectId, Name, State, StartedUtc, EndedUtc, SortOrder)
            VALUES ('{sessionId}', '{projectId}', 'Session', 'Ready', '{createdUtc}', NULL, 0);
            """,
            cancellationToken);

        await InsertCaptureAsync(connection, captureId, sessionId, sequence: 1, cancellationToken);

        var duplicateSequenceException = await Assert.ThrowsAsync<SqliteException>(
            () => InsertCaptureAsync(
                connection,
                Guid.NewGuid().ToString("N"),
                sessionId,
                sequence: 1,
                cancellationToken));

        Assert.Contains("UNIQUE", duplicateSequenceException.Message, StringComparison.OrdinalIgnoreCase);

        var missingSessionException = await Assert.ThrowsAsync<SqliteException>(
            () => InsertCaptureAsync(
                connection,
                Guid.NewGuid().ToString("N"),
                Guid.NewGuid().ToString("N"),
                sequence: 2,
                cancellationToken));

        Assert.Contains("FOREIGN KEY", missingSessionException.Message, StringComparison.OrdinalIgnoreCase);

        var deleteSessionException = await Assert.ThrowsAsync<SqliteException>(
            () => ExecuteNonQueryAsync(
                connection,
                $"DELETE FROM Sessions WHERE Id = '{sessionId}';",
                cancellationToken));

        Assert.Contains("FOREIGN KEY", deleteSessionException.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RequiresAnOpenConnection()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => ProjectDatabaseInitializer.InitializeAsync(connection, cancellationToken));

        Assert.Contains("must be open", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<SqliteConnection> CreateOpenConnectionAsync(
        CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        return connection;
    }

    private static async Task<List<string>> ReadColumnAsync(
        SqliteConnection connection,
        string commandText,
        CancellationToken cancellationToken,
        int columnIndex = 0)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = commandText;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var values = new List<string>();

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            values.Add(reader.GetString(columnIndex));
        }

        return values;
    }

    private static async Task<object?> ExecuteScalarAsync(
        SqliteConnection connection,
        string commandText,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = commandText;

        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task ExecuteNonQueryAsync(
        SqliteConnection connection,
        string commandText,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = commandText;
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static Task InsertCaptureAsync(
        SqliteConnection connection,
        string captureId,
        string sessionId,
        int sequence,
        CancellationToken cancellationToken)
    {
        var createdUtc = "2026-12-25T10:30:00.0000000+00:00";
        var commandText = $"""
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
                SourceAppName)
            VALUES (
                '{captureId}',
                '{sessionId}',
                {sequence},
                '{createdUtc}',
                'Clipboard',
                'Originals/{sessionId}/{captureId}.png',
                'Thumbnails/{sessionId}/{captureId}.png',
                1920,
                1080,
                4096,
                'image/png',
                '{Guid.NewGuid():N}',
                NULL);
            """;

        return ExecuteNonQueryAsync(connection, commandText, cancellationToken);
    }
}

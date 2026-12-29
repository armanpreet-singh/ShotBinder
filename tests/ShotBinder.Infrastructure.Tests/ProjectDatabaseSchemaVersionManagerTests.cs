using Microsoft.Data.Sqlite;
using ShotBinder.Infrastructure.Storage;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class ProjectDatabaseSchemaVersionManagerTests
{
    [Fact]
    public async Task RecordsInitialSchemaVersionAfterBaselineSchemaCreation()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateOpenConnectionAsync(cancellationToken);

        await ProjectDatabaseInitializer.InitializeAsync(connection, cancellationToken);

        Assert.Equal(
            0,
            await ProjectDatabaseSchemaVersionManager.GetVersionAsync(connection, cancellationToken));

        var version = await ProjectDatabaseSchemaVersionManager.EnsureCurrentVersionAsync(
            connection,
            cancellationToken);

        Assert.Equal(ProjectDatabaseSchemaVersionManager.CurrentVersion, version);
        Assert.Equal(
            ProjectDatabaseSchemaVersionManager.CurrentVersion,
            await ProjectDatabaseSchemaVersionManager.GetVersionAsync(connection, cancellationToken));
    }

    [Fact]
    public async Task VersionInitializationIsIdempotent()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateOpenConnectionAsync(cancellationToken);
        await ProjectDatabaseInitializer.InitializeAsync(connection, cancellationToken);

        var firstVersion = await ProjectDatabaseSchemaVersionManager.EnsureCurrentVersionAsync(
            connection,
            cancellationToken);
        var secondVersion = await ProjectDatabaseSchemaVersionManager.EnsureCurrentVersionAsync(
            connection,
            cancellationToken);

        Assert.Equal(ProjectDatabaseSchemaVersionManager.CurrentVersion, firstVersion);
        Assert.Equal(firstVersion, secondVersion);
    }

    [Fact]
    public async Task DoesNotVersionAnUninitializedDatabase()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateOpenConnectionAsync(cancellationToken);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => ProjectDatabaseSchemaVersionManager.EnsureCurrentVersionAsync(
                connection,
                cancellationToken));

        Assert.Contains("Projects", exception.Message, StringComparison.Ordinal);
        Assert.Equal(
            0,
            await ProjectDatabaseSchemaVersionManager.GetVersionAsync(connection, cancellationToken));
    }

    [Fact]
    public async Task DoesNotVersionAnIncompleteInitialSchema()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateOpenConnectionAsync(cancellationToken);
        await ProjectDatabaseInitializer.InitializeAsync(connection, cancellationToken);
        await ExecuteNonQueryAsync(connection, "DROP TABLE ExportRecords;", cancellationToken);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => ProjectDatabaseSchemaVersionManager.EnsureCurrentVersionAsync(
                connection,
                cancellationToken));

        Assert.Contains("ExportRecords", exception.Message, StringComparison.Ordinal);
        Assert.Equal(
            0,
            await ProjectDatabaseSchemaVersionManager.GetVersionAsync(connection, cancellationToken));
    }

    [Fact]
    public async Task DoesNotVersionAnIncompatibleBaselineTableLayout()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateOpenConnectionAsync(cancellationToken);
        await ProjectDatabaseInitializer.InitializeAsync(connection, cancellationToken);
        await ExecuteNonQueryAsync(connection, "ALTER TABLE ExportRecords RENAME TO LegacyExportRecords;", cancellationToken);
        await ExecuteNonQueryAsync(
            connection,
            "CREATE TABLE ExportRecords (Id TEXT NOT NULL PRIMARY KEY);",
            cancellationToken);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => ProjectDatabaseSchemaVersionManager.EnsureCurrentVersionAsync(
                connection,
                cancellationToken));

        Assert.Contains("ExportRecords", exception.Message, StringComparison.Ordinal);
        Assert.Contains("column layout", exception.Message, StringComparison.Ordinal);
        Assert.Equal(
            0,
            await ProjectDatabaseSchemaVersionManager.GetVersionAsync(connection, cancellationToken));
    }

    [Fact]
    public async Task MigratesVersionOneDatabaseAndPreservesExistingCaptureMetadata()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateOpenConnectionAsync(cancellationToken);
        await ProjectDatabaseInitializer.InitializeAsync(connection, cancellationToken);
        await ExecuteNonQueryAsync(
            connection,
            """
            INSERT INTO Projects (Id, Name, CreatedUtc, SchemaVersion)
            VALUES ('10000000000000000000000000000001', 'Migration project',
                '2026-12-28T00:00:00.0000000+00:00', 1);
            INSERT INTO Sessions (Id, ProjectId, Name, State, StartedUtc, EndedUtc, SortOrder)
            VALUES ('20000000000000000000000000000001', '10000000000000000000000000000001',
                'Migration session', 'Ready', '2026-12-28T00:00:00.0000000+00:00', NULL, 0);
            INSERT INTO Captures (
                Id, SessionId, Sequence, CapturedUtc, CaptureMethod, RelativePath,
                ThumbnailPath, Width, Height, ByteSize, MimeType, Hash, SourceAppName)
            VALUES ('30000000000000000000000000000001', '20000000000000000000000000000001',
                1, '2026-12-28T00:00:00.0000000+00:00', 'Clipboard',
                'Originals/20000000000000000000000000000001/30000000000000000000000000000001.png',
                'Thumbnails/20000000000000000000000000000001/30000000000000000000000000000001.png',
                1920, 1080, 4096, 'image/png', 'sha256:unchanged', 'Snipping Tool');
            PRAGMA user_version = 1;
            """,
            cancellationToken);

        var version = await ProjectDatabaseSchemaVersionManager.EnsureCurrentVersionAsync(
            connection,
            cancellationToken);

        Assert.Equal(ProjectDatabaseSchemaVersionManager.CurrentVersion, version);
        Assert.Equal(
            ProjectDatabaseSchemaVersionManager.CurrentVersion,
            await ProjectDatabaseSchemaVersionManager.GetVersionAsync(connection, cancellationToken));

        await using (var trashTableCommand = connection.CreateCommand())
        {
            trashTableCommand.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'CaptureTrash';";
            Assert.Equal(1L, await trashTableCommand.ExecuteScalarAsync(cancellationToken));
        }

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT DisplayName, Hash, RelativePath, ThumbnailPath
            FROM Captures
            WHERE Id = '30000000000000000000000000000001';
            """;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        Assert.True(await reader.ReadAsync(cancellationToken));
        Assert.True(reader.IsDBNull(0));
        Assert.Equal("sha256:unchanged", reader.GetString(1));
        Assert.Contains("/30000000000000000000000000000001.png", reader.GetString(2), StringComparison.Ordinal);
        Assert.Contains("/30000000000000000000000000000001.png", reader.GetString(3), StringComparison.Ordinal);
    }

    [Fact]
    public async Task RejectsDatabaseCreatedByANewerApplicationVersionWithoutChangingIt()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateOpenConnectionAsync(cancellationToken);
        await ExecuteNonQueryAsync(
            connection,
            $"PRAGMA user_version = {ProjectDatabaseSchemaVersionManager.CurrentVersion + 1};",
            cancellationToken);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => ProjectDatabaseSchemaVersionManager.EnsureCurrentVersionAsync(
                connection,
                cancellationToken));

        Assert.Contains("newer than the supported version", exception.Message, StringComparison.Ordinal);
        Assert.Equal(
            ProjectDatabaseSchemaVersionManager.CurrentVersion + 1,
            await ProjectDatabaseSchemaVersionManager.GetVersionAsync(connection, cancellationToken));
    }

    [Fact]
    public async Task RequiresAnOpenConnection()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => ProjectDatabaseSchemaVersionManager.EnsureCurrentVersionAsync(
                connection,
                cancellationToken));

        Assert.Contains("must be open", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<SqliteConnection> CreateOpenConnectionAsync(
        CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        return connection;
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
}

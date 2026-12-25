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
    public async Task RejectsDatabaseCreatedByANewerApplicationVersionWithoutChangingIt()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateOpenConnectionAsync(cancellationToken);
        await ExecuteNonQueryAsync(connection, "PRAGMA user_version = 2;", cancellationToken);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => ProjectDatabaseSchemaVersionManager.EnsureCurrentVersionAsync(
                connection,
                cancellationToken));

        Assert.Contains("newer than the supported version", exception.Message, StringComparison.Ordinal);
        Assert.Equal(2, await ProjectDatabaseSchemaVersionManager.GetVersionAsync(connection, cancellationToken));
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

using System.Data;
using System.Globalization;
using Microsoft.Data.Sqlite;

namespace ShotBinder.Infrastructure.Storage;

/// <summary>
/// Reads and records the SQLite DDL schema version for a project database.
/// </summary>
/// <remarks>
/// This version is stored in SQLite's native <c>PRAGMA user_version</c> and is separate from
/// the project metadata <c>Projects.SchemaVersion</c> and the descriptor's <c>schemaVersion</c>.
/// </remarks>
public static class ProjectDatabaseSchemaVersionManager
{
    /// <summary>
    /// Gets the current SQLite DDL schema version supported by this application.
    /// </summary>
    public const int CurrentVersion = 1;

    private static readonly string[] InitialSchemaTables =
    [
        "Projects",
        "Sessions",
        "Captures",
        "DerivedAssets",
        "Comparisons",
        "ExportRecords",
    ];

    /// <summary>
    /// Reads the SQLite DDL schema version recorded in <c>PRAGMA user_version</c>.
    /// </summary>
    /// <param name="connection">An open connection to the project database.</param>
    /// <param name="cancellationToken">Token used to cancel the read operation.</param>
    /// <returns>The recorded SQLite schema version. A new, unversioned database reports zero.</returns>
    public static async Task<int> GetVersionAsync(
        SqliteConnection connection,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connection);
        EnsureConnectionIsOpen(connection);

        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version;";

        var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return Convert.ToInt32(result, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Records the initial schema version after the P2-08 baseline schema has been created.
    /// </summary>
    /// <param name="connection">An open connection to the project database.</param>
    /// <param name="cancellationToken">Token used to cancel the version update.</param>
    /// <returns>The current SQLite schema version.</returns>
    /// <remarks>
    /// Version zero is the unversioned P2-08 baseline. This method verifies that all six
    /// baseline tables exist before recording version one. The version stamp is committed
    /// transactionally. Databases with a version newer than this application supports are
    /// rejected rather than downgraded. Future schema changes add explicit version migrations.
    /// </remarks>
    public static async Task<int> EnsureCurrentVersionAsync(
        SqliteConnection connection,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connection);
        EnsureConnectionIsOpen(connection);

        var recordedVersion = await GetVersionAsync(connection, cancellationToken).ConfigureAwait(false);

        if (recordedVersion > CurrentVersion)
        {
            throw CreateNewerSchemaException(recordedVersion);
        }

        if (recordedVersion == CurrentVersion)
        {
            return CurrentVersion;
        }

        if (recordedVersion != 0)
        {
            throw new InvalidOperationException(
                $"No SQLite schema migration is available from version {recordedVersion} to version {CurrentVersion}.");
        }

        await using var transaction = connection.BeginTransaction();

        var versionInsideTransaction = await ReadVersionAsync(
                connection,
                transaction,
                cancellationToken)
            .ConfigureAwait(false);

        if (versionInsideTransaction > CurrentVersion)
        {
            throw CreateNewerSchemaException(versionInsideTransaction);
        }

        if (versionInsideTransaction == CurrentVersion)
        {
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return CurrentVersion;
        }

        if (versionInsideTransaction != 0)
        {
            throw new InvalidOperationException(
                $"No SQLite schema migration is available from version {versionInsideTransaction} to version {CurrentVersion}.");
        }

        await EnsureInitialSchemaExistsAsync(connection, transaction, cancellationToken).ConfigureAwait(false);

        await using (var versionCommand = connection.CreateCommand())
        {
            versionCommand.Transaction = transaction;
            versionCommand.CommandText = $"PRAGMA user_version = {CurrentVersion};";
            await versionCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return CurrentVersion;
    }

    private static async Task<int> ReadVersionAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "PRAGMA user_version;";

        var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return Convert.ToInt32(result, CultureInfo.InvariantCulture);
    }

    private static async Task EnsureInitialSchemaExistsAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        CancellationToken cancellationToken)
    {
        foreach (var tableName in InitialSchemaTables)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText =
                "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $tableName;";
            command.Parameters.AddWithValue("$tableName", tableName);

            var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            var tableCount = Convert.ToInt32(result, CultureInfo.InvariantCulture);

            if (tableCount != 1)
            {
                throw new InvalidOperationException(
                    $"The initial project database schema is incomplete. The required '{tableName}' table is missing. " +
                    "Run ProjectDatabaseInitializer.InitializeAsync before recording the schema version.");
            }
        }
    }

    private static InvalidOperationException CreateNewerSchemaException(int recordedVersion)
    {
        return new InvalidOperationException(
            $"The project database schema version ({recordedVersion}) is newer than the supported version " +
            $"({CurrentVersion}). Update ShotBinder before opening this project.");
    }

    private static void EnsureConnectionIsOpen(SqliteConnection connection)
    {
        if (connection.State != ConnectionState.Open)
        {
            throw new InvalidOperationException(
                "The project database connection must be open before reading or updating its schema version.");
        }
    }
}

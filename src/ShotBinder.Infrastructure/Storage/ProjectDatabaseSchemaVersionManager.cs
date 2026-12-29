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
    public const int CurrentVersion = 3;

    private static readonly IReadOnlyDictionary<string, string[]> InitialSchemaColumns =
        new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Projects"] = ["Id", "Name", "CreatedUtc", "SchemaVersion"],
            ["Sessions"] = ["Id", "ProjectId", "Name", "State", "StartedUtc", "EndedUtc", "SortOrder"],
            ["Captures"] =
            [
                "Id",
                "SessionId",
                "Sequence",
                "CapturedUtc",
                "CaptureMethod",
                "RelativePath",
                "ThumbnailPath",
                "Width",
                "Height",
                "ByteSize",
                "MimeType",
                "Hash",
                "SourceAppName",
            ],
            ["DerivedAssets"] =
            [
                "Id",
                "CaptureId",
                "Kind",
                "Format",
                "RelativePath",
                "Width",
                "Height",
                "ByteSize",
                "CreatedUtc",
                "SettingsJson",
            ],
            ["Comparisons"] =
            [
                "Id",
                "Name",
                "CaptureAId",
                "CaptureBId",
                "Mode",
                "Opacity",
                "RelativeOutputPath",
                "CreatedUtc",
            ],
            ["ExportRecords"] = ["Id", "Type", "RelativePath", "Status", "SettingsJson", "CreatedUtc"],
        };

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
    /// Applies the sequential SQLite schema migrations required by the current application.
    /// </summary>
    /// <param name="connection">An open connection to the project database.</param>
    /// <param name="cancellationToken">Token used to cancel the version update.</param>
    /// <returns>The current SQLite schema version.</returns>
    /// <remarks>
    /// Version zero is the original P2-08 baseline. The manager verifies all baseline columns,
    /// records version one transactionally, then applies each additive migration in its own
    /// transaction. A failed migration leaves the prior version available for a safe retry.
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

        if (recordedVersion < 0)
        {
            throw new InvalidOperationException($"The project database schema version ({recordedVersion}) is invalid.");
        }

        if (recordedVersion == 0)
        {
            recordedVersion = await RecordVersionOneAsync(connection, cancellationToken).ConfigureAwait(false);
        }

        while (recordedVersion < CurrentVersion)
        {
            recordedVersion = recordedVersion switch
            {
                1 => await MigrateVersionOneToTwoAsync(connection, cancellationToken).ConfigureAwait(false),
                2 => await MigrateVersionTwoToThreeAsync(connection, cancellationToken).ConfigureAwait(false),
                _ => throw new InvalidOperationException(
                    $"No SQLite schema migration is available from version {recordedVersion} to version {CurrentVersion}."),
            };
        }

        return recordedVersion;
    }

    private static async Task<int> RecordVersionOneAsync(
        SqliteConnection connection,
        CancellationToken cancellationToken)
    {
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

        if (versionInsideTransaction >= 1)
        {
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return versionInsideTransaction;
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
            versionCommand.CommandText = "PRAGMA user_version = 1;";
            await versionCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return 1;
    }

    private static async Task<int> MigrateVersionOneToTwoAsync(
        SqliteConnection connection,
        CancellationToken cancellationToken)
    {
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

        if (versionInsideTransaction != 1)
        {
            throw new InvalidOperationException(
                $"No SQLite schema migration is available from version {versionInsideTransaction} to version {CurrentVersion}.");
        }

        await EnsureInitialSchemaExistsAsync(connection, transaction, cancellationToken).ConfigureAwait(false);

        await using (var migrationCommand = connection.CreateCommand())
        {
            migrationCommand.Transaction = transaction;
            migrationCommand.CommandText = """
                ALTER TABLE Captures
                ADD COLUMN DisplayName TEXT NULL
                    CHECK (DisplayName IS NULL OR length(trim(DisplayName)) > 0);
                """;
            await migrationCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await using (var versionCommand = connection.CreateCommand())
        {
            versionCommand.Transaction = transaction;
            versionCommand.CommandText = "PRAGMA user_version = 2;";
            await versionCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return 2;
    }

    private static async Task<int> MigrateVersionTwoToThreeAsync(
        SqliteConnection connection,
        CancellationToken cancellationToken)
    {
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

        if (versionInsideTransaction != 2)
        {
            throw new InvalidOperationException(
                $"No SQLite schema migration is available from version {versionInsideTransaction} to version {CurrentVersion}.");
        }

        await using (var migrationCommand = connection.CreateCommand())
        {
            migrationCommand.Transaction = transaction;
            migrationCommand.CommandText = """
                CREATE TABLE CaptureTrash (
                    CaptureId TEXT NOT NULL PRIMARY KEY,
                    OperationId TEXT NOT NULL,
                    SessionId TEXT NOT NULL,
                    Sequence INTEGER NOT NULL CHECK (Sequence > 0),
                    CapturedUtc TEXT NOT NULL,
                    CaptureMethod TEXT NOT NULL CHECK (length(trim(CaptureMethod)) > 0),
                    RelativePath TEXT NOT NULL CHECK (length(trim(RelativePath)) > 0),
                    ThumbnailPath TEXT NOT NULL CHECK (length(trim(ThumbnailPath)) > 0),
                    TrashRelativeDirectory TEXT NOT NULL CHECK (length(trim(TrashRelativeDirectory)) > 0),
                    Width INTEGER NOT NULL CHECK (Width > 0),
                    Height INTEGER NOT NULL CHECK (Height > 0),
                    ByteSize INTEGER NOT NULL CHECK (ByteSize > 0),
                    MimeType TEXT NOT NULL CHECK (length(trim(MimeType)) > 0),
                    Hash TEXT NOT NULL CHECK (length(trim(Hash)) > 0),
                    SourceAppName TEXT NULL,
                    DisplayName TEXT NULL CHECK (DisplayName IS NULL OR length(trim(DisplayName)) > 0),
                    DeletedUtc TEXT NOT NULL,
                    FOREIGN KEY (SessionId) REFERENCES Sessions (Id) ON DELETE RESTRICT
                );

                CREATE INDEX IX_CaptureTrash_DeletedUtc
                    ON CaptureTrash (DeletedUtc);

                CREATE INDEX IX_CaptureTrash_SessionId
                    ON CaptureTrash (SessionId);
                """;
            await migrationCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await using (var versionCommand = connection.CreateCommand())
        {
            versionCommand.Transaction = transaction;
            versionCommand.CommandText = "PRAGMA user_version = 3;";
            await versionCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return 3;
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
        foreach (var table in InitialSchemaColumns)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = $"PRAGMA table_info(\"{table.Key}\");";

            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            var actualColumns = new List<string>();

            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                actualColumns.Add(reader.GetString(1));
            }

            if (!actualColumns.SequenceEqual(table.Value, StringComparer.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"The initial project database schema is incomplete or incompatible. " +
                    $"The '{table.Key}' table does not match the expected P2-08 column layout. " +
                    "Run ProjectDatabaseInitializer.InitializeAsync on a new project database before recording the schema version.");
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

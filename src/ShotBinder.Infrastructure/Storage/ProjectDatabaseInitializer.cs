using System.Data;
using System.Globalization;
using Microsoft.Data.Sqlite;

namespace ShotBinder.Infrastructure.Storage;

/// <summary>
/// Creates the initial relational schema for a ShotBinder project database.
/// </summary>
public static class ProjectDatabaseInitializer
{
    private const string InitialSchemaSql = """
        CREATE TABLE IF NOT EXISTS Projects (
            Id TEXT NOT NULL PRIMARY KEY,
            Name TEXT NOT NULL CHECK (length(trim(Name)) > 0),
            CreatedUtc TEXT NOT NULL,
            SchemaVersion INTEGER NOT NULL CHECK (SchemaVersion > 0)
        );

        CREATE TABLE IF NOT EXISTS Sessions (
            Id TEXT NOT NULL PRIMARY KEY,
            ProjectId TEXT NOT NULL,
            Name TEXT NOT NULL CHECK (length(trim(Name)) > 0),
            State TEXT NOT NULL CHECK (State IN ('Ready', 'Capturing', 'Paused', 'Completed')),
            StartedUtc TEXT NOT NULL,
            EndedUtc TEXT NULL,
            SortOrder INTEGER NOT NULL CHECK (SortOrder >= 0),
            FOREIGN KEY (ProjectId) REFERENCES Projects (Id) ON DELETE RESTRICT
        );

        CREATE TABLE IF NOT EXISTS Captures (
            Id TEXT NOT NULL PRIMARY KEY,
            SessionId TEXT NOT NULL,
            Sequence INTEGER NOT NULL CHECK (Sequence > 0),
            CapturedUtc TEXT NOT NULL,
            CaptureMethod TEXT NOT NULL CHECK (length(trim(CaptureMethod)) > 0),
            RelativePath TEXT NOT NULL CHECK (length(trim(RelativePath)) > 0),
            ThumbnailPath TEXT NOT NULL CHECK (length(trim(ThumbnailPath)) > 0),
            Width INTEGER NOT NULL CHECK (Width > 0),
            Height INTEGER NOT NULL CHECK (Height > 0),
            ByteSize INTEGER NOT NULL CHECK (ByteSize > 0),
            MimeType TEXT NOT NULL CHECK (length(trim(MimeType)) > 0),
            Hash TEXT NOT NULL CHECK (length(trim(Hash)) > 0),
            SourceAppName TEXT NULL,
            FOREIGN KEY (SessionId) REFERENCES Sessions (Id) ON DELETE RESTRICT,
            UNIQUE (SessionId, Sequence)
        );

        CREATE TABLE IF NOT EXISTS DerivedAssets (
            Id TEXT NOT NULL PRIMARY KEY,
            CaptureId TEXT NOT NULL,
            Kind TEXT NOT NULL CHECK (length(trim(Kind)) > 0),
            Format TEXT NOT NULL CHECK (length(trim(Format)) > 0),
            RelativePath TEXT NOT NULL CHECK (length(trim(RelativePath)) > 0),
            Width INTEGER NOT NULL CHECK (Width > 0),
            Height INTEGER NOT NULL CHECK (Height > 0),
            ByteSize INTEGER NOT NULL CHECK (ByteSize > 0),
            CreatedUtc TEXT NOT NULL,
            SettingsJson TEXT NOT NULL,
            FOREIGN KEY (CaptureId) REFERENCES Captures (Id) ON DELETE RESTRICT
        );

        CREATE TABLE IF NOT EXISTS Comparisons (
            Id TEXT NOT NULL PRIMARY KEY,
            Name TEXT NOT NULL CHECK (length(trim(Name)) > 0),
            CaptureAId TEXT NOT NULL,
            CaptureBId TEXT NOT NULL,
            Mode TEXT NOT NULL CHECK (length(trim(Mode)) > 0),
            Opacity REAL NOT NULL,
            RelativeOutputPath TEXT NULL,
            CreatedUtc TEXT NOT NULL,
            FOREIGN KEY (CaptureAId) REFERENCES Captures (Id) ON DELETE RESTRICT,
            FOREIGN KEY (CaptureBId) REFERENCES Captures (Id) ON DELETE RESTRICT
        );

        CREATE TABLE IF NOT EXISTS ExportRecords (
            Id TEXT NOT NULL PRIMARY KEY,
            Type TEXT NOT NULL CHECK (length(trim(Type)) > 0),
            RelativePath TEXT NOT NULL CHECK (length(trim(RelativePath)) > 0),
            Status TEXT NOT NULL CHECK (length(trim(Status)) > 0),
            SettingsJson TEXT NOT NULL,
            CreatedUtc TEXT NOT NULL
        );

        CREATE INDEX IF NOT EXISTS IX_Sessions_ProjectId_SortOrder
            ON Sessions (ProjectId, SortOrder);

        CREATE INDEX IF NOT EXISTS IX_DerivedAssets_CaptureId
            ON DerivedAssets (CaptureId);

        CREATE INDEX IF NOT EXISTS IX_Comparisons_CaptureAId
            ON Comparisons (CaptureAId);

        CREATE INDEX IF NOT EXISTS IX_Comparisons_CaptureBId
            ON Comparisons (CaptureBId);

        CREATE INDEX IF NOT EXISTS IX_ExportRecords_CreatedUtc
            ON ExportRecords (CreatedUtc);
        """;

    /// <summary>
    /// Creates the initial project tables and indexes if they do not already exist.
    /// </summary>
    /// <param name="connection">An open connection to the project's SQLite database.</param>
    /// <param name="cancellationToken">Token used to cancel schema creation.</param>
    /// <remarks>
    /// Foreign-key enforcement is enabled on the supplied connection. The DDL is applied in
    /// one transaction. Call ProjectDatabaseSchemaVersionManager.EnsureCurrentVersionAsync after
    /// creating the baseline schema to record the SQLite DDL version. This method does not
    /// create the project directory or database file.
    /// </remarks>
    public static async Task InitializeAsync(
        SqliteConnection connection,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connection);

        if (connection.State != ConnectionState.Open)
        {
            throw new InvalidOperationException(
                "The project database connection must be open before initializing its schema.");
        }

        await using (var foreignKeysCommand = connection.CreateCommand())
        {
            foreignKeysCommand.CommandText = "PRAGMA foreign_keys = ON;";
            await foreignKeysCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

            foreignKeysCommand.CommandText = "PRAGMA foreign_keys;";
            var foreignKeysEnabled = Convert.ToInt32(
                await foreignKeysCommand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false),
                CultureInfo.InvariantCulture);

            if (foreignKeysEnabled != 1)
            {
                throw new InvalidOperationException(
                    "SQLite foreign-key enforcement could not be enabled for the project database connection.");
            }
        }

        await using var transaction = connection.BeginTransaction();
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = InitialSchemaSql;

        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }
}

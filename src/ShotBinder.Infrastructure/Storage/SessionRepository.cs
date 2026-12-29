using System.Data;
using System.Globalization;
using Microsoft.Data.Sqlite;
using ShotBinder.Core.Sessions;

namespace ShotBinder.Infrastructure.Storage;

/// <summary>
/// Persists capture session metadata in the Sessions table of a project's SQLite database.
/// </summary>
/// <remarks>
/// The repository uses but does not own or dispose the supplied SQLite connection.
/// Session ordering is project-scoped and reads are returned by SortOrder, then StartedUtc,
/// then stable session ID for deterministic ordering.
/// </remarks>
public sealed class SessionRepository
{
    private readonly SqliteConnection _connection;

    /// <summary>
    /// Creates a session repository over a caller-owned project database connection.
    /// </summary>
    /// <param name="connection">The caller-owned SQLite connection.</param>
    public SessionRepository(SqliteConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        _connection = connection;
    }

    /// <summary>
    /// Inserts a session without replacing an existing row.
    /// </summary>
    /// <param name="session">Session metadata to persist.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public Task CreateAsync(Session session, CancellationToken cancellationToken = default)
    {
        return CreateAsync(session, transaction: null, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Inserts a session without replacing an existing row, optionally inside a caller-owned transaction.
    /// </summary>
    /// <param name="session">Session metadata to persist.</param>
    /// <param name="transaction">Optional transaction created by this repository's connection.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task CreateAsync(
        Session session,
        SqliteTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        EnsureConnectionIsOpen();

        await using var command = _connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO Sessions (
                Id,
                ProjectId,
                Name,
                State,
                StartedUtc,
                EndedUtc,
                SortOrder)
            VALUES (
                $id,
                $projectId,
                $name,
                $state,
                $startedUtc,
                $endedUtc,
                $sortOrder);
            """;
        AddSessionParameters(command, session);

        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds a session by its stable identifier.
    /// </summary>
    /// <param name="sessionId">Session identifier to find.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The session, or <see langword="null"/> when no row matches.</returns>
    public Task<Session?> GetByIdAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        return GetByIdAsync(sessionId, transaction: null, cancellationToken);
    }

    /// <summary>
    /// Finds a session by its stable identifier, optionally inside a caller-owned transaction.
    /// </summary>
    /// <param name="sessionId">Session identifier to find.</param>
    /// <param name="transaction">Optional transaction created by this repository's connection.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The session, or <see langword="null"/> when no row matches.</returns>
    public async Task<Session?> GetByIdAsync(
        Guid sessionId,
        SqliteTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        EnsureIdentifierIsValid(sessionId, nameof(sessionId));
        EnsureConnectionIsOpen();

        await using var command = _connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT Id, ProjectId, Name, State, StartedUtc, EndedUtc, SortOrder
            FROM Sessions
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$id", sessionId.ToString("N"));

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        return ReadSession(reader);
    }

    /// <summary>
    /// Lists the sessions belonging to one project in deterministic display order.
    /// </summary>
    /// <param name="projectId">Owning project identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>Sessions ordered by SortOrder, StartedUtc, and stable session ID.</returns>
    public Task<IReadOnlyList<Session>> ListByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return ListByProjectIdAsync(projectId, transaction: null, cancellationToken);
    }

    /// <summary>
    /// Lists sessions belonging to one project, optionally inside a caller-owned transaction.
    /// </summary>
    /// <param name="projectId">Owning project identifier.</param>
    /// <param name="transaction">Optional transaction created by this repository's connection.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>Sessions ordered by SortOrder, StartedUtc, and stable session ID.</returns>
    public async Task<IReadOnlyList<Session>> ListByProjectIdAsync(
        Guid projectId,
        SqliteTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        EnsureIdentifierIsValid(projectId, nameof(projectId));
        EnsureConnectionIsOpen();

        await using var command = _connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT Id, ProjectId, Name, State, StartedUtc, EndedUtc, SortOrder
            FROM Sessions
            WHERE ProjectId = $projectId
            ORDER BY SortOrder ASC, StartedUtc ASC, Id ASC;
            """;
        command.Parameters.AddWithValue("$projectId", projectId.ToString("N"));

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var sessions = new List<Session>();

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            sessions.Add(ReadSession(reader));
        }

        return sessions;
    }

    /// <summary>
    /// Updates all persisted metadata for an existing session.
    /// </summary>
    /// <param name="session">Updated session metadata.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns><see langword="true"/> when a row was updated; otherwise, <see langword="false"/>.</returns>
    public Task<bool> UpdateAsync(Session session, CancellationToken cancellationToken = default)
    {
        return UpdateAsync(session, transaction: null, cancellationToken);
    }

    /// <summary>
    /// Updates all persisted metadata for an existing session, optionally inside a caller-owned transaction.
    /// </summary>
    /// <param name="session">Updated session metadata.</param>
    /// <param name="transaction">Optional transaction created by this repository's connection.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns><see langword="true"/> when a row was updated; otherwise, <see langword="false"/>.</returns>
    public async Task<bool> UpdateAsync(
        Session session,
        SqliteTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        EnsureConnectionIsOpen();

        await using var command = _connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE Sessions
            SET ProjectId = $projectId,
                Name = $name,
                State = $state,
                StartedUtc = $startedUtc,
                EndedUtc = $endedUtc,
                SortOrder = $sortOrder
            WHERE Id = $id;
            """;
        AddSessionParameters(command, session);

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return affectedRows == 1;
    }

    /// <summary>
    /// Deletes a session. SQLite foreign-key restrictions prevent deletion while captures
    /// still reference the session.
    /// </summary>
    /// <param name="sessionId">Session identifier to delete.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns><see langword="true"/> when a row was deleted; otherwise, <see langword="false"/>.</returns>
    public async Task<bool> DeleteAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        EnsureIdentifierIsValid(sessionId, nameof(sessionId));
        EnsureConnectionIsOpen();

        await using var command = _connection.CreateCommand();
        command.CommandText = "DELETE FROM Sessions WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", sessionId.ToString("N"));

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return affectedRows == 1;
    }

    private void EnsureConnectionIsOpen()
    {
        if (_connection.State != ConnectionState.Open)
        {
            throw new InvalidOperationException(
                "The project database connection must be open before using the session repository.");
        }
    }

    private static void EnsureIdentifierIsValid(Guid identifier, string parameterName)
    {
        if (identifier == Guid.Empty)
        {
            throw new ArgumentException("An identifier cannot be empty.", parameterName);
        }
    }

    private static void AddSessionParameters(SqliteCommand command, Session session)
    {
        command.Parameters.AddWithValue("$id", session.Id.ToString("N"));
        command.Parameters.AddWithValue("$projectId", session.ProjectId.ToString("N"));
        command.Parameters.AddWithValue("$name", session.Name);
        command.Parameters.AddWithValue("$state", session.State.ToString());
        command.Parameters.AddWithValue(
            "$startedUtc",
            session.StartedUtc.ToString("O", CultureInfo.InvariantCulture));

        var endedUtcParameter = command.Parameters.Add("$endedUtc", SqliteType.Text);
        endedUtcParameter.Value = session.EndedUtc is { } endedUtc
            ? endedUtc.ToString("O", CultureInfo.InvariantCulture)
            : DBNull.Value;

        command.Parameters.AddWithValue("$sortOrder", session.SortOrder);
    }

    private static Session ReadSession(SqliteDataReader reader)
    {
        try
        {
            var id = Guid.ParseExact(reader.GetString(0), "N");
            var projectId = Guid.ParseExact(reader.GetString(1), "N");
            var name = reader.GetString(2);
            var stateValue = reader.GetString(3);

            if (!Enum.TryParse<SessionState>(stateValue, ignoreCase: false, out var state)
                || !Enum.IsDefined(state))
            {
                throw new InvalidDataException(
                    "The session database row contains an unknown session state.");
            }

            var startedUtc = DateTimeOffset.Parse(
                reader.GetString(4),
                CultureInfo.InvariantCulture,
                DateTimeStyles.None);
            DateTimeOffset? endedUtc = reader.IsDBNull(5)
                ? null
                : DateTimeOffset.Parse(
                    reader.GetString(5),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None);
            var sortOrder = reader.GetInt32(6);

            return new Session(id, projectId, name, state, startedUtc, endedUtc, sortOrder);
        }
        catch (Exception exception) when (
            exception is ArgumentException
                or FormatException
                or InvalidCastException
                or OverflowException)
        {
            throw new InvalidDataException(
                "The project database contains invalid session metadata.",
                exception);
        }
    }
}

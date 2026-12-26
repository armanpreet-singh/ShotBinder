using Microsoft.Data.Sqlite;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Storage;

namespace ShotBinder.Infrastructure.Projects;

/// <summary>
/// Applies and persists a validated session lifecycle transition.
/// </summary>
/// <remarks>
/// The service validates the selected project against its root descriptor and database row,
/// then reloads the session and performs the state transition and update in one SQLite
/// transaction. It never creates or migrates a project database.
/// </remarks>
public sealed class SessionLifecycleService
{
    private readonly ProjectDescriptorStore _descriptorStore;

    /// <summary>
    /// Creates a session lifecycle service.
    /// </summary>
    /// <param name="descriptorStore">Optional project descriptor store.</param>
    public SessionLifecycleService(ProjectDescriptorStore? descriptorStore = null)
    {
        _descriptorStore = descriptorStore ?? new ProjectDescriptorStore();
    }

    /// <summary>
    /// Transitions a session and persists its new lifecycle metadata.
    /// </summary>
    /// <param name="selectedProject">The project currently displayed by the caller.</param>
    /// <param name="expectedSession">The session snapshot currently displayed by the caller.</param>
    /// <param name="nextState">The requested lifecycle state.</param>
    /// <param name="cancellationToken">Token used to cancel validation and persistence.</param>
    /// <returns>The newly persisted immutable session.</returns>
    public async Task<Session> TransitionAsync(
        Project selectedProject,
        Session expectedSession,
        SessionState nextState,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(selectedProject);
        ArgumentNullException.ThrowIfNull(expectedSession);
        cancellationToken.ThrowIfCancellationRequested();

        if (expectedSession.ProjectId != selectedProject.Id)
        {
            throw new InvalidDataException("The selected session does not belong to the selected project.");
        }

        var projectRootPath = Path.GetFullPath(selectedProject.RootPath);
        if (!Directory.Exists(projectRootPath))
        {
            throw new DirectoryNotFoundException("The selected ShotBinder project folder is unavailable.");
        }

        var descriptorProject = await _descriptorStore.LoadAsync(
                projectRootPath,
                cancellationToken)
            .ConfigureAwait(false);
        EnsureSameProject(
            selectedProject,
            descriptorProject,
            "The project descriptor changed after the project was selected.");

        var databasePath = Path.Combine(projectRootPath, ".shotbinder", "project.db");
        if (!File.Exists(databasePath))
        {
            throw new InvalidDataException("The selected project database is missing.");
        }

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWrite,
            ForeignKeys = true,
            Pooling = false,
        }.ToString();

        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        var databaseVersion = await ProjectDatabaseSchemaVersionManager.GetVersionAsync(
                connection,
                cancellationToken)
            .ConfigureAwait(false);
        if (databaseVersion != ProjectDatabaseSchemaVersionManager.CurrentVersion)
        {
            throw new InvalidDataException(
                $"The project database schema version ({databaseVersion}) is not supported by this version of ShotBinder.");
        }

        var storedProject = await new ProjectRepository(connection, projectRootPath)
            .GetByIdAsync(descriptorProject.Id, cancellationToken)
            .ConfigureAwait(false);
        if (storedProject is null)
        {
            throw new InvalidDataException("The project database does not contain its matching Project record.");
        }

        EnsureSameProject(
            descriptorProject,
            storedProject,
            "The project database metadata does not match the project descriptor.");

        await using var transaction = connection.BeginTransaction();
        var repository = new SessionRepository(connection);
        var currentSession = await repository.GetByIdAsync(
                expectedSession.Id,
                transaction,
                cancellationToken)
            .ConfigureAwait(false);
        if (currentSession is null)
        {
            throw new InvalidDataException("The selected session no longer exists in the project database.");
        }

        EnsureSameSession(
            expectedSession,
            currentSession,
            "The session changed after it was displayed. Reopen the project before trying again.");

        if (nextState == SessionState.Capturing)
        {
            var projectSessions = await repository.ListByProjectIdAsync(
                    descriptorProject.Id,
                    transaction,
                    cancellationToken)
                .ConfigureAwait(false);
            if (projectSessions.Any(session =>
                session.Id != currentSession.Id && session.State == SessionState.Capturing))
            {
                throw new InvalidOperationException(
                    "Only one session per project can capture clipboard screenshots at a time. Pause or complete the other capturing session first.");
            }
        }

        var completedUtc = nextState == SessionState.Completed
            ? DateTimeOffset.UtcNow
            : (DateTimeOffset?)null;
        var updatedSession = SessionStateMachine.Transition(
            currentSession,
            nextState,
            completedUtc);

        var wasUpdated = await repository.UpdateAsync(
                updatedSession,
                transaction,
                cancellationToken)
            .ConfigureAwait(false);
        if (!wasUpdated)
        {
            throw new InvalidDataException("The session could not be updated in the project database.");
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return updatedSession;
    }

    private static void EnsureSameProject(Project expected, Project actual, string message)
    {
        if (expected.Id != actual.Id
            || !string.Equals(expected.Name, actual.Name, StringComparison.Ordinal)
            || expected.CreatedUtc != actual.CreatedUtc
            || expected.SchemaVersion != actual.SchemaVersion
            || !string.Equals(
                Path.GetFullPath(expected.RootPath),
                Path.GetFullPath(actual.RootPath),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(message);
        }
    }

    private static void EnsureSameSession(Session expected, Session actual, string message)
    {
        if (expected.Id != actual.Id
            || expected.ProjectId != actual.ProjectId
            || !string.Equals(expected.Name, actual.Name, StringComparison.Ordinal)
            || expected.State != actual.State
            || expected.StartedUtc != actual.StartedUtc
            || expected.EndedUtc != actual.EndedUtc
            || expected.SortOrder != actual.SortOrder)
        {
            throw new InvalidDataException(message);
        }
    }
}

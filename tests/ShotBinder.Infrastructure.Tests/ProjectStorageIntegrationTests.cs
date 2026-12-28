using Microsoft.Data.Sqlite;
using ShotBinder.Core.Captures;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Projects;
using ShotBinder.Infrastructure.Storage;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class ProjectStorageIntegrationTests
{
    [Fact]
    public async Task ProjectReopensWithDescriptorDatabaseRepositoriesAndCommittedOriginalFile()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var (session, capture, originalBytes) = await CreateCommittedCaptureAsync(
                workspace,
                cancellationToken);

            Assert.True(File.Exists(workspace.DatabasePath));
            Assert.True(File.Exists(ResolveProjectPath(workspace.ProjectRootPath, capture.RelativePath)));

            var loadedDescriptor = await new ProjectDescriptorStore().LoadAsync(
                workspace.ProjectRootPath,
                cancellationToken);

            Assert.Equal(workspace.Project.Id, loadedDescriptor.Id);
            Assert.Equal(workspace.Project.Name, loadedDescriptor.Name);
            Assert.Equal(workspace.Project.RootPath, loadedDescriptor.RootPath);

            await using var reopenedConnection = await OpenInitializedConnectionAsync(
                workspace.DatabasePath,
                cancellationToken);
            var projectRepository = new ProjectRepository(reopenedConnection, workspace.ProjectRootPath);
            var sessionRepository = new SessionRepository(reopenedConnection);
            var captureRepository = new CaptureRepository(reopenedConnection);

            var loadedProject = await projectRepository.GetByIdAsync(
                workspace.Project.Id,
                cancellationToken);
            var loadedSession = await sessionRepository.GetByIdAsync(
                session.Id,
                cancellationToken);
            var loadedCapture = await captureRepository.GetByIdAsync(
                capture.Id,
                cancellationToken);
            var loadedCaptures = await captureRepository.ListBySessionIdAsync(
                session.Id,
                cancellationToken);
            var loadedBytes = await File.ReadAllBytesAsync(
                ResolveProjectPath(workspace.ProjectRootPath, capture.RelativePath),
                cancellationToken);

            Assert.NotNull(loadedProject);
            Assert.Equal(workspace.Project.Name, loadedProject.Name);
            Assert.Equal(workspace.Project.RootPath, loadedProject.RootPath);
            Assert.NotNull(loadedSession);
            Assert.Equal(session.ProjectId, loadedSession.ProjectId);
            Assert.Equal(session.Name, loadedSession.Name);
            Assert.Equal(session.State, loadedSession.State);
            Assert.NotNull(loadedCapture);
            Assert.Equal(capture.Id, loadedCapture.Id);
            Assert.Equal(capture.RelativePath, loadedCapture.RelativePath);
            Assert.Equal(capture.ByteSize, loadedCapture.ByteSize);
            Assert.Equal(capture.Hash, loadedCapture.Hash);
            Assert.Equal(capture.Id, Assert.Single(loadedCaptures).Id);
            Assert.Equal(originalBytes, loadedBytes);
            Assert.Empty(Directory.GetFiles(
                Path.Combine(workspace.ProjectRootPath, ".shotbinder", "staging"),
                "*",
                SearchOption.AllDirectories));

            Assert.Equal(
                ProjectDatabaseSchemaVersionManager.CurrentVersion,
                await ReadSchemaVersionAsync(reopenedConnection, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task FailedAtomicReplacementPreservesCommittedCaptureFileAndMetadataAfterReopen()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var (session, capture, originalBytes) = await CreateCommittedCaptureAsync(
                workspace,
                cancellationToken);
            var replacementBytes = new byte[] { 90, 91, 92, 93, 94 };
            var writer = new AtomicFileWriter(workspace.ProjectRootPath);
            var destinationPath = ResolveProjectPath(workspace.ProjectRootPath, capture.RelativePath);

            await Assert.ThrowsAsync<InvalidOperationException>(() => writer.WriteAsync(
                capture.RelativePath,
                async (stream, token) =>
                {
                    await stream.WriteAsync(replacementBytes, token);
                    throw new InvalidOperationException("Synthetic replacement failure.");
                },
                cancellationToken,
                overwriteExisting: true,
                stagingDirectoryRelativePath: ".shotbinder/staging/captures"));

            Assert.Equal(originalBytes, await File.ReadAllBytesAsync(destinationPath, cancellationToken));
            Assert.Empty(Directory.GetFiles(
                Path.Combine(workspace.ProjectRootPath, ".shotbinder", "staging"),
                "*",
                SearchOption.AllDirectories));

            await using var reopenedConnection = await OpenInitializedConnectionAsync(
                workspace.DatabasePath,
                cancellationToken);
            var reopenedCapture = await new CaptureRepository(reopenedConnection).GetByIdAsync(
                capture.Id,
                cancellationToken);
            var reopenedSession = await new SessionRepository(reopenedConnection).GetByIdAsync(
                session.Id,
                cancellationToken);

            Assert.NotNull(reopenedCapture);
            Assert.Equal(capture.RelativePath, reopenedCapture.RelativePath);
            Assert.Equal(capture.ByteSize, reopenedCapture.ByteSize);
            Assert.Equal(capture.Hash, reopenedCapture.Hash);
            Assert.NotNull(reopenedSession);
            Assert.Equal(session.Name, reopenedSession.Name);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task IndependentProjectRootsKeepTheirDatabaseRecordsAndFilesIsolated()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var firstWorkspace = await CreateWorkspaceAsync(cancellationToken);
        var secondWorkspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var (firstSession, firstCapture, _) = await CreateCommittedCaptureAsync(
                firstWorkspace,
                cancellationToken);

            await using var secondConnection = await OpenInitializedConnectionAsync(
                secondWorkspace.DatabasePath,
                cancellationToken);
            await new ProjectRepository(secondConnection, secondWorkspace.ProjectRootPath)
                .CreateAsync(secondWorkspace.Project, cancellationToken);

            var secondSession = await new SessionRepository(secondConnection).GetByIdAsync(
                firstSession.Id,
                cancellationToken);
            var secondCapture = await new CaptureRepository(secondConnection).GetByIdAsync(
                firstCapture.Id,
                cancellationToken);
            var captureCount = await ExecuteScalarAsync(
                secondConnection,
                "SELECT COUNT(*) FROM Captures;",
                cancellationToken);

            Assert.Null(secondSession);
            Assert.Null(secondCapture);
            Assert.Equal(0L, Convert.ToInt64(captureCount, System.Globalization.CultureInfo.InvariantCulture));
            Assert.False(File.Exists(ResolveProjectPath(secondWorkspace.ProjectRootPath, firstCapture.RelativePath)));
            Assert.True(File.Exists(ResolveProjectPath(firstWorkspace.ProjectRootPath, firstCapture.RelativePath)));
        }
        finally
        {
            DeleteTemporaryDirectory(firstWorkspace.WorkspacePath);
            DeleteTemporaryDirectory(secondWorkspace.WorkspacePath);
        }
    }

    private static async Task<(Session Session, CaptureItem Capture, byte[] OriginalBytes)> CreateCommittedCaptureAsync(
        ProjectWorkspace workspace,
        CancellationToken cancellationToken)
    {
        await using var connection = await OpenInitializedConnectionAsync(
            workspace.DatabasePath,
            cancellationToken);

        await new ProjectRepository(connection, workspace.ProjectRootPath)
            .CreateAsync(workspace.Project, cancellationToken);

        var session = new Session(
            Guid.NewGuid(),
            workspace.Project.Id,
            "Integration session",
            SessionState.Ready,
            new DateTimeOffset(2026, 12, 25, 10, 0, 0, TimeSpan.Zero),
            endedUtc: null,
            sortOrder: 0);
        await new SessionRepository(connection).CreateAsync(session, cancellationToken);

        var captureId = Guid.NewGuid();
        var relativePath = $"Originals/{session.Id:N}/{captureId:N}.png";
        var thumbnailPath = $"Thumbnails/{session.Id:N}/{captureId:N}.png";
        var originalBytes = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10, 1, 2, 3, 4 };
        var capture = new CaptureItem(
            captureId,
            session.Id,
            sequence: 1,
            new DateTimeOffset(2026, 12, 25, 10, 30, 0, TimeSpan.Zero),
            captureMethod: "Clipboard",
            relativePath,
            thumbnailPath,
            width: 1920,
            height: 1080,
            byteSize: originalBytes.LongLength,
            mimeType: "image/png",
            hash: "sha256:integration-original",
            sourceAppName: "Shot Snipping Tool");

        var writer = new AtomicFileWriter(workspace.ProjectRootPath);
        await writer.WriteAsync(
            relativePath,
            (stream, token) => stream.WriteAsync(originalBytes, token).AsTask(),
            cancellationToken,
            stagingDirectoryRelativePath: ".shotbinder/staging/captures");

        Assert.True(File.Exists(ResolveProjectPath(workspace.ProjectRootPath, relativePath)));
        await new CaptureRepository(connection).CreateAsync(capture, cancellationToken);

        return (session, capture, originalBytes);
    }

    private static async Task<ProjectWorkspace> CreateWorkspaceAsync(CancellationToken cancellationToken)
    {
        var workspacePath = Path.Combine(
            Path.GetTempPath(),
            $"ShotBinder-Storage-Integration-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workspacePath);

        var projectRootPath = Path.Combine(workspacePath, "Project");
        var project = new Project(
            Guid.NewGuid(),
            "Storage integration project",
            new DateTimeOffset(2026, 12, 25, 9, 0, 0, TimeSpan.Zero),
            projectRootPath,
            schemaVersion: 1);

        await new ProjectDescriptorStore().CreateAsync(project, cancellationToken);

        var databasePath = Path.Combine(projectRootPath, ".shotbinder", "project.db");
        return new ProjectWorkspace(workspacePath, projectRootPath, databasePath, project);
    }

    private static async Task<SqliteConnection> OpenInitializedConnectionAsync(
        string databasePath,
        CancellationToken cancellationToken)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            ForeignKeys = true,
            Pooling = false,
        }.ToString();
        var connection = new SqliteConnection(connectionString);

        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            await ProjectDatabaseInitializer.InitializeAsync(connection, cancellationToken).ConfigureAwait(false);
            await ProjectDatabaseSchemaVersionManager.EnsureCurrentVersionAsync(connection, cancellationToken)
                .ConfigureAwait(false);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private static async Task<int> ReadSchemaVersionAsync(
        SqliteConnection connection,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version;";
        return Convert.ToInt32(
            await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false),
            System.Globalization.CultureInfo.InvariantCulture);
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

    private static string ResolveProjectPath(string projectRootPath, string relativePath)
    {
        return Path.Combine(
            projectRootPath,
            relativePath.Replace('/', Path.DirectorySeparatorChar));
    }

    private static void DeleteTemporaryDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }

    private sealed record ProjectWorkspace(
        string WorkspacePath,
        string ProjectRootPath,
        string DatabasePath,
        Project Project);
}

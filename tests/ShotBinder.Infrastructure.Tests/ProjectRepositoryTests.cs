using System.Globalization;
using Microsoft.Data.Sqlite;
using ShotBinder.Core.Projects;
using ShotBinder.Infrastructure.Storage;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class ProjectRepositoryTests
{
    [Fact]
    public async Task CreatesAndLoadsProjectMetadataWithoutPersistingRootPath()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var projectRootPath = Path.Combine(Path.GetTempPath(), $"ShotBinder-Project-{Guid.NewGuid():N}");
        var projectId = Guid.NewGuid();
        var createdUtc = new DateTimeOffset(2026, 12, 25, 10, 30, 0, TimeSpan.Zero);
        var project = new Project(projectId, "Product: Research / Q4", createdUtc, projectRootPath, 2);
        var repository = new ProjectRepository(connection, projectRootPath);

        await repository.CreateAsync(project, cancellationToken);

        var loadedProject = await repository.GetByIdAsync(projectId, cancellationToken);

        Assert.NotNull(loadedProject);
        Assert.Equal(projectId, loadedProject.Id);
        Assert.Equal(project.Name, loadedProject.Name);
        Assert.Equal(createdUtc, loadedProject.CreatedUtc);
        Assert.Equal(projectRootPath, loadedProject.RootPath);
        Assert.Equal(project.SchemaVersion, loadedProject.SchemaVersion);

        var storedId = await ExecuteScalarAsync(
            connection,
            "SELECT Id FROM Projects WHERE Id = $id;",
            cancellationToken,
            ("$id", projectId.ToString("N")));
        var storedCreatedUtc = await ExecuteScalarAsync(
            connection,
            "SELECT CreatedUtc FROM Projects WHERE Id = $id;",
            cancellationToken,
            ("$id", projectId.ToString("N")));
        var columns = await ReadProjectColumnsAsync(connection, cancellationToken);

        Assert.Equal(projectId.ToString("N"), storedId);
        Assert.Equal(createdUtc.ToString("O", CultureInfo.InvariantCulture), storedCreatedUtc);
        Assert.Equal(new[] { "Id", "Name", "CreatedUtc", "SchemaVersion" }, columns);
        Assert.DoesNotContain("RootPath", columns);
    }

    [Fact]
    public async Task CreateDoesNotOverwriteAnExistingProject()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var projectRootPath = Path.Combine(Path.GetTempPath(), $"ShotBinder-Project-{Guid.NewGuid():N}");
        var projectId = Guid.NewGuid();
        var repository = new ProjectRepository(connection, projectRootPath);

        await repository.CreateAsync(CreateProject(projectRootPath, projectId, "Original"), cancellationToken);

        var exception = await Assert.ThrowsAsync<SqliteException>(
            () => repository.CreateAsync(
                CreateProject(projectRootPath, projectId, "Replacement"),
                cancellationToken));

        Assert.Contains("UNIQUE", exception.Message, StringComparison.OrdinalIgnoreCase);
        var loadedProject = await repository.GetByIdAsync(projectId, cancellationToken);
        Assert.NotNull(loadedProject);
        Assert.Equal("Original", loadedProject.Name);
    }

    [Fact]
    public async Task GetByIdReturnsNullWhenProjectDoesNotExist()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var repository = new ProjectRepository(
            connection,
            Path.Combine(Path.GetTempPath(), $"ShotBinder-Project-{Guid.NewGuid():N}"));

        var project = await repository.GetByIdAsync(Guid.NewGuid(), cancellationToken);

        Assert.Null(project);
    }

    [Fact]
    public async Task GetByIdRejectsAnEmptyIdentifier()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var repository = new ProjectRepository(
            connection,
            Path.Combine(Path.GetTempPath(), $"ShotBinder-Project-{Guid.NewGuid():N}"));

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => repository.GetByIdAsync(Guid.Empty, cancellationToken));

        Assert.Equal("projectId", exception.ParamName);
    }

    [Fact]
    public async Task UpdateChangesProjectMetadataAndReturnsFalseForAnUnknownId()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var projectRootPath = Path.Combine(Path.GetTempPath(), $"ShotBinder-Project-{Guid.NewGuid():N}");
        var projectId = Guid.NewGuid();
        var repository = new ProjectRepository(connection, projectRootPath);
        var originalProject = CreateProject(projectRootPath, projectId, "Original");

        await repository.CreateAsync(originalProject, cancellationToken);

        var updatedCreatedUtc = new DateTimeOffset(2026, 12, 26, 11, 45, 0, TimeSpan.Zero);
        var updatedProject = new Project(projectId, "Updated name", updatedCreatedUtc, projectRootPath, 3);

        Assert.True(await repository.UpdateAsync(updatedProject, cancellationToken));

        var loadedProject = await repository.GetByIdAsync(projectId, cancellationToken);
        Assert.NotNull(loadedProject);
        Assert.Equal("Updated name", loadedProject.Name);
        Assert.Equal(updatedCreatedUtc, loadedProject.CreatedUtc);
        Assert.Equal(3, loadedProject.SchemaVersion);
        Assert.False(await repository.UpdateAsync(
            CreateProject(projectRootPath, Guid.NewGuid(), "Missing"),
            cancellationToken));
    }

    [Fact]
    public async Task DeleteRemovesAnExistingProjectAndReturnsFalseWhenMissing()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var projectRootPath = Path.Combine(Path.GetTempPath(), $"ShotBinder-Project-{Guid.NewGuid():N}");
        var projectId = Guid.NewGuid();
        var repository = new ProjectRepository(connection, projectRootPath);

        await repository.CreateAsync(CreateProject(projectRootPath, projectId, "Delete me"), cancellationToken);

        Assert.True(await repository.DeleteAsync(projectId, cancellationToken));
        Assert.False(await repository.DeleteAsync(projectId, cancellationToken));
        Assert.Null(await repository.GetByIdAsync(projectId, cancellationToken));
    }

    [Fact]
    public async Task DeleteHonorsProjectSessionForeignKeyRestriction()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var projectRootPath = Path.Combine(Path.GetTempPath(), $"ShotBinder-Project-{Guid.NewGuid():N}");
        var projectId = Guid.NewGuid();
        var repository = new ProjectRepository(connection, projectRootPath);
        var project = CreateProject(projectRootPath, projectId, "Referenced project");

        await repository.CreateAsync(project, cancellationToken);
        await ExecuteNonQueryAsync(
            connection,
            """
            INSERT INTO Sessions (Id, ProjectId, Name, State, StartedUtc, EndedUtc, SortOrder)
            VALUES ($id, $projectId, 'Session', 'Ready', '2026-12-25T10:30:00.0000000+00:00', NULL, 0);
            """,
            cancellationToken,
            ("$id", Guid.NewGuid().ToString("N")),
            ("$projectId", projectId.ToString("N")));

        var exception = await Assert.ThrowsAsync<SqliteException>(
            () => repository.DeleteAsync(projectId, cancellationToken));

        Assert.Contains("FOREIGN KEY", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RepositoryRejectsAProjectFromAnotherRootDirectory()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = await CreateInitializedConnectionAsync(cancellationToken);
        var repositoryRootPath = Path.Combine(Path.GetTempPath(), $"ShotBinder-Project-{Guid.NewGuid():N}");
        var otherRootPath = Path.Combine(Path.GetTempPath(), $"ShotBinder-Project-{Guid.NewGuid():N}");
        var repository = new ProjectRepository(connection, repositoryRootPath);

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => repository.CreateAsync(
                CreateProject(otherRootPath, Guid.NewGuid(), "Wrong root"),
                cancellationToken));

        Assert.Equal("project", exception.ParamName);
    }

    [Fact]
    public async Task RepositoryRequiresAnOpenConnection()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");
        var repository = new ProjectRepository(
            connection,
            Path.Combine(Path.GetTempPath(), $"ShotBinder-Project-{Guid.NewGuid():N}"));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => repository.GetByIdAsync(Guid.NewGuid(), cancellationToken));

        Assert.Contains("must be open", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static Project CreateProject(string rootPath, Guid? id = null, string name = "Test project")
    {
        return new Project(
            id ?? Guid.NewGuid(),
            name,
            new DateTimeOffset(2026, 12, 25, 10, 30, 0, TimeSpan.Zero),
            rootPath,
            schemaVersion: 1);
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

    private static async Task<List<string>> ReadProjectColumnsAsync(
        SqliteConnection connection,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA table_info(Projects);";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var columns = new List<string>();

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            columns.Add(reader.GetString(1));
        }

        return columns;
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

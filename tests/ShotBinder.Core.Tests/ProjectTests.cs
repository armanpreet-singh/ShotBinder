using ShotBinder.Core.Projects;
using Xunit;

namespace ShotBinder.Core.Tests;

public sealed class ProjectTests
{
    [Fact]
    public void CreatesProjectWithAllPersistedMetadata()
    {
        var id = Guid.NewGuid();
        var createdUtc = new DateTimeOffset(2026, 12, 25, 10, 30, 0, TimeSpan.Zero);

        var project = new Project(
            id,
            "Website Redesign",
            createdUtc,
            @"D:\Work\ShotBinder\Website Redesign",
            schemaVersion: 1);

        Assert.Equal(id, project.Id);
        Assert.Equal("Website Redesign", project.Name);
        Assert.Equal(createdUtc, project.CreatedUtc);
        Assert.Equal(TimeSpan.Zero, project.CreatedUtc.Offset);
        Assert.Equal(@"D:\Work\ShotBinder\Website Redesign", project.RootPath);
        Assert.Equal(1, project.SchemaVersion);
    }

    [Fact]
    public void PreservesNameAndRootPathWithoutSanitizingOrNormalizing()
    {
        const string name = "  Product: Research / Q4  ";
        const string rootPath = @"C:\Projects\Research\..\Product";

        var project = new Project(
            Guid.NewGuid(),
            name,
            DateTimeOffset.UtcNow,
            rootPath,
            schemaVersion: 1);

        Assert.Equal(name, project.Name);
        Assert.Equal(rootPath, project.RootPath);
    }

    [Fact]
    public void RejectsEmptyIdentifier()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            new Project(
                Guid.Empty,
                "Valid name",
                DateTimeOffset.UtcNow,
                @"C:\Projects\Valid",
                schemaVersion: 1));

        Assert.Equal("id", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RejectsMissingOrWhitespaceName(string? name)
    {
        var exception = Assert.ThrowsAny<ArgumentException>(() =>
            new Project(
                Guid.NewGuid(),
                name!,
                DateTimeOffset.UtcNow,
                @"C:\Projects\Valid",
                schemaVersion: 1));

        Assert.Equal("name", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RejectsMissingOrWhitespaceRootPath(string? rootPath)
    {
        var exception = Assert.ThrowsAny<ArgumentException>(() =>
            new Project(
                Guid.NewGuid(),
                "Valid name",
                DateTimeOffset.UtcNow,
                rootPath!,
                schemaVersion: 1));

        Assert.Equal("rootPath", exception.ParamName);
    }

    [Fact]
    public void RejectsCreationTimestampWithNonUtcOffset()
    {
        var localOffset = new DateTimeOffset(
            2026,
            12,
            25,
            10,
            30,
            0,
            TimeSpan.FromHours(5.5));

        var exception = Assert.Throws<ArgumentException>(() =>
            new Project(
                Guid.NewGuid(),
                "Valid name",
                localOffset,
                @"C:\Projects\Valid",
                schemaVersion: 1));

        Assert.Equal("createdUtc", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RejectsNonPositiveSchemaVersion(int schemaVersion)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Project(
                Guid.NewGuid(),
                "Valid name",
                DateTimeOffset.UtcNow,
                @"C:\Projects\Valid",
                schemaVersion));

        Assert.Equal("schemaVersion", exception.ParamName);
    }
}

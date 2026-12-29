using ShotBinder.Infrastructure.Capture;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class CaptureFileStagerTests
{
    [Fact]
    public async Task StagesAndVerifiesPngAtTheCanonicalOriginalsPath()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var projectRoot = CreateTemporaryDirectory();

        try
        {
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
            var sessionId = Guid.NewGuid();
            var captureId = Guid.NewGuid();
            var stager = new CaptureFileStager(projectRoot);

            var staged = await stager.StageAsync(sessionId, captureId, image, cancellationToken);

            var expectedRelativePath = $"Originals/{sessionId:N}/{captureId:N}.png";
            var finalPath = Path.Combine(
                projectRoot,
                "Originals",
                sessionId.ToString("N"),
                $"{captureId:N}.png");
            Assert.Equal(sessionId, staged.SessionId);
            Assert.Equal(captureId, staged.CaptureId);
            Assert.Equal(expectedRelativePath, staged.RelativePath);
            Assert.Equal(image.SourceFormat, staged.SourceFormat);
            Assert.Equal(image.Width, staged.Width);
            Assert.Equal(image.Height, staged.Height);
            Assert.Equal(image.ByteSize, staged.ByteSize);
            Assert.Equal(image.MimeType, staged.MimeType);
            Assert.Equal(image.PngData.ToArray(), await File.ReadAllBytesAsync(finalPath, cancellationToken));
            Assert.Empty(Directory.GetFiles(
                Path.Combine(projectRoot, ".shotbinder", "staging"),
                "*",
                SearchOption.AllDirectories));
        }
        finally
        {
            DeleteTemporaryDirectory(projectRoot);
        }
    }

    [Fact]
    public async Task DoesNotOverwriteAnExistingCaptureFile()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var projectRoot = CreateTemporaryDirectory();

        try
        {
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
            var sessionId = Guid.NewGuid();
            var captureId = Guid.NewGuid();
            var stager = new CaptureFileStager(projectRoot);
            var first = await stager.StageAsync(sessionId, captureId, image, cancellationToken);
            var finalPath = Path.Combine(projectRoot, first.RelativePath.Replace('/', Path.DirectorySeparatorChar));
            var originalBytes = await File.ReadAllBytesAsync(finalPath, cancellationToken);

            await Assert.ThrowsAsync<IOException>(
                () => stager.StageAsync(sessionId, captureId, image, cancellationToken));

            Assert.Equal(originalBytes, await File.ReadAllBytesAsync(finalPath, cancellationToken));
            Assert.Empty(Directory.GetFiles(
                Path.Combine(projectRoot, ".shotbinder", "staging"),
                "*",
                SearchOption.AllDirectories));
        }
        finally
        {
            DeleteTemporaryDirectory(projectRoot);
        }
    }

    [Fact]
    public async Task RejectsEmptySessionOrCaptureIdentifiersBeforeCreatingProjectFiles()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var projectRoot = Path.Combine(
            Path.GetTempPath(),
            $"ShotBinder-CaptureStager-{Guid.NewGuid():N}");
        var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
        var stager = new CaptureFileStager(projectRoot);

        await Assert.ThrowsAsync<ArgumentException>(
            () => stager.StageAsync(Guid.Empty, Guid.NewGuid(), image, cancellationToken));
        await Assert.ThrowsAsync<ArgumentException>(
            () => stager.StageAsync(Guid.NewGuid(), Guid.Empty, image, cancellationToken));

        Assert.False(Directory.Exists(projectRoot));
    }

    [Fact]
    public async Task HonorsCancellationBeforeCreatingProjectFiles()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var projectRoot = Path.Combine(
            Path.GetTempPath(),
            $"ShotBinder-CaptureStager-{Guid.NewGuid():N}");
        var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
        var stager = new CaptureFileStager(projectRoot);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => stager.StageAsync(Guid.NewGuid(), Guid.NewGuid(), image, cancellation.Token));

        Assert.False(Directory.Exists(projectRoot));
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            $"ShotBinder-CaptureStager-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteTemporaryDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}

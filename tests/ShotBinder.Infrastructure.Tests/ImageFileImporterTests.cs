using ShotBinder.Infrastructure.Capture;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class ImageFileImporterTests
{
    [Fact]
    public async Task ImportsPngFileAndReturnsNormalizedLosslessImage()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var directory = CreateTemporaryDirectory();
        var filePath = Path.Combine(directory, "selected.png");

        try
        {
            var sourceImage = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(
                cancellationToken);
            await File.WriteAllBytesAsync(
                filePath,
                sourceImage.PngData.ToArray(),
                cancellationToken);
            var originalBytes = await File.ReadAllBytesAsync(filePath, cancellationToken);

            var imported = await new ImageFileImporter().ImportAsync(
                filePath,
                cancellationToken);

            Assert.Equal(CaptureImageSourceFormat.ImportedFile, imported.SourceFormat);
            Assert.Equal(1, imported.Width);
            Assert.Equal(1, imported.Height);
            Assert.Equal("image/png", imported.MimeType);
            Assert.True(imported.PngData.Span.StartsWith(
                new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));
            Assert.Equal(originalBytes, await File.ReadAllBytesAsync(filePath, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public async Task RejectsAnImageFileWithInvalidContents()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var directory = CreateTemporaryDirectory();
        var filePath = Path.Combine(directory, "not-an-image.png");

        try
        {
            await File.WriteAllTextAsync(
                filePath,
                "This is not an image.",
                cancellationToken);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new ImageFileImporter().ImportAsync(filePath, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public async Task RejectsAnEmptyImageFile()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var directory = CreateTemporaryDirectory();
        var filePath = Path.Combine(directory, "empty.png");

        try
        {
            await File.WriteAllBytesAsync(filePath, [], cancellationToken);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new ImageFileImporter().ImportAsync(filePath, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public async Task RejectsMissingImageFile()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var filePath = Path.Combine(
            Path.GetTempPath(),
            $"ShotBinder-Missing-Image-{Guid.NewGuid():N}.png");

        await Assert.ThrowsAsync<FileNotFoundException>(
            () => new ImageFileImporter().ImportAsync(filePath, cancellationToken));
    }

    [Fact]
    public async Task RejectsBlankImagePath()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => new ImageFileImporter().ImportAsync(" "));
    }

    [Fact]
    public async Task HonorsCancellationBeforeOpeningImageFile()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => new ImageFileImporter().ImportAsync(
                Path.Combine(Path.GetTempPath(), "unused-image.png"),
                cancellation.Token));
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            $"ShotBinder-ImageImport-{Guid.NewGuid():N}");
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

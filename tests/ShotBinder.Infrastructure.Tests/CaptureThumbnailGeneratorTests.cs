using ShotBinder.Infrastructure.Capture;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class CaptureThumbnailGeneratorTests
{
    [Fact]
    public async Task GeneratesPngThumbnailWithinMaximumDimensionAndPreservesAspectRatio()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var directory = CreateTemporaryDirectory();
        var originalPath = Path.Combine(directory, "original.png");

        try
        {
            var originalBytes = await CreatePngBytesAsync(1280, 640, cancellationToken);
            await File.WriteAllBytesAsync(originalPath, originalBytes, cancellationToken);

            var thumbnail = await new CaptureThumbnailGenerator().GenerateAsync(
                originalPath,
                cancellationToken);

            Assert.Equal(320, thumbnail.Width);
            Assert.Equal(160, thumbnail.Height);
            Assert.Equal("image/png", thumbnail.MimeType);
            Assert.Equal(".png", thumbnail.FileExtension);
            Assert.InRange<long>(thumbnail.ByteSize, 1L, CaptureThumbnailGenerator.MaximumThumbnailBytes);
            Assert.True(thumbnail.PngData.Span.StartsWith(
                new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));
            Assert.Equal(originalBytes, await File.ReadAllBytesAsync(originalPath, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public async Task DoesNotUpscaleAnOriginalSmallerThanThumbnailBounds()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var directory = CreateTemporaryDirectory();
        var originalPath = Path.Combine(directory, "small.png");

        try
        {
            await File.WriteAllBytesAsync(
                originalPath,
                await CreatePngBytesAsync(80, 50, cancellationToken),
                cancellationToken);

            var thumbnail = await new CaptureThumbnailGenerator().GenerateAsync(
                originalPath,
                cancellationToken);

            Assert.Equal(80, thumbnail.Width);
            Assert.Equal(50, thumbnail.Height);
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public async Task RoundsScaledDimensionsToNearestPixelWhileRemainingWithinBounds()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var directory = CreateTemporaryDirectory();
        var originalPath = Path.Combine(directory, "non-integral-ratio.png");

        try
        {
            await File.WriteAllBytesAsync(
                originalPath,
                await CreatePngBytesAsync(1000, 333, cancellationToken),
                cancellationToken);

            var thumbnail = await new CaptureThumbnailGenerator().GenerateAsync(
                originalPath,
                cancellationToken);

            Assert.Equal(320, thumbnail.Width);
            Assert.Equal(107, thumbnail.Height);
            Assert.True(thumbnail.Width <= CaptureThumbnailGenerator.MaximumDimension);
            Assert.True(thumbnail.Height <= CaptureThumbnailGenerator.MaximumDimension);
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public async Task RejectsAnOriginalWithInvalidImageContents()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var directory = CreateTemporaryDirectory();
        var originalPath = Path.Combine(directory, "not-an-image.png");

        try
        {
            await File.WriteAllTextAsync(
                originalPath,
                "This is not an image.",
                cancellationToken);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new CaptureThumbnailGenerator().GenerateAsync(
                    originalPath,
                    cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public async Task RejectsAnEmptyOriginalFile()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var directory = CreateTemporaryDirectory();
        var originalPath = Path.Combine(directory, "empty.png");

        try
        {
            await File.WriteAllBytesAsync(originalPath, [], cancellationToken);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new CaptureThumbnailGenerator().GenerateAsync(
                    originalPath,
                    cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public async Task RejectsAMissingOriginalFile()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var originalPath = Path.Combine(
            Path.GetTempPath(),
            $"ShotBinder-Missing-Thumbnail-Original-{Guid.NewGuid():N}.png");

        await Assert.ThrowsAsync<FileNotFoundException>(
            () => new CaptureThumbnailGenerator().GenerateAsync(
                originalPath,
                cancellationToken));
    }

    [Fact]
    public async Task HonorsCancellationBeforeOpeningTheOriginalFile()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => new CaptureThumbnailGenerator().GenerateAsync(
                Path.Combine(Path.GetTempPath(), "unused-thumbnail-original.png"),
                cancellation.Token));
    }

    private static async Task<byte[]> CreatePngBytesAsync(
        int width,
        int height,
        CancellationToken cancellationToken)
    {
        using var bitmap = new SoftwareBitmap(
            BitmapPixelFormat.Bgra8,
            width,
            height,
            BitmapAlphaMode.Straight);
        using var outputStream = new InMemoryRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(
            BitmapEncoder.PngEncoderId,
            outputStream);
        encoder.IsThumbnailGenerated = false;
        encoder.SetSoftwareBitmap(bitmap);
        await encoder.FlushAsync();
        cancellationToken.ThrowIfCancellationRequested();

        if (outputStream.Size == 0 || outputStream.Size > int.MaxValue)
        {
            throw new InvalidDataException("The generated test PNG has an invalid size.");
        }

        outputStream.Seek(0);
        using var reader = new DataReader(outputStream.GetInputStreamAt(0));
        var outputLength = checked((uint)outputStream.Size);
        var loadedBytes = await reader.LoadAsync(outputLength);
        if (loadedBytes != outputLength)
        {
            throw new InvalidDataException("The generated test PNG could not be copied completely.");
        }

        var bytes = new byte[checked((int)outputLength)];
        reader.ReadBytes(bytes);
        return bytes;
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            $"ShotBinder-Thumbnail-{Guid.NewGuid():N}");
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

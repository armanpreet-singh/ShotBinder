using ShotBinder.Core.Imaging;
using ShotBinder.Infrastructure.Imaging;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class WindowsImageProcessorTests
{
    [Fact]
    public async Task InspectAndDecodeReturnMetadataAndOwnedBgraPixels()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var directory = CreateTemporaryDirectory();
        var imagePath = Path.Combine(directory, "source.png");

        try
        {
            await File.WriteAllBytesAsync(
                imagePath,
                await CreatePngBytesAsync(128, 64, cancellationToken),
                cancellationToken);

            var processor = new WindowsImageProcessor();
            var inspection = await processor.InspectAsync(imagePath, cancellationToken);
            var decoded = await processor.DecodeAsync(imagePath, cancellationToken);

            Assert.Equal(128, inspection.Width);
            Assert.Equal(64, inspection.Height);
            Assert.True(inspection.ByteSize > 0);
            Assert.False(string.IsNullOrWhiteSpace(inspection.Format));
            Assert.Equal("image/png", inspection.MimeType);
            Assert.Equal(128, decoded.Width);
            Assert.Equal(64, decoded.Height);
            Assert.Equal(128 * 64 * ImagePixelBuffer.BytesPerPixel, decoded.Pixels.Length);
            Assert.Equal(128 * ImagePixelBuffer.BytesPerPixel, decoded.Stride);
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public async Task CreatesBoundedPngThumbnailWithoutUpscaling()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var directory = CreateTemporaryDirectory();
        var imagePath = Path.Combine(directory, "source.png");

        try
        {
            await File.WriteAllBytesAsync(
                imagePath,
                await CreatePngBytesAsync(1280, 640, cancellationToken),
                cancellationToken);

            var thumbnail = await new WindowsImageProcessor().CreateThumbnailAsync(
                imagePath,
                new ImageThumbnailOptions(320),
                cancellationToken);

            Assert.Equal(320, thumbnail.Width);
            Assert.Equal(160, thumbnail.Height);
            Assert.Equal(ImageEncodingFormat.Png, thumbnail.Format);
            Assert.Equal("image/png", thumbnail.MimeType);
            Assert.InRange<long>(thumbnail.ByteSize, 1, ImageProcessingLimits.MaximumThumbnailBytes);
            Assert.True(thumbnail.Data.Span.StartsWith(
                new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public async Task ResizePreservesAspectRatioAndEncodeReturnsRequestedFormat()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var directory = CreateTemporaryDirectory();
        var imagePath = Path.Combine(directory, "source.png");

        try
        {
            await File.WriteAllBytesAsync(
                imagePath,
                await CreatePngBytesAsync(1280, 640, cancellationToken),
                cancellationToken);

            var processor = new WindowsImageProcessor();
            var resized = await processor.ResizeAsync(
                imagePath,
                new ImageResizeOptions(100, 100),
                new ImageEncodingOptions(ImageEncodingFormat.Png),
                cancellationToken);
            var pixels = await processor.DecodeAsync(imagePath, cancellationToken);
            var encoded = await processor.EncodeAsync(
                pixels,
                new ImageEncodingOptions(ImageEncodingFormat.Jpeg, quality: 82),
                cancellationToken);

            Assert.Equal(100, resized.Width);
            Assert.Equal(50, resized.Height);
            Assert.Equal(ImageEncodingFormat.Png, resized.Format);
            Assert.Equal(ImageEncodingFormat.Jpeg, encoded.Format);
            Assert.Equal("image/jpeg", encoded.MimeType);
            Assert.True(encoded.Data.Span.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }));
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public async Task HonorsCancellationBeforeOpeningTheSource()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => new WindowsImageProcessor().InspectAsync(
                Path.Combine(Path.GetTempPath(), "unused-image-source.png"),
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
            BitmapAlphaMode.Premultiplied);
        using var outputStream = new InMemoryRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, outputStream);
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
        var path = Path.Combine(Path.GetTempPath(), $"ShotBinder-ImageProcessor-{Guid.NewGuid():N}");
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

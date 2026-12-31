using ShotBinder.Core.Imaging;
using Xunit;

namespace ShotBinder.Core.Tests;

public sealed class ImageProcessingContractTests
{
    [Fact]
    public void ImagePixelBufferCopiesInputAndExposesExpectedStride()
    {
        var pixels = new byte[3 * 2 * ImagePixelBuffer.BytesPerPixel];
        pixels[0] = 42;

        var buffer = new ImagePixelBuffer(pixels, width: 3, height: 2);
        pixels[0] = 99;

        Assert.Equal(3, buffer.Width);
        Assert.Equal(2, buffer.Height);
        Assert.Equal(12, buffer.Stride);
        Assert.Equal(24, buffer.Pixels.Length);
        Assert.Equal((byte)42, buffer.Pixels.Span[0]);
    }

    [Fact]
    public void ImagePixelBufferRejectsInvalidDimensionsAndBufferLength()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ImagePixelBuffer([], width: 0, height: 1));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ImagePixelBuffer([], width: 1, height: 0));
        Assert.Throws<ArgumentException>(
            () => new ImagePixelBuffer([], width: 1, height: 1));
    }

    [Fact]
    public void ThumbnailOptionsEnforceTheSharedDimensionLimit()
    {
        Assert.Equal(320, new ImageThumbnailOptions().MaximumDimension);
        Assert.Equal(160, new ImageThumbnailOptions(160).MaximumDimension);

        Assert.Throws<ArgumentOutOfRangeException>(() => new ImageThumbnailOptions(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ImageThumbnailOptions(321));
    }

    [Fact]
    public void EncodingOptionsAllowQualityOnlyForJpeg()
    {
        Assert.Equal(82, new ImageEncodingOptions(ImageEncodingFormat.Jpeg, 82).Quality);
        Assert.Null(new ImageEncodingOptions(ImageEncodingFormat.Png).Quality);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ImageEncodingOptions(ImageEncodingFormat.Jpeg, 0));
        Assert.Throws<ArgumentException>(
            () => new ImageEncodingOptions(ImageEncodingFormat.Png, 80));
    }

    [Fact]
    public void EncodedImageExposesCorrectFormatMetadataAndCopiesBytes()
    {
        var data = new byte[] { 1, 2, 3 };
        var image = new EncodedImage(data, 2, 1, ImageEncodingFormat.Jpeg);
        data[0] = 99;

        Assert.Equal((byte)1, image.Data.Span[0]);
        Assert.Equal(3, image.ByteSize);
        Assert.Equal("image/jpeg", image.MimeType);
        Assert.Equal(".jpg", image.FileExtension);
    }
}

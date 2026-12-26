using System.Buffers.Binary;
using System.Runtime.InteropServices;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace ShotBinder.Infrastructure.Capture;

/// <summary>
/// Validates clipboard image data and converts bitmap representations to a lossless PNG file.
/// </summary>
/// <remarks>
/// PNG clipboard data is validated and preserved byte-for-byte. DIB, DIBV5, and the DIB payload
/// produced for CF_BITMAP are wrapped as a BMP container, decoded by the Windows Imaging
/// Component, and encoded as PNG. This class returns complete PNG file contents in memory; it
/// does not create directories, stage files, hash data, or update capture metadata.
/// </remarks>
public sealed class ClipboardImagePngConverter
{
    /// <summary>
    /// Maximum decoded image pixel count accepted by the conversion boundary.
    /// </summary>
    public const ulong MaximumPixelCount = 64_000_000;

    private const int BitmapFileHeaderSize = 14;
    private const uint BitmapInfoHeaderSize = 40;
    private const uint BitmapV2InfoHeaderSize = 52;
    private const uint BitmapV3InfoHeaderSize = 56;
    private const uint BitmapV4InfoHeaderSize = 108;
    private const uint BitmapV5InfoHeaderSize = 124;
    private const uint BiRgb = 0;
    private const uint BiRle8 = 1;
    private const uint BiRle4 = 2;
    private const uint BiBitfields = 3;
    private const uint BiJpeg = 4;
    private const uint BiPng = 5;
    private const uint BiAlphaBitfields = 6;

    /// <summary>
    /// Converts a clipboard-owned-memory copy into a validated, lossless PNG image.
    /// </summary>
    /// <param name="clipboardImage">The process-owned image bytes copied from the clipboard.</param>
    /// <param name="cancellationToken">Token checked between decoding and encoding operations.</param>
    /// <returns>A complete PNG file payload with validated pixel dimensions.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="clipboardImage"/> is null.</exception>
    /// <exception cref="InvalidDataException">
    /// The source data is invalid, unsupported, oversized, or cannot be decoded as an image.
    /// </exception>
    public async Task<LosslessCaptureImage> ConvertToPngAsync(
        ClipboardImageData clipboardImage,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(clipboardImage);
        cancellationToken.ThrowIfCancellationRequested();

        if (clipboardImage.Data.IsEmpty
            || clipboardImage.Data.Length > ClipboardDataCopier.MaximumImageBytes)
        {
            throw new InvalidDataException(
                "The clipboard image payload is empty or exceeds the supported size limit.");
        }

        var sourceBytes = clipboardImage.Data.ToArray();
        var containerBytes = clipboardImage.Format switch
        {
            ClipboardImageFormat.Png => sourceBytes,
            ClipboardImageFormat.Dib or ClipboardImageFormat.DibV5 or ClipboardImageFormat.Bitmap
                => CreateBitmapFile(sourceBytes),
            _ => throw new InvalidDataException("The clipboard image format is not supported."),
        };

        try
        {
            using var inputStream = new InMemoryRandomAccessStream();
            using (var writer = new DataWriter(inputStream))
            {
                writer.WriteBytes(containerBytes);
                var storedBytes = await writer.StoreAsync();
                if (storedBytes != checked((uint)containerBytes.Length))
                {
                    throw new InvalidDataException("The bitmap container could not be copied completely into the decoder stream.");
                }

                _ = writer.DetachStream();
            }

            inputStream.Seek(0);
            var decoder = await BitmapDecoder.CreateAsync(inputStream);

            var width = checked((int)decoder.PixelWidth);
            var height = checked((int)decoder.PixelHeight);
            ValidateDimensions(width, height);
            cancellationToken.ThrowIfCancellationRequested();

            // Decode all pixel data even for PNG input. CreateAsync validates container
            // metadata, while GetSoftwareBitmapAsync also forces the image payload to decode.
            // This prevents a truncated or corrupt IDAT stream from passing validation.
            using var softwareBitmap = await decoder.GetSoftwareBitmapAsync(
                BitmapPixelFormat.Bgra8,
                BitmapAlphaMode.Straight);
            cancellationToken.ThrowIfCancellationRequested();

            if (clipboardImage.Format == ClipboardImageFormat.Png)
            {
                // Preserve an already lossless PNG exactly, including its metadata and color
                // profile. Full pixel decoding above validates the complete image payload.
                return new LosslessCaptureImage(
                    clipboardImage.Format,
                    sourceBytes,
                    width,
                    height);
            }

            using var outputStream = new InMemoryRandomAccessStream();
            var encoder = await BitmapEncoder.CreateAsync(
                BitmapEncoder.PngEncoderId,
                outputStream);
            encoder.IsThumbnailGenerated = false;
            encoder.SetSoftwareBitmap(softwareBitmap);
            await encoder.FlushAsync();
            cancellationToken.ThrowIfCancellationRequested();

            if (outputStream.Size == 0
                || outputStream.Size > (ulong)ClipboardDataCopier.MaximumImageBytes
                || outputStream.Size > int.MaxValue)
            {
                throw new InvalidDataException(
                    "The normalized PNG exceeds the supported output size limit.");
            }

            outputStream.Seek(0);
            using var reader = new DataReader(outputStream.GetInputStreamAt(0));
            var outputLength = checked((uint)outputStream.Size);
            var loadedBytes = await reader.LoadAsync(outputLength);
            if (loadedBytes != outputLength)
            {
                throw new InvalidDataException("The encoded PNG stream could not be copied completely.");
            }

            var pngBytes = new byte[checked((int)outputLength)];
            reader.ReadBytes(pngBytes);

            return new LosslessCaptureImage(
                clipboardImage.Format,
                pngBytes,
                width,
                height);
        }
        catch (InvalidDataException)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is COMException
                or ArgumentException
                or InvalidOperationException
                or OverflowException)
        {
            throw new InvalidDataException(
                "The clipboard image could not be decoded and encoded as a lossless PNG.",
                exception);
        }
    }

    private static void ValidateDimensions(int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            throw new InvalidDataException("The decoded image has invalid pixel dimensions.");
        }

        var pixelCount = checked((ulong)width * (ulong)height);
        if (pixelCount > MaximumPixelCount)
        {
            throw new InvalidDataException(
                $"The decoded image exceeds the {MaximumPixelCount:N0}-pixel safety limit.");
        }
    }

    private static byte[] CreateBitmapFile(byte[] dibBytes)
    {
        ArgumentNullException.ThrowIfNull(dibBytes);
        if (dibBytes.Length < BitmapInfoHeaderSize)
        {
            throw new InvalidDataException("The clipboard DIB header is truncated.");
        }

        var dib = dibBytes.AsSpan();
        var headerSize = BinaryPrimitives.ReadUInt32LittleEndian(dib);
        if (headerSize is not (
            BitmapInfoHeaderSize
            or BitmapV2InfoHeaderSize
            or BitmapV3InfoHeaderSize
            or BitmapV4InfoHeaderSize
            or BitmapV5InfoHeaderSize))
        {
            throw new InvalidDataException("The clipboard DIB header version is not supported.");
        }

        if (headerSize > dib.Length)
        {
            throw new InvalidDataException("The clipboard DIB header exceeds its payload.");
        }

        var width = BinaryPrimitives.ReadInt32LittleEndian(dib.Slice(4, 4));
        var signedHeight = BinaryPrimitives.ReadInt32LittleEndian(dib.Slice(8, 4));
        var planes = BinaryPrimitives.ReadUInt16LittleEndian(dib.Slice(12, 2));
        var bitCount = BinaryPrimitives.ReadUInt16LittleEndian(dib.Slice(14, 2));
        var compression = BinaryPrimitives.ReadUInt32LittleEndian(dib.Slice(16, 4));
        var colorsUsed = BinaryPrimitives.ReadUInt32LittleEndian(dib.Slice(32, 4));

        if (width <= 0
            || signedHeight == 0
            || signedHeight == int.MinValue
            || planes != 1)
        {
            throw new InvalidDataException("The clipboard DIB dimensions or planes are invalid.");
        }

        if (bitCount is not (1 or 2 or 4 or 8 or 16 or 24 or 32))
        {
            throw new InvalidDataException("The clipboard DIB pixel depth is not supported.");
        }

        if (compression is not (
            BiRgb
            or BiRle8
            or BiRle4
            or BiBitfields
            or BiJpeg
            or BiPng
            or BiAlphaBitfields))
        {
            throw new InvalidDataException("The clipboard DIB compression type is not supported.");
        }

        if (signedHeight < 0 && compression is not (BiRgb or BiBitfields))
        {
            throw new InvalidDataException(
                "A top-down clipboard DIB must use BI_RGB or BI_BITFIELDS compression.");
        }

        ValidateDimensions(width, Math.Abs(signedHeight));

        long pixelOffset = headerSize;
        if (headerSize == BitmapInfoHeaderSize)
        {
            if (compression == BiBitfields)
            {
                pixelOffset += 12;
            }
            else if (compression == BiAlphaBitfields)
            {
                pixelOffset += 16;
            }
        }

        // biClrUsed may describe an optimization palette even for higher bit depths. For
        // indexed images, zero means the full palette for the selected bit depth.
        var paletteEntries = colorsUsed;
        if (paletteEntries == 0 && bitCount <= 8)
        {
            paletteEntries = 1u << bitCount;
        }

        pixelOffset = checked(pixelOffset + ((long)paletteEntries * 4));
        if (pixelOffset > dibBytes.Length)
        {
            throw new InvalidDataException("The clipboard DIB color table exceeds its payload.");
        }

        if (headerSize == BitmapV5InfoHeaderSize)
        {
            var profileOffset = BinaryPrimitives.ReadUInt32LittleEndian(dib.Slice(112, 4));
            var profileSize = BinaryPrimitives.ReadUInt32LittleEndian(dib.Slice(116, 4));
            if ((profileOffset == 0) != (profileSize == 0)
                || (profileSize != 0
                    && ((ulong)profileOffset + profileSize > (ulong)dibBytes.Length)))
            {
                throw new InvalidDataException("The clipboard DIBV5 color profile is malformed.");
            }
        }

        if (compression is BiRgb or BiBitfields or BiAlphaBitfields)
        {
            var rowBits = checked((long)width * bitCount);
            var rowBytes = checked(((rowBits + 31) / 32) * 4);
            var requiredPixelBytes = checked(rowBytes * Math.Abs((long)signedHeight));
            if (requiredPixelBytes > dibBytes.Length - pixelOffset)
            {
                throw new InvalidDataException("The clipboard DIB pixel array is truncated.");
            }
        }

        var fileLength = checked(BitmapFileHeaderSize + dibBytes.Length);
        if (fileLength > ClipboardDataCopier.MaximumImageBytes
            || fileLength > uint.MaxValue)
        {
            throw new InvalidDataException("The bitmap container exceeds the supported file size.");
        }

        var bitmapFile = new byte[checked((int)fileLength)];
        var fileHeader = bitmapFile.AsSpan(0, BitmapFileHeaderSize);
        BinaryPrimitives.WriteUInt16LittleEndian(fileHeader, 0x4D42);
        BinaryPrimitives.WriteUInt32LittleEndian(fileHeader.Slice(2, 4), checked((uint)fileLength));
        BinaryPrimitives.WriteUInt32LittleEndian(
            fileHeader.Slice(10, 4),
            checked((uint)(BitmapFileHeaderSize + pixelOffset)));
        dibBytes.CopyTo(bitmapFile, BitmapFileHeaderSize);

        return bitmapFile;
    }
}

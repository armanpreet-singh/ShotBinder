using System.Runtime.InteropServices;
using ShotBinder.Infrastructure.Capture;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class ClipboardImagePngConverterTests
{
    private const uint RegisteredPngFormatId = 0xC123;
    private const uint CfBitmap = 2;
    private const uint CfDib = 8;
    private const uint CfDibV5 = 17;
    private static readonly nint OwnerWindow = (nint)0x1234;
    private static readonly byte[] PngSignature = [137, 80, 78, 71, 13, 10, 26, 10];
    private static readonly byte[] OnePixelPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4z8DwHwAFAAH/iZk9HQAAAABJRU5ErkJggg==");

    private readonly ClipboardImagePngConverter _converter = new();

    [Fact]
    public async Task PreservesValidatedPngBytesAndReportsImageDimensions()
    {
        var source = CopyFromClipboard(ClipboardImageFormat.Png, OnePixelPng);

        var result = await ConvertToPngAsync(source);

        Assert.Equal(OnePixelPng, result.PngData.ToArray());
        Assert.Equal(CaptureImageSourceFormat.ClipboardPng, result.SourceFormat);
        Assert.Equal(1, result.Width);
        Assert.Equal(1, result.Height);
        Assert.Equal("image/png", result.MimeType);
        Assert.Equal(".png", result.FileExtension);
        Assert.Equal(OnePixelPng.Length, result.ByteSize);
    }

    [Fact]
    public async Task RejectsPngWithCorruptIdatChunkChecksum()
    {
        var corruptedPng = OnePixelPng.ToArray();
        corruptedPng[43] ^= 0xFF;
        var source = CopyFromClipboard(ClipboardImageFormat.Png, corruptedPng);

        await Assert.ThrowsAsync<InvalidDataException>(
            () => ConvertToPngAsync(source));
    }

    [Fact]
    public async Task ConvertsDibToLosslessPngAndPreservesPixelDimensions()
    {
        var source = CopyFromClipboard(ClipboardImageFormat.Dib, CreateDib(40));

        var result = await ConvertToPngAsync(source);

        Assert.True(result.PngData.Span.StartsWith(PngSignature));
        Assert.Equal(CaptureImageSourceFormat.ClipboardDib, result.SourceFormat);
        Assert.Equal(2, result.Width);
        Assert.Equal(2, result.Height);
        Assert.Equal("image/png", result.MimeType);
    }

    [Fact]
    public async Task ConvertsDibV5ToLosslessPng()
    {
        var source = CopyFromClipboard(ClipboardImageFormat.DibV5, CreateDib(124));

        var result = await ConvertToPngAsync(source);

        Assert.True(result.PngData.Span.StartsWith(PngSignature));
        Assert.Equal(CaptureImageSourceFormat.ClipboardDibV5, result.SourceFormat);
        Assert.Equal(2, result.Width);
        Assert.Equal(2, result.Height);
    }

    [Fact]
    public async Task ConvertsBitmapFallbackDibPayloadToLosslessPng()
    {
        var source = CopyFromClipboard(
            ClipboardImageFormat.Bitmap,
            CreateDib(40),
            useBitmapCopy: true);

        var result = await ConvertToPngAsync(source);

        Assert.True(result.PngData.Span.StartsWith(PngSignature));
        Assert.Equal(CaptureImageSourceFormat.ClipboardBitmap, result.SourceFormat);
        Assert.Equal(2, result.Width);
        Assert.Equal(2, result.Height);
    }

    [Fact]
    public async Task RejectsTruncatedDibPayload()
    {
        var source = CopyFromClipboard(
            ClipboardImageFormat.Dib,
            new byte[] { 40, 0, 0, 0, 1, 2, 3, 4 });

        await Assert.ThrowsAsync<InvalidDataException>(
            () => ConvertToPngAsync(source));
    }

    [Fact]
    public async Task RejectsUnsupportedDibHeaderVersion()
    {
        var dib = CreateDib(40);
        BitConverter.GetBytes(64u).CopyTo(dib, 0);
        var source = CopyFromClipboard(ClipboardImageFormat.Dib, dib);

        await Assert.ThrowsAsync<InvalidDataException>(
            () => ConvertToPngAsync(source));
    }

    [Fact]
    public async Task RejectsDibDimensionsAboveTheDecodedPixelLimitBeforeDecoding()
    {
        var dib = CreateDib(40);
        BitConverter.GetBytes(100_000).CopyTo(dib, 4);
        BitConverter.GetBytes(100_000).CopyTo(dib, 8);
        var source = CopyFromClipboard(ClipboardImageFormat.Dib, dib);

        await Assert.ThrowsAsync<InvalidDataException>(
            () => ConvertToPngAsync(source));
    }

    [Fact]
    public async Task RejectsMalformedPngPayload()
    {
        var source = CopyFromClipboard(
            ClipboardImageFormat.Png,
            [137, 80, 78, 71, 1, 2, 3, 4]);

        await Assert.ThrowsAsync<InvalidDataException>(
            () => ConvertToPngAsync(source));
    }

    [Fact]
    public async Task HonorsCancellationBeforeOpeningTheImageDecoder()
    {
        var source = CopyFromClipboard(ClipboardImageFormat.Png, OnePixelPng);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

#pragma warning disable xUnit1051 // This test must pass an explicitly cancelled token.
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _converter.ConvertToPngAsync(source, cancellation.Token));
#pragma warning restore xUnit1051
    }

    internal static async Task<LosslessCaptureImage> CreateValidatedPngImageAsync(
        CancellationToken cancellationToken)
    {
        var source = CopyFromClipboard(ClipboardImageFormat.Png, OnePixelPng);
        return await new ClipboardImagePngConverter()
            .ConvertToPngAsync(source, cancellationToken);
    }

    internal static async Task<byte[]> CreateDistinctPngBytesAsync(
        int variant,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(variant);

        var dib = CreateDib(40);
        const int pixelOffset = 40;
        for (var pixelIndex = 0; pixelIndex < 4; pixelIndex++)
        {
            var offset = pixelOffset + (pixelIndex * 4);
            dib[offset] = unchecked((byte)(variant * 37 + pixelIndex * 19));
            dib[offset + 1] = unchecked((byte)(variant * 53 + pixelIndex * 31));
            dib[offset + 2] = unchecked((byte)(variant * 71 + pixelIndex * 43));
            dib[offset + 3] = byte.MaxValue;
        }

        var source = CopyFromClipboard(ClipboardImageFormat.Dib, dib);
        var image = await new ClipboardImagePngConverter()
            .ConvertToPngAsync(source, cancellationToken);
        return image.PngData.ToArray();
    }

    private Task<LosslessCaptureImage> ConvertToPngAsync(ClipboardImageData source)
    {
        return _converter.ConvertToPngAsync(source, TestContext.Current.CancellationToken);
    }

    private static ClipboardImageData CopyFromClipboard(
        ClipboardImageFormat format,
        byte[] data,
        bool useBitmapCopy = false)
    {
        using var api = new FakeClipboardDataApi
        {
            AvailableFormats =
            [
                format switch
                {
                    ClipboardImageFormat.Png => RegisteredPngFormatId,
                    ClipboardImageFormat.DibV5 => CfDibV5,
                    ClipboardImageFormat.Dib => CfDib,
                    ClipboardImageFormat.Bitmap => CfBitmap,
                    _ => throw new ArgumentOutOfRangeException(nameof(format)),
                },
            ],
            BitmapBytes = useBitmapCopy ? data : null,
        };

        if (!useBitmapCopy)
        {
            var formatId = format switch
            {
                ClipboardImageFormat.Png => RegisteredPngFormatId,
                ClipboardImageFormat.DibV5 => CfDibV5,
                ClipboardImageFormat.Dib => CfDib,
                _ => throw new ArgumentOutOfRangeException(nameof(format)),
            };
            api.GlobalDataByFormat[formatId] = data;
        }

        var copier = new ClipboardDataCopier(api);
        return copier.TryCopyAvailableImage(OwnerWindow)
            ?? throw new InvalidOperationException("The test clipboard did not return image data.");
    }

    private static byte[] CreateDib(uint headerSize)
    {
        const int width = 2;
        const int height = 2;
        const int pixelBytes = width * height * 4;
        var dib = new byte[checked((int)headerSize + pixelBytes)];

        BitConverter.GetBytes(headerSize).CopyTo(dib, 0);
        BitConverter.GetBytes(width).CopyTo(dib, 4);
        BitConverter.GetBytes(-height).CopyTo(dib, 8);
        BitConverter.GetBytes((ushort)1).CopyTo(dib, 12);
        BitConverter.GetBytes((ushort)32).CopyTo(dib, 14);
        var compression = headerSize == 124 ? 3u : 0u;
        BitConverter.GetBytes(compression).CopyTo(dib, 16);
        BitConverter.GetBytes((uint)pixelBytes).CopyTo(dib, 20);

        if (headerSize == 124)
        {
            // BITMAPV5HEADER: explicit RGBA masks and sRGB color space.
            BitConverter.GetBytes(0x00FF0000u).CopyTo(dib, 40);
            BitConverter.GetBytes(0x0000FF00u).CopyTo(dib, 44);
            BitConverter.GetBytes(0x000000FFu).CopyTo(dib, 48);
            BitConverter.GetBytes(0xFF000000u).CopyTo(dib, 52);
            BitConverter.GetBytes(0x73524742u).CopyTo(dib, 56);
        }

        // Two rows of straight-alpha BGRA pixels with different colors.
        var pixels = new byte[]
        {
            0, 0, 255, 255, 0, 255, 0, 255,
            255, 0, 0, 255, 255, 255, 255, 255,
        };
        pixels.CopyTo(dib, checked((int)headerSize));
        return dib;
    }

    private sealed class FakeClipboardDataApi : IClipboardDataApi, IDisposable
    {
        private readonly Dictionary<uint, nint> _lockedPointers = [];

        public HashSet<uint> AvailableFormats { get; init; } = [];

        public Dictionary<uint, byte[]> GlobalDataByFormat { get; } = [];

        public byte[]? BitmapBytes { get; init; }

        public int OpenCallCount { get; private set; }

        public int CloseCallCount { get; private set; }

        public bool IsOpen { get; private set; }

        public uint? GetClipboardOwnerProcessId()
        {
            return null;
        }

        public string? GetProcessDisplayName(uint processId)
        {
            return null;
        }

        public uint GetClipboardSequenceNumber()
        {
            Assert.True(IsOpen);
            return 1;
        }

        public uint RegisterClipboardFormat(string formatName)
        {
            Assert.Equal(ClipboardImageFormatDetector.PngClipboardFormatName, formatName);
            return RegisteredPngFormatId;
        }

        public bool IsClipboardFormatAvailable(uint formatId)
        {
            return IsOpen && AvailableFormats.Contains(formatId);
        }

        public bool OpenClipboard(nint ownerWindow)
        {
            OpenCallCount++;
            IsOpen = true;
            return true;
        }

        public void CloseClipboard()
        {
            CloseCallCount++;
            IsOpen = false;
        }

        public nint GetClipboardData(uint formatId)
        {
            if (!IsOpen || !AvailableFormats.Contains(formatId))
            {
                return nint.Zero;
            }

            if (formatId == CfBitmap)
            {
                return (nint)CfBitmap;
            }

            return GlobalDataByFormat.ContainsKey(formatId)
                ? (nint)formatId
                : nint.Zero;
        }

        public nuint GetGlobalSize(nint memoryHandle)
        {
            var formatId = checked((uint)memoryHandle);
            return (nuint)GlobalDataByFormat[formatId].Length;
        }

        public nint LockGlobalMemory(nint memoryHandle)
        {
            var formatId = checked((uint)memoryHandle);
            var data = GlobalDataByFormat[formatId];
            var pointer = Marshal.AllocHGlobal(data.Length);
            Marshal.Copy(data, 0, pointer, data.Length);
            _lockedPointers[formatId] = pointer;
            return pointer;
        }

        public void UnlockGlobalMemory(nint memoryHandle)
        {
            var formatId = checked((uint)memoryHandle);
            if (_lockedPointers.Remove(formatId, out var pointer))
            {
                Marshal.FreeHGlobal(pointer);
            }
        }

        public byte[]? CopyBitmapToDib(nint bitmapHandle, long maximumBytes)
        {
            Assert.Equal((nint)CfBitmap, bitmapHandle);
            Assert.Equal(ClipboardDataCopier.MaximumImageBytes, maximumBytes);
            return BitmapBytes;
        }

        public void Dispose()
        {
            foreach (var pointer in _lockedPointers.Values)
            {
                Marshal.FreeHGlobal(pointer);
            }

            _lockedPointers.Clear();
        }
    }
}

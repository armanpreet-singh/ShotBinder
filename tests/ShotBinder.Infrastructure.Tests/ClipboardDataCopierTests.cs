using System.ComponentModel;
using System.Runtime.InteropServices;
using ShotBinder.Infrastructure.Capture;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class ClipboardDataCopierTests
{
    private const uint RegisteredPngFormatId = 0xC123;
    private const uint CfBitmap = 2;
    private const uint CfDib = 8;
    private const uint CfDibV5 = 17;
    private static readonly nint OwnerWindow = (nint)0x1234;

    [Fact]
    public void CopiesPreferredPngIntoOwnedMemoryAndClosesClipboard()
    {
        using var api = new FakeClipboardDataApi
        {
            AvailableFormats = [RegisteredPngFormatId, CfDibV5],
            ClipboardOwnerProcessId = 123,
        };
        api.GlobalDataByFormat[RegisteredPngFormatId] = [1, 2, 3, 4];
        api.ClipboardOwnerProcessName = "Snipping Tool";
        var copier = new ClipboardDataCopier(api);

        var copied = copier.TryCopyAvailableImage(OwnerWindow);

        Assert.NotNull(copied);
        Assert.Equal(ClipboardImageFormat.Png, copied.Format);
        Assert.Equal(RegisteredPngFormatId, copied.FormatId);
        Assert.Equal(73u, copied.SequenceNumber);
        Assert.Equal(new byte[] { 1, 2, 3, 4 }, copied.Data.ToArray());
        Assert.Equal("Snipping Tool", copied.SourceAppName);
        Assert.Equal(1, api.OwnerProcessIdLookupCallCount);
        Assert.True(api.OwnerProcessIdLookupWasClipboardOpen);
        Assert.Equal(1, api.ProcessNameLookupCallCount);
        Assert.False(api.ProcessNameLookupWasClipboardOpen);
        Assert.Equal(OwnerWindow, api.LastOwnerWindow);
        Assert.Equal(1, api.OpenCallCount);
        Assert.Equal(1, api.CloseCallCount);
        Assert.Equal(new[] { RegisteredPngFormatId }, api.RequestedFormats);
        Assert.Equal(1, api.GlobalLockCallCount);
        Assert.Equal(1, api.GlobalUnlockCallCount);
        Assert.All(api.AvailabilityChecks, check => Assert.True(check.WasClipboardOpen));
    }

    [Fact]
    public void UsesUnknownWhenClipboardOwnerCannotBeIdentified()
    {
        using var api = new FakeClipboardDataApi
        {
            AvailableFormats = [RegisteredPngFormatId],
        };
        api.GlobalDataByFormat[RegisteredPngFormatId] = [21, 22, 23];
        var copier = new ClipboardDataCopier(api);

        var copied = copier.TryCopyAvailableImage(OwnerWindow);

        Assert.NotNull(copied);
        Assert.Equal("Unknown", copied.SourceAppName);
        Assert.Equal(new byte[] { 21, 22, 23 }, copied.Data.ToArray());
        Assert.True(api.OwnerProcessIdLookupWasClipboardOpen);
        Assert.Equal(0, api.ProcessNameLookupCallCount);
    }

    [Fact]
    public void ContinuesCopyWhenClipboardOwnerProcessIdLookupFails()
    {
        using var api = new FakeClipboardDataApi
        {
            AvailableFormats = [RegisteredPngFormatId],
            ThrowOnClipboardOwnerProcessIdLookup = true,
        };
        api.GlobalDataByFormat[RegisteredPngFormatId] = [31, 32, 33];
        var copier = new ClipboardDataCopier(api);

        var copied = copier.TryCopyAvailableImage(OwnerWindow);

        Assert.NotNull(copied);
        Assert.Equal("Unknown", copied.SourceAppName);
        Assert.Equal(new byte[] { 31, 32, 33 }, copied.Data.ToArray());
        Assert.Equal(1, api.CloseCallCount);
        Assert.Equal(0, api.ProcessNameLookupCallCount);
    }

    [Fact]
    public void ContinuesCopyWhenProcessDisplayNameLookupFails()
    {
        using var api = new FakeClipboardDataApi
        {
            AvailableFormats = [RegisteredPngFormatId],
            ClipboardOwnerProcessId = 123,
            ThrowOnProcessDisplayNameLookup = true,
        };
        api.GlobalDataByFormat[RegisteredPngFormatId] = [41, 42, 43];
        var copier = new ClipboardDataCopier(api);

        var copied = copier.TryCopyAvailableImage(OwnerWindow);

        Assert.NotNull(copied);
        Assert.Equal("Unknown", copied.SourceAppName);
        Assert.Equal(new byte[] { 41, 42, 43 }, copied.Data.ToArray());
        Assert.False(api.ProcessNameLookupWasClipboardOpen);
        Assert.Equal(1, api.CloseCallCount);
    }

    [Fact]
    public void FallsBackToNextFormatWhenPreferredHandleCannotBeRetrieved()
    {
        using var api = new FakeClipboardDataApi
        {
            AvailableFormats = [RegisteredPngFormatId, CfDibV5],
            NullHandleFormats = [RegisteredPngFormatId],
        };
        api.GlobalDataByFormat[CfDibV5] = [5, 6, 7];
        var copier = new ClipboardDataCopier(api);

        var copied = copier.TryCopyAvailableImage(OwnerWindow);

        Assert.NotNull(copied);
        Assert.Equal(ClipboardImageFormat.DibV5, copied.Format);
        Assert.Equal(new byte[] { 5, 6, 7 }, copied.Data.ToArray());
        Assert.Equal(new[] { RegisteredPngFormatId, CfDibV5 }, api.RequestedFormats);
        Assert.Equal(1, api.CloseCallCount);
    }

    [Fact]
    public void FallsBackWhenGlobalMemoryHasZeroSize()
    {
        using var api = new FakeClipboardDataApi
        {
            AvailableFormats = [RegisteredPngFormatId, CfDibV5],
            ZeroSizeFormats = [RegisteredPngFormatId],
        };
        api.GlobalDataByFormat[CfDibV5] = [8, 9];
        var copier = new ClipboardDataCopier(api);

        var copied = copier.TryCopyAvailableImage(OwnerWindow);

        Assert.NotNull(copied);
        Assert.Equal(ClipboardImageFormat.DibV5, copied.Format);
        Assert.Equal(new[] { RegisteredPngFormatId, CfDibV5 }, api.RequestedFormats);
    }


    [Fact]
    public void FallsBackWhenGlobalMemoryCannotBeLocked()
    {
        using var api = new FakeClipboardDataApi
        {
            AvailableFormats = [RegisteredPngFormatId, CfDibV5],
            LockFailureFormats = [RegisteredPngFormatId],
        };
        api.GlobalDataByFormat[RegisteredPngFormatId] = [1, 2];
        api.GlobalDataByFormat[CfDibV5] = [8, 9];
        var copier = new ClipboardDataCopier(api);

        var copied = copier.TryCopyAvailableImage(OwnerWindow);

        Assert.NotNull(copied);
        Assert.Equal(ClipboardImageFormat.DibV5, copied.Format);
        Assert.Equal(new byte[] { 8, 9 }, copied.Data.ToArray());
        Assert.Equal(2, api.GlobalLockCallCount);
        Assert.Equal(1, api.GlobalUnlockCallCount);
    }

    [Fact]
    public void DoesNotLockGlobalMemoryWhenItsSizeExceedsTheSafetyLimit()
    {
        using var api = new FakeClipboardDataApi
        {
            AvailableFormats = [RegisteredPngFormatId],
            OversizedFormats = [RegisteredPngFormatId],
        };
        var copier = new ClipboardDataCopier(api);

        var copied = copier.TryCopyAvailableImage(OwnerWindow);

        Assert.Null(copied);
        Assert.Equal(0, api.GlobalLockCallCount);
        Assert.Equal(1, api.CloseCallCount);
    }

    [Fact]
    public void ReturnsNullWhenNoSupportedFormatIsAvailable()
    {
        using var api = new FakeClipboardDataApi();
        var copier = new ClipboardDataCopier(api);

        var copied = copier.TryCopyAvailableImage(OwnerWindow);

        Assert.Null(copied);
        Assert.Empty(api.RequestedFormats);
        Assert.Equal(1, api.OpenCallCount);
        Assert.Equal(1, api.CloseCallCount);
    }

    [Fact]
    public void ReturnsNullAndDoesNotCloseWhenClipboardCannotBeOpened()
    {
        using var api = new FakeClipboardDataApi
        {
            OpenResults = [false, false, false],
            AvailableFormats = [RegisteredPngFormatId],
        };
        var copier = new ClipboardDataCopier(api);

        var copied = copier.TryCopyAvailableImage(OwnerWindow);

        Assert.Null(copied);
        Assert.Equal(3, api.OpenCallCount);
        Assert.Equal(0, api.CloseCallCount);
        Assert.Empty(api.RequestedFormats);
    }

    [Fact]
    public void ClosesClipboardWhenRetrievalThrows()
    {
        using var api = new FakeClipboardDataApi
        {
            AvailableFormats = [RegisteredPngFormatId],
            ThrowOnGetClipboardData = true,
        };
        var copier = new ClipboardDataCopier(api);

        Assert.Throws<InvalidOperationException>(
            () => copier.TryCopyAvailableImage(OwnerWindow));
        Assert.Equal(1, api.CloseCallCount);
    }

    [Fact]
    public void UsesBitmapConversionInsteadOfGlobalMemoryLockingForCfBitmap()
    {
        using var api = new FakeClipboardDataApi
        {
            AvailableFormats = [CfBitmap],
            BitmapBytes = [10, 11, 12, 13],
        };
        var copier = new ClipboardDataCopier(api);

        var copied = copier.TryCopyAvailableImage(OwnerWindow);

        Assert.NotNull(copied);
        Assert.Equal(ClipboardImageFormat.Bitmap, copied.Format);
        Assert.Equal(CfBitmap, copied.FormatId);
        Assert.Equal(new byte[] { 10, 11, 12, 13 }, copied.Data.ToArray());
        Assert.Equal(1, api.BitmapCopyCallCount);
        Assert.Equal(0, api.GlobalLockCallCount);
        Assert.Equal(1, api.CloseCallCount);
    }

    [Fact]
    public void ReturnsNullWhenBitmapConversionCannotProduceData()
    {
        using var api = new FakeClipboardDataApi
        {
            AvailableFormats = [CfBitmap],
            BitmapBytes = null,
        };
        var copier = new ClipboardDataCopier(api);

        var copied = copier.TryCopyAvailableImage(OwnerWindow);

        Assert.Null(copied);
        Assert.Equal(1, api.BitmapCopyCallCount);
        Assert.Equal(0, api.GlobalLockCallCount);
        Assert.Equal(1, api.CloseCallCount);
    }

    [Fact]
    public void ClosesClipboardAndPropagatesNativeCloseFailure()
    {
        using var api = new FakeClipboardDataApi
        {
            AvailableFormats = [RegisteredPngFormatId],
            ThrowOnCloseClipboard = true,
        };
        api.GlobalDataByFormat[RegisteredPngFormatId] = [30, 31];
        var copier = new ClipboardDataCopier(api);

        Assert.Throws<Win32Exception>(() => copier.TryCopyAvailableImage(OwnerWindow));
        Assert.Equal(1, api.CloseCallCount);
        Assert.Equal(1, api.GlobalUnlockCallCount);
    }

    [Fact]
    public void RejectsUseFromAThreadOtherThanTheCreatingThread()
    {
        using var api = new FakeClipboardDataApi();
        var copier = new ClipboardDataCopier(api);
        Exception? capturedException = null;
        var thread = new Thread(() =>
        {
            try
            {
                _ = copier.TryCopyAvailableImage(OwnerWindow);
            }
            catch (Exception exception)
            {
                capturedException = exception;
            }
        });

        thread.Start();
        thread.Join();

        Assert.IsType<InvalidOperationException>(capturedException);
        Assert.Equal(0, api.OpenCallCount);
    }

    [Fact]
    public void RejectsANullClipboardApi()
    {
        Assert.Throws<ArgumentNullException>(() => new ClipboardDataCopier(null!));
    }

    private sealed class FakeClipboardDataApi : IClipboardDataApi, IDisposable
    {
        private readonly Dictionary<uint, nint> _lockedPointers = [];

        public uint PngFormatId { get; init; } = RegisteredPngFormatId;

        public HashSet<uint> AvailableFormats { get; init; } = [];

        public HashSet<uint> NullHandleFormats { get; init; } = [];

        public HashSet<uint> ZeroSizeFormats { get; init; } = [];

        public HashSet<uint> LockFailureFormats { get; init; } = [];

        public HashSet<uint> OversizedFormats { get; init; } = [];

        public Dictionary<uint, byte[]> GlobalDataByFormat { get; } = [];

        public byte[]? BitmapBytes { get; init; }

        public bool ThrowOnGetClipboardData { get; init; }

        public bool ThrowOnClipboardOwnerProcessIdLookup { get; init; }

        public bool ThrowOnProcessDisplayNameLookup { get; init; }

        public uint? ClipboardOwnerProcessId { get; set; }

        public string? ClipboardOwnerProcessName { get; set; }

        public bool OwnerProcessIdLookupWasClipboardOpen { get; private set; }

        public int OwnerProcessIdLookupCallCount { get; private set; }

        public bool ProcessNameLookupWasClipboardOpen { get; private set; }

        public int ProcessNameLookupCallCount { get; private set; }

        public bool ThrowOnCloseClipboard { get; init; }

        public bool[] OpenResults { get; init; } = [true];

        public nint LastOwnerWindow { get; private set; }

        public uint ClipboardSequenceNumber { get; set; } = 73;

        public int RegisterCallCount { get; private set; }

        public int OpenCallCount { get; private set; }

        public int CloseCallCount { get; private set; }

        public int GlobalLockCallCount { get; private set; }

        public int GlobalUnlockCallCount { get; private set; }

        public int BitmapCopyCallCount { get; private set; }

        public List<uint> RequestedFormats { get; } = [];

        public List<(uint FormatId, bool WasClipboardOpen)> AvailabilityChecks { get; } = [];

        private bool IsClipboardOpen { get; set; }

        public uint RegisterClipboardFormat(string formatName)
        {
            RegisterCallCount++;
            Assert.Equal(ClipboardImageFormatDetector.PngClipboardFormatName, formatName);
            return PngFormatId;
        }

        public uint GetClipboardSequenceNumber()
        {
            Assert.True(IsClipboardOpen);
            return ClipboardSequenceNumber;
        }

        public uint? GetClipboardOwnerProcessId()
        {
            OwnerProcessIdLookupCallCount++;
            OwnerProcessIdLookupWasClipboardOpen = IsClipboardOpen;
            if (ThrowOnClipboardOwnerProcessIdLookup)
            {
                throw new InvalidOperationException("Simulated clipboard owner process lookup failure.");
            }

            return ClipboardOwnerProcessId;
        }

        public string? GetProcessDisplayName(uint processId)
        {
            ProcessNameLookupCallCount++;
            ProcessNameLookupWasClipboardOpen = IsClipboardOpen;
            Assert.Equal(ClipboardOwnerProcessId, processId);
            if (ThrowOnProcessDisplayNameLookup)
            {
                throw new InvalidOperationException("Simulated process display name lookup failure.");
            }

            return ClipboardOwnerProcessName;
        }

        public bool IsClipboardFormatAvailable(uint formatId)
        {
            AvailabilityChecks.Add((formatId, IsClipboardOpen));
            return AvailableFormats.Contains(formatId);
        }

        public bool OpenClipboard(nint ownerWindow)
        {
            LastOwnerWindow = ownerWindow;
            var resultIndex = Math.Min(OpenCallCount, OpenResults.Length - 1);
            var result = OpenResults[resultIndex];
            OpenCallCount++;
            IsClipboardOpen = result;
            return result;
        }

        public void CloseClipboard()
        {
            CloseCallCount++;
            IsClipboardOpen = false;
            if (ThrowOnCloseClipboard)
            {
                throw new Win32Exception("Simulated CloseClipboard failure.");
            }
        }

        public nint GetClipboardData(uint formatId)
        {
            RequestedFormats.Add(formatId);
            if (ThrowOnGetClipboardData)
            {
                throw new InvalidOperationException("Simulated retrieval failure.");
            }

            if (NullHandleFormats.Contains(formatId)
                || (!GlobalDataByFormat.ContainsKey(formatId) && formatId != CfBitmap))
            {
                return nint.Zero;
            }

            return (nint)formatId;
        }

        public nuint GetGlobalSize(nint memoryHandle)
        {
            var formatId = checked((uint)memoryHandle);
            if (OversizedFormats.Contains(formatId))
            {
                return (nuint)(ClipboardDataCopier.MaximumImageBytes + 1);
            }

            if (ZeroSizeFormats.Contains(formatId))
            {
                return 0;
            }

            return (nuint)GlobalDataByFormat[formatId].Length;
        }

        public nint LockGlobalMemory(nint memoryHandle)
        {
            GlobalLockCallCount++;
            var formatId = checked((uint)memoryHandle);
            if (LockFailureFormats.Contains(formatId))
            {
                return nint.Zero;
            }

            var data = GlobalDataByFormat[formatId];
            var pointer = Marshal.AllocHGlobal(data.Length);
            Marshal.Copy(data, 0, pointer, data.Length);
            _lockedPointers[formatId] = pointer;
            return pointer;
        }

        public void UnlockGlobalMemory(nint memoryHandle)
        {
            GlobalUnlockCallCount++;
            var formatId = checked((uint)memoryHandle);
            if (_lockedPointers.Remove(formatId, out var pointer))
            {
                Marshal.FreeHGlobal(pointer);
            }
        }

        public byte[]? CopyBitmapToDib(nint bitmapHandle, long maximumBytes)
        {
            BitmapCopyCallCount++;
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

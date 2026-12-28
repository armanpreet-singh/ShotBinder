using System.ComponentModel;
using System.Runtime.InteropServices;

namespace ShotBinder.Infrastructure.Capture;

/// <summary>
/// Implements clipboard format detection and image-data copying with Win32 APIs.
/// </summary>
internal sealed class Win32ClipboardDataApi : IClipboardDataApi
{
    private const uint DibRgbColors = 0;

    public uint RegisterClipboardFormat(string formatName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(formatName);
        return NativeMethods.RegisterClipboardFormatW(formatName);
    }

    public bool IsClipboardFormatAvailable(uint formatId)
    {
        return formatId != 0 && NativeMethods.IsClipboardFormatAvailable(formatId);
    }

    public uint GetClipboardSequenceNumber()
    {
        return NativeMethods.GetClipboardSequenceNumber();
    }

    public bool OpenClipboard(nint ownerWindow)
    {
        return NativeMethods.OpenClipboard(ownerWindow);
    }

    public void CloseClipboard()
    {
        if (!NativeMethods.CloseClipboard())
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                "The Windows clipboard could not be closed after copying image data.");
        }
    }

    public nint GetClipboardData(uint formatId)
    {
        return NativeMethods.GetClipboardData(formatId);
    }

    public nuint GetGlobalSize(nint memoryHandle)
    {
        return NativeMethods.GlobalSize(memoryHandle);
    }

    public nint LockGlobalMemory(nint memoryHandle)
    {
        return NativeMethods.GlobalLock(memoryHandle);
    }

    public void UnlockGlobalMemory(nint memoryHandle)
    {
        if (!NativeMethods.GlobalUnlock(memoryHandle))
        {
            var error = Marshal.GetLastWin32Error();
            if (error != 0)
            {
                throw new Win32Exception(error, "Clipboard global memory could not be unlocked.");
            }
        }
    }

    public byte[]? CopyBitmapToDib(nint bitmapHandle, long maximumBytes)
    {
        if (bitmapHandle == nint.Zero || maximumBytes <= 40)
        {
            return null;
        }

        if (NativeMethods.GetObjectW(
            bitmapHandle,
            Marshal.SizeOf<BitmapObject>(),
            out var bitmap) == 0)
        {
            return null;
        }

        if (bitmap.Width <= 0 || bitmap.Height <= 0)
        {
            return null;
        }

        long pixelByteCount;
        long totalByteCount;
        try
        {
            pixelByteCount = checked((long)bitmap.Width * bitmap.Height * 4);
            totalByteCount = checked(40L + pixelByteCount);
        }
        catch (OverflowException)
        {
            return null;
        }

        if (totalByteCount > maximumBytes || totalByteCount > int.MaxValue)
        {
            return null;
        }

        var deviceContext = NativeMethods.GetDC(nint.Zero);
        if (deviceContext == nint.Zero)
        {
            return null;
        }

        var pixelBuffer = nint.Zero;
        var headerBuffer = nint.Zero;
        try
        {
            pixelBuffer = Marshal.AllocHGlobal(checked((nint)pixelByteCount));
            var bitmapInfo = new BitmapInfo
            {
                Header = new BitmapInfoHeader
                {
                    Size = 40,
                    Width = bitmap.Width,
                    Height = -bitmap.Height,
                    Planes = 1,
                    BitCount = 32,
                    Compression = 0,
                    SizeImage = checked((uint)pixelByteCount),
                },
            };

            var scanLines = NativeMethods.GetDIBits(
                deviceContext,
                bitmapHandle,
                0,
                checked((uint)bitmap.Height),
                pixelBuffer,
                ref bitmapInfo,
                DibRgbColors);

            if (scanLines != bitmap.Height)
            {
                return null;
            }

            var result = new byte[checked((int)totalByteCount)];
            headerBuffer = Marshal.AllocHGlobal(40);
            Marshal.StructureToPtr(bitmapInfo.Header, headerBuffer, fDeleteOld: false);
            Marshal.Copy(headerBuffer, result, 0, 40);
            Marshal.Copy(pixelBuffer, result, 40, checked((int)pixelByteCount));
            return result;
        }
        finally
        {
            if (headerBuffer != nint.Zero)
            {
                Marshal.FreeHGlobal(headerBuffer);
            }

            if (pixelBuffer != nint.Zero)
            {
                Marshal.FreeHGlobal(pixelBuffer);
            }

            _ = NativeMethods.ReleaseDC(nint.Zero, deviceContext);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapObject
    {
        public int Type;
        public int Width;
        public int Height;
        public int WidthBytes;
        public ushort Planes;
        public ushort BitsPixel;
        public nint Bits;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfo
    {
        public BitmapInfoHeader Header;
        public uint Colors;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfoHeader
    {
        public uint Size;
        public int Width;
        public int Height;
        public ushort Planes;
        public ushort BitCount;
        public uint Compression;
        public uint SizeImage;
        public int XPelsPerMeter;
        public int YPelsPerMeter;
        public uint ColorsUsed;
        public uint ColorsImportant;
    }

    private static class NativeMethods
    {
        [DllImport("user32.dll", EntryPoint = "RegisterClipboardFormatW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        internal static extern uint RegisterClipboardFormatW(string formatName);

        [DllImport("user32.dll", EntryPoint = "IsClipboardFormatAvailable", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool IsClipboardFormatAvailable(uint formatId);

        [DllImport("user32.dll", EntryPoint = "GetClipboardSequenceNumber", ExactSpelling = true)]
        internal static extern uint GetClipboardSequenceNumber();

        [DllImport("user32.dll", EntryPoint = "OpenClipboard", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool OpenClipboard(nint ownerWindow);

        [DllImport("user32.dll", EntryPoint = "CloseClipboard", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool CloseClipboard();

        [DllImport("user32.dll", EntryPoint = "GetClipboardData", ExactSpelling = true, SetLastError = true)]
        internal static extern nint GetClipboardData(uint formatId);

        [DllImport("kernel32.dll", EntryPoint = "GlobalSize", ExactSpelling = true, SetLastError = true)]
        internal static extern nuint GlobalSize(nint memoryHandle);

        [DllImport("kernel32.dll", EntryPoint = "GlobalLock", ExactSpelling = true, SetLastError = true)]
        internal static extern nint GlobalLock(nint memoryHandle);

        [DllImport("kernel32.dll", EntryPoint = "GlobalUnlock", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GlobalUnlock(nint memoryHandle);

        [DllImport("gdi32.dll", EntryPoint = "GetObjectW", ExactSpelling = true, SetLastError = true)]
        internal static extern int GetObjectW(nint handle, int byteCount, out BitmapObject bitmap);

        [DllImport("user32.dll", EntryPoint = "GetDC", ExactSpelling = true, SetLastError = true)]
        internal static extern nint GetDC(nint windowHandle);

        [DllImport("user32.dll", EntryPoint = "ReleaseDC", ExactSpelling = true, SetLastError = true)]
        internal static extern int ReleaseDC(nint windowHandle, nint deviceContext);

        [DllImport("gdi32.dll", EntryPoint = "GetDIBits", ExactSpelling = true, SetLastError = true)]
        internal static extern int GetDIBits(
            nint deviceContext,
            nint bitmapHandle,
            uint startScan,
            uint scanLines,
            nint bits,
            ref BitmapInfo bitmapInfo,
            uint usage);
    }
}

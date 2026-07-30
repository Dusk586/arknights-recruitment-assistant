using System.ComponentModel;
using System.Runtime.InteropServices;

namespace RecruitmentAssistant.Capture;

public sealed class GdiWindowCaptureService : ICaptureService
{
    public Task<CapturedFrame> CaptureAsync(
        nint windowHandle,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!GetWindowRect(windowHandle, out var windowRect))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        var width = windowRect.Right - windowRect.Left;
        var height = windowRect.Bottom - windowRect.Top;

        if (width <= 0 || height <= 0)
        {
            throw new InvalidOperationException("対象ウィンドウの描画サイズを取得できませんでした。");
        }

        var windowDc = GetWindowDC(windowHandle);
        var memoryDc = CreateCompatibleDC(windowDc);
        var bitmap = CreateCompatibleBitmap(windowDc, width, height);
        var previousObject = SelectObject(memoryDc, bitmap);

        try
        {
            const uint printWindowRenderFullContent = 0x00000002;
            if (!PrintWindow(windowHandle, memoryDc, printWindowRenderFullContent))
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    "対象ウィンドウのキャプチャに失敗しました。");
            }

            var bitmapInfo = new BitmapInfo
            {
                Header = new BitmapInfoHeader
                {
                    Size = (uint)Marshal.SizeOf<BitmapInfoHeader>(),
                    Width = width,
                    Height = -height,
                    Planes = 1,
                    BitCount = 32,
                    Compression = 0
                }
            };

            var pixels = new byte[checked(width * height * 4)];
            var scanLines = GetDIBits(
                memoryDc,
                bitmap,
                0,
                (uint)height,
                pixels,
                ref bitmapInfo,
                0);

            if (scanLines == 0)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            return Task.FromResult(new CapturedFrame(
                width,
                height,
                pixels,
                DateTimeOffset.Now));
        }
        finally
        {
            _ = SelectObject(memoryDc, previousObject);
            _ = DeleteObject(bitmap);
            _ = DeleteDC(memoryDc);
            _ = ReleaseDC(windowHandle, windowDc);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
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

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfo
    {
        public BitmapInfoHeader Header;
        public uint Colors;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(nint windowHandle, out Rect rectangle);

    [DllImport("user32.dll")]
    private static extern nint GetWindowDC(nint windowHandle);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PrintWindow(nint windowHandle, nint destinationDc, uint flags);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(nint windowHandle, nint deviceContext);

    [DllImport("gdi32.dll")]
    private static extern nint CreateCompatibleDC(nint deviceContext);

    [DllImport("gdi32.dll")]
    private static extern nint CreateCompatibleBitmap(nint deviceContext, int width, int height);

    [DllImport("gdi32.dll")]
    private static extern nint SelectObject(nint deviceContext, nint graphicsObject);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(nint graphicsObject);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteDC(nint deviceContext);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern int GetDIBits(
        nint deviceContext,
        nint bitmap,
        uint startScan,
        uint scanLineCount,
        [Out] byte[] bits,
        ref BitmapInfo bitmapInfo,
        uint usage);
}

using System.Runtime.InteropServices;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using WinRT;
using static Vortice.Direct3D11.D3D11;

namespace RecruitmentAssistant.Capture;

/// <summary>
/// Windows Graphics Captureを使い、指定ウィンドウの描画内容を取得します。
/// </summary>
public sealed class WindowsGraphicsCaptureService : ICaptureService
{
    private static readonly Guid GraphicsCaptureItemId =
        new("79C3F95B-31F7-4EC2-A464-632EF5D30760");

    public async Task<CapturedFrame> CaptureAsync(
        nint windowHandle,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!GraphicsCaptureSession.IsSupported())
        {
            throw new PlatformNotSupportedException(
                "このWindows環境ではGraphics Captureを使用できません。");
        }

        var captureItem = CreateCaptureItem(windowHandle);
        if (captureItem.Size.Width <= 0 || captureItem.Size.Height <= 0)
        {
            throw new InvalidOperationException(
                "対象ウィンドウの描画サイズを取得できませんでした。");
        }

        var device = D3D11CreateDevice(
            DriverType.Hardware,
            DeviceCreationFlags.BgraSupport);
        var context = device.ImmediateContext;

        using (device)
        using (context)
        using (var direct3DDevice = CreateDirect3DDevice(device))
        using (var framePool = Direct3D11CaptureFramePool.CreateFreeThreaded(
                   direct3DDevice,
                   DirectXPixelFormat.B8G8R8A8UIntNormalized,
                   1,
                   captureItem.Size))
        using (var session = framePool.CreateCaptureSession(captureItem))
        {
            var frameSource = new TaskCompletionSource<Direct3D11CaptureFrame>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            void OnFrameArrived(
                Direct3D11CaptureFramePool sender,
                object arguments)
            {
                var frame = sender.TryGetNextFrame();
                if (frame is not null && !frameSource.TrySetResult(frame))
                {
                    frame.Dispose();
                }
            }

            framePool.FrameArrived += OnFrameArrived;
            try
            {
                session.IsCursorCaptureEnabled = false;
                session.StartCapture();

                using var timeoutSource = new CancellationTokenSource(
                    TimeSpan.FromSeconds(3));
                using var linkedSource = CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken,
                    timeoutSource.Token);
                using var registration = linkedSource.Token.Register(() =>
                    frameSource.TrySetCanceled(linkedSource.Token));

                using var frame = await frameSource.Task.ConfigureAwait(false);
                return CopyFrameToMemory(frame, device, context);
            }
            finally
            {
                framePool.FrameArrived -= OnFrameArrived;
            }
        }
    }

    private static GraphicsCaptureItem CreateCaptureItem(nint windowHandle)
    {
        var className = "Windows.Graphics.Capture.GraphicsCaptureItem";
        WindowsCreateString(className, className.Length, out var classNameHandle)
            .ThrowOnFailure();

        try
        {
            var interopId = typeof(IGraphicsCaptureItemInterop).GUID;
            RoGetActivationFactory(classNameHandle, ref interopId, out var factoryPointer)
                .ThrowOnFailure();

            try
            {
                var interop = (IGraphicsCaptureItemInterop)Marshal.GetObjectForIUnknown(
                    factoryPointer);
                var graphicsCaptureItemId = GraphicsCaptureItemId;
                interop.CreateForWindow(
                    windowHandle,
                    ref graphicsCaptureItemId,
                    out var itemPointer).ThrowOnFailure();

                try
                {
                    return MarshalInterface<GraphicsCaptureItem>.FromAbi(itemPointer);
                }
                finally
                {
                    Marshal.Release(itemPointer);
                }
            }
            finally
            {
                Marshal.Release(factoryPointer);
            }
        }
        finally
        {
            WindowsDeleteString(classNameHandle);
        }
    }

    private static IDirect3DDevice CreateDirect3DDevice(ID3D11Device device)
    {
        using var dxgiDevice = device.QueryInterface<IDXGIDevice>();
        CreateDirect3D11DeviceFromDXGIDevice(
            dxgiDevice.NativePointer,
            out var inspectablePointer).ThrowOnFailure();

        try
        {
            return MarshalInterface<IDirect3DDevice>.FromAbi(inspectablePointer);
        }
        finally
        {
            Marshal.Release(inspectablePointer);
        }
    }

    private static CapturedFrame CopyFrameToMemory(
        Direct3D11CaptureFrame frame,
        ID3D11Device device,
        ID3D11DeviceContext context)
    {
        var access = frame.Surface.As<IDirect3DDxgiInterfaceAccess>();
        var textureId = typeof(ID3D11Texture2D).GUID;
        access.GetInterface(ref textureId, out var texturePointer).ThrowOnFailure();

        // ID3D11Texture2DがGetInterfaceで得た参照の所有権を引き継ぐため、
        // texturePointerを別途Releaseして二重解放しないようにします。
        using (var sourceTexture = new ID3D11Texture2D(texturePointer))
        {
            var width = frame.ContentSize.Width;
            var height = frame.ContentSize.Height;
            var description = new Texture2DDescription(
                Format.B8G8R8A8_UNorm,
                (uint)width,
                (uint)height,
                1,
                1,
                BindFlags.None,
                ResourceUsage.Staging,
                CpuAccessFlags.Read);

            using var stagingTexture = device.CreateTexture2D(description);
            context.CopyResource(stagingTexture, sourceTexture);
            var mapped = context.Map(
                stagingTexture,
                0,
                MapMode.Read,
                Vortice.Direct3D11.MapFlags.None);

            try
            {
                var pixels = new byte[checked(width * height * 4)];
                var targetStride = width * 4;
                for (var row = 0; row < height; row++)
                {
                    Marshal.Copy(
                        (nint)(mapped.DataPointer + (row * mapped.RowPitch)),
                        pixels,
                        row * targetStride,
                        targetStride);
                }

                return new CapturedFrame(
                    width,
                    height,
                    pixels,
                    DateTimeOffset.Now);
            }
            finally
            {
                context.Unmap(stagingTexture, 0);
            }
        }
    }

    [ComImport]
    [Guid("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IGraphicsCaptureItemInterop
    {
        [PreserveSig]
        int CreateForWindow(
            nint windowHandle,
            ref Guid interfaceId,
            out nint result);
    }

    [ComImport]
    [Guid("A9B3D012-3DF2-4EE3-B8D1-8695F457D3C1")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDirect3DDxgiInterfaceAccess
    {
        [PreserveSig]
        int GetInterface(ref Guid interfaceId, out nint result);
    }

    [DllImport("combase.dll", CharSet = CharSet.Unicode)]
    private static extern int WindowsCreateString(
        string sourceString,
        int length,
        out nint stringHandle);

    [DllImport("combase.dll")]
    private static extern int WindowsDeleteString(nint stringHandle);

    [DllImport("combase.dll")]
    private static extern int RoGetActivationFactory(
        nint className,
        ref Guid interfaceId,
        out nint factory);

    [DllImport("d3d11.dll")]
    private static extern int CreateDirect3D11DeviceFromDXGIDevice(
        nint dxgiDevice,
        out nint graphicsDevice);
}

internal static class HResultExtensions
{
    public static void ThrowOnFailure(this int result)
    {
        Marshal.ThrowExceptionForHR(result);
    }
}

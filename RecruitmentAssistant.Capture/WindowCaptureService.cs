namespace RecruitmentAssistant.Capture;

/// <summary>
/// DirectX描画のウィンドウを優先して取得し、非対応時は従来方式へ戻します。
/// </summary>
public sealed class WindowCaptureService : ICaptureService
{
    private readonly WindowsGraphicsCaptureService _graphicsCapture = new();
    private readonly GdiWindowCaptureService _gdiCapture = new();

    public async Task<CapturedFrame> CaptureAsync(
        nint windowHandle,
        CancellationToken cancellationToken)
    {
        try
        {
            return await _graphicsCapture.CaptureAsync(windowHandle, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return await _gdiCapture.CaptureAsync(windowHandle, cancellationToken);
        }
    }
}

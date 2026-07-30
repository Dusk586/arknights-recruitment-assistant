namespace RecruitmentAssistant.Capture;

public sealed record CapturedFrame(
    int Width,
    int Height,
    ReadOnlyMemory<byte> BgraPixels,
    DateTimeOffset CapturedAt);

public sealed record GameTargetProfile(
    string Id,
    string DisplayName,
    IReadOnlyList<string> ProcessNames,
    IReadOnlyList<string> WindowTitlePatterns,
    string? PreferredWindowTitlePattern = null);

public sealed record GameWindowInfo(
    nint Handle,
    int ProcessId,
    string ProcessName,
    string WindowTitle);

public interface IGameWindowLocator
{
    GameWindowInfo? FindGameWindow(GameTargetProfile profile);
}

public interface ICaptureService
{
    Task<CapturedFrame> CaptureAsync(nint windowHandle, CancellationToken cancellationToken);
}

public interface IGameLifetimeMonitor
{
    event EventHandler? GameExited;
    Task WaitForGameAsync(CancellationToken cancellationToken);
}

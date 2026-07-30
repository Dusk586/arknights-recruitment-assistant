using System.Diagnostics;

namespace RecruitmentAssistant.Capture;

public sealed class ProcessLifetimeMonitor(int processId) : IGameLifetimeMonitor
{
    public event EventHandler? GameExited;

    public async Task WaitForGameAsync(CancellationToken cancellationToken)
    {
        Process gameProcess;
        try
        {
            gameProcess = Process.GetProcessById(processId);
        }
        catch (ArgumentException)
        {
            GameExited?.Invoke(this, EventArgs.Empty);
            return;
        }

        using (gameProcess)
        {
            await gameProcess.WaitForExitAsync(cancellationToken);
        }
        GameExited?.Invoke(this, EventArgs.Empty);
    }
}

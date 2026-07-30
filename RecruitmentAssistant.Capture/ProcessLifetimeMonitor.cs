using System.Diagnostics;

namespace RecruitmentAssistant.Capture;

public sealed class ProcessLifetimeMonitor(string processName) : IGameLifetimeMonitor
{
    public event EventHandler? GameExited;

    public async Task WaitForGameAsync(CancellationToken cancellationToken)
    {
        Process? gameProcess = null;

        while (gameProcess is null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            gameProcess = Process.GetProcessesByName(processName).FirstOrDefault();

            if (gameProcess is null)
            {
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
            }
        }

        await gameProcess.WaitForExitAsync(cancellationToken);
        GameExited?.Invoke(this, EventArgs.Empty);
    }
}

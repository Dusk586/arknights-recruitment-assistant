using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace RecruitmentAssistant.Capture;

public sealed class WindowsGameWindowLocator : IGameWindowLocator
{
    public GameWindowInfo? FindGameWindow(GameTargetProfile profile)
    {
        var matches = new List<GameWindowInfo>();

        EnumWindows((windowHandle, _) =>
        {
            if (!IsWindowVisible(windowHandle))
            {
                return true;
            }

            GetWindowThreadProcessId(windowHandle, out var processId);

            try
            {
                using var process = Process.GetProcessById((int)processId);
                var processName = process.ProcessName;

                if (!profile.ProcessNames.Contains(processName, StringComparer.OrdinalIgnoreCase))
                {
                    return true;
                }

                var title = GetWindowTitle(windowHandle);
                var titleMatches = profile.WindowTitlePatterns.Count == 0 ||
                                   profile.WindowTitlePatterns.Any(pattern =>
                                       Regex.IsMatch(title, pattern, RegexOptions.IgnoreCase));

                if (!titleMatches)
                {
                    return true;
                }

                matches.Add(new GameWindowInfo(windowHandle, (int)processId, processName, title));
                return true;
            }
            catch (ArgumentException)
            {
                return true;
            }
        }, nint.Zero);

        if (!string.IsNullOrWhiteSpace(profile.PreferredWindowTitlePattern))
        {
            var preferred = matches.FirstOrDefault(candidate =>
                Regex.IsMatch(
                    candidate.WindowTitle,
                    profile.PreferredWindowTitlePattern,
                    RegexOptions.IgnoreCase));

            if (preferred is not null)
            {
                return preferred;
            }
        }

        return matches.FirstOrDefault();
    }

    private static string GetWindowTitle(nint windowHandle)
    {
        var length = GetWindowTextLength(windowHandle);
        var buffer = new StringBuilder(length + 1);
        _ = GetWindowText(windowHandle, buffer, buffer.Capacity);
        return buffer.ToString();
    }

    private delegate bool EnumWindowsCallback(nint windowHandle, nint parameter);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsCallback callback, nint parameter);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(nint windowHandle);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint windowHandle, out uint processId);

    [DllImport("user32.dll", EntryPoint = "GetWindowTextLengthW")]
    private static extern int GetWindowTextLength(nint windowHandle);

    [DllImport("user32.dll", EntryPoint = "GetWindowTextW", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(nint windowHandle, StringBuilder text, int maximumCount);
}

using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RecruitmentAssistant.App;

/// <summary>
/// アプリケーション全体の起動処理を表します。
/// </summary>
public partial class App : System.Windows.Application
{
    private Mutex? _installerRunningMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        var settings = new AppSettingsService().Load();
        AppThemeManager.Apply(settings.ThemeMode);
        SystemEvents.UserPreferenceChanged += SystemEvents_UserPreferenceChanged;

        if (InstallationContext.IsInstallerVersion())
        {
            _installerRunningMutex = new Mutex(
                false,
                "Dusk586.ArknightsRecruitmentAssistant.InstallerVersion");
        }

        base.OnStartup(e);

        _ = Dispatcher.BeginInvoke(
            DispatcherPriority.ApplicationIdle,
            new Action(CheckForUpdates));
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SystemEvents.UserPreferenceChanged -= SystemEvents_UserPreferenceChanged;
        base.OnExit(e);
    }

    private void SystemEvents_UserPreferenceChanged(
        object sender,
        UserPreferenceChangedEventArgs e)
    {
        _ = Dispatcher.BeginInvoke(() =>
        {
            var settings = new AppSettingsService().Load();
            if (settings.ThemeMode == AppThemeManager.SystemMode)
            {
                AppThemeManager.Apply(settings.ThemeMode);
            }
        });
    }

    private async void CheckForUpdates()
    {
        if (MainWindow is not RecruitmentAssistant.App.MainWindow mainWindow)
        {
            return;
        }

        mainWindow.ShowReleaseNotesIfNeeded();

        var checkResult = await GitHubReleaseChecker.CheckAsync();
        var release = checkResult.Release;
        if (checkResult.Status != ReleaseCheckStatus.UpdateAvailable ||
            release is null ||
            mainWindow.IsUpdateVersionIgnored(release.VersionText))
        {
            return;
        }

        var action = UpdateAvailableWindow.ShowFor(
            mainWindow,
            release);
        if (action == UpdatePromptAction.IgnoreVersion)
        {
            mainWindow.IgnoreUpdateVersion(release.VersionText);
        }
        else if (action == UpdatePromptAction.OpenPage)
        {
            OpenReleasePage(release.PageUrl);
        }
    }

    internal static void OpenReleasePage(string pageUrl)
    {
        try
        {
            Process.Start(new ProcessStartInfo(pageUrl)
            {
                UseShellExecute = true
            });
        }
        catch
        {
            // 更新ページを開けなくても、アプリの通常動作は続けます。
        }
    }
}

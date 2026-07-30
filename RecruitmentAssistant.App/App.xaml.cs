using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;

namespace RecruitmentAssistant.App;

/// <summary>
/// アプリケーション全体の起動処理を表します。
/// </summary>
public partial class App : System.Windows.Application
{
    private Mutex? _installerRunningMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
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

    private async void CheckForUpdates()
    {
        var release = await GitHubReleaseChecker.CheckAsync();
        if (release is null)
        {
            return;
        }

        var result = System.Windows.MessageBox.Show(
            MainWindow,
            $"新しいバージョン {release.VersionText} を利用できます。\n更新ページを開きますか？",
            "更新があります",
            MessageBoxButton.YesNo,
            MessageBoxImage.Information);
        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(release.PageUrl)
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

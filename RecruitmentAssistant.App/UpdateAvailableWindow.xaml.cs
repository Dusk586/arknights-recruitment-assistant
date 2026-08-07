using System.Windows;

namespace RecruitmentAssistant.App;

internal enum UpdatePromptAction
{
    Later,
    OpenPage,
    IgnoreVersion
}

public partial class UpdateAvailableWindow : Window
{
    private UpdateAvailableWindow(AvailableRelease release)
    {
        InitializeComponent();
        VersionTextBlock.Text =
            $"現在：v{GitHubReleaseChecker.CurrentVersionText}\n最新：{release.VersionText}";
    }

    internal UpdatePromptAction SelectedAction { get; private set; } =
        UpdatePromptAction.Later;

    internal static UpdatePromptAction ShowFor(
        Window owner,
        AvailableRelease release)
    {
        var window = new UpdateAvailableWindow(release)
        {
            Owner = owner
        };
        _ = window.ShowDialog();
        return window.SelectedAction;
    }

    private void OpenPageButton_Click(object sender, RoutedEventArgs e)
    {
        SelectedAction = UpdatePromptAction.OpenPage;
        DialogResult = true;
    }

    private void LaterButton_Click(object sender, RoutedEventArgs e)
    {
        SelectedAction = UpdatePromptAction.Later;
        DialogResult = false;
    }

    private void IgnoreVersionButton_Click(object sender, RoutedEventArgs e)
    {
        SelectedAction = UpdatePromptAction.IgnoreVersion;
        DialogResult = true;
    }
}

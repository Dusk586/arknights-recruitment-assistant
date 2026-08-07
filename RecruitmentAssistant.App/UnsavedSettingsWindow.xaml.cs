using System.Windows;

namespace RecruitmentAssistant.App;

internal enum UnsavedSettingsAction
{
    ReturnToSettings,
    SaveAndClose,
    DiscardAndClose
}

public partial class UnsavedSettingsWindow : Window
{
    private UnsavedSettingsWindow()
    {
        InitializeComponent();
    }

    internal UnsavedSettingsAction SelectedAction { get; private set; } =
        UnsavedSettingsAction.ReturnToSettings;

    internal static UnsavedSettingsAction ShowFor(Window owner)
    {
        var window = new UnsavedSettingsWindow
        {
            Owner = owner
        };
        _ = window.ShowDialog();
        return window.SelectedAction;
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        SelectedAction = UnsavedSettingsAction.SaveAndClose;
        DialogResult = true;
    }

    private void DiscardButton_Click(object sender, RoutedEventArgs e)
    {
        SelectedAction = UnsavedSettingsAction.DiscardAndClose;
        DialogResult = true;
    }

    private void ReturnButton_Click(object sender, RoutedEventArgs e)
    {
        SelectedAction = UnsavedSettingsAction.ReturnToSettings;
        DialogResult = false;
    }
}

using System.Windows;

namespace RecruitmentAssistant.App;

public partial class ReleaseNotesWindow : Window
{
    public ReleaseNotesWindow()
    {
        InitializeComponent();
        VersionTextBlock.Text = ReleaseNotes.VersionText;
        ReleaseNoteItemsControl.ItemsSource = ReleaseNotes.Items;
    }

    internal static void ShowFor(Window owner)
    {
        var window = new ReleaseNotesWindow
        {
            Owner = owner
        };
        _ = window.ShowDialog();
    }
}

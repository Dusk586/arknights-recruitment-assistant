using System.Windows;

namespace RecruitmentAssistant.App;

public partial class ReleaseNotesWindow : Window
{
    public ReleaseNotesWindow()
        : this(ReleaseNotes.GetCurrent())
    {
    }

    private ReleaseNotesWindow(IReadOnlyList<ReleaseNoteVersion> notes)
    {
        InitializeComponent();
        ReleaseNoteItemsControl.ItemsSource = notes;
    }

    internal static void ShowFor(Window owner)
    {
        var window = new ReleaseNotesWindow
        {
            Owner = owner
        };
        _ = window.ShowDialog();
    }

    internal static void ShowForUpgrade(
        Window owner,
        string? lastShownVersion,
        string currentVersion)
    {
        var window = new ReleaseNotesWindow(
            ReleaseNotes.GetForUpgrade(lastShownVersion, currentVersion))
        {
            Owner = owner
        };
        _ = window.ShowDialog();
    }
}

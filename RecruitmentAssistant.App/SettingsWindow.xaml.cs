using System.Windows;

namespace RecruitmentAssistant.App;

public partial class SettingsWindow : Window
{
    private readonly AppSettings _settings;

    public SettingsWindow(AppSettings settings)
    {
        InitializeComponent();
        _settings = settings;
        HotkeyKeyComboBox.ItemsSource = Enumerable.Range('A', 26)
            .Select(value => ((char)value).ToString())
            .Concat(Enumerable.Range(1, 12).Select(value => $"F{value}"))
            .ToArray();
        FontSizeComboBox.SelectedValue = settings.FontSize.ToString();
        WindowPositionComboBox.SelectedValue = settings.WindowPosition.ToString();
        HotkeyEnabledCheckBox.IsChecked = settings.HotkeyEnabled;
        HotkeyModifiersComboBox.SelectedValue = settings.HotkeyModifiers;
        HotkeyKeyComboBox.SelectedItem = settings.HotkeyKey;
        OverlayEnabledCheckBox.IsChecked = settings.OverlayEnabled;
        OverlayPositionComboBox.SelectedValue = settings.OverlayPosition.ToString();
        OverlayAutoHideComboBox.SelectedValue =
            settings.OverlayAutoHideSeconds.ToString();
    }

    public AppSettings? SavedSettings { get; private set; }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!Enum.TryParse<AppFontSize>(
                FontSizeComboBox.SelectedValue as string,
                out var fontSize) ||
            !Enum.TryParse<InitialWindowPosition>(
                WindowPositionComboBox.SelectedValue as string,
                out var windowPosition))
        {
            return;
        }

        SavedSettings = _settings with
        {
            FontSize = fontSize,
            WindowPosition = windowPosition,
            HotkeyEnabled = HotkeyEnabledCheckBox.IsChecked == true,
            HotkeyModifiers =
                HotkeyModifiersComboBox.SelectedValue as string ?? "ControlShift",
            HotkeyKey = HotkeyKeyComboBox.SelectedItem as string ?? "R",
            OverlayEnabled = OverlayEnabledCheckBox.IsChecked == true,
            OverlayPosition = Enum.TryParse<OverlayPosition>(
                OverlayPositionComboBox.SelectedValue as string,
                out var overlayPosition)
                ? overlayPosition
                : OverlayPosition.TopRight,
            OverlayAutoHideSeconds = int.TryParse(
                OverlayAutoHideComboBox.SelectedValue as string,
                out var autoHideSeconds)
                ? autoHideSeconds
                : 10
        };
        DialogResult = true;
    }
}

using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using RecruitmentAssistant.Capture;
using WpfKeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace RecruitmentAssistant.App;

public partial class SettingsWindow : Window
{
    private readonly AppSettings _settings;
    private string _hotkeyModifiers;
    private string _hotkeyKey;
    private readonly WindowsGameWindowLocator _windowLocator = new();

    public SettingsWindow(AppSettings settings)
    {
        InitializeComponent();
        _settings = settings;
        _hotkeyModifiers = settings.HotkeyModifiers;
        _hotkeyKey = settings.HotkeyKey;
        ApplyFontSize(settings.FontSizePixels);
        FontSizeTextBox.Text = settings.FontSizePixels.ToString("0.#");
        HotkeyEnabledCheckBox.IsChecked = settings.HotkeyEnabled;
        UpdateHotkeyText();
        LoadTargetApplications();
    }

    public AppSettings? SavedSettings { get; private set; }

    private void ApplyFontSize(double requestedSize)
    {
        var bodySize = Math.Clamp(requestedSize, 8, 32);
        Resources["TitleFontSize"] = bodySize * 23d / 13d;
        Resources["LabelFontSize"] = bodySize * 14d / 13d;
        Resources["BodyFontSize"] = bodySize;
        Resources["NoteFontSize"] = bodySize * 12d / 13d;
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!double.TryParse(FontSizeTextBox.Text, out var fontSize) ||
            fontSize is < 8 or > 32)
        {
            System.Windows.MessageBox.Show(
                this,
                "文字サイズは8～32pxの数値で入力してください。",
                "設定を確認してください",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        if (TargetApplicationComboBox.SelectedItem is not
            TargetApplicationChoice selectedTarget)
        {
            System.Windows.MessageBox.Show(
                this,
                "解析する対象アプリを選択してください。",
                "設定を確認してください",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        SavedSettings = _settings with
        {
            FontSizePixels = fontSize,
            HotkeyEnabled = HotkeyEnabledCheckBox.IsChecked == true,
            HotkeyModifiers = _hotkeyModifiers,
            HotkeyKey = _hotkeyKey,
            TargetDisplayName = string.IsNullOrWhiteSpace(
                selectedTarget.ProcessName)
                ? ""
                : selectedTarget.DisplayName,
            TargetProcessName = selectedTarget.ProcessName,
            TargetWindowTitle = selectedTarget.WindowTitle
        };
        DialogResult = true;
    }

    private void RefreshApplicationsButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        LoadTargetApplications();
    }

    private void OpenStartupSettingsButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:startupapps")
            {
                UseShellExecute = true
            });
        }
        catch (Exception exception)
        {
            System.Windows.MessageBox.Show(
                this,
                $"Windowsの設定画面を開けませんでした。\n{exception.Message}",
                "設定を開けません",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void LoadTargetApplications()
    {
        var currentProcessId = Environment.ProcessId;
        var choices = _windowLocator.GetVisibleWindows()
            .Where(window => window.ProcessId != currentProcessId)
            .Select(window => new TargetApplicationChoice(
                window.WindowTitle,
                window.ProcessName,
                window.WindowTitle,
                true))
            .DistinctBy(choice =>
                $"{choice.ProcessName}\u001f{choice.WindowTitle}",
                StringComparer.OrdinalIgnoreCase)
            .ToList();

        var savedChoice = new TargetApplicationChoice(
            string.IsNullOrWhiteSpace(_settings.TargetDisplayName)
                ? "未設定"
                : _settings.TargetDisplayName,
            _settings.TargetProcessName,
            _settings.TargetWindowTitle,
            false);
        var selectedChoice = choices.FirstOrDefault(choice =>
            string.Equals(
                choice.ProcessName,
                savedChoice.ProcessName,
                StringComparison.OrdinalIgnoreCase) &&
            string.Equals(
                choice.WindowTitle,
                savedChoice.WindowTitle,
                StringComparison.Ordinal));

        if (selectedChoice is null)
        {
            choices.Insert(0, savedChoice);
            selectedChoice = choices[0];
        }

        TargetApplicationComboBox.ItemsSource = choices;
        TargetApplicationComboBox.SelectedItem = selectedChoice;
    }

    private void FontSizeTextBox_PreviewTextInput(
        object sender,
        TextCompositionEventArgs e)
    {
        e.Handled = e.Text.Any(character =>
            !char.IsDigit(character) && character != '.');
    }

    private void HotkeyInputTextBox_PreviewKeyDown(
        object sender,
        WpfKeyEventArgs e)
    {
        e.Handled = true;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.LeftCtrl or Key.RightCtrl or
            Key.LeftAlt or Key.RightAlt or
            Key.LeftShift or Key.RightShift)
        {
            return;
        }

        var modifiers = Keyboard.Modifiers;
        if (!modifiers.HasFlag(ModifierKeys.Control) &&
            !modifiers.HasFlag(ModifierKeys.Alt))
        {
            HotkeyInputTextBox.Text =
                "CtrlまたはAltと同時に押してください";
            return;
        }

        _hotkeyModifiers = string.Join(
            ",",
            new[]
            {
                modifiers.HasFlag(ModifierKeys.Control) ? "Control" : null,
                modifiers.HasFlag(ModifierKeys.Alt) ? "Alt" : null,
                modifiers.HasFlag(ModifierKeys.Shift) ? "Shift" : null
            }.Where(value => value is not null));
        _hotkeyKey = key.ToString();
        UpdateHotkeyText();
    }

    private void UpdateHotkeyText()
    {
        var labels = new List<string>();
        if (_hotkeyModifiers.Contains("Control", StringComparison.Ordinal))
        {
            labels.Add("Ctrl");
        }
        if (_hotkeyModifiers.Contains("Alt", StringComparison.Ordinal))
        {
            labels.Add("Alt");
        }
        if (_hotkeyModifiers.Contains("Shift", StringComparison.Ordinal))
        {
            labels.Add("Shift");
        }
        labels.Add(_hotkeyKey);
        HotkeyInputTextBox.Text = string.Join(" + ", labels);
    }
}

public sealed record TargetApplicationChoice(
    string DisplayName,
    string ProcessName,
    string WindowTitle,
    bool IsDetected)
{
    public string DisplayText =>
        string.IsNullOrWhiteSpace(ProcessName)
            ? "未設定"
            : $"{DisplayName}  [{ProcessName}.exe]" +
              (IsDetected ? "" : "（現在は未検出）");
}

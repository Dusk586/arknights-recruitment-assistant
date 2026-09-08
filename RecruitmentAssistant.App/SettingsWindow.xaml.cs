using System.Diagnostics;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using RecruitmentAssistant.Capture;
using WpfKeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace RecruitmentAssistant.App;

public partial class SettingsWindow : Window
{
    private const string StartupShortcutName = "公開求人アシスタント.lnk";
    private const string LatestReleasePageUrl =
        "https://github.com/Dusk586/arknights-recruitment-assistant/releases/latest";
    private const string SourceRepositoryUrl =
        "https://github.com/Dusk586/arknights-recruitment-assistant";
    private const string OperatorHistorySourceUrl =
        "https://arknights.wikiru.jp/?%E3%82%AA%E3%83%9A%E3%83%AC%E3%83%BC%E3%82%BF%E3%83%BC%E5%AE%9F%E8%A3%85%E5%B1%A5%E6%AD%B4";
    private readonly AppSettings _settings;
    private string _hotkeyModifiers;
    private string _hotkeyKey;
    private bool _allowClose;
    private readonly WindowsGameWindowLocator _windowLocator = new();

    public SettingsWindow(AppSettings settings)
    {
        InitializeComponent();
        _settings = settings;
        _hotkeyModifiers = settings.HotkeyModifiers;
        _hotkeyKey = settings.HotkeyKey;
        ApplyFontSize(settings.FontSizePixels);
        FontSizeTextBox.Text = settings.FontSizePixels.ToString("0.#");
        AutomaticMonitoringIntervalSecondsTextBox.Text =
            settings.AutomaticMonitoringIntervalSeconds.ToString();
        AutomaticReturnSecondsTextBox.Text =
            settings.AutomaticReturnSeconds.ToString();
        OverlayDisplaySecondsTextBox.Text =
            settings.OverlayDisplaySeconds.ToString();
        ThemeModeComboBox.ItemsSource = new[]
        {
            new ThemeModeChoice(
                AppThemeManager.SystemMode,
                "Windowsの設定に合わせる"),
            new ThemeModeChoice(AppThemeManager.LightMode, "ライト"),
            new ThemeModeChoice(AppThemeManager.DarkMode, "ダーク")
        };
        ThemeModeComboBox.SelectedValue = settings.ThemeMode;
        if (ThemeModeComboBox.SelectedIndex < 0)
        {
            ThemeModeComboBox.SelectedValue = AppThemeManager.SystemMode;
        }
        HotkeyEnabledCheckBox.IsChecked = settings.HotkeyEnabled;
        VersionSummaryTextBlock.Text =
            $"現在：v{GitHubReleaseChecker.CurrentVersionText}　最新：確認中…";
        UninstallSection.Visibility = InstallationContext.IsInstallerVersion()
            ? Visibility.Visible
            : Visibility.Collapsed;
        UpdateHotkeyText();
        LoadTargetApplications();
        Loaded += SettingsWindow_Loaded;
        Closing += SettingsWindow_Closing;
    }

    public AppSettings? SavedSettings { get; private set; }

    private async void SettingsWindow_Loaded(object sender, RoutedEventArgs e)
    {
        var checkResult = await GitHubReleaseChecker.CheckAsync();
        VersionSummaryTextBlock.Text = checkResult.Release is { } release
            ? $"現在：v{GitHubReleaseChecker.CurrentVersionText}　最新：{release.VersionText}"
            : $"現在：v{GitHubReleaseChecker.CurrentVersionText}　最新：取得できませんでした";
    }

    private void ShowReleaseNotesButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        ReleaseNotesWindow.ShowFor(this);
    }

    private void OpenDownloadPageButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        App.OpenReleasePage(LatestReleasePageUrl);
    }

    private void OpenOperatorHistorySourceButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        App.OpenReleasePage(OperatorHistorySourceUrl);
    }

    private void OpenSourceRepositoryButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        App.OpenReleasePage(SourceRepositoryUrl);
    }

    private void OpenLicenseButton_Click(object sender, RoutedEventArgs e)
    {
        OpenBundledDocument("LICENSE", "ライセンス");
    }

    private void OpenThirdPartyNoticesButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        OpenBundledDocument(
            "THIRD_PARTY_NOTICES.md",
            "第三者ソフトウェア通知");
    }

    private void OpenBundledDocument(string fileName, string displayName)
    {
        var filePath = Path.Combine(AppContext.BaseDirectory, fileName);
        try
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException(null, filePath);
            }

            Process.Start(new ProcessStartInfo(filePath)
            {
                UseShellExecute = true
            });
        }
        catch
        {
            System.Windows.MessageBox.Show(
                this,
                $"{displayName}を開けませんでした。",
                "ファイルを開けません",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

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
        if (!TryPrepareSavedSettings())
        {
            return;
        }

        _allowClose = true;
        DialogResult = true;
    }

    private bool TryPrepareSavedSettings()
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
            return false;
        }

        if (!int.TryParse(
                AutomaticMonitoringIntervalSecondsTextBox.Text,
                out var automaticMonitoringIntervalSeconds) ||
            automaticMonitoringIntervalSeconds is < 1 or > 30)
        {
            System.Windows.MessageBox.Show(
                this,
                "監視間隔は1～30秒の整数で入力してください。",
                "設定を確認してください",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return false;
        }

        if (!int.TryParse(
                AutomaticReturnSecondsTextBox.Text,
                out var automaticReturnSeconds) ||
            automaticReturnSeconds < 1)
        {
            System.Windows.MessageBox.Show(
                this,
                "通常モードへ戻るまでの時間は、1秒以上の整数で入力してください。",
                "設定を確認してください",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return false;
        }

        if (!int.TryParse(
                OverlayDisplaySecondsTextBox.Text,
                out var overlayDisplaySeconds) ||
            overlayDisplaySeconds < 1)
        {
            System.Windows.MessageBox.Show(
                this,
                "結果を前面に表示する時間は、1秒以上の整数で入力してください。",
                "設定を確認してください",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return false;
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
            return false;
        }

        SavedSettings = _settings with
        {
            FontSizePixels = fontSize,
            ThemeMode = ThemeModeComboBox.SelectedValue as string
                ?? AppThemeManager.SystemMode,
            AutomaticMonitoringIntervalSeconds =
                automaticMonitoringIntervalSeconds,
            AutomaticReturnSeconds = automaticReturnSeconds,
            OverlayDisplaySeconds = overlayDisplaySeconds,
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
        return true;
    }

    private void SettingsWindow_Closing(object? sender, CancelEventArgs e)
    {
        if (_allowClose || !HasUnsavedChanges())
        {
            return;
        }

        var action = UnsavedSettingsWindow.ShowFor(this);
        if (action == UnsavedSettingsAction.ReturnToSettings)
        {
            e.Cancel = true;
            return;
        }

        if (action == UnsavedSettingsAction.SaveAndClose &&
            !TryPrepareSavedSettings())
        {
            e.Cancel = true;
            return;
        }

        _allowClose = true;
    }

    private bool HasUnsavedChanges()
    {
        var selectedTarget = TargetApplicationComboBox.SelectedItem as
            TargetApplicationChoice;
        return FontSizeTextBox.Text != _settings.FontSizePixels.ToString("0.#") ||
               AutomaticMonitoringIntervalSecondsTextBox.Text !=
               _settings.AutomaticMonitoringIntervalSeconds.ToString() ||
               AutomaticReturnSecondsTextBox.Text !=
               _settings.AutomaticReturnSeconds.ToString() ||
               OverlayDisplaySecondsTextBox.Text !=
               _settings.OverlayDisplaySeconds.ToString() ||
               !string.Equals(
                   ThemeModeComboBox.SelectedValue as string,
                   _settings.ThemeMode,
                   StringComparison.Ordinal) ||
               HotkeyEnabledCheckBox.IsChecked != _settings.HotkeyEnabled ||
               !string.Equals(
                   _hotkeyModifiers,
                   _settings.HotkeyModifiers,
                   StringComparison.Ordinal) ||
               !string.Equals(
                   _hotkeyKey,
                   _settings.HotkeyKey,
                   StringComparison.Ordinal) ||
               !string.Equals(
                   selectedTarget?.ProcessName,
                   _settings.TargetProcessName,
                   StringComparison.OrdinalIgnoreCase) ||
               !string.Equals(
                   selectedTarget?.WindowTitle,
                   _settings.TargetWindowTitle,
                   StringComparison.Ordinal);
    }

    private void SecondsTextBox_PreviewTextInput(
        object sender,
        TextCompositionEventArgs e)
    {
        e.Handled = e.Text.Any(character => !char.IsDigit(character));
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
        _ = OpenWindowsSettings("ms-settings:startupapps");
    }

    private void RegisterStartupButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        var executablePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(executablePath) ||
            string.Equals(
                Path.GetFileName(executablePath),
                "dotnet.exe",
                StringComparison.OrdinalIgnoreCase) ||
            executablePath.Contains(
                $"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}Debug{Path.DirectorySeparatorChar}",
                StringComparison.OrdinalIgnoreCase))
        {
            System.Windows.MessageBox.Show(
                this,
                "開発用の起動状態では登録できません。ZIP版の実行ファイルから起動して、もう一度登録してください。",
                "スタートアップへ登録できません",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        object? shell = null;
        object? shortcut = null;
        try
        {
            var shellType = Type.GetTypeFromProgID("WScript.Shell")
                ?? throw new InvalidOperationException(
                    "Windowsのショートカット作成機能を利用できません。");
            shell = Activator.CreateInstance(shellType)
                ?? throw new InvalidOperationException(
                    "Windowsのショートカット作成機能を起動できません。");
            var shortcutPath = GetStartupShortcutPath();
            shortcut = shellType.InvokeMember(
                "CreateShortcut",
                System.Reflection.BindingFlags.InvokeMethod,
                null,
                shell,
                [shortcutPath]);
            if (shortcut is null)
            {
                throw new InvalidOperationException(
                    "スタートアップ用ショートカットを作成できません。");
            }

            var shortcutType = shortcut.GetType();
            shortcutType.InvokeMember(
                "TargetPath",
                System.Reflection.BindingFlags.SetProperty,
                null,
                shortcut,
                [executablePath]);
            shortcutType.InvokeMember(
                "WorkingDirectory",
                System.Reflection.BindingFlags.SetProperty,
                null,
                shortcut,
                [Path.GetDirectoryName(executablePath) ?? AppContext.BaseDirectory]);
            shortcutType.InvokeMember(
                "IconLocation",
                System.Reflection.BindingFlags.SetProperty,
                null,
                shortcut,
                [$"{executablePath},0"]);
            shortcutType.InvokeMember(
                "Save",
                System.Reflection.BindingFlags.InvokeMethod,
                null,
                shortcut,
                null);

            System.Windows.MessageBox.Show(
                this,
                "Windows起動時に公開求人アシスタントを起動するよう登録しました。",
                "スタートアップへ登録しました",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception exception)
        {
            ShowStartupOperationError("登録", exception);
        }
        finally
        {
            ReleaseComObject(shortcut);
            ReleaseComObject(shell);
        }
    }

    private void UnregisterStartupButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        try
        {
            var shortcutPath = GetStartupShortcutPath();
            if (!File.Exists(shortcutPath))
            {
                System.Windows.MessageBox.Show(
                    this,
                    "スタートアップへの登録は見つかりませんでした。",
                    "登録されていません",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            File.Delete(shortcutPath);
            System.Windows.MessageBox.Show(
                this,
                "スタートアップへの登録を解除しました。",
                "登録を解除しました",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception exception)
        {
            ShowStartupOperationError("解除", exception);
        }
    }

    private void UninstallApplicationButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        var result = System.Windows.MessageBox.Show(
            this,
            "公開求人アシスタントをアンインストールしますか？\n続行するとアプリを終了し、アンインストール確認画面を開きます。",
            "アンインストールの確認",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question,
            MessageBoxResult.No);
        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        var uninstallerPath = InstallationContext.GetUninstallerPath();
        if (uninstallerPath is null)
        {
            System.Windows.MessageBox.Show(
                this,
                "登録されているアンインストーラーを確認できませんでした。Windowsの「インストールされているアプリ」から削除してください。",
                "アンインストールを開始できません",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        try
        {
            LaunchUninstallerAfterExit(uninstallerPath);
            if (Owner is MainWindow mainWindow)
            {
                mainWindow.ExitForUninstall();
            }
            else
            {
                System.Windows.Application.Current.Shutdown();
            }
        }
        catch (Exception exception)
        {
            System.Windows.MessageBox.Show(
                this,
                $"アンインストーラーを起動できませんでした。\n{exception.Message}",
                "アンインストールを開始できません",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private static void LaunchUninstallerAfterExit(string uninstallerPath)
    {
        var escapedUninstallerPath = uninstallerPath.Replace("'", "''");
        var command =
            $"$process = Get-Process -Id {Environment.ProcessId} -ErrorAction SilentlyContinue; " +
            "if ($process) { $process.WaitForExit() }; " +
            $"Start-Process -FilePath '{escapedUninstallerPath}'";
        var processStartInfo = new ProcessStartInfo("powershell.exe")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };
        processStartInfo.ArgumentList.Add("-NoProfile");
        processStartInfo.ArgumentList.Add("-NonInteractive");
        processStartInfo.ArgumentList.Add("-WindowStyle");
        processStartInfo.ArgumentList.Add("Hidden");
        processStartInfo.ArgumentList.Add("-Command");
        processStartInfo.ArgumentList.Add(command);
        _ = Process.Start(processStartInfo)
            ?? throw new InvalidOperationException(
                "アンインストール待機処理を開始できません。");
    }

    private void OpenApplicationFolderButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        try
        {
            var executablePath = Environment.ProcessPath;
            var applicationDirectory = string.IsNullOrWhiteSpace(executablePath)
                ? AppContext.BaseDirectory
                : Path.GetDirectoryName(executablePath)
                  ?? AppContext.BaseDirectory;
            Process.Start(new ProcessStartInfo(applicationDirectory)
            {
                UseShellExecute = true
            });
        }
        catch (Exception exception)
        {
            System.Windows.MessageBox.Show(
                this,
                $"配置先を開けませんでした。\n{exception.Message}",
                "配置先を開けません",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private bool OpenWindowsSettings(string settingsUri)
    {
        try
        {
            Process.Start(new ProcessStartInfo(settingsUri)
            {
                UseShellExecute = true
            });
            return true;
        }
        catch (Exception exception)
        {
            System.Windows.MessageBox.Show(
                this,
                $"Windowsの設定画面を開けませんでした。\n{exception.Message}",
                "設定を開けません",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return false;
        }
    }

    private static string GetStartupShortcutPath()
    {
        var startupDirectory = Environment.GetFolderPath(
            Environment.SpecialFolder.Startup);
        return Path.Combine(startupDirectory, StartupShortcutName);
    }

    private void ShowStartupOperationError(
        string operationName,
        Exception exception)
    {
        System.Windows.MessageBox.Show(
            this,
            $"スタートアップへの{operationName}に失敗しました。\n{exception.Message}",
            $"スタートアップへ{operationName}できません",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
    }

    private static void ReleaseComObject(object? comObject)
    {
        if (comObject is not null && Marshal.IsComObject(comObject))
        {
            Marshal.FinalReleaseComObject(comObject);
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

    private void HotkeyInputTextBox_GotKeyboardFocus(
        object sender,
        KeyboardFocusChangedEventArgs e)
    {
        HotkeyInputTextBox.Background =
            new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(255, 244, 202));
        HotkeyInputTextBox.BorderBrush =
            new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(230, 184, 74));
        HotkeyInputTextBox.BorderThickness = new Thickness(2);
        HotkeyInputStatusTextBlock.Text =
            "キー入力を受付中です。使用するキーの組み合わせを押してください。";
        HotkeyInputStatusTextBlock.Foreground =
            new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(240, 199, 94));
    }

    private void HotkeyInputTextBox_LostKeyboardFocus(
        object sender,
        KeyboardFocusChangedEventArgs e)
    {
        HotkeyInputTextBox.ClearValue(BackgroundProperty);
        HotkeyInputTextBox.ClearValue(BorderBrushProperty);
        HotkeyInputTextBox.ClearValue(BorderThicknessProperty);
        HotkeyInputStatusTextBlock.Text =
            "入力欄を選び、使用するキーの組み合わせを押してください。CtrlまたはAltが必要です。";
        HotkeyInputStatusTextBlock.Foreground =
            new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(127, 140, 154));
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

public sealed record ThemeModeChoice(string Mode, string DisplayName);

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

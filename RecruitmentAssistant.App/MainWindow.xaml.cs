using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Interop;
using RecruitmentAssistant.Capture;
using Forms = System.Windows.Forms;
using Application = System.Windows.Application;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;

namespace RecruitmentAssistant.App;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    private readonly RecruitmentAnalysisService _analysisService = new();
    private readonly AppSettingsService _settingsService = new();
    private readonly CancellationTokenSource _lifetimeCancellation = new();
    private AppSettings _settings;
    private GlobalHotkeyService? _hotkeyService;
    private readonly Forms.NotifyIcon _trayIcon;
    private string _statusText = "";
    private Brush _statusBrush = new SolidColorBrush(Color.FromRgb(229, 169, 59));
    private bool _isAnalyzing;
    private bool _hasAnalyzed;
    private bool _allowApplicationExit;
    private bool _hasShownBackgroundNotice;
    private int? _monitoredProcessId;
    private CancellationTokenSource? _automaticMonitoringCancellation;
    private AutomaticOverlayWindow? _automaticOverlayWindow;
    private bool _isAutomaticMonitoring;
    private bool _hadCompleteRecognitionOnPreviousCycle;
    private string _lastAutomaticTagSignature = "";
    private Forms.ToolStripMenuItem _automaticModeMenuItem = null!;

    public MainWindow()
    {
        _settings = _settingsService.Load();
        _statusText = GetWaitingStatusText();
        InitializeComponent();
        _trayIcon = CreateTrayIcon();
        DataContext = this;
        ApplyFontSize();
        Loaded += MainWindow_Loaded;
        SourceInitialized += MainWindow_SourceInitialized;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<RecognizedTagItem> RecognizedTags { get; } = [];
    public ObservableCollection<RecruitmentResultItem> Results { get; } = [];

    public string StatusText
    {
        get => _statusText;
        private set => SetField(ref _statusText, value);
    }

    public Brush StatusBrush
    {
        get => _statusBrush;
        private set => SetField(ref _statusBrush, value);
    }

    public bool CanAnalyze => !_isAnalyzing;
    public string AnalyzeButtonText => _isAnalyzing ? "解析中…" : "解析";
    public bool HasRecognizedTags => RecognizedTags.Count > 0;
    public bool ShowInitialMessage => !_hasAnalyzed && !_isAnalyzing;
    public string InitialInstruction =>
        string.IsNullOrWhiteSpace(_settings.TargetDisplayName)
            ? "設定から解析する対象アプリを選択してください。"
            : $"{_settings.TargetDisplayName}で公開求人画面を開き、下のボタンを押してください。別のウィンドウが前面でも解析できます。";

    protected override void OnClosing(CancelEventArgs e)
    {
        SaveWindowPlacement();
        if (!_allowApplicationExit)
        {
            e.Cancel = true;
            Hide();
            ShowBackgroundNotice();
            return;
        }

        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        SaveWindowPlacement();
        SaveOverlayPlacement();
        _automaticMonitoringCancellation?.Cancel();
        _automaticMonitoringCancellation?.Dispose();
        _automaticMonitoringCancellation = null;
        _settingsService.Save(_settings);
        _hotkeyService?.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _lifetimeCancellation.Cancel();
        _lifetimeCancellation.Dispose();
        base.OnClosed(e);
    }

    private Forms.NotifyIcon CreateTrayIcon()
    {
        var resource = Application.GetResourceStream(
            new Uri("pack://application:,,,/Assets/app-icon.ico"))
            ?? throw new InvalidOperationException(
                "通知領域用のアイコンを読み込めませんでした。");
        using var stream = resource.Stream;
        using var sourceIcon = new System.Drawing.Icon(stream);

        var contextMenu = new Forms.ContextMenuStrip();
        contextMenu.Items.Add(
            "ウィンドウを表示",
            null,
            (_, _) => Dispatcher.Invoke(ShowNormalMode));
        contextMenu.Items.Add(
            "再解析",
            null,
            (_, _) => Dispatcher.Invoke(HandleHotkey));
        _automaticModeMenuItem = new Forms.ToolStripMenuItem(
            "自動監視を開始",
            null,
            (_, _) => Dispatcher.Invoke(ToggleAutomaticMonitoring));
        contextMenu.Items.Add(_automaticModeMenuItem);
        contextMenu.Items.Add(new Forms.ToolStripSeparator());
        contextMenu.Items.Add(
            "アプリを終了",
            null,
            (_, _) => Dispatcher.Invoke(ExitApplication));

        var trayIcon = new Forms.NotifyIcon
        {
            Icon = (System.Drawing.Icon)sourceIcon.Clone(),
            Text = "公開求人アシスタント",
            ContextMenuStrip = contextMenu,
            Visible = true
        };
        trayIcon.DoubleClick += (_, _) => Dispatcher.Invoke(ShowNormalMode);
        return trayIcon;
    }

    private void ShowBackgroundNotice()
    {
        if (_hasShownBackgroundNotice)
        {
            return;
        }

        _hasShownBackgroundNotice = true;
        _trayIcon.ShowBalloonTip(
            2500,
            "公開求人アシスタント",
            "バックグラウンドで動作しています。通知領域のアイコンまたはホットキーから再表示できます。",
            Forms.ToolTipIcon.Info);
    }

    private void SaveWindowPlacement()
    {
        var bounds = WindowState == WindowState.Normal
            ? new Rect(Left, Top, ActualWidth, ActualHeight)
            : RestoreBounds;
        _settings = _settings with
        {
            LastLeft = bounds.Left,
            LastTop = bounds.Top,
            LastWidth = bounds.Width,
            LastHeight = bounds.Height
        };
        _settingsService.Save(_settings);
    }

    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        _hotkeyService = new GlobalHotkeyService(
            new WindowInteropHelper(this).Handle,
            HandleHotkey);
        RegisterHotkey();
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        ApplyInitialWindowPosition();
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var settingsWindow = new SettingsWindow(_settings)
        {
            Owner = this
        };

        _ = settingsWindow.ShowDialog();
        if (settingsWindow.SavedSettings is null)
        {
            return;
        }

        _settings = settingsWindow.SavedSettings;
        _settingsService.Save(_settings);
        AppThemeManager.Apply(_settings.ThemeMode);
        ApplyFontSize();
        RegisterHotkey();
        OnPropertyChanged(nameof(InitialInstruction));
        if (!_hasAnalyzed)
        {
            StatusText = GetWaitingStatusText();
        }
    }

    internal bool IsUpdateVersionIgnored(string versionText) =>
        string.Equals(
            _settings.IgnoredUpdateVersion,
            versionText,
            StringComparison.OrdinalIgnoreCase);

    internal void IgnoreUpdateVersion(string versionText)
    {
        _settings = _settings with
        {
            IgnoredUpdateVersion = versionText
        };
        _settingsService.Save(_settings);
    }

    internal void ShowReleaseNotesIfNeeded()
    {
        var currentVersion = GitHubReleaseChecker.CurrentVersionText;
        if (string.Equals(
                _settings.LastShownReleaseNotesVersion,
                currentVersion,
                StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        ReleaseNotesWindow.ShowForUpgrade(
            this,
            _settings.LastShownReleaseNotesVersion,
            currentVersion);
        _settings = _settings with
        {
            LastShownReleaseNotesVersion = currentVersion
        };
        _settingsService.Save(_settings);
    }

    private void RegisterHotkey()
    {
        if (_hotkeyService?.Register(_settings) != false)
        {
            return;
        }

        StatusText = "ホットキーを登録できません。他のキー設定を選んでください";
        StatusBrush = new SolidColorBrush(Color.FromRgb(229, 169, 59));
    }

    private void ApplyFontSize()
    {
        var bodySize = Math.Clamp(_settings.FontSizePixels, 8, 32);
        Resources["TitleFontSize"] = bodySize * 25d / 13d;
        Resources["SectionFontSize"] = bodySize * 16d / 13d;
        Resources["BodyFontSize"] = bodySize;
        Resources["NoteFontSize"] = bodySize * 12d / 13d;
        Resources["ResultFontSize"] = bodySize * 15d / 13d;
        Resources["InitialFontSize"] = bodySize * 17d / 13d;
        Resources["BodyLineHeight"] = bodySize * 20d / 13d;
    }

    private void ApplyInitialWindowPosition()
    {
        var leftBoundary = SystemParameters.VirtualScreenLeft;
        var topBoundary = SystemParameters.VirtualScreenTop;
        var rightBoundary = leftBoundary + SystemParameters.VirtualScreenWidth;
        var bottomBoundary = topBoundary + SystemParameters.VirtualScreenHeight;
        Width = Math.Clamp(
            _settings.LastWidth,
            MinWidth,
            SystemParameters.VirtualScreenWidth);
        Height = Math.Clamp(
            _settings.LastHeight,
            MinHeight,
            SystemParameters.VirtualScreenHeight);

        Left = Math.Clamp(
            _settings.LastLeft ?? leftBoundary +
                (SystemParameters.VirtualScreenWidth - Width) / 2,
            leftBoundary,
            Math.Max(leftBoundary, rightBoundary - Width));
        Top = Math.Clamp(
            _settings.LastTop ?? topBoundary +
                (SystemParameters.VirtualScreenHeight - Height) / 2,
            topBoundary,
            Math.Max(topBoundary, bottomBoundary - Height));
    }

    private void HandleHotkey()
    {
        if (_isAutomaticMonitoring)
        {
            ReturnToNormalMode();
            return;
        }

        BringMainWindowToFront();
        _ = AnalyzeAsync();
    }

    private async void StartAutomaticMonitoringButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        await StartAutomaticMonitoringAsync();
    }

    private void ToggleAutomaticMonitoring()
    {
        if (_isAutomaticMonitoring)
        {
            ReturnToNormalMode();
        }
        else
        {
            _ = StartAutomaticMonitoringAsync();
        }
    }

    private async Task StartAutomaticMonitoringAsync()
    {
        if (_isAutomaticMonitoring)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(_settings.TargetProcessName))
        {
            StatusText = "設定から解析する対象アプリを選択してください";
            StatusBrush = new SolidColorBrush(Color.FromRgb(229, 169, 59));
            BringMainWindowToFront();
            return;
        }

        SaveWindowPlacement();
        _isAutomaticMonitoring = true;
        _automaticModeMenuItem.Text = "通常モードへ戻る";
        _automaticMonitoringCancellation =
            CancellationTokenSource.CreateLinkedTokenSource(
                _lifetimeCancellation.Token);
        Hide();
        _trayIcon.ShowBalloonTip(
            2500,
            "自動監視を開始しました",
            "5個の公開求人タグを認識すると、オーバーレイを表示します。",
            Forms.ToolTipIcon.Info);

        await MonitorRecruitmentScreenAsync(
            _automaticMonitoringCancellation.Token);
    }

    private async Task MonitorRecruitmentScreenAsync(
        CancellationToken cancellationToken)
    {
        var lastCompleteRecognition = DateTimeOffset.Now;
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    var analysis = await _analysisService
                        .AnalyzeForMonitoringAsync(_settings, cancellationToken);
                    StartTargetProcessMonitor(analysis.Target.ProcessId);
                    var recognizedCount = analysis.RecognizedTags.Count;
                    if (recognizedCount == 5)
                    {
                        lastCompleteRecognition = DateTimeOffset.Now;
                        var tagSignature = string.Join(
                            "\u001f",
                            analysis.RecognizedTags.Order(StringComparer.Ordinal));
                        var shouldPresent =
                            !_hadCompleteRecognitionOnPreviousCycle ||
                            !string.Equals(
                                _lastAutomaticTagSignature,
                                tagSignature,
                                StringComparison.Ordinal);
                        ShowOrUpdateAutomaticOverlay(
                            analysis,
                            shouldPresent);
                        _lastAutomaticTagSignature = tagSignature;
                        _hadCompleteRecognitionOnPreviousCycle = true;
                    }
                    else
                    {
                        _hadCompleteRecognitionOnPreviousCycle = false;
                        _automaticOverlayWindow?.UpdateMonitoringStatus(
                            recognizedCount);
                    }
                }
                catch (OperationCanceledException)
                    when (cancellationToken.IsCancellationRequested)
                {
                    return;
                }
                catch
                {
                    _hadCompleteRecognitionOnPreviousCycle = false;
                    _automaticOverlayWindow?.UpdateMonitoringUnavailable();
                }

                if (DateTimeOffset.Now - lastCompleteRecognition >=
                    TimeSpan.FromSeconds(_settings.AutomaticReturnSeconds))
                {
                    ReturnToNormalMode();
                    return;
                }

                await Task.Delay(
                    TimeSpan.FromSeconds(
                        _settings.AutomaticMonitoringIntervalSeconds),
                    cancellationToken);
            }
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private void ShowOrUpdateAutomaticOverlay(
        RecruitmentAnalysis analysis,
        bool shouldPresent)
    {
        var guaranteedResults = analysis.Results.Where(result =>
            !result.IsRobotResult &&
            result.Kind != RecruitmentAssistant.Core.RecruitmentMatchKind.CandidateList);
        IEnumerable<RecruitmentResultItem> robotResults =
            analysis.RecognizedTags.Contains(
                "ロボット",
                StringComparer.Ordinal)
            ? analysis.Results.Where(result => result.IsRobotResult)
            : Array.Empty<RecruitmentResultItem>();

        if (_automaticOverlayWindow is null)
        {
            _automaticOverlayWindow = new AutomaticOverlayWindow(_settings);
            _automaticOverlayWindow.MonitoringStopRequested += (_, _) =>
                ReturnToNormalMode();
            _automaticOverlayWindow.Closed += (_, _) =>
            {
                _automaticOverlayWindow = null;
            };
        }

        _automaticOverlayWindow.UpdateMonitoringStatus(5);
        _automaticOverlayWindow.UpdateResults(
            guaranteedResults,
            robotResults);
        if (shouldPresent)
        {
            _automaticOverlayWindow.PresentFor(
                TimeSpan.FromSeconds(_settings.OverlayDisplaySeconds));
        }
    }

    private void SaveOverlayPlacement()
    {
        if (_automaticOverlayWindow is null)
        {
            return;
        }

        _settings = _settings with
        {
            OverlayLeft = _automaticOverlayWindow.Left,
            OverlayTop = _automaticOverlayWindow.Top,
            OverlayWidth = _automaticOverlayWindow.PersistentWidth,
            OverlayHeight = _automaticOverlayWindow.PersistentHeight
        };
        _settingsService.Save(_settings);
    }

    private void ShowNormalMode()
    {
        if (_isAutomaticMonitoring)
        {
            ReturnToNormalMode();
        }
        else
        {
            BringMainWindowToFront();
        }
    }

    private void ReturnToNormalMode()
    {
        if (!_isAutomaticMonitoring)
        {
            BringMainWindowToFront();
            return;
        }

        SaveOverlayPlacement();
        _automaticMonitoringCancellation?.Cancel();
        _automaticMonitoringCancellation?.Dispose();
        _automaticMonitoringCancellation = null;
        _automaticOverlayWindow?.Close();
        _automaticOverlayWindow = null;
        _isAutomaticMonitoring = false;
        _hadCompleteRecognitionOnPreviousCycle = false;
        _lastAutomaticTagSignature = "";
        _automaticModeMenuItem.Text = "自動監視を開始";
        ApplyInitialWindowPosition();
        BringMainWindowToFront();
    }

    private async void AnalyzeButton_Click(object sender, RoutedEventArgs e)
    {
        await AnalyzeAsync();
    }

    private async Task AnalyzeAsync()
    {
        if (_isAnalyzing)
        {
            return;
        }

        SetAnalyzing(true);
        StatusText = string.IsNullOrWhiteSpace(_settings.TargetDisplayName)
            ? "対象アプリを確認しています…"
            : $"{_settings.TargetDisplayName}の画面を解析しています…";
        StatusBrush = new SolidColorBrush(Color.FromRgb(77, 166, 232));

        try
        {
            var analysis = await _analysisService.AnalyzeAsync(
                _settings,
                _lifetimeCancellation.Token);

            RecognizedTags.Clear();
            foreach (var tag in analysis.RecognizedTags)
            {
                RecognizedTags.Add(new RecognizedTagItem(tag));
            }
            OnPropertyChanged(nameof(HasRecognizedTags));

            Results.Clear();
            foreach (var result in analysis.Results)
            {
                Results.Add(result);
            }
            StartTargetProcessMonitor(analysis.Target.ProcessId);

            _hasAnalyzed = true;
            StatusText = analysis.HasAllTags
                ? "解析が完了しました"
                : $"{analysis.RecognizedTags.Count}/5個を認識しました。結果を確認してください";
            StatusBrush = analysis.HasAllTags
                ? new SolidColorBrush(Color.FromRgb(72, 190, 128))
                : new SolidColorBrush(Color.FromRgb(229, 169, 59));
            BringMainWindowToFront();
        }
        catch (OperationCanceledException) when (_lifetimeCancellation.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception)
        {
            _hasAnalyzed = true;
            RecognizedTags.Clear();
            Results.Clear();
            OnPropertyChanged(nameof(HasRecognizedTags));
            StatusText = exception.Message;
            StatusBrush = new SolidColorBrush(Color.FromRgb(224, 94, 94));
        }
        finally
        {
            SetAnalyzing(false);
        }
    }

    private void TagToggle_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not ToggleButton toggleButton ||
            toggleButton.DataContext is not RecognizedTagItem tag)
        {
            return;
        }

        UpdateTagSelection(tag, toggleButton.IsChecked == true);
    }

    internal void UpdateTagSelection(
        RecognizedTagItem tag,
        bool isSelected)
    {
        tag.IsSelected = isSelected;
        RefreshResults();
    }

    private void RefreshResults()
    {
        var selectedTags = RecognizedTags
            .Where(tag => tag.IsSelected)
            .Select(tag => tag.Name)
            .ToArray();

        Results.Clear();
        foreach (var result in _analysisService.BuildResults(selectedTags))
        {
            Results.Add(result);
        }

        StatusText = selectedTags.Length == 0
            ? "検索対象のタグがありません"
            : $"{selectedTags.Length}/{RecognizedTags.Count}個のタグを検索対象にしています";
        StatusBrush = selectedTags.Length == 0
            ? new SolidColorBrush(Color.FromRgb(229, 169, 59))
            : new SolidColorBrush(Color.FromRgb(72, 190, 128));
    }

    private void BringMainWindowToFront()
    {
        Show();
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
    }

    private void StartTargetProcessMonitor(int processId)
    {
        if (_monitoredProcessId == processId)
        {
            return;
        }

        _monitoredProcessId = processId;
        var monitor = new ProcessLifetimeMonitor(processId);
        monitor.GameExited += (_, _) =>
        {
            Dispatcher.Invoke(ExitApplication);
        };
        _ = MonitorTargetProcessAsync(monitor);
    }

    private async Task MonitorTargetProcessAsync(
        IGameLifetimeMonitor monitor)
    {
        try
        {
            await monitor.WaitForGameAsync(_lifetimeCancellation.Token);
        }
        catch (OperationCanceledException)
            when (_lifetimeCancellation.IsCancellationRequested)
        {
        }
    }

    private void ExitButton_Click(object sender, RoutedEventArgs e)
    {
        ExitApplication();
    }

    private void ExitApplication()
    {
        _automaticMonitoringCancellation?.Cancel();
        SaveOverlayPlacement();
        _allowApplicationExit = true;
        Application.Current.Shutdown();
    }

    public void ExitForUninstall()
    {
        ExitApplication();
    }

    private void SetAnalyzing(bool value)
    {
        _isAnalyzing = value;
        OnPropertyChanged(nameof(CanAnalyze));
        OnPropertyChanged(nameof(AnalyzeButtonText));
        OnPropertyChanged(nameof(ShowInitialMessage));
        OnPropertyChanged(nameof(HasRecognizedTags));
    }

    private bool SetField<T>(
        ref T field,
        T value,
        [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    }

    private string GetWaitingStatusText()
    {
        return string.IsNullOrWhiteSpace(_settings.TargetDisplayName)
            ? "解析する対象アプリが未設定です"
            : $"{_settings.TargetDisplayName}の公開求人画面を待っています";
    }
}

public sealed class RecognizedTagItem(string name) : INotifyPropertyChanged
{
    private bool _isSelected = true;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Name { get; } = name;

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
            {
                return;
            }

            _isSelected = value;
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }
}

public sealed class EmptyStringToVisibilityConverter : IValueConverter
{
    public object Convert(
        object value,
        Type targetType,
        object parameter,
        CultureInfo culture)
    {
        return string.IsNullOrWhiteSpace(value as string)
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    public object ConvertBack(
        object value,
        Type targetType,
        object parameter,
        CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

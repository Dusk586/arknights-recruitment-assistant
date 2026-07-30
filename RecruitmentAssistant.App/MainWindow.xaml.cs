using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Interop;

namespace RecruitmentAssistant.App;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    private readonly RecruitmentAnalysisService _analysisService = new();
    private readonly AppSettingsService _settingsService = new();
    private readonly CancellationTokenSource _lifetimeCancellation = new();
    private AppSettings _settings;
    private GlobalHotkeyService? _hotkeyService;
    private readonly OverlayWindow _overlayWindow;
    private string _statusText = "LDPlayerの公開求人画面を待っています";
    private Brush _statusBrush = new SolidColorBrush(Color.FromRgb(229, 169, 59));
    private bool _isAnalyzing;
    private bool _hasAnalyzed;

    public MainWindow()
    {
        _settings = _settingsService.Load();
        InitializeComponent();
        _overlayWindow = new OverlayWindow(this, _settings);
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
    public string AnalyzeButtonText => _isAnalyzing ? "解析中…" : _hasAnalyzed ? "もう一度解析" : "画面を解析";
    public bool HasRecognizedTags => RecognizedTags.Count > 0;
    public bool ShowInitialMessage => !_hasAnalyzed && !_isAnalyzing;

    protected override void OnClosed(EventArgs e)
    {
        _settings = _settings with
        {
            LastLeft = Left,
            LastTop = Top
        };
        _settingsService.Save(_settings);
        _hotkeyService?.Dispose();
        _overlayWindow.Close();
        _lifetimeCancellation.Cancel();
        _lifetimeCancellation.Dispose();
        base.OnClosed(e);
    }

    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        _hotkeyService = new GlobalHotkeyService(
            new WindowInteropHelper(this).Handle,
            () => _ = AnalyzeAsync());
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

        if (settingsWindow.ShowDialog() != true ||
            settingsWindow.SavedSettings is null)
        {
            return;
        }

        _settings = settingsWindow.SavedSettings;
        _settingsService.Save(_settings);
        ApplyFontSize();
        RegisterHotkey();
        _overlayWindow.UpdateSettings(_settings);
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
        var scale = _settings.FontSize switch
        {
            AppFontSize.Small => 0.88,
            AppFontSize.MediumSmall => 0.94,
            AppFontSize.Large => 1.18,
            AppFontSize.ExtraLarge => 1.35,
            _ => 1.0
        };

        Resources["TitleFontSize"] = 25d * scale;
        Resources["SectionFontSize"] = 16d * scale;
        Resources["BodyFontSize"] = 13d * scale;
        Resources["NoteFontSize"] = 12d * scale;
        Resources["ResultFontSize"] = 15d * scale;
        Resources["InitialFontSize"] = 17d * scale;
    }

    private void ApplyInitialWindowPosition()
    {
        var area = SystemParameters.WorkArea;
        const double margin = 16;

        (Left, Top) = _settings.WindowPosition switch
        {
            InitialWindowPosition.RememberLast
                when _settings.LastLeft is double left &&
                     _settings.LastTop is double top =>
                (
                    Math.Clamp(left, area.Left, Math.Max(area.Left, area.Right - ActualWidth)),
                    Math.Clamp(top, area.Top, Math.Max(area.Top, area.Bottom - ActualHeight))
                ),
            InitialWindowPosition.TopLeft => (area.Left + margin, area.Top + margin),
            InitialWindowPosition.TopRight => (area.Right - ActualWidth - margin, area.Top + margin),
            InitialWindowPosition.BottomLeft => (area.Left + margin, area.Bottom - ActualHeight - margin),
            InitialWindowPosition.BottomRight => (
                area.Right - ActualWidth - margin,
                area.Bottom - ActualHeight - margin),
            _ => (
                area.Left + (area.Width - ActualWidth) / 2,
                area.Top + (area.Height - ActualHeight) / 2)
        };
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
        StatusText = "LDPlayerの画面を解析しています…";
        StatusBrush = new SolidColorBrush(Color.FromRgb(77, 166, 232));

        try
        {
            var analysis = await _analysisService.AnalyzeAsync(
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
            _overlayWindow.ShowResults(
                analysis.RecognizedTags,
                analysis.Results);

            _hasAnalyzed = true;
            StatusText = analysis.HasAllTags
                ? $"{analysis.Target.WindowTitle}から5個のタグを認識しました"
                : $"{analysis.RecognizedTags.Count}/5個を認識しました。結果を確認してください";
            StatusBrush = analysis.HasAllTags
                ? new SolidColorBrush(Color.FromRgb(72, 190, 128))
                : new SolidColorBrush(Color.FromRgb(229, 169, 59));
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

        tag.IsSelected = toggleButton.IsChecked == true;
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
        _overlayWindow.ShowResults(selectedTags, Results);

        StatusText = selectedTags.Length == 0
            ? "検索対象のタグがありません"
            : $"{selectedTags.Length}/{RecognizedTags.Count}個のタグを検索対象にしています";
        StatusBrush = selectedTags.Length == 0
            ? new SolidColorBrush(Color.FromRgb(229, 169, 59))
            : new SolidColorBrush(Color.FromRgb(72, 190, 128));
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

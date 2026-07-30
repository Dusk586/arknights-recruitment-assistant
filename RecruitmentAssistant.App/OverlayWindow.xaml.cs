using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace RecruitmentAssistant.App;

public partial class OverlayWindow : Window
{
    private readonly MainWindow _mainWindow;
    private readonly DispatcherTimer _hideTimer = new();
    private AppSettings _settings;

    public OverlayWindow(MainWindow mainWindow, AppSettings settings)
    {
        InitializeComponent();
        _mainWindow = mainWindow;
        _settings = settings;
        DataContext = this;
        _hideTimer.Tick += HideTimer_Tick;
    }

    public string TagsText { get; private set; } = string.Empty;
    public ObservableCollection<RecruitmentResultItem> Results { get; } = [];

    public void UpdateSettings(AppSettings settings)
    {
        _settings = settings;
        if (!settings.OverlayEnabled)
        {
            Hide();
        }
    }

    public void ShowResults(
        IEnumerable<string> tags,
        IEnumerable<RecruitmentResultItem> results)
    {
        if (!_settings.OverlayEnabled)
        {
            return;
        }

        TagsText = string.Join(" / ", tags);
        Results.Clear();
        foreach (var result in results.Take(3))
        {
            Results.Add(result);
        }

        DataContext = null;
        DataContext = this;
        Show();
        UpdateLayout();
        PositionWindow();

        _hideTimer.Stop();
        if (_settings.OverlayAutoHideSeconds > 0)
        {
            _hideTimer.Interval = TimeSpan.FromSeconds(
                _settings.OverlayAutoHideSeconds);
            _hideTimer.Start();
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _hideTimer.Stop();
        base.OnClosed(e);
    }

    private void PositionWindow()
    {
        var area = SystemParameters.WorkArea;
        const double margin = 14;
        var height = ActualHeight > 0 ? ActualHeight : 360;

        (Left, Top) = _settings.OverlayPosition switch
        {
            OverlayPosition.TopLeft =>
                (area.Left + margin, area.Top + margin),
            OverlayPosition.BottomLeft =>
                (area.Left + margin, area.Bottom - height - margin),
            OverlayPosition.BottomRight =>
                (area.Right - Width - margin, area.Bottom - height - margin),
            _ =>
                (area.Right - Width - margin, area.Top + margin)
        };
    }

    private void HideTimer_Tick(object? sender, EventArgs e)
    {
        _hideTimer.Stop();
        Hide();
    }

    private void Content_MouseLeftButtonUp(
        object sender,
        MouseButtonEventArgs e)
    {
        _hideTimer.Stop();
        Hide();
        _mainWindow.Show();
        if (_mainWindow.WindowState == WindowState.Minimized)
        {
            _mainWindow.WindowState = WindowState.Normal;
        }

        _mainWindow.Activate();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        _hideTimer.Stop();
        Hide();
    }
}

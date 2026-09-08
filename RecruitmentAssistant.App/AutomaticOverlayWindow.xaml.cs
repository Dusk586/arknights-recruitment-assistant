using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;

namespace RecruitmentAssistant.App;

public partial class AutomaticOverlayWindow : Window, INotifyPropertyChanged
{
    private const double CompactWidth = 280;
    private const double CompactHeight = 120;
    private const double MinimumExpandedWidth = 320;
    private const double MinimumExpandedHeight = 180;
    private string _recognitionText = "監視中　認識 5/5";
    private Brush _recognitionBrush = new SolidColorBrush(
        Color.FromRgb(72, 190, 128));
    private readonly DispatcherTimer _displayTimer;
    private TimeSpan _remainingDisplayTime;
    private DateTimeOffset _lastTimerTick;
    private double _expandedWidth;
    private double _expandedHeight;
    private bool _isCompact;

    public AutomaticOverlayWindow(AppSettings settings)
    {
        InitializeComponent();
        DataContext = this;
        ApplyFontSize(settings.FontSizePixels);
        ApplyPlacement(settings);
        _displayTimer = new DispatcherTimer(
            TimeSpan.FromMilliseconds(100),
            DispatcherPriority.Background,
            DisplayTimer_Tick,
            Dispatcher);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? MonitoringStopRequested;

    public ObservableCollection<AutomaticOverlayResultItem> GuaranteedResults { get; } = [];
    public ObservableCollection<AutomaticOverlayResultItem> RobotResults { get; } = [];

    public string RecognitionText
    {
        get => _recognitionText;
        private set => SetField(ref _recognitionText, value);
    }

    public Brush RecognitionBrush
    {
        get => _recognitionBrush;
        private set => SetField(ref _recognitionBrush, value);
    }

    public bool HasGuaranteedResults => GuaranteedResults.Count > 0;
    public bool HasRobotResults => RobotResults.Count > 0;
    public bool HasNoResults => !HasGuaranteedResults && !HasRobotResults;
    public double PersistentWidth => _expandedWidth;
    public double PersistentHeight => _expandedHeight;
    public void UpdateMonitoringStatus(int recognizedCount)
    {
        var isComplete = recognizedCount == 5;
        RecognitionText = isComplete
            ? "監視中　認識 5/5"
            : $"監視中　認識 {recognizedCount}/5";
        RecognitionBrush = new SolidColorBrush(isComplete
            ? Color.FromRgb(72, 190, 128)
            : Color.FromRgb(229, 169, 59));
    }

    public void UpdateMonitoringUnavailable()
    {
        RecognitionText = "監視中　画面取得待機";
        RecognitionBrush = new SolidColorBrush(Color.FromRgb(229, 169, 59));
    }

    public void UpdateResults(
        IEnumerable<RecruitmentResultItem> guaranteedResults,
        IEnumerable<RecruitmentResultItem> robotResults)
    {
        ReplaceResults(GuaranteedResults, guaranteedResults);
        ReplaceResults(RobotResults, robotResults);
        OnPropertyChanged(nameof(HasGuaranteedResults));
        OnPropertyChanged(nameof(HasRobotResults));
        OnPropertyChanged(nameof(HasNoResults));
        SetCompactMode(HasNoResults);
    }

    public void PresentFor(TimeSpan displayTime)
    {
        _remainingDisplayTime = displayTime;
        _lastTimerTick = DateTimeOffset.Now;
        Topmost = true;
        if (!IsVisible)
        {
            Show();
        }

        _displayTimer.Start();
    }

    private static void ReplaceResults(
        ObservableCollection<AutomaticOverlayResultItem> destination,
        IEnumerable<RecruitmentResultItem> source)
    {
        destination.Clear();
        foreach (var result in source)
        {
            destination.Add(new AutomaticOverlayResultItem(
                result.OverlaySelectedTags,
                result.OverlayCandidates));
        }
    }

    private void ApplyPlacement(AppSettings settings)
    {
        _expandedWidth = Math.Clamp(
            settings.OverlayWidth,
            MinimumExpandedWidth,
            SystemParameters.VirtualScreenWidth);
        _expandedHeight = Math.Clamp(
            settings.OverlayHeight,
            MinimumExpandedHeight,
            SystemParameters.VirtualScreenHeight);
        Width = _expandedWidth;
        Height = _expandedHeight;

        var leftBoundary = SystemParameters.VirtualScreenLeft;
        var topBoundary = SystemParameters.VirtualScreenTop;
        var rightBoundary = leftBoundary + SystemParameters.VirtualScreenWidth;
        var bottomBoundary = topBoundary + SystemParameters.VirtualScreenHeight;
        Left = Math.Clamp(
            settings.OverlayLeft ?? rightBoundary - Width - 24,
            leftBoundary,
            Math.Max(leftBoundary, rightBoundary - Width));
        Top = Math.Clamp(
            settings.OverlayTop ?? topBoundary + 24,
            topBoundary,
            Math.Max(topBoundary, bottomBoundary - Height));
    }

    private void ApplyFontSize(double requestedSize)
    {
        var bodySize = Math.Clamp(requestedSize, 8, 32);
        Resources["SectionFontSize"] = bodySize * 16d / 13d;
        Resources["BodyFontSize"] = bodySize;
        Resources["NoteFontSize"] = bodySize * 12d / 13d;
    }

    private void DragArea_MouseLeftButtonDown(
        object sender,
        MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void ResizeThumb_DragDelta(
        object sender,
        DragDeltaEventArgs e)
    {
        _expandedWidth = Math.Clamp(
            ActualWidth + e.HorizontalChange,
            MinimumExpandedWidth,
            SystemParameters.VirtualScreenWidth);
        _expandedHeight = Math.Clamp(
            ActualHeight + e.VerticalChange,
            MinimumExpandedHeight,
            SystemParameters.VirtualScreenHeight);
        Width = _expandedWidth;
        Height = _expandedHeight;
        KeepInsideVirtualScreen();
    }

    private void StopMonitoringButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        MonitoringStopRequested?.Invoke(this, EventArgs.Empty);
    }

    private void SetCompactMode(bool compact)
    {
        if (_isCompact == compact)
        {
            return;
        }

        if (compact)
        {
            if (ActualWidth >= MinimumExpandedWidth &&
                ActualHeight >= MinimumExpandedHeight)
            {
                _expandedWidth = ActualWidth;
                _expandedHeight = ActualHeight;
            }
            Width = CompactWidth;
            Height = CompactHeight;
            ResizeThumb.Visibility = Visibility.Collapsed;
        }
        else
        {
            Width = _expandedWidth;
            Height = _expandedHeight;
            ResizeThumb.Visibility = Visibility.Visible;
        }

        _isCompact = compact;
        KeepInsideVirtualScreen();
    }

    private void KeepInsideVirtualScreen()
    {
        var leftBoundary = SystemParameters.VirtualScreenLeft;
        var topBoundary = SystemParameters.VirtualScreenTop;
        var rightBoundary = leftBoundary + SystemParameters.VirtualScreenWidth;
        var bottomBoundary = topBoundary + SystemParameters.VirtualScreenHeight;
        Left = Math.Clamp(
            Left,
            leftBoundary,
            Math.Max(leftBoundary, rightBoundary - Width));
        Top = Math.Clamp(
            Top,
            topBoundary,
            Math.Max(topBoundary, bottomBoundary - Height));
    }

    private void DisplayTimer_Tick(object? sender, EventArgs e)
    {
        var now = DateTimeOffset.Now;
        if (IsMouseOver)
        {
            _lastTimerTick = now;
            return;
        }

        _remainingDisplayTime -= now - _lastTimerTick;
        _lastTimerTick = now;
        if (_remainingDisplayTime > TimeSpan.Zero)
        {
            return;
        }

        _displayTimer.Stop();
        Topmost = false;
        Hide();
    }

    protected override void OnClosed(EventArgs e)
    {
        _displayTimer.Stop();
        base.OnClosed(e);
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

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

}

public sealed record AutomaticOverlayResultItem(
    string SelectedTags,
    string Candidates);

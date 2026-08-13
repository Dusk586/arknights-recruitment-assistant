using System.IO;
using System.Text.Json;

namespace RecruitmentAssistant.App;

public sealed record AppSettings
{
    public double FontSizePixels { get; init; } = 13;
    public string ThemeMode { get; init; } = AppThemeManager.SystemMode;
    public bool HotkeyEnabled { get; init; } = true;
    public string HotkeyModifiers { get; init; } = "ControlShift";
    public string HotkeyKey { get; init; } = "R";
    public string TargetDisplayName { get; init; } = "アークナイツ";
    public string TargetProcessName { get; init; } = "Arknights";
    public string TargetWindowTitle { get; init; } = "アークナイツ";
    public string IgnoredUpdateVersion { get; init; } = "";
    public string LastShownReleaseNotesVersion { get; init; } = "";
    public int AutomaticMonitoringIntervalSeconds { get; init; } = 2;
    public int AutomaticReturnSeconds { get; init; } = 300;
    public int OverlayDisplaySeconds { get; init; } = 3;
    public double? OverlayLeft { get; init; }
    public double? OverlayTop { get; init; }
    public double OverlayWidth { get; init; } = 420;
    public double OverlayHeight { get; init; } = 420;
    public double? LastLeft { get; init; }
    public double? LastTop { get; init; }
    public double LastWidth { get; init; } = 520;
    public double LastHeight { get; init; } = 700;
}

public sealed class AppSettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _settingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "RecruitmentAssistant",
        "settings.json");

    public AppSettings Load()
    {
        try
        {
            return File.Exists(_settingsPath)
                ? JsonSerializer.Deserialize<AppSettings>(
                      File.ReadAllText(_settingsPath),
                      JsonOptions) ?? new AppSettings()
                : new AppSettings();
        }
        catch (JsonException)
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        var directory = Path.GetDirectoryName(_settingsPath)!;
        Directory.CreateDirectory(directory);
        File.WriteAllText(
            _settingsPath,
            JsonSerializer.Serialize(settings, JsonOptions));
    }
}

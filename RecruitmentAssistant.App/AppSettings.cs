using System.IO;
using System.Text.Json;

namespace RecruitmentAssistant.App;

public enum AppFontSize
{
    Small,
    MediumSmall,
    Standard,
    Large,
    ExtraLarge
}

public enum InitialWindowPosition
{
    Center,
    RememberLast,
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight
}

public enum OverlayPosition
{
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight
}

public sealed record AppSettings
{
    public AppFontSize FontSize { get; init; } = AppFontSize.Standard;
    public InitialWindowPosition WindowPosition { get; init; } = InitialWindowPosition.Center;
    public bool HotkeyEnabled { get; init; } = true;
    public string HotkeyModifiers { get; init; } = "ControlShift";
    public string HotkeyKey { get; init; } = "R";
    public bool OverlayEnabled { get; init; } = true;
    public OverlayPosition OverlayPosition { get; init; } = OverlayPosition.TopRight;
    public int OverlayAutoHideSeconds { get; init; } = 10;
    public double? LastLeft { get; init; }
    public double? LastTop { get; init; }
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

using Microsoft.Win32;
using System.Windows;
using System.Windows.Media;

namespace RecruitmentAssistant.App;

public static class AppThemeManager
{
    public const string SystemMode = "System";
    public const string LightMode = "Light";
    public const string DarkMode = "Dark";

    private static readonly IReadOnlyDictionary<string, string> DarkColors =
        new Dictionary<string, string>
        {
            ["WindowBackgroundBrush"] = "#0D1219",
            ["OverlayBackgroundBrush"] = "#F20D1219",
            ["SurfaceBrush"] = "#18212D",
            ["SurfaceAltBrush"] = "#141C26",
            ["SurfaceMutedBrush"] = "#263343",
            ["PrimaryTextBrush"] = "#F4F7FA",
            ["SecondaryTextBrush"] = "#DCE3EA",
            ["ResultTextBrush"] = "#AEBAC7",
            ["MutedTextBrush"] = "#8996A6",
            ["NoteTextBrush"] = "#7F8C9A",
            ["AccentBrush"] = "#E6B84A",
            ["AccentTextBrush"] = "#F0C75E",
            ["ButtonTextBrush"] = "#111820",
            ["ActionBrush"] = "#294E6B",
            ["ActionTextBrush"] = "#FFFFFF",
            ["MainActionBrush"] = "#294E6B",
            ["MainActionTextBrush"] = "#FFFFFF",
            ["OverlayBorderBrush"] = "#22D6E7",
            ["RobotAccentBrush"] = "#67D5C0",
            ["TagBackgroundBrush"] = "#151D27",
            ["TagForegroundBrush"] = "#758190",
            ["TagSelectedBackgroundBrush"] = "#2E4053",
            ["ControlBorderBrush"] = "#3A4A5D",
            ["DangerBrush"] = "#5A3034",
            ["DangerTextBrush"] = "#F4F7FA"
        };

    private static readonly IReadOnlyDictionary<string, string> LightColors =
        new Dictionary<string, string>
        {
            ["WindowBackgroundBrush"] = "#F4F7FA",
            ["OverlayBackgroundBrush"] = "#F7F4F7FA",
            ["SurfaceBrush"] = "#FFFFFF",
            ["SurfaceAltBrush"] = "#E9EEF4",
            ["SurfaceMutedBrush"] = "#DCE5EE",
            ["PrimaryTextBrush"] = "#17202A",
            ["SecondaryTextBrush"] = "#2F3B47",
            ["ResultTextBrush"] = "#43515F",
            ["MutedTextBrush"] = "#596878",
            ["NoteTextBrush"] = "#6C7987",
            ["AccentBrush"] = "#E6B84A",
            ["AccentTextBrush"] = "#8A5D00",
            ["ButtonTextBrush"] = "#111820",
            ["ActionBrush"] = "#356B91",
            ["ActionTextBrush"] = "#FFFFFF",
            ["MainActionBrush"] = "#58758A",
            ["MainActionTextBrush"] = "#FFFFFF",
            ["OverlayBorderBrush"] = "#0796A8",
            ["RobotAccentBrush"] = "#177967",
            ["TagBackgroundBrush"] = "#E7EDF3",
            ["TagForegroundBrush"] = "#536170",
            ["TagSelectedBackgroundBrush"] = "#B9DDEA",
            ["ControlBorderBrush"] = "#BAC7D3",
            ["DangerBrush"] = "#8A3D43",
            ["DangerTextBrush"] = "#FFFFFF"
        };

    public static void Apply(string? requestedMode)
    {
        var useLightTheme = requestedMode switch
        {
            LightMode => true,
            DarkMode => false,
            _ => WindowsUsesLightTheme()
        };
        var colors = useLightTheme ? LightColors : DarkColors;
        foreach (var (resourceKey, colorText) in colors)
        {
            var brush = new SolidColorBrush(
                (System.Windows.Media.Color)
                System.Windows.Media.ColorConverter.ConvertFromString(
                    colorText));
            brush.Freeze();
            System.Windows.Application.Current.Resources[resourceKey] = brush;
        }
    }

    private static bool WindowsUsesLightTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is not int value ||
                   value != 0;
        }
        catch
        {
            return true;
        }
    }
}

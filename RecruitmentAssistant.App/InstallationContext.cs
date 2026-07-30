using System.IO;
using Microsoft.Win32;

namespace RecruitmentAssistant.App;

/// <summary>
/// 現在起動しているアプリがインストーラー版か判定します。
/// </summary>
internal static class InstallationContext
{
    public static bool IsInstallerVersion()
    {
        const string installerRegistryPath =
            @"Software\RecruitmentAssistant";
        using var registryKey = Registry.CurrentUser.OpenSubKey(
            installerRegistryPath);
        var installedExecutable =
            registryKey?.GetValue("InstalledExecutable") as string;
        var currentExecutable = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(installedExecutable) ||
            string.IsNullOrWhiteSpace(currentExecutable))
        {
            return false;
        }

        try
        {
            return string.Equals(
                Path.GetFullPath(installedExecutable),
                Path.GetFullPath(currentExecutable),
                StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public static string? GetUninstallerPath()
    {
        const string installerRegistryPath =
            @"Software\RecruitmentAssistant";
        using var registryKey = Registry.CurrentUser.OpenSubKey(
            installerRegistryPath);
        var uninstallerPath =
            registryKey?.GetValue("UninstallerExecutable") as string;
        var currentExecutable = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(uninstallerPath) ||
            string.IsNullOrWhiteSpace(currentExecutable))
        {
            return null;
        }

        try
        {
            var fullUninstallerPath = Path.GetFullPath(uninstallerPath);
            var applicationDirectory = Path.GetDirectoryName(
                Path.GetFullPath(currentExecutable));
            var uninstallerDirectory = Path.GetDirectoryName(
                fullUninstallerPath);
            var uninstallerName = Path.GetFileName(fullUninstallerPath);
            return string.Equals(
                       applicationDirectory,
                       uninstallerDirectory,
                       StringComparison.OrdinalIgnoreCase) &&
                   uninstallerName.StartsWith(
                       "unins",
                       StringComparison.OrdinalIgnoreCase) &&
                   uninstallerName.EndsWith(
                       ".exe",
                       StringComparison.OrdinalIgnoreCase) &&
                   File.Exists(fullUninstallerPath)
                ? fullUninstallerPath
                : null;
        }
        catch
        {
            return null;
        }
    }
}

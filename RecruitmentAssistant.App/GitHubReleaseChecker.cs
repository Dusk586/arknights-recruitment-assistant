using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RecruitmentAssistant.App;

/// <summary>
/// GitHub上の最新リリースが現在のアプリより新しいか確認します。
/// </summary>
internal static class GitHubReleaseChecker
{
    private const string LatestReleaseApiUrl =
        "https://api.github.com/repos/Dusk586/arknights-recruitment-assistant/releases/latest";
    private static readonly HttpClient HttpClient = CreateHttpClient();

    public static async Task<AvailableRelease?> CheckAsync()
    {
        try
        {
            using var cancellationSource = new CancellationTokenSource(
                TimeSpan.FromSeconds(5));
            using var response = await HttpClient.GetAsync(
                LatestReleaseApiUrl,
                cancellationSource.Token);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            await using var responseStream = await response.Content
                .ReadAsStreamAsync(cancellationSource.Token);
            var release = await JsonSerializer.DeserializeAsync<GitHubRelease>(
                responseStream,
                cancellationToken: cancellationSource.Token);
            if (release is null ||
                !TryParseVersion(release.TagName, out var latestVersion) ||
                !Uri.TryCreate(
                    release.HtmlUrl,
                    UriKind.Absolute,
                    out var releasePageUri) ||
                releasePageUri.Scheme is not ("https" or "http"))
            {
                return null;
            }

            var currentVersion = Assembly.GetEntryAssembly()?
                .GetName()
                .Version;
            if (currentVersion is null || latestVersion <= currentVersion)
            {
                return null;
            }

            return new AvailableRelease(
                release.TagName,
                releasePageUri.AbsoluteUri);
        }
        catch
        {
            // 通信失敗やGitHub側の応答異常は通知せず、通常起動を続けます。
            return null;
        }
    }

    private static bool TryParseVersion(
        string? versionText,
        out Version version)
    {
        var normalizedVersion = versionText?.Trim().TrimStart('v', 'V');
        var suffixIndex = normalizedVersion?.IndexOf('-') ?? -1;
        if (suffixIndex >= 0)
        {
            normalizedVersion = normalizedVersion![..suffixIndex];
        }

        return Version.TryParse(normalizedVersion, out version!);
    }

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient();
        var applicationVersion = Assembly.GetExecutingAssembly()
            .GetName()
            .Version?
            .ToString(3) ?? "unknown";
        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            $"ArknightsRecruitmentAssistant/{applicationVersion}");
        client.DefaultRequestHeaders.Accept.ParseAdd(
            "application/vnd.github+json");
        return client;
    }

    private sealed record GitHubRelease(
        [property: JsonPropertyName("tag_name")]
        string TagName,
        [property: JsonPropertyName("html_url")]
        string HtmlUrl);
}

internal sealed record AvailableRelease(
    string VersionText,
    string PageUrl);

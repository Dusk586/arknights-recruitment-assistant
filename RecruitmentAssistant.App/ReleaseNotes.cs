namespace RecruitmentAssistant.App;

/// <summary>
/// アプリ内に表示する現在のバージョンの主な変更点です。
/// リリース時には利用者に影響する項目だけを簡潔に更新します。
/// </summary>
internal static class ReleaseNotes
{
    internal static string VersionText =>
        $"v{GitHubReleaseChecker.CurrentVersionText}";

    internal static IReadOnlyList<string> Items { get; } =
    [
        "新規利用時の解析対象として、PC版アークナイツをあらかじめ設定するようにしました。"
    ];
}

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
        "自動監視オーバーレイを追加しました。",
        "ライト／ダークモードを追加しました。",
        "公開求人タグの認識精度と結果表示を改善しました。",
        "更新通知から、あとで確認するか対象バージョンを無視できるようになりました。"
    ];
}

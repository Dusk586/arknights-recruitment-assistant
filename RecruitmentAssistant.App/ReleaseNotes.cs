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
        "Windows Graphics Captureに対応し、DirectX描画の画面取得を改善しました。",
        "Windows Graphics Captureを利用できない環境では、従来の画面取得方式へ自動的に切り替わります。",
        "自動監視の間隔を1～30秒の範囲で設定できるようになりました。"
    ];
}

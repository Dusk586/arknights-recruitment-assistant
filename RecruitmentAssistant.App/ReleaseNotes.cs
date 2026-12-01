namespace RecruitmentAssistant.App;

/// <summary>
/// アプリ内に表示するバージョン別の主な変更点を管理します。
/// 新しい版を公開するときは、履歴の末尾へ項目を追加します。
/// </summary>
internal static class ReleaseNotes
{
    private static readonly IReadOnlyList<ReleaseNoteVersion> History =
    [
        new(
            new Version(1, 0, 0),
            [
                "Windows Graphics Captureに対応し、DirectX描画の画面取得を改善しました。",
                "Windows Graphics Captureを利用できない環境では、従来の画面取得方式へ自動的に切り替わるようにしました。",
                "自動監視の間隔を1～30秒の範囲で設定できるようにしました。"
            ]),
        new(
            new Version(1, 0, 1),
            [
                "新規利用時の解析対象として、PC版アークナイツをあらかじめ設定するようにしました。"
            ]),
        new(
            new Version(1, 0, 2),
            [
                "設定画面をカテゴリ別のタブに整理し、アプリ情報や参照資料を確認できるようにしました。",
                "自動監視オーバーレイに、認識数や画面取得待機中などの監視状態を表示するようにしました。",
                "複数のバージョンを飛ばして更新した場合も、未確認の変更点をまとめて表示するようにしました。"
            ]),
        new(
            new Version(1, 0, 3),
            [
                "公開求人の対象にパラスとGALLUS²を追加しました。2026年10月14日16時以降、自動的に検索対象へ加わります。"
            ]),
        new(
            new Version(1, 0, 4),
            [
                "上級エリートとエリートが正しく認識されない問題を修正しました。",
                "その他の公開求人タグについても、認識精度と安定性を改善しました。"
            ])
    ];

    internal static IReadOnlyList<ReleaseNoteVersion> GetCurrent() =>
        GetForUpgrade(null, GitHubReleaseChecker.CurrentVersionText);

    internal static IReadOnlyList<ReleaseNoteVersion> GetForUpgrade(
        string? lastShownVersion,
        string currentVersion)
    {
        if (!TryParseVersion(currentVersion, out var current))
        {
            return [];
        }

        var currentNotes = History
            .Where(notes => notes.Version == current)
            .ToArray();

        // 初回利用や古い設定では全履歴を並べず、現在版だけを案内します。
        if (!TryParseVersion(lastShownVersion, out var lastShown))
        {
            return currentNotes;
        }

        return History
            .Where(notes => notes.Version > lastShown && notes.Version <= current)
            .OrderBy(notes => notes.Version)
            .ToArray();
    }

    private static bool TryParseVersion(string? text, out Version version) =>
        Version.TryParse(text?.Trim().TrimStart('v', 'V'), out version!);
}

internal sealed record ReleaseNoteVersion(
    Version Version,
    IReadOnlyList<string> Items)
{
    public string VersionText => $"v{Version.ToString(3)}";
}

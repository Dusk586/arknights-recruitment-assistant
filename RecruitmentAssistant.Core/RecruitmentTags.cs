namespace RecruitmentAssistant.Core;

public static class RecruitmentTags
{
    public static IReadOnlyList<string> All { get; } =
    [
        "ロボット",
        "エリート",
        "上級エリート",
        "先鋒",
        "前衛",
        "狙撃",
        "術師",
        "重装",
        "医療",
        "補助",
        "特殊",
        "近距離",
        "遠距離",
        "初期",
        "火力",
        "生存",
        "防御",
        "治療",
        "支援",
        "範囲攻撃",
        "減速",
        "牽制",
        "弱化",
        "COST回復",
        "強制移動",
        "爆発力",
        "召喚",
        "高速再配置",
        "元素"
    ];

    private static readonly IReadOnlyDictionary<string, string> Aliases =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["先鋒タイプ"] = "先鋒",
            ["前衛タイプ"] = "前衛",
            ["狙撃タイプ"] = "狙撃",
            ["術師タイプ"] = "術師",
            ["重装タイプ"] = "重装",
            ["医療タイプ"] = "医療",
            ["補助タイプ"] = "補助",
            ["特殊タイプ"] = "特殊",
            // Windows OCRがゲーム内フォントの「治療」をこの形で誤認識することがあります。
            ["ムロ"] = "治療",
            ["COST回復"] = "COST回復"
        };

    public static IReadOnlyList<string> NormalizeRecognizedText(
        IEnumerable<string> recognizedLines)
    {
        var normalizedLines = recognizedLines
            .Select(Compact)
            .Where(line => line.Length > 0)
            .ToArray();

        var results = new List<string>();
        var candidates = Aliases
            .Concat(All.ToDictionary(tag => tag, tag => tag, StringComparer.OrdinalIgnoreCase))
            .OrderByDescending(pair => Compact(pair.Key).Length);

        foreach (var line in normalizedLines)
        {
            var matchedAliases = new List<string>();

            foreach (var (alias, canonical) in candidates)
            {
                var compactAlias = Compact(alias);
                if (!line.Contains(compactAlias, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                // 長いタグ名に含まれる短いタグを、別の認識結果として追加しない。
                // 例: 「上級エリート」に一致した後の「エリート」は無視する。
                if (matchedAliases.Any(matchedAlias =>
                        matchedAlias.Contains(compactAlias, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                matchedAliases.Add(compactAlias);
                if (!results.Contains(canonical, StringComparer.Ordinal))
                {
                    results.Add(canonical);
                }
            }
        }

        return results;
    }

    private static string Compact(string value)
    {
        return new string(value
            .Where(character =>
                !char.IsWhiteSpace(character) &&
                character is not '・' and not ':' and not '：')
            .ToArray());
    }
}

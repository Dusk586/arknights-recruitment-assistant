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
            // 黄色い文字と格子背景の影響で「エ」が「工」になることがあります。
            ["上級工リート"] = "上級エリート",
            ["工リート"] = "エリート",
            ["ェリート"] = "エリート",
            // 濁点が欠け、「ボ」が「ポ」になることがあります。
            ["ロポット"] = "ロボット",
            // Windows OCRがゲーム内フォントの「治療」をこの形で誤認識することがあります。
            ["ムロ"] = "治療",
            ["COST回復"] = "COST回復"
        };

    private static readonly IReadOnlyDictionary<string, string> ExactAliases =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // 短い別の文字列に含まれやすいため、行全体が「治」の場合だけ補正します。
            ["治"] = "治療"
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
            if (ExactAliases.TryGetValue(line, out var exactCanonical) &&
                !results.Contains(exactCanonical, StringComparer.Ordinal))
            {
                results.Add(exactCanonical);
            }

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

    public static bool TryNormalizeSingleTag(
        string recognizedText,
        out string? canonicalTag)
    {
        canonicalTag = null;
        var exactMatches = NormalizeRecognizedText([recognizedText]);
        if (exactMatches.Count == 1)
        {
            canonicalTag = exactMatches[0];
            return true;
        }

        if (exactMatches.Count > 1)
        {
            return false;
        }

        var comparisonText = NormalizeForComparison(recognizedText);
        if (comparisonText.Length == 0)
        {
            return false;
        }

        var fuzzyMatches = All
            .Where(tag =>
                LevenshteinDistance(
                    comparisonText,
                    NormalizeForComparison(tag)) == 1)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (fuzzyMatches.Length != 1)
        {
            return false;
        }

        canonicalTag = fuzzyMatches[0];
        return true;
    }

    private static string NormalizeForComparison(string value)
    {
        var compact = Compact(value)
            .Replace("タイプ", string.Empty, StringComparison.OrdinalIgnoreCase);
        return new string(compact
            .Where(char.IsLetterOrDigit)
            .ToArray());
    }

    private static int LevenshteinDistance(string left, string right)
    {
        var previous = Enumerable.Range(0, right.Length + 1).ToArray();
        var current = new int[right.Length + 1];

        for (var leftIndex = 1; leftIndex <= left.Length; leftIndex++)
        {
            current[0] = leftIndex;
            for (var rightIndex = 1; rightIndex <= right.Length; rightIndex++)
            {
                var substitutionCost =
                    left[leftIndex - 1] == right[rightIndex - 1] ? 0 : 1;
                current[rightIndex] = Math.Min(
                    Math.Min(
                        current[rightIndex - 1] + 1,
                        previous[rightIndex] + 1),
                    previous[rightIndex - 1] + substitutionCost);
            }

            (previous, current) = (current, previous);
        }

        return previous[right.Length];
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

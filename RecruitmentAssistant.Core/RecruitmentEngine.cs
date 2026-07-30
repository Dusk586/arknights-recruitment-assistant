namespace RecruitmentAssistant.Core;

public sealed class RecruitmentEngine
{
    private readonly Func<DateTimeOffset> _currentTimeProvider;

    public RecruitmentEngine(
        Func<DateTimeOffset>? currentTimeProvider = null)
    {
        _currentTimeProvider =
            currentTimeProvider ?? (() => DateTimeOffset.Now);
    }

    public IReadOnlyList<RecruitmentMatch> FindMatches(
        IEnumerable<string> recognizedTags,
        IEnumerable<Operator> operators)
    {
        var tags = recognizedTags
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var currentTime = _currentTimeProvider();
        var recruitable = operators
            .Where(op =>
                op.IsRecruitable &&
                (op.AvailableFrom is null ||
                 op.AvailableFrom <= currentTime))
            .ToArray();
        var matches = new List<RecruitmentMatch>();

        for (var size = 1; size <= Math.Min(3, tags.Length); size++)
        {
            foreach (var combination in Combinations(tags, size))
            {
                var candidates = recruitable
                    .Where(op =>
                        IsEligibleForCombination(op, combination) &&
                        combination.All(op.Tags.Contains))
                    .OrderByDescending(op => op.Rarity)
                    .ThenBy(op => op.Name, StringComparer.Ordinal)
                    .ToArray();

                if (candidates.Length > 0)
                {
                    matches.Add(new RecruitmentMatch(combination, candidates));
                }
            }
        }

        return matches
            .OrderByDescending(match => match.MinimumRarity)
            .ThenBy(match => match.Candidates.Count)
            .ThenByDescending(match => match.SelectedTags.Count)
            .ToArray();
    }

    private static bool IsEligibleForCombination(
        Operator operatorData,
        IReadOnlyList<string> selectedTags)
    {
        if (operatorData.Rarity == 6 &&
            !selectedTags.Contains("上級エリート", StringComparer.Ordinal))
        {
            return false;
        }

        return true;
    }

    private static IEnumerable<IReadOnlyList<string>> Combinations(
        IReadOnlyList<string> source,
        int size,
        int start = 0,
        IReadOnlyList<string>? prefix = null)
    {
        prefix ??= [];

        if (prefix.Count == size)
        {
            yield return prefix;
            yield break;
        }

        for (var index = start; index <= source.Count - (size - prefix.Count); index++)
        {
            foreach (var result in Combinations(
                         source,
                         size,
                         index + 1,
                         prefix.Append(source[index]).ToArray()))
            {
                yield return result;
            }
        }
    }
}

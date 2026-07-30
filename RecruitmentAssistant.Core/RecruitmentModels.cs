namespace RecruitmentAssistant.Core;

public sealed record Operator(
    string Name,
    int Rarity,
    IReadOnlySet<string> Tags,
    bool IsRecruitable = true,
    DateTimeOffset? AvailableFrom = null);

public sealed record RecruitmentMatch(
    IReadOnlyList<string> SelectedTags,
    IReadOnlyList<Operator> Candidates)
{
    public int MinimumRarity => Candidates.Count == 0 ? 0 : Candidates.Min(x => x.Rarity);
}

public sealed record AnalysisResult(
    IReadOnlyList<string> RecognizedTags,
    IReadOnlyList<RecruitmentMatch> Matches,
    DateTimeOffset AnalyzedAt);

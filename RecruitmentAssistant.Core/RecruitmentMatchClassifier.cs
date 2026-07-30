namespace RecruitmentAssistant.Core;

public enum RecruitmentMatchKind
{
    OperatorGuaranteed,
    RarityGuaranteed,
    CandidateList
}

public sealed record RecruitmentMatchPresentation(
    RecruitmentMatchKind Kind,
    string Label);

public static class RecruitmentMatchClassifier
{
    public static RecruitmentMatchPresentation Classify(RecruitmentMatch match)
    {
        var guaranteedCandidates = match.SelectedTags.Contains(
            "ロボット",
            StringComparer.Ordinal)
            ? match.Candidates
            : match.Candidates.Where(candidate => candidate.Rarity != 1).ToArray();

        if (guaranteedCandidates.Count == 1 &&
            guaranteedCandidates[0].Rarity >= 4)
        {
            var candidate = guaranteedCandidates[0];
            return new RecruitmentMatchPresentation(
                RecruitmentMatchKind.OperatorGuaranteed,
                $"★{candidate.Rarity} {candidate.Name} 確定");
        }

        var minimumGuaranteedRarity = guaranteedCandidates.Count == 0
            ? 0
            : guaranteedCandidates.Min(candidate => candidate.Rarity);
        if (minimumGuaranteedRarity >= 4)
        {
            var rarities = guaranteedCandidates
                .Select(candidate => candidate.Rarity)
                .Distinct()
                .ToArray();
            var label = rarities.Length == 1
                ? $"★{rarities[0]}確定"
                : $"★{minimumGuaranteedRarity}以上確定";

            return new RecruitmentMatchPresentation(
                RecruitmentMatchKind.RarityGuaranteed,
                label);
        }

        return new RecruitmentMatchPresentation(
            RecruitmentMatchKind.CandidateList,
            string.Empty);
    }
}

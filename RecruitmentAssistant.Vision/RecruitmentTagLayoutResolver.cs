using RecruitmentAssistant.Core;

namespace RecruitmentAssistant.Vision;

public sealed record RecruitmentTagSlotRegion(
    int Index,
    double LeftRatio,
    double TopRatio,
    double WidthRatio,
    double HeightRatio);

public sealed record PositionedRecruitmentTag(
    int SlotIndex,
    string Text,
    RecognizedTextBounds Bounds);

public static class RecruitmentTagLayoutResolver
{
    public static IReadOnlyList<RecruitmentTagSlotRegion> Slots { get; } =
    [
        new(0, 0.285, 0.48, 0.125, 0.11),
        new(1, 0.410, 0.48, 0.130, 0.11),
        new(2, 0.540, 0.48, 0.130, 0.11),
        new(3, 0.285, 0.59, 0.125, 0.11),
        new(4, 0.410, 0.59, 0.130, 0.11)
    ];

    public static IReadOnlyList<PositionedRecruitmentTag> Resolve(
        int frameWidth,
        int frameHeight,
        IReadOnlyList<IReadOnlyList<RecognizedTextLine>> individualSlotLines,
        IReadOnlyList<RecognizedTextLine> fullFrameLines)
    {
        if (individualSlotLines.Count != Slots.Count)
        {
            throw new ArgumentException(
                $"個別OCRは{Slots.Count}枠分必要です。",
                nameof(individualSlotLines));
        }

        var fullFrameBySlot = fullFrameLines
            .Where(line => line.Bounds is not null)
            .Select(line => new
            {
                Line = line,
                Slot = FindSlot(line.Bounds!, frameWidth, frameHeight)
            })
            .Where(item => item.Slot is not null)
            .GroupBy(item => item.Slot!.Index)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<RecognizedTextLine>)group
                    .Select(item => item.Line)
                    .ToArray());

        var resolved = new List<PositionedRecruitmentTag>(Slots.Count);
        foreach (var slot in Slots)
        {
            var individualCandidates = ResolveCandidates(individualSlotLines[slot.Index]);
            var fullCandidates = fullFrameBySlot.TryGetValue(slot.Index, out var fullLines)
                ? ResolveCandidates(fullLines)
                : [];
            var candidates = individualCandidates
                .Concat(fullCandidates)
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            if (candidates.Length == 0)
            {
                throw new InvalidOperationException(
                    $"公開求人タグ{slot.Index + 1}を認識できませんでした。");
            }

            if (candidates.Length > 1)
            {
                throw new InvalidOperationException(
                    $"公開求人タグ{slot.Index + 1}に複数の候補があります: " +
                    string.Join(" / ", candidates));
            }

            resolved.Add(new PositionedRecruitmentTag(
                slot.Index,
                candidates[0],
                ToPixelBounds(slot, frameWidth, frameHeight)));
        }

        var duplicateTags = resolved
            .GroupBy(tag => tag.Text, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToArray();
        if (duplicateTags.Length > 0)
        {
            throw new InvalidOperationException(
                "同じ公開求人タグが複数の枠に割り当てられました: " +
                string.Join(" / ", duplicateTags));
        }

        return resolved;
    }

    private static IReadOnlyList<string> ResolveCandidates(
        IReadOnlyList<RecognizedTextLine> lines)
    {
        if (lines.Count == 0)
        {
            return [];
        }

        var orderedTexts = lines
            .OrderBy(line => line.Bounds?.Top ?? 0)
            .ThenBy(line => line.Bounds?.Left ?? 0)
            .Select(line => line.Text)
            .Where(text => !string.IsNullOrWhiteSpace(text))
            .ToArray();
        var recognizedForms = orderedTexts
            .Append(string.Concat(orderedTexts))
            .Distinct(StringComparer.OrdinalIgnoreCase);

        var candidates = new List<string>();
        foreach (var recognizedForm in recognizedForms)
        {
            if (RecruitmentTags.TryNormalizeSingleTag(
                    recognizedForm,
                    out var canonicalTag) &&
                canonicalTag is not null &&
                !candidates.Contains(canonicalTag, StringComparer.Ordinal))
            {
                candidates.Add(canonicalTag);
            }
        }

        return candidates;
    }

    private static RecruitmentTagSlotRegion? FindSlot(
        RecognizedTextBounds bounds,
        int frameWidth,
        int frameHeight)
    {
        var centerX = bounds.CenterX / frameWidth;
        var centerY = bounds.CenterY / frameHeight;
        return Slots.SingleOrDefault(slot =>
            centerX >= slot.LeftRatio &&
            centerX < slot.LeftRatio + slot.WidthRatio &&
            centerY >= slot.TopRatio &&
            centerY < slot.TopRatio + slot.HeightRatio);
    }

    private static RecognizedTextBounds ToPixelBounds(
        RecruitmentTagSlotRegion slot,
        int frameWidth,
        int frameHeight) =>
        new(
            frameWidth * slot.LeftRatio,
            frameHeight * slot.TopRatio,
            frameWidth * slot.WidthRatio,
            frameHeight * slot.HeightRatio);
}

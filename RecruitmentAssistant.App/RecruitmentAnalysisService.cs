using System.IO;
using System.Text.Json;
using RecruitmentAssistant.Capture;
using RecruitmentAssistant.Core;
using RecruitmentAssistant.Vision;

namespace RecruitmentAssistant.App;

public sealed record RecruitmentAnalysis(
    GameWindowInfo Target,
    IReadOnlyList<string> RecognizedTags,
    IReadOnlyList<RecruitmentResultItem> Results,
    bool HasAllTags);

public sealed record RecruitmentResultItem(
    string Label,
    string SelectedTags,
    string Candidates,
    RecruitmentMatchKind Kind,
    int GuaranteedRarity);

public sealed class RecruitmentAnalysisService
{
    private sealed record PresentedMatch(
        RecruitmentMatch Match,
        RecruitmentMatchPresentation Presentation);

    private readonly WindowsGameWindowLocator _windowLocator = new();
    private readonly GdiWindowCaptureService _captureService = new();
    private readonly WindowsOcrService _ocrService = new();
    private readonly RecruitmentEngine _engine = new();
    private readonly OperatorCatalog _catalog = OperatorCatalogLoader.LoadEmbedded();

    public async Task<RecruitmentAnalysis> AnalyzeAsync(
        CancellationToken cancellationToken)
    {
        var profile = LoadTargetProfiles()
                          .FirstOrDefault(item => item.Id == "ldplayer")
                      ?? throw new InvalidOperationException(
                          "LDPlayerの検出設定が見つかりません。");

        var target = _windowLocator.FindGameWindow(profile)
                     ?? throw new InvalidOperationException(
                         "LDPlayerを検出できませんでした。");

        var frame = await _captureService.CaptureAsync(
            target.Handle,
            cancellationToken);
        var recognizedLines = await _ocrService.ReadAsync(
            frame,
            cancellationToken);
        var recognizedTags = RecruitmentTags.NormalizeRecognizedText(
            recognizedLines.Select(line => line.Text));

        if (recognizedTags.Count == 0)
        {
            throw new InvalidOperationException(
                "公開求人タグを認識できませんでした。公開求人画面を開いて再試行してください。");
        }

        var results = BuildResults(recognizedTags);

        return new RecruitmentAnalysis(
            target,
            recognizedTags,
            results,
            recognizedTags.Count == 5);
    }

    public IReadOnlyList<RecruitmentResultItem> BuildResults(
        IEnumerable<string> selectedTags)
    {
        var matches = _engine.FindMatches(selectedTags, _catalog.Operators);
        var presentedMatches = matches
            .Select(match => new PresentedMatch(
                match,
                RecruitmentMatchClassifier.Classify(match)))
            .Where(item =>
                item.Presentation.Kind != RecruitmentMatchKind.CandidateList ||
                item.Match.SelectedTags.Count >= 2 ||
                item.Match.Candidates.Any(candidate => candidate.Rarity == 1))
            .ToArray();

        return presentedMatches
            .GroupBy(ResultIdentity)
            .Select(group => new
            {
                Item = group.First(),
                TagCombinations = RemoveRedundantTagCombinations(
                    group.Select(item => item.Match.SelectedTags))
            })
            .OrderBy(item => DisplayPriority(
                item.Item.Presentation.Kind,
                item.Item.Match.SelectedTags))
            .ThenBy(item => KindPriority(item.Item.Presentation.Kind))
            .ThenByDescending(item => item.Item.Match.MinimumRarity)
            .ThenBy(item => item.Item.Match.Candidates.Count)
            .Take(10)
            .Select(item => new RecruitmentResultItem(
                item.Item.Presentation.Label,
                string.Join(
                    " / ",
                    item.TagCombinations.Select(tags => string.Join(" + ", tags))),
                FormatCandidates(item.Item.Match.Candidates),
                item.Item.Presentation.Kind,
                item.Item.Match.MinimumRarity))
            .ToArray();
    }

    private static string ResultIdentity(PresentedMatch item)
    {
        return string.Join(
            "\u001f",
            item.Presentation.Kind,
            item.Presentation.Label,
            string.Join(
                "\u001e",
                item.Match.Candidates
                    .OrderBy(candidate => candidate.Name, StringComparer.Ordinal)
                    .Select(candidate => $"{candidate.Rarity}:{candidate.Name}")));
    }

    private static IReadOnlyList<IReadOnlyList<string>> RemoveRedundantTagCombinations(
        IEnumerable<IReadOnlyList<string>> combinations)
    {
        var distinct = combinations
            .DistinctBy(tags => string.Join("\u001f", tags.Order(StringComparer.Ordinal)))
            .OrderBy(tags => tags.Count)
            .ThenBy(tags => string.Join("\u001f", tags), StringComparer.Ordinal)
            .ToArray();

        return distinct
            .Where(tags => !distinct.Any(other =>
                other.Count < tags.Count &&
                other.All(tag => tags.Contains(tag, StringComparer.Ordinal))))
            .ToArray();
    }

    private static IReadOnlyList<GameTargetProfile> LoadTargetProfiles()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "target-profiles.json");
        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                "検出対象の設定ファイルが見つかりません。",
                path);
        }

        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<GameTargetProfile[]>(
                   json,
                   new JsonSerializerOptions
                   {
                       PropertyNameCaseInsensitive = true
                   })
               ?? [];
    }

    private static string FormatCandidates(IReadOnlyList<Operator> candidates)
    {
        return string.Join(
            Environment.NewLine,
            candidates
                .GroupBy(candidate => candidate.Rarity)
                .OrderByDescending(group => group.Key)
                .Select(group =>
                    $"★{group.Key}  {string.Join(" / ", group.Select(candidate => candidate.Name))}"));
    }

    private static int KindPriority(RecruitmentMatchKind kind)
    {
        return kind switch
        {
            RecruitmentMatchKind.OperatorGuaranteed => 0,
            RecruitmentMatchKind.RarityGuaranteed => 1,
            _ => 2
        };
    }

    private static int DisplayPriority(
        RecruitmentMatchKind kind,
        IReadOnlyList<string> selectedTags)
    {
        if (kind != RecruitmentMatchKind.CandidateList)
        {
            return 0;
        }

        return selectedTags.Contains("初期", StringComparer.Ordinal)
            ? 2
            : 1;
    }
}

using System.Text.RegularExpressions;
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
    int GuaranteedRarity,
    bool IsRobotResult,
    string OverlaySelectedTags,
    string OverlayCandidates);

public sealed class RecruitmentAnalysisService
{
    private const int StableRecognitionAttemptCount = 5;
    private static readonly TimeSpan StableRecognitionInterval =
        TimeSpan.FromMilliseconds(150);

    private sealed record PresentedMatch(
        RecruitmentMatch Match,
        RecruitmentMatchPresentation Presentation);

    private readonly WindowsGameWindowLocator _windowLocator = new();
    private readonly WindowCaptureService _captureService = new();
    private readonly WindowsOcrService _ocrService = new();
    private readonly RecruitmentEngine _engine = new();
    private readonly OperatorCatalog _catalog = OperatorCatalogLoader.LoadEmbedded();

    public async Task<RecruitmentAnalysis> AnalyzeAsync(
        AppSettings settings,
        CancellationToken cancellationToken)
    {
        var analysis = await AnalyzeCoreAsync(settings, cancellationToken);
        if (analysis.RecognizedTags.Count == 0)
        {
            throw new InvalidOperationException(
                "公開求人タグを認識できませんでした。公開求人画面を開いて再試行してください。");
        }

        return analysis;
    }

    public Task<RecruitmentAnalysis> AnalyzeForMonitoringAsync(
        AppSettings settings,
        CancellationToken cancellationToken) =>
        AnalyzeCoreAsync(settings, cancellationToken);

    private async Task<RecruitmentAnalysis> AnalyzeCoreAsync(
        AppSettings settings,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settings.TargetProcessName))
        {
            throw new InvalidOperationException(
                "解析する対象アプリが未設定です。設定から対象アプリを選択してください。");
        }

        var profile = new GameTargetProfile(
            "user-selected",
            settings.TargetDisplayName,
            [settings.TargetProcessName],
            string.IsNullOrWhiteSpace(settings.TargetWindowTitle)
                ? []
                : [$"^{Regex.Escape(settings.TargetWindowTitle)}$"],
            null);

        var target = _windowLocator.FindGameWindow(profile)
                     ?? throw new InvalidOperationException(
                         $"{GetTargetName(settings)}を検出できませんでした。設定から対象アプリを確認してください。");

        var recognizedTags = await RecognizeStableTagsAsync(
            target,
            cancellationToken);

        var results = BuildResults(recognizedTags);

        return new RecruitmentAnalysis(
            target,
            recognizedTags,
            results,
            recognizedTags.Count == 5);
    }

    private async Task<IReadOnlyList<string>> RecognizeStableTagsAsync(
        GameWindowInfo target,
        CancellationToken cancellationToken)
    {
        var stabilityTracker = new TagRecognitionStabilityTracker();
        Exception? lastRecognitionError = null;

        for (var attempt = 0;
             attempt < StableRecognitionAttemptCount;
             attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var frame = await _captureService.CaptureAsync(
                    target.Handle,
                    cancellationToken);
                var recognizedLines = await _ocrService.ReadAsync(
                    frame,
                    cancellationToken);
                var recognizedTags = recognizedLines
                    .Select(line => line.Text)
                    .ToArray();
                if (stabilityTracker.Observe(recognizedTags))
                {
                    return recognizedTags;
                }
            }
            catch (InvalidOperationException exception)
            {
                lastRecognitionError = exception;
                stabilityTracker.Reset();
            }

            if (attempt + 1 < StableRecognitionAttemptCount)
            {
                await Task.Delay(
                    StableRecognitionInterval,
                    cancellationToken);
            }
        }

        throw new InvalidOperationException(
            "公開求人タグが安定しませんでした。同じ5タグを2回連続で認識できませんでした。",
            lastRecognitionError);
    }

    private static string GetTargetName(AppSettings settings)
    {
        return string.IsNullOrWhiteSpace(settings.TargetDisplayName)
            ? "対象アプリ"
            : settings.TargetDisplayName;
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
            .Select(item =>
            {
                var isRobotResult = item.TagCombinations.Any(tags =>
                    tags.Contains("ロボット", StringComparer.Ordinal));
                var overlayTagCombinations = isRobotResult
                    ? item.TagCombinations.Where(tags =>
                        tags.Contains("ロボット", StringComparer.Ordinal))
                    : item.TagCombinations;
                var overlayCandidates = isRobotResult
                    ? item.Item.Match.Candidates.Where(candidate =>
                        candidate.Rarity == 1)
                    : item.Item.Match.Candidates.Where(candidate =>
                        candidate.Rarity >= 4);

                return new RecruitmentResultItem(
                    item.Item.Presentation.Label,
                    FormatTagCombinations(item.TagCombinations),
                    FormatCandidates(item.Item.Match.Candidates),
                    item.Item.Presentation.Kind,
                    GetGuaranteedRarity(item.Item.Match, isRobotResult),
                    isRobotResult,
                    FormatTagCombinations(overlayTagCombinations),
                    FormatCandidates(overlayCandidates));
            })
            .ToArray();
    }

    private static string FormatTagCombinations(
        IEnumerable<IReadOnlyList<string>> combinations) =>
        string.Join(
            " / ",
            combinations.Select(tags => string.Join(" + ", tags)));

    private static int GetGuaranteedRarity(
        RecruitmentMatch match,
        bool isRobotResult)
    {
        var candidates = isRobotResult
            ? match.Candidates.Where(candidate => candidate.Rarity == 1)
            : match.Candidates.Where(candidate => candidate.Rarity != 1);
        return candidates.Select(candidate => candidate.Rarity)
            .DefaultIfEmpty(0)
            .Min();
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

    private static string FormatCandidates(IEnumerable<Operator> candidates)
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

public sealed class TagRecognitionStabilityTracker
{
    private IReadOnlyList<string>? _previousTags;

    public bool Observe(IReadOnlyList<string> tags)
    {
        if (tags.Count != 5 ||
            tags.Distinct(StringComparer.Ordinal).Count() != 5)
        {
            Reset();
            return false;
        }

        var isStable = _previousTags is not null &&
                       _previousTags.SequenceEqual(tags, StringComparer.Ordinal);
        _previousTags = tags.ToArray();
        return isStable;
    }

    public void Reset()
    {
        _previousTags = null;
    }
}

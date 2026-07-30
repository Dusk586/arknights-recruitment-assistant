using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RecruitmentAssistant.Capture;
using RecruitmentAssistant.Core;
using RecruitmentAssistant.Vision;

var profile = new GameTargetProfile(
    "ldplayer",
    "LDPlayer",
    ["dnplayer"],
    ["^LDPlayer(?:-\\d+)?$", "アークナイツ", "Arknights"],
    "^LDPlayer-1$");

var target = new WindowsGameWindowLocator().FindGameWindow(profile);
if (target is null)
{
    Console.Error.WriteLine("LDPlayerのウィンドウを検出できませんでした。");
    return 1;
}

Console.WriteLine(
    $"検出: {target.ProcessName} ({target.ProcessId}) / {target.WindowTitle} / 0x{target.Handle:X}");

var frame = await new GdiWindowCaptureService()
    .CaptureAsync(target.Handle, CancellationToken.None);

var outputPath = Path.GetFullPath(
    args.FirstOrDefault() ?? Path.Combine("artifacts", "ldplayer-capture.png"));
Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);

var bitmap = BitmapSource.Create(
    frame.Width,
    frame.Height,
    96,
    96,
    PixelFormats.Bgra32,
    null,
    frame.BgraPixels.ToArray(),
    frame.Width * 4);

var encoder = new PngBitmapEncoder();
encoder.Frames.Add(BitmapFrame.Create(bitmap));

await using (var stream = File.Create(outputPath))
{
    encoder.Save(stream);
}

Console.WriteLine($"保存: {outputPath}");
Console.WriteLine($"サイズ: {frame.Width}x{frame.Height}");

var recognizedLines = await new WindowsOcrService()
    .ReadAsync(frame, CancellationToken.None);

Console.WriteLine("OCR:");
foreach (var line in recognizedLines)
{
    Console.WriteLine($"  {line.Text}");
}

var recognizedTags = RecruitmentTags.NormalizeRecognizedText(
    recognizedLines.Select(line => line.Text));

Console.WriteLine();
Console.WriteLine($"認識タグ ({recognizedTags.Count}/5): {string.Join(" / ", recognizedTags)}");

if (recognizedTags.Count == 0)
{
    Console.Error.WriteLine("公開求人タグを認識できませんでした。");
    return 2;
}

var catalog = OperatorCatalogLoader.LoadEmbedded();
var matches = new RecruitmentEngine()
    .FindMatches(recognizedTags, catalog.Operators);

Console.WriteLine($"求人データ: {catalog.Operators.Count}人 ({catalog.SourceName})");
Console.WriteLine();
Console.WriteLine("推奨候補:");

foreach (var match in matches.Take(15))
{
    var presentation = RecruitmentMatchClassifier.Classify(match);
    var candidateLines = match.Candidates
        .GroupBy(op => op.Rarity)
        .OrderByDescending(group => group.Key)
        .Select(group =>
            $"★{group.Key}  {string.Join(" / ", group.Select(op => op.Name))}")
        .ToArray();

    var heading = string.IsNullOrEmpty(presentation.Label)
        ? string.Join(" + ", match.SelectedTags)
        : $"{presentation.Label} | {string.Join(" + ", match.SelectedTags)}";
    Console.WriteLine($"  {heading}");
    foreach (var candidateLine in candidateLines)
    {
        Console.WriteLine($"    {candidateLine}");
    }
}

Console.WriteLine();
Console.WriteLine("※「確定」は選択したタグが募集時に維持された場合の結果です。");

return 0;

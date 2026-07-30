using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using RecruitmentAssistant.Capture;

namespace RecruitmentAssistant.Vision;

public sealed record RecognizedTextLine(string Text, double? Confidence);

public interface IOcrService
{
    Task<IReadOnlyList<RecognizedTextLine>> ReadAsync(
        CapturedFrame frame,
        CancellationToken cancellationToken);
}

public sealed class WindowsOcrService : IOcrService
{
    public async Task<IReadOnlyList<RecognizedTextLine>> ReadAsync(
        CapturedFrame frame,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var language = new Language("ja-JP");
        var engine = OcrEngine.TryCreateFromLanguage(language)
                     ?? throw new InvalidOperationException(
                         "Windowsの日本語OCRを利用できません。日本語言語パックを確認してください。");

        using var bitmap = SoftwareBitmap.CreateCopyFromBuffer(
            frame.BgraPixels.ToArray().AsBuffer(),
            BitmapPixelFormat.Bgra8,
            frame.Width,
            frame.Height,
            BitmapAlphaMode.Ignore);

        var result = await engine.RecognizeAsync(bitmap).AsTask(cancellationToken);

        return result.Lines
            .Select(line => new RecognizedTextLine(line.Text, null))
            .ToArray();
    }
}

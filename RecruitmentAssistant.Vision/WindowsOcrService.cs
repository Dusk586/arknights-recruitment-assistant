using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using RecruitmentAssistant.Capture;
using RecruitmentAssistant.Core;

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

        var recognizedLines = await RecognizeFrameAsync(
            engine,
            frame,
            cancellationToken);
        var initiallyRecognizedTagCount = RecruitmentTags.NormalizeRecognizedText(
            recognizedLines.Select(line => line.Text)).Count;
        if (initiallyRecognizedTagCount is 0 or >= 5)
        {
            return recognizedLines;
        }

        // 全画面OCRが短いタグを行として拾わない場合があるため、
        // タグボタンの上段と下段を個別に拡大して再度OCRします。
        var supplementalLines = new List<RecognizedTextLine>();
        foreach (var tagRowFrame in CropTagRows(frame))
        {
            supplementalLines.AddRange(await RecognizeFrameAsync(
                engine,
                ScaleFrame(tagRowFrame, 2),
                cancellationToken));
        }

        return recognizedLines
            .Concat(supplementalLines)
            .DistinctBy(line => line.Text, StringComparer.Ordinal)
            .ToArray();
    }

    private static async Task<IReadOnlyList<RecognizedTextLine>> RecognizeFrameAsync(
        OcrEngine engine,
        CapturedFrame frame,
        CancellationToken cancellationToken)
    {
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

    private static IEnumerable<CapturedFrame> CropTagRows(CapturedFrame frame)
    {
        yield return CropFrame(frame, 0.27, 0.50, 0.40, 0.09);
        yield return CropFrame(frame, 0.27, 0.60, 0.40, 0.09);
    }

    private static CapturedFrame CropFrame(
        CapturedFrame frame,
        double leftRatio,
        double topRatio,
        double widthRatio,
        double heightRatio)
    {
        var left = (int)(frame.Width * leftRatio);
        var top = (int)(frame.Height * topRatio);
        var width = Math.Max(1, (int)(frame.Width * widthRatio));
        var height = Math.Max(1, (int)(frame.Height * heightRatio));
        width = Math.Min(width, frame.Width - left);
        height = Math.Min(height, frame.Height - top);

        var sourcePixels = frame.BgraPixels.Span;
        var croppedPixels = new byte[checked(width * height * 4)];
        var sourceStride = frame.Width * 4;
        var destinationStride = width * 4;
        for (var row = 0; row < height; row++)
        {
            sourcePixels.Slice(
                    (top + row) * sourceStride + left * 4,
                    destinationStride)
                .CopyTo(croppedPixels.AsSpan(row * destinationStride));
        }

        return new CapturedFrame(
            width,
            height,
            croppedPixels,
            frame.CapturedAt);
    }

    private static CapturedFrame ScaleFrame(CapturedFrame frame, int scale)
    {
        var width = checked(frame.Width * scale);
        var height = checked(frame.Height * scale);
        var sourcePixels = frame.BgraPixels.Span;
        var scaledPixels = new byte[checked(width * height * 4)];

        for (var destinationY = 0; destinationY < height; destinationY++)
        {
            var sourceY = destinationY / scale;
            for (var destinationX = 0; destinationX < width; destinationX++)
            {
                var sourceX = destinationX / scale;
                var sourceOffset = (sourceY * frame.Width + sourceX) * 4;
                var destinationOffset = (destinationY * width + destinationX) * 4;
                sourcePixels.Slice(sourceOffset, 4)
                    .CopyTo(scaledPixels.AsSpan(destinationOffset, 4));
            }
        }

        return new CapturedFrame(
            width,
            height,
            scaledPixels,
            frame.CapturedAt);
    }
}

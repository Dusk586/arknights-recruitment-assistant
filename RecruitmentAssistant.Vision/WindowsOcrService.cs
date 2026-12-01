using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using RecruitmentAssistant.Capture;

namespace RecruitmentAssistant.Vision;

public sealed record RecognizedTextBounds(
    double Left,
    double Top,
    double Width,
    double Height)
{
    public double CenterX => Left + Width / 2;

    public double CenterY => Top + Height / 2;
}

public sealed record RecognizedTextLine(
    string Text,
    double? Confidence,
    RecognizedTextBounds? Bounds = null);

public interface IOcrService
{
    Task<IReadOnlyList<RecognizedTextLine>> ReadAsync(
        CapturedFrame frame,
        CancellationToken cancellationToken);
}

public sealed class WindowsOcrService : IOcrService
{
    private const int IndividualCropScale = 2;

    public async Task<IReadOnlyList<RecognizedTextLine>> ReadAsync(
        CapturedFrame frame,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var language = new Language("ja-JP");
        var engine = OcrEngine.TryCreateFromLanguage(language)
                     ?? throw new InvalidOperationException(
                         "Windowsの日本語OCRを利用できません。日本語言語パックを確認してください。");

        var fullFrameLines = await RecognizeFrameAsync(
            engine,
            frame,
            0,
            0,
            1,
            cancellationToken);

        var individualLines = new List<IReadOnlyList<RecognizedTextLine>>();
        foreach (var slot in RecruitmentTagLayoutResolver.Slots)
        {
            var crop = CropFrame(frame, slot);
            var scaled = ScaleFrame(crop.Frame, IndividualCropScale);
            individualLines.Add(await RecognizeFrameAsync(
                engine,
                scaled,
                crop.Left,
                crop.Top,
                IndividualCropScale,
                cancellationToken));
        }

        var tags = RecruitmentTagLayoutResolver.Resolve(
            frame.Width,
            frame.Height,
            individualLines,
            fullFrameLines);

        return tags
            .Select(tag => new RecognizedTextLine(
                tag.Text,
                null,
                tag.Bounds))
            .ToArray();
    }

    private static async Task<IReadOnlyList<RecognizedTextLine>> RecognizeFrameAsync(
        OcrEngine engine,
        CapturedFrame frame,
        double sourceOffsetX,
        double sourceOffsetY,
        int scale,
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
            .Select(line =>
            {
                var words = line.Words.ToArray();
                if (words.Length == 0)
                {
                    return new RecognizedTextLine(line.Text, null);
                }

                var left = words.Min(word => word.BoundingRect.X);
                var top = words.Min(word => word.BoundingRect.Y);
                var right = words.Max(word =>
                    word.BoundingRect.X + word.BoundingRect.Width);
                var bottom = words.Max(word =>
                    word.BoundingRect.Y + word.BoundingRect.Height);
                return new RecognizedTextLine(
                    line.Text,
                    null,
                    new RecognizedTextBounds(
                        sourceOffsetX + left / scale,
                        sourceOffsetY + top / scale,
                        (right - left) / scale,
                        (bottom - top) / scale));
            })
            .ToArray();
    }

    private static CroppedFrame CropFrame(
        CapturedFrame frame,
        RecruitmentTagSlotRegion slot)
    {
        var left = (int)(frame.Width * slot.LeftRatio);
        var top = (int)(frame.Height * slot.TopRatio);
        var width = Math.Max(1, (int)(frame.Width * slot.WidthRatio));
        var height = Math.Max(1, (int)(frame.Height * slot.HeightRatio));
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

        return new CroppedFrame(
            new CapturedFrame(
                width,
                height,
                croppedPixels,
                frame.CapturedAt),
            left,
            top);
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

    private sealed record CroppedFrame(CapturedFrame Frame, int Left, int Top);
}

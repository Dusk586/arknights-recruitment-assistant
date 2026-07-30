using RecruitmentAssistant.Capture;

namespace RecruitmentAssistant.Vision;

public sealed record TagRecognition(string Text, double Confidence);

public sealed record RecruitmentScreenRecognition(
    bool IsRecruitmentScreen,
    IReadOnlyList<TagRecognition> Tags);

public interface IRecruitmentScreenRecognizer
{
    Task<RecruitmentScreenRecognition> RecognizeAsync(
        CapturedFrame frame,
        CancellationToken cancellationToken);
}

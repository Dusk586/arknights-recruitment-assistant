using RecruitmentAssistant.Vision;

namespace RecruitmentAssistant.Tests;

public sealed class RecruitmentTagLayoutResolverTests
{
    private const int FrameWidth = 1920;
    private const int FrameHeight = 1080;

    [Fact]
    public void Resolve_ImageWithFiveIndividualTags_UsesSlotOrder()
    {
        var result = Resolve(
            [
                Lines("前衛タイプ"),
                Lines("狙撃タイプ"),
                Lines("医療タイプ"),
                Lines("遠距離"),
                Lines("治療")
            ],
            []);

        Assert.Equal(
            ["前衛", "狙撃", "医療", "遠距離", "治療"],
            result.Select(tag => tag.Text));
    }

    [Fact]
    public void Resolve_ImageWithOneEmptyIndividualTag_UsesPositionedFullFrameTag()
    {
        var result = Resolve(
            [
                Lines("前衛タイプ"),
                Lines("狙撃タイプ"),
                [],
                Lines("遠距離"),
                Lines("治")
            ],
            [PositionedLine(2, "医療タイプ")]);

        Assert.Equal(
            ["前衛", "狙撃", "医療", "遠距離", "治療"],
            result.Select(tag => tag.Text));
    }

    [Fact]
    public void Resolve_ImageWithTwoEmptyIndividualTags_UsesCoordinatesNotOcrOrder()
    {
        var result = Resolve(
            [
                Lines("前衛タイプ"),
                Lines("狙撃タイプ"),
                [],
                Lines("高速再配置"),
                []
            ],
            [
                PositionedLine(4, "減速"),
                PositionedLine(2, "召喚")
            ]);

        Assert.Equal(
            ["前衛", "狙撃", "召喚", "高速再配置", "減速"],
            result.Select(tag => tag.Text));
    }

    [Fact]
    public void Resolve_ImageWithTopOperator_CorrectsConfirmedOcrError()
    {
        var result = Resolve(
            [
                Lines("前衛タイプ"),
                Lines("特殊タイプ"),
                Lines("上 級 工 リ ー ト"),
                Lines("支援"),
                Lines("召喚")
            ],
            []);

        Assert.Equal("上級エリート", result[2].Text);
        Assert.DoesNotContain(result, tag => tag.Text == "エリート");
    }

    [Fact]
    public void Resolve_AmbiguousSlot_RejectsInsteadOfGuessing()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => Resolve(
            [
                Lines("前衛タイプ"),
                Lines("狙撃タイプ"),
                Lines("医療タイプ"),
                Lines("遠距離"),
                Lines("治療")
            ],
            [PositionedLine(0, "特殊タイプ")]));

        Assert.Contains("複数の候補", exception.Message);
    }

    private static IReadOnlyList<PositionedRecruitmentTag> Resolve(
        IReadOnlyList<IReadOnlyList<RecognizedTextLine>> individualLines,
        IReadOnlyList<RecognizedTextLine> fullFrameLines) =>
        RecruitmentTagLayoutResolver.Resolve(
            FrameWidth,
            FrameHeight,
            individualLines,
            fullFrameLines);

    private static IReadOnlyList<RecognizedTextLine> Lines(string text) =>
        [new(text, null)];

    private static RecognizedTextLine PositionedLine(int slotIndex, string text)
    {
        var slot = RecruitmentTagLayoutResolver.Slots[slotIndex];
        return new RecognizedTextLine(
            text,
            null,
            new RecognizedTextBounds(
                FrameWidth * (slot.LeftRatio + slot.WidthRatio * 0.25),
                FrameHeight * (slot.TopRatio + slot.HeightRatio * 0.25),
                FrameWidth * slot.WidthRatio * 0.5,
                FrameHeight * slot.HeightRatio * 0.5));
    }
}

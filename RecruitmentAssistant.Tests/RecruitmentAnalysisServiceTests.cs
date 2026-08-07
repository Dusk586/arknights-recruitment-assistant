using RecruitmentAssistant.App;
using RecruitmentAssistant.Core;

namespace RecruitmentAssistant.Tests;

public sealed class RecruitmentAnalysisServiceTests
{
    [Fact]
    public void BuildResults_CombinesEquivalentGuaranteedOperatorRecipes()
    {
        var results = new RecruitmentAnalysisService().BuildResults(
            ["COST回復", "先鋒", "召喚"]);

        var beanStalk = Assert.Single(
            results,
            result => result.Label == "★4 ビーンストーク 確定");

        Assert.Equal(
            "COST回復 + 召喚 / 先鋒 + 召喚",
            beanStalk.SelectedTags);
        Assert.DoesNotContain(
            "COST回復 + 先鋒 + 召喚",
            beanStalk.SelectedTags);
    }

    [Fact]
    public void BuildResults_DoesNotLimitDisplayedResultsToTen()
    {
        var results = new RecruitmentAnalysisService().BuildResults(
            RecruitmentTags.All);

        Assert.True(results.Count > 10);
    }

    [Fact]
    public void BuildResults_ProvidesRobotOnlyCandidatesForOverlay()
    {
        var results = new RecruitmentAnalysisService().BuildResults(
            ["ロボット", "近距離"]);

        var robotResults = results
            .Where(result => result.IsRobotResult)
            .ToArray();

        Assert.NotEmpty(robotResults);
        Assert.All(robotResults, result =>
        {
            Assert.Contains("ロボット", result.OverlaySelectedTags);
            Assert.Contains("★1", result.OverlayCandidates);
            Assert.DoesNotContain("★2", result.OverlayCandidates);
            Assert.DoesNotContain("★3", result.OverlayCandidates);
            Assert.DoesNotContain("★4", result.OverlayCandidates);
            Assert.DoesNotContain("★5", result.OverlayCandidates);
            Assert.DoesNotContain("★6", result.OverlayCandidates);
        });
    }

    [Fact]
    public void BuildResults_ExcludesRobotCandidatesFromGuaranteedOverlayFrame()
    {
        var result = Assert.Single(
            new RecruitmentAnalysisService().BuildResults(["爆発力"]),
            item => item.Kind != RecruitmentMatchKind.CandidateList);

        Assert.Contains("★4", result.OverlayCandidates);
        Assert.DoesNotContain("★1", result.OverlayCandidates);
    }
}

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
}

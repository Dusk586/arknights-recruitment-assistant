using RecruitmentAssistant.Core;

namespace RecruitmentAssistant.Tests;

public sealed class RecruitmentEngineTests
{
    [Fact]
    public void FindMatches_PrioritizesHigherMinimumRarity()
    {
        var operators = new[]
        {
            new Operator("高レア候補", 5, new HashSet<string> { "牽制", "特殊" }),
            new Operator("低レア候補", 3, new HashSet<string> { "特殊" })
        };

        var result = new RecruitmentEngine().FindMatches(
            ["牽制", "特殊", "近距離"],
            operators);

        Assert.Equal(5, result[0].MinimumRarity);
        Assert.Equal(["牽制", "特殊"], result[0].SelectedTags);
    }

    [Fact]
    public void FindMatches_IgnoresDuplicateRecognizedTags()
    {
        var operators = new[]
        {
            new Operator("候補", 4, new HashSet<string> { "治療" })
        };

        var result = new RecruitmentEngine().FindMatches(
            ["治療", "治療"],
            operators);

        Assert.Single(result);
    }

    [Fact]
    public void Catalog_HasExpectedVerifiedRarityCounts()
    {
        var catalog = OperatorCatalogLoader.LoadEmbedded();

        Assert.Equal(160, catalog.Operators.Count);
        Assert.Equal(35, catalog.Operators.Count(op => op.Rarity == 6));
        Assert.Equal(55, catalog.Operators.Count(op => op.Rarity == 5));
        Assert.Equal(41, catalog.Operators.Count(op => op.Rarity == 4));
        Assert.Equal(16, catalog.Operators.Count(op => op.Rarity == 3));
        Assert.Equal(5, catalog.Operators.Count(op => op.Rarity == 2));
        Assert.Equal(8, catalog.Operators.Count(op => op.Rarity == 1));
    }

    [Fact]
    public void NormalizeRecognizedText_MapsUiProfessionNames()
    {
        var tags = RecruitmentTags.NormalizeRecognizedText(
            ["前衛タイプ", "狙撃 タイプ", "COST 回 復", "範囲攻撃", "初期"]);

        Assert.Equal(
            ["前衛", "狙撃", "COST回復", "範囲攻撃", "初期"],
            tags);
    }

    [Theory]
    [InlineData("ム ロ")]
    [InlineData("ムロ")]
    public void NormalizeRecognizedText_CorrectsHealingTagOcrError(
        string recognizedText)
    {
        var tags = RecruitmentTags.NormalizeRecognizedText([recognizedText]);

        Assert.Equal(["治療"], tags);
    }

    [Fact]
    public void NormalizeRecognizedText_CorrectsTruncatedHealingTag()
    {
        var tags = RecruitmentTags.NormalizeRecognizedText(["治"]);

        Assert.Equal(["治療"], tags);
    }

    [Fact]
    public void NormalizeRecognizedText_CorrectsTopOperatorOcrError()
    {
        var tags = RecruitmentTags.NormalizeRecognizedText(["上 級 工 リ ー ト"]);

        Assert.Equal(["上級エリート"], tags);
    }

    [Theory]
    [InlineData("工 リ ー ト")]
    [InlineData("ェ リ ー ト")]
    public void NormalizeRecognizedText_CorrectsEliteOcrError(string recognizedText)
    {
        var tags = RecruitmentTags.NormalizeRecognizedText([recognizedText]);

        Assert.Equal(["エリート"], tags);
    }

    [Fact]
    public void NormalizeRecognizedText_CorrectsRobotOcrError()
    {
        var tags = RecruitmentTags.NormalizeRecognizedText(["ロ ポ ッ ト"]);

        Assert.Equal(["ロボット"], tags);
    }

    [Fact]
    public void TryNormalizeSingleTag_CorrectsUniqueEditDistanceOneMatch()
    {
        var matched = RecruitmentTags.TryNormalizeSingleTag(
            "範 囲 攻 聾",
            out var tag);

        Assert.True(matched);
        Assert.Equal("範囲攻撃", tag);
    }

    [Fact]
    public void TryNormalizeSingleTag_RejectsAmbiguousEditDistanceOneMatch()
    {
        var matched = RecruitmentTags.TryNormalizeSingleTag(
            "火期",
            out var tag);

        Assert.False(matched);
        Assert.Null(tag);
    }

    [Fact]
    public void NormalizeRecognizedText_DoesNotExtractEliteFromTopOperator()
    {
        var tags = RecruitmentTags.NormalizeRecognizedText(
            ["上級エリート", "前衛タイプ 医療タイプ"]);

        Assert.Equal(["上級エリート", "前衛", "医療"], tags);
    }

    [Fact]
    public void FindMatches_DoesNotIncludeSixStarWithoutTopOperator()
    {
        var operators = new[]
        {
            new Operator("★6", 6, new HashSet<string> { "前衛", "火力", "上級エリート" }),
            new Operator("★3", 3, new HashSet<string> { "前衛", "火力" })
        };

        var result = new RecruitmentEngine().FindMatches(["前衛", "火力"], operators);

        Assert.DoesNotContain(
            result.SelectMany(match => match.Candidates),
            op => op.Rarity == 6);
    }

    [Fact]
    public void Classifier_DoesNotReportLowRaritySingleCandidateAsGuaranteed()
    {
        var candidate = new Operator(
            "レンジャー",
            2,
            new HashSet<string> { "狙撃", "初期" });
        var match = new RecruitmentMatch(
            ["狙撃", "初期"],
            [candidate]);

        var result = RecruitmentMatchClassifier.Classify(match);

        Assert.Equal(RecruitmentMatchKind.CandidateList, result.Kind);
        Assert.Equal(string.Empty, result.Label);
    }

    [Fact]
    public void Classifier_ReportsFourStarSingleCandidateAsGuaranteed()
    {
        var candidate = new Operator(
            "★4候補",
            4,
            new HashSet<string> { "特殊", "減速" });
        var match = new RecruitmentMatch(
            ["特殊", "減速"],
            [candidate]);

        var result = RecruitmentMatchClassifier.Classify(match);

        Assert.Equal(RecruitmentMatchKind.OperatorGuaranteed, result.Kind);
        Assert.Equal("★4 ★4候補 確定", result.Label);
    }

    [Fact]
    public void Classifier_ReportsGuaranteedRarityWithoutMinimumWording()
    {
        var match = new RecruitmentMatch(
            ["牽制", "特殊"],
            [
                new Operator("候補A", 5, new HashSet<string> { "牽制", "特殊" }),
                new Operator("候補B", 5, new HashSet<string> { "牽制", "特殊" })
            ]);

        var result = RecruitmentMatchClassifier.Classify(match);

        Assert.Equal(RecruitmentMatchKind.RarityGuaranteed, result.Kind);
        Assert.Equal("★5確定", result.Label);
        Assert.DoesNotContain("最低", result.Label);
    }

    [Fact]
    public void Classifier_ReportsFourStarGuaranteeAtNineHoursDespiteOneStarCandidate()
    {
        var match = new RecruitmentMatch(
            ["爆発力"],
            [
                new Operator("THRM-EX", 1, new HashSet<string> { "爆発力", "ロボット" }),
                new Operator("★4候補", 4, new HashSet<string> { "爆発力" }),
                new Operator("★5候補", 5, new HashSet<string> { "爆発力" })
            ]);

        var result = RecruitmentMatchClassifier.Classify(match);

        Assert.Equal(RecruitmentMatchKind.RarityGuaranteed, result.Kind);
        Assert.Equal("★4以上確定", result.Label);
    }

    [Fact]
    public void FindMatches_IncludesOneStarOperatorsWhenRobotTagIsSelected()
    {
        var operators = new[]
        {
            new Operator(
                "ロボット候補",
                1,
                new HashSet<string> { "ロボット", "近距離" }),
            new Operator(
                "通常候補",
                3,
                new HashSet<string> { "近距離" })
        };

        var result = new RecruitmentEngine().FindMatches(
            ["ロボット"],
            operators);

        Assert.Contains(
            result.SelectMany(match => match.Candidates),
            candidate => candidate.Rarity == 1);
    }

    [Fact]
    public void FindMatches_IncludesMatchingOneStarOperatorsWithoutRobotTag()
    {
        var operators = new[]
        {
            new Operator(
                "ロボット候補",
                1,
                new HashSet<string> { "ロボット", "近距離" }),
            new Operator(
                "通常候補",
                3,
                new HashSet<string> { "近距離" })
        };

        var result = new RecruitmentEngine().FindMatches(
            ["近距離"],
            operators);

        var match = Assert.Single(result);
        Assert.Contains(
            match.Candidates,
            candidate => candidate.Name == "ロボット候補");
    }

    [Fact]
    public void FindMatches_ExcludesOperatorBeforeRecruitmentReleaseTime()
    {
        var releaseTime = new DateTimeOffset(
            2026,
            8,
            1,
            16,
            0,
            0,
            TimeSpan.FromHours(9));
        var futureOperator = new Operator(
            "未来の候補",
            4,
            new HashSet<string> { "前衛", "火力" },
            AvailableFrom: releaseTime);
        var engine = new RecruitmentEngine(
            () => releaseTime.AddTicks(-1));

        var result = engine.FindMatches(["前衛"], [futureOperator]);

        Assert.Empty(result);
    }

    [Fact]
    public void FindMatches_IncludesOperatorAtRecruitmentReleaseTime()
    {
        var releaseTime = new DateTimeOffset(
            2026,
            8,
            1,
            16,
            0,
            0,
            TimeSpan.FromHours(9));
        var futureOperator = new Operator(
            "未来の候補",
            4,
            new HashSet<string> { "前衛", "火力" },
            AvailableFrom: releaseTime);
        var engine = new RecruitmentEngine(() => releaseTime);

        var result = engine.FindMatches(["前衛"], [futureOperator]);

        var match = Assert.Single(result);
        Assert.Contains(
            match.Candidates,
            candidate => candidate.Name == "未来の候補");
    }

    [Fact]
    public void Catalog_UsesFourPmJapanTimeAsRecruitmentReleaseTime()
    {
        var catalog = OperatorCatalogLoader.LoadEmbedded();
        var carnelian = Assert.Single(
            catalog.Operators,
            op => op.Name == "カーネリアン");

        Assert.Equal(
            new DateTimeOffset(
                2026,
                7,
                16,
                16,
                0,
                0,
                TimeSpan.FromHours(9)),
            carnelian.AvailableFrom);
    }
}

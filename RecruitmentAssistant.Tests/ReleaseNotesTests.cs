using RecruitmentAssistant.App;

namespace RecruitmentAssistant.Tests;

public sealed class ReleaseNotesTests
{
    [Fact]
    public void GetForUpgrade_飛ばしたバージョンをすべて返す()
    {
        var notes = ReleaseNotes.GetForUpgrade("0.9.2", "1.0.2");

        Assert.Equal(
            ["v1.0.0", "v1.0.1", "v1.0.2"],
            notes.Select(item => item.VersionText));
    }

    [Fact]
    public void GetForUpgrade_初回は現在版だけを返す()
    {
        var notes = ReleaseNotes.GetForUpgrade("", "1.0.2");

        var current = Assert.Single(notes);
        Assert.Equal("v1.0.2", current.VersionText);
    }

    [Fact]
    public void GetForUpgrade_確認済みの版は返さない()
    {
        var notes = ReleaseNotes.GetForUpgrade("1.0.1", "1.0.2");

        var current = Assert.Single(notes);
        Assert.Equal("v1.0.2", current.VersionText);
    }

    [Fact]
    public void GetForUpgrade_1_0_3から1_0_4の変更点を返す()
    {
        var notes = ReleaseNotes.GetForUpgrade("1.0.3", "1.0.4");

        var current = Assert.Single(notes);
        Assert.Equal("v1.0.4", current.VersionText);
        Assert.Contains(
            current.Items,
            item => item.Contains("認識精度", StringComparison.Ordinal));
    }
}

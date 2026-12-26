using Xunit;

namespace Trysac.UnityBuildReportAnalyzer.Tests;

public sealed class BuildDiffTests
{
    private static BuildReport Report(params (string path, long size)[] assets) =>
        new(assets.Select(a => new BuildAsset(a.path, a.size, 0)));

    [Fact]
    public void CompareAddedRemovedGrownShrunk()
    {
        var before = Report(("Assets/a.png", 100), ("Assets/b.png", 200), ("Assets/c.png", 300), ("Assets/d.png", 400));
        var after = Report(("Assets/a.png", 100), ("Assets/b.png", 250), ("Assets/c.png", 200), ("Assets/e.png", 500));

        var diffs = BuildDiff.Compare(before, after);

        Assert.Equal(4, diffs.Count);

        var added = Assert.Single(diffs, d => d.Status == DiffStatus.Added);
        Assert.Equal("Assets/e.png", added.Path);
        Assert.Equal(500, added.DifferenceBytes);
        Assert.Equal("Added: Assets/e.png (500 bytes)", added.ToString());

        var removed = Assert.Single(diffs, d => d.Status == DiffStatus.Removed);
        Assert.Equal("Assets/d.png", removed.Path);
        Assert.Equal(-400, removed.DifferenceBytes);

        var grown = Assert.Single(diffs, d => d.Status == DiffStatus.Grown);
        Assert.Equal("Assets/b.png", grown.Path);
        Assert.Equal(50, grown.DifferenceBytes);

        var shrunk = Assert.Single(diffs, d => d.Status == DiffStatus.Shrunk);
        Assert.Equal("Assets/c.png", shrunk.Path);
        Assert.Equal(-100, shrunk.DifferenceBytes);

        // Equal asset a should be omitted.
        Assert.DoesNotContain(diffs, d => d.Path == "Assets/a.png");
    }

    [Fact]
    public void CompareEmptyReportsReturnsEmpty()
    {
        var before = Report();
        var after = Report();
        var diffs = BuildDiff.Compare(before, after);
        Assert.Empty(diffs);
    }

    [Fact]
    public void CompareAddsUpAPathListedTwice()
    {
        var before = new BuildReport(new[] { new BuildAsset("a.png", 10, 1), new BuildAsset("a.png", 20, 1) });
        var after = new BuildReport(new[] { new BuildAsset("a.png", 50, 1) });

        BuildDiffEntry entry = Assert.Single(BuildDiff.Compare(before, after));

        Assert.Equal(DiffStatus.Grown, entry.Status);
        Assert.Equal(20, entry.DifferenceBytes);
    }
}

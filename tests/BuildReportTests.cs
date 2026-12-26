using Xunit;

namespace Trysac.UnityBuildReportAnalyzer.Tests;

public sealed class BuildReportTests
{
    private static BuildAsset Asset(string path, long size, double percent) => new(path, size, percent);

    [Fact]
    public void BySizeOrdersBySizeDescThenPath()
    {
        var report = new BuildReport(new[]
        {
            Asset("b", 100, 10),
            Asset("a", 200, 20),
            Asset("c", 100, 10),
        });

        var ordered = report.BySize(0);
        Assert.Equal(3, ordered.Count);
        Assert.Equal("a", ordered[0].Path);
        Assert.Equal("b", ordered[1].Path);
        Assert.Equal("c", ordered[2].Path);
    }

    [Fact]
    public void BySizeTopReturnsLimited()
    {
        var report = new BuildReport(new[]
        {
            Asset("a", 300, 30),
            Asset("b", 200, 20),
            Asset("c", 100, 10),
        });

        var top = report.BySize(2);
        Assert.Equal(2, top.Count);
        Assert.Equal("a", top[0].Path);
        Assert.Equal("b", top[1].Path);
    }

    [Fact]
    public void ByTypeGroupsByLowercaseExtensionAndNoneForMissing()
    {
        var report = new BuildReport(new[]
        {
            Asset("Assets/tex.PNG", 100, 10),
            Asset("Assets/other.png", 200, 20),
            Asset("Assets/noext", 50, 5),
            Asset("Assets/mesh.FBX", 300, 30),
        });

        var groups = report.ByType();

        Assert.Equal(3, groups.Count);
        Assert.True(groups.ContainsKey("png"));
        Assert.True(groups.ContainsKey("fbx"));
        Assert.True(groups.ContainsKey("(none)"));

        var pngGroup = groups["png"];
        Assert.Equal(2, pngGroup.Count);
        Assert.Equal("Assets/other.png", pngGroup[0].Path);
        Assert.Equal("Assets/tex.PNG", pngGroup[1].Path);
    }

    [Fact]
    public void TotalSizeIsSumOfAssets()
    {
        var report = new BuildReport(new[]
        {
            Asset("a", 100, 10),
            Asset("b", 200, 20),
        });
        Assert.Equal(300, report.TotalSizeBytes);
    }

    [Fact]
    public void ByTypeTreatsTrailingDotAsNoExtension()
    {
        var report = new BuildReport(new[]
        {
            Asset("Assets/dir.", 100, 10),
        });

        var groups = report.ByType();

        Assert.True(groups.ContainsKey("(none)"));
        Assert.Equal("Assets/dir.", groups["(none)"][0].Path);
    }

    [Fact]
    public void ToStringIncludesPathSizeAndPercent()
    {
        var asset = Asset("Assets/a.png", 1024, 12.5);
        Assert.Equal("Assets/a.png (1024 bytes, 12.5%)", asset.ToString());
    }

    [Fact]
    public void ByTypeIgnoresDotsInFolderNames()
    {
        var report = new BuildReport(new[] { Asset("Assets/v1.2/README", 10, 1), Asset("Assets/v1.2/a.PNG", 5, 1) });

        Assert.Equal("(none),png", string.Join(',', report.ByType().Keys.Order(StringComparer.Ordinal)));
    }
}

using System.Globalization;
using Xunit;

namespace Trysac.UnityBuildReportAnalyzer.Tests;

public sealed class BuildReportParserTests
{
    [Fact]
    public void ParseValidLogReturnsAssets()
    {
        string log = """
            Some random lines
            Build Report
            Textures      123.4 mb	 45.0% 
            Meshes        67.8 mb	 24.5% 
             1.5 mb	 12.0% Assets/Textures/hero.png
             512 kb	 0.5% Assets/UI/icon.png
            End
            """;

        BuildReport report = BuildReportParser.Parse(log);

        Assert.Equal(2, report.Assets.Count);
        Assert.Equal("Assets/Textures/hero.png", report.Assets[0].Path);
        Assert.Equal(1572864, report.Assets[0].SizeBytes);
        Assert.Equal(12.0, report.Assets[0].Percent, 10);
        Assert.Equal("Assets/UI/icon.png", report.Assets[1].Path);
        Assert.Equal(524288, report.Assets[1].SizeBytes);
        Assert.Equal(0.5, report.Assets[1].Percent, 10);
    }

    [Fact]
    public void ParseNoReportThrows()
    {
        string log = "no report here";
        var ex = Assert.Throws<BuildReportException>(() => BuildReportParser.Parse(log));
        Assert.Equal("no build report found", ex.Message);
        Assert.Equal("NO_BUILD_REPORT", ex.Code);
    }

    [Fact]
    public void ParseMultipleReportsTakesLast()
    {
        string log = """
            Build Report
             1.0 mb	 10.0% Assets/old.png
            Some other stuff
            Build Report
             2.0 mb	 20.0% Assets/new.png
            """;

        BuildReport report = BuildReportParser.Parse(log);

        Assert.Single(report.Assets);
        Assert.Equal("Assets/new.png", report.Assets[0].Path);
    }

    [Fact]
    public void ParseCultureInvariant()
    {
        string log = """
            Build Report
             1.5 mb	 12.0% Assets/Textures/hero.png
            """;

        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("es-ES");
            BuildReport report = BuildReportParser.Parse(log);
            Assert.Equal(1572864, report.Assets[0].SizeBytes);
            Assert.Equal(12.0, report.Assets[0].Percent, 10);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void ParseEmptyReportSectionReturnsEmpty()
    {
        string log = "Build Report\n";
        BuildReport report = BuildReportParser.Parse(log);
        Assert.Empty(report.Assets);
        Assert.Equal(0, report.TotalSizeBytes);
    }

    [Fact]
    public void DefaultExceptionHasGenericMessageAndCode()
    {
        var ex = new BuildReportException();
        Assert.Equal("build report processing failed", ex.Message);
        Assert.Equal("BUILD_REPORT", ex.Code);
    }

    [Fact]
    public void ParseUnitVariationsAreHandled()
    {
        string log = """
            Build Report
             1 KB	 1.0% Assets/kb.asset
             1 MB	 1.0% Assets/mb.asset
             1 GB	 1.0% Assets/gb.asset
            """;
        BuildReport report = BuildReportParser.Parse(log);
        Assert.Equal(3, report.Assets.Count);
        Assert.Equal(1024, report.Assets[0].SizeBytes);
        Assert.Equal(1048576, report.Assets[1].SizeBytes);
        Assert.Equal(1073741824, report.Assets[2].SizeBytes);
    }

    [Fact]
    public void ParseReadsTheUnityLayoutAndStopsAtTheClosingLine()
    {
        string line = new('-', 79);
        string log = string.Join('\n',
            line,
            "Build Report",
            "Uncompressed usage by category:",
            "Textures      40.0 mb\t 100.0% ",
            "Complete build size           50.0 mb",
            "Used Assets and files from the Resources folder, sorted by uncompressed size:",
            " 40.0 mb\t 80.0% Assets/a.png",
            line,
            " 9.0 mb\t 9.0% Assets/after-the-section.png");

        BuildReport report = BuildReportParser.Parse(log);

        Assert.Equal("Assets/a.png", Assert.Single(report.Assets).Path);
    }
}

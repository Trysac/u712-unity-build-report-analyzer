using System.Globalization;
using Xunit;

namespace Trysac.UnityBuildReportAnalyzer.Tests;

public sealed class ProgramTests
{
    private static readonly object ConsoleLock = new();

    private const string SmallLog = "Build Report\n 0.5 kb\t 1.0% Assets/tiny.txt\n";
    private const string GigaLog = "Build Report\n 2.0 gb\t 99.0% Assets/big.bin\n";

    [Fact]
    public void NoArgumentsPrintsUsageAndExitsTwo()
    {
        (int exitCode, string stdout, string stderr) = RunMain();

        Assert.Equal(2, exitCode);
        Assert.Empty(stdout);
        Assert.Contains("Usage: unity-build-report", stderr);
    }

    [Fact]
    public void TopAndTextFormatPrintAssetsAndExitZero()
    {
        string log = WriteTempLog("""
            Build Report
             1.5 mb	 12.0% Assets/Textures/hero.png
             512 kb	 0.5% Assets/UI/icon.png
            """);
        try
        {
            (int exitCode, string stdout, string stderr) = RunMain(log, "--top", "10", "--format", "text");

            Assert.Equal(0, exitCode);
            Assert.Empty(stderr);
            Assert.Contains("Assets/Textures/hero.png", stdout);
            Assert.Contains("Total:", stdout);
        }
        finally
        {
            File.Delete(log);
        }
    }

    [Fact]
    public void JsonFormatExitsZero()
    {
        string log = WriteTempLog(SmallLog);
        try
        {
            (int exitCode, string stdout, string stderr) = RunMain(log, "--top", "5", "--format", "json");

            Assert.Equal(0, exitCode);
            Assert.Empty(stderr);
            Assert.Contains("Assets/tiny.txt", stdout);
            Assert.Contains("totalSizeBytes", stdout);
        }
        finally
        {
            File.Delete(log);
        }
    }

    [Fact]
    public void MaxTotalExceededInMbExitsOneWithMessage()
    {
        string log = WriteTempLog("""
            Build Report
             40.0 mb	 40.0% Assets/a.bin
             20.0 mb	 20.0% Assets/b.bin
            """);
        try
        {
            (int exitCode, string stdout, string stderr) = RunMain(log, "--max-total", "50mb");

            Assert.Equal(1, exitCode);
            Assert.Empty(stdout);
            Assert.Contains("total size 60.0 mb exceeds the limit 50.0 mb", stderr);
        }
        finally
        {
            File.Delete(log);
        }
    }

    [Fact]
    public void MaxTotalExceededInGbExitsOneWithMessage()
    {
        string log = WriteTempLog(GigaLog);
        try
        {
            (int exitCode, string stdout, string stderr) = RunMain(log, "--max-total", "1gb");

            Assert.Equal(1, exitCode);
            Assert.Empty(stdout);
            Assert.Contains("total size 2.0 gb exceeds the limit 1.0 gb", stderr);
        }
        finally
        {
            File.Delete(log);
        }
    }

    [Fact]
    public void MaxTotalExceededInBytesExitsOneWithMessage()
    {
        string log = WriteTempLog(SmallLog);
        try
        {
            (int exitCode, string stdout, string stderr) = RunMain(log, "--max-total", "100");

            Assert.Equal(1, exitCode);
            Assert.Empty(stdout);
            Assert.Contains("total size 512 b exceeds the limit 100 b", stderr);
        }
        finally
        {
            File.Delete(log);
        }
    }

    [Fact]
    public void MaxTotalWithinLimitExitsZeroAndTextShowsBytes()
    {
        string log = WriteTempLog(SmallLog);
        try
        {
            (int exitCode, string stdout, string stderr) = RunMain(log, "--max-total", "1kb");

            Assert.Equal(0, exitCode);
            Assert.Empty(stderr);
            Assert.Contains("512 b", stdout);
        }
        finally
        {
            File.Delete(log);
        }
    }

    [Fact]
    public void TextFormatWithGigabyteTotalShowsGigabytes()
    {
        string log = WriteTempLog(GigaLog);
        try
        {
            (int exitCode, string stdout, string stderr) = RunMain(log);

            Assert.Equal(0, exitCode);
            Assert.Empty(stderr);
            Assert.Contains("2.0 gb", stdout);
        }
        finally
        {
            File.Delete(log);
        }
    }

    [Fact]
    public void MissingFileExitsTwo()
    {
        string missingPath = Path.Combine(Path.GetTempPath(), "u712-missing-" + Path.GetRandomFileName() + ".log");

        (int exitCode, string stdout, string stderr) = RunMain(missingPath);

        Assert.Equal(2, exitCode);
        Assert.Empty(stdout);
        Assert.Contains("File not found", stderr);
    }

    [Fact]
    public void MissingDirectoryExitsTwo()
    {
        string missingPath = Path.Combine(
            Path.GetTempPath(),
            "u712-missing-dir-" + Path.GetRandomFileName(),
            "editor.log");

        (int exitCode, string stdout, string stderr) = RunMain(missingPath);

        Assert.Equal(2, exitCode);
        Assert.Empty(stdout);
        Assert.Contains("Directory not found", stderr);
    }

    [Fact]
    public void NoBuildReportInLogExitsTwo()
    {
        string log = WriteTempLog("nothing useful here");
        try
        {
            (int exitCode, string stdout, string stderr) = RunMain(log);

            Assert.Equal(2, exitCode);
            Assert.Empty(stdout);
            Assert.Contains("no build report found", stderr);
        }
        finally
        {
            File.Delete(log);
        }
    }

    [Fact]
    public void InvalidTopValueExitsTwo()
    {
        (int exitCode, string stdout, string stderr) = RunMain("some.log", "--top", "abc");

        Assert.Equal(2, exitCode);
        Assert.Empty(stdout);
        Assert.Contains("Invalid value for --top", stderr);
    }

    [Fact]
    public void MissingTopValueExitsTwo()
    {
        (int exitCode, string stdout, string stderr) = RunMain("some.log", "--top");

        Assert.Equal(2, exitCode);
        Assert.Empty(stdout);
        Assert.Contains("Invalid value for --top", stderr);
    }

    [Fact]
    public void MissingFormatValueExitsTwo()
    {
        (int exitCode, string stdout, string stderr) = RunMain("some.log", "--format");

        Assert.Equal(2, exitCode);
        Assert.Empty(stdout);
        Assert.Contains("Missing value for --format", stderr);
    }

    [Fact]
    public void UnsupportedFormatExitsTwo()
    {
        (int exitCode, string stdout, string stderr) = RunMain("some.log", "--format", "xml");

        Assert.Equal(2, exitCode);
        Assert.Empty(stdout);
        Assert.Contains("Format must be 'text' or 'json'", stderr);
    }

    [Fact]
    public void MissingMaxTotalValueExitsTwo()
    {
        (int exitCode, string stdout, string stderr) = RunMain("some.log", "--max-total");

        Assert.Equal(2, exitCode);
        Assert.Empty(stdout);
        Assert.Contains("Missing value for --max-total", stderr);
    }

    [Fact]
    public void UnknownOptionExitsTwo()
    {
        (int exitCode, string stdout, string stderr) = RunMain("some.log", "--verbose");

        Assert.Equal(2, exitCode);
        Assert.Empty(stdout);
        Assert.Contains("Unknown option: --verbose", stderr);
    }

    [Fact]
    public void InvalidMaxTotalFormatExitsTwo()
    {
        string log = WriteTempLog(SmallLog);
        try
        {
            (int exitCode, string stdout, string stderr) = RunMain(log, "--max-total", "lot");

            Assert.Equal(2, exitCode);
            Assert.Empty(stdout);
            Assert.Contains("Invalid size format: lot", stderr);
        }
        finally
        {
            File.Delete(log);
        }
    }

    private static (int ExitCode, string StandardOutput, string StandardError) RunMain(params string[] arguments)
    {
        lock (ConsoleLock)
        {
            TextWriter originalOut = Console.Out;
            TextWriter originalError = Console.Error;
            using var outWriter = new StringWriter();
            using var errorWriter = new StringWriter();
            try
            {
                Console.SetOut(outWriter);
                Console.SetError(errorWriter);
                int exitCode = Program.Main(arguments);
                return (exitCode, outWriter.ToString(), errorWriter.ToString());
            }
            finally
            {
                Console.SetOut(originalOut);
                Console.SetError(originalError);
            }
        }
    }

    private static string WriteTempLog(string content)
    {
        string path = Path.Combine(Path.GetTempPath(), "u712-program-" + Path.GetRandomFileName() + ".log");
        File.WriteAllText(path, content);
        return path;
    }

    [Fact]
    public void OutputUsesADecimalPointInAnyCulture()
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        string log = WriteTempLog("Build Report\n 60.0 mb\t 12.5% Assets/a.png\n");
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-ES");

            (int limitCode, _, string stderr) = RunMain(log, "--max-total", "50mb");
            (int textCode, string stdout, _) = RunMain(log);

            Assert.Equal(1, limitCode);
            Assert.Contains("total size 60.0 mb exceeds the limit 50.0 mb", stderr);
            Assert.Equal(0, textCode);
            Assert.Contains("12.5%", stdout);
            Assert.Equal("a (1 bytes, 1.5%)", new BuildAsset("a", 1, 1.5).ToString());
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
            File.Delete(log);
        }
    }

    [Fact]
    public void FolderInsteadOfALogExitsTwo()
    {
        (int exitCode, string stdout, string stderr) = RunMain(AppContext.BaseDirectory);

        Assert.Equal(2, exitCode);
        Assert.Empty(stdout);
        Assert.Contains("Not a log file but a folder:", stderr);
    }
}

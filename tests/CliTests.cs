using System.Diagnostics;
using System.Runtime.CompilerServices;
using Xunit;

namespace Trysac.UnityBuildReportAnalyzer.Tests;

public sealed class CliTests
{
    private static readonly Lazy<string> BuiltCliPath = new(BuildCli, LazyThreadSafetyMode.ExecutionAndPublication);

    [Fact]
    public void CliWithValidLogAndTopPrintsAssetsAndExitsZero()
    {
        (int exitCode, string stdout, string stderr) = RunCli(GetFixturePath(), "--top", "10");

        Assert.Equal(0, exitCode);
        Assert.Contains("Assets/Textures/hero.png", stdout);
        Assert.Empty(stderr);
    }

    [Fact]
    public void CliMaxTotalExceededExitsOneWithMessage()
    {
        string[] arguments = [GetFixturePath(), .. "--max-total 50mb".Split(' ')];
        (int exitCode, string stdout, string stderr) = RunCli(arguments);

        Assert.Equal(1, exitCode);
        Assert.Contains("total size 60.0 mb exceeds the limit 50.0 mb", stderr);
        Assert.Empty(stdout);
    }

    [Fact]
    public void CliRunsTheDocumentedSynopsisForTextAndJson()
    {
        const string Synopsis = "unity-build-report <log> --top 10 --format text|json";
        string[] tokens = Synopsis.Split(' ');
        string formatToken = tokens[^1];

        foreach (string format in formatToken.Split('|'))
        {
            string[] arguments = tokens
                .Skip(1)
                .Select(t => t == "<log>" ? GetFixturePath() : t == formatToken ? format : t)
                .ToArray();

            (int exitCode, string stdout, string stderr) = RunCli(arguments);

            Assert.Equal(0, exitCode);
            Assert.Contains("Assets/Textures/hero.png", stdout);
            Assert.Empty(stderr);
        }
    }

    [Fact]
    public void CliMissingFileExitsTwo()
    {
        string missingPath = Path.Combine(AppContext.BaseDirectory, "does-not-exist.log");

        (int exitCode, string stdout, string stderr) = RunCli(missingPath);

        Assert.Equal(2, exitCode);
        Assert.Contains("File not found", stderr);
        Assert.Empty(stdout);
    }

    [Fact]
    public void CliNoBuildReportExitsTwo()
    {
        string noReportFixture = Path.Combine(Path.GetTempPath(), "u712-no-report-" + Path.GetRandomFileName() + ".log");
        File.WriteAllText(noReportFixture, "no build report here");
        try
        {
            (int exitCode, string stdout, string stderr) = RunCli(noReportFixture);

            Assert.Equal(2, exitCode);
            Assert.Contains("no build report found", stderr);
            Assert.Empty(stdout);
        }
        finally
        {
            File.Delete(noReportFixture);
        }
    }

    [Fact]
    public void CliJsonFormatExitsZero()
    {
        (int exitCode, string stdout, string stderr) = RunCli(GetFixturePath(), "--top", "10", "--format", "json");

        Assert.Equal(0, exitCode);
        Assert.Contains("Assets/Textures/hero.png", stdout);
        Assert.Empty(stderr);
    }

    private static (int ExitCode, string StandardOutput, string StandardError) RunCli(params string[] arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = BuiltCliPath.Value,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (string argument in arguments)
        {
            psi.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(psi)
            ?? throw new InvalidOperationException("The CLI process could not be started.");
        string stdout = process.StandardOutput.ReadToEnd();
        string stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, stdout, stderr);
    }

    /// <summary>
    /// Builds the CLI as an executable in a temporary artifacts directory and returns its path.
    /// The library project is normally a library, so the executable output type is requested on the command line.
    /// </summary>
    private static string BuildCli()
    {
        string projectPath = Path.Combine(GetRepositoryRoot(), "src", "Library.csproj");
        string artifactsPath = Path.Combine(Path.GetTempPath(), "u712-cli-" + Path.GetRandomFileName());
        Directory.CreateDirectory(artifactsPath);

        var psi = new ProcessStartInfo
        {
            FileName = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add("build");
        psi.ArgumentList.Add(projectPath);
        psi.ArgumentList.Add("--nologo");
        psi.ArgumentList.Add("-v");
        psi.ArgumentList.Add("quiet");
        psi.ArgumentList.Add("-p:OutputType=Exe");
        psi.ArgumentList.Add("-p:UseArtifactsOutput=true");
        psi.ArgumentList.Add("-p:ArtifactsPath=" + artifactsPath);

        using Process build = Process.Start(psi)
            ?? throw new InvalidOperationException("The build of the CLI could not be started.");
        string stdout = build.StandardOutput.ReadToEnd();
        string stderr = build.StandardError.ReadToEnd();
        build.WaitForExit();
        if (build.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"Building the CLI failed with exit code {build.ExitCode}: {stdout}{stderr}");
        }

        string fileName = "Trysac.UnityBuildReportAnalyzer" + (OperatingSystem.IsWindows() ? ".exe" : string.Empty);
        string? cliPath = Directory
            .GetFiles(artifactsPath, fileName, SearchOption.AllDirectories)
            .FirstOrDefault();
        if (cliPath is null)
        {
            throw new InvalidOperationException($"The CLI executable '{fileName}' was not found under {artifactsPath}.");
        }

        return cliPath;
    }

    private static string GetFixturePath()
    {
        string fixturePath = Path.Combine(AppContext.BaseDirectory, "fixtures", "build-report.log");
        if (!File.Exists(fixturePath))
        {
            throw new FileNotFoundException($"Fixture not found at {fixturePath}");
        }
        return fixturePath;
    }

    private static string GetRepositoryRoot([CallerFilePath] string sourceFile = "")
    {
        string? directory = Path.GetDirectoryName(sourceFile);
        while (!string.IsNullOrEmpty(directory))
        {
            if (File.Exists(Path.Combine(directory, "src", "Library.csproj")))
            {
                return directory;
            }
            directory = Path.GetDirectoryName(directory);
        }

        throw new InvalidOperationException($"The repository root was not found starting from '{sourceFile}'.");
    }
}

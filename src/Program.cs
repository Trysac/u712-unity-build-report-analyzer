using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Trysac.UnityBuildReportAnalyzer;

/// <summary>
/// Command-line entry point for the Unity build report analyzer.
/// </summary>
public static class Program
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>
    /// Application entry point.
    /// </summary>
    /// <param name="args">Command-line arguments: &lt;log-file&gt; [--top N] [--format text|json] [--max-total SIZE].</param>
    /// <returns>Exit code: 0 success, 1 budget exceeded, 2 error (missing file/report/args).</returns>
    public static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.Error.WriteLine("Usage: unity-build-report <log-file> [--top N] [--format text|json] [--max-total SIZE]");
            return 2;
        }

        string logPath = args[0];
        int top = 0;
        string format = "text";
        string? maxTotalString = null;

        for (int i = 1; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--top":
                    if (i + 1 >= args.Length || !int.TryParse(args[++i], NumberStyles.None, CultureInfo.InvariantCulture, out top))
                    {
                        Console.Error.WriteLine("Invalid value for --top.");
                        return 2;
                    }
                    break;
                case "--format":
                    if (i + 1 >= args.Length)
                    {
                        Console.Error.WriteLine("Missing value for --format.");
                        return 2;
                    }
                    format = args[++i].ToLowerInvariant();
                    if (format != "text" && format != "json")
                    {
                        Console.Error.WriteLine("Format must be 'text' or 'json'.");
                        return 2;
                    }
                    break;
                case "--max-total":
                    if (i + 1 >= args.Length)
                    {
                        Console.Error.WriteLine("Missing value for --max-total.");
                        return 2;
                    }
                    maxTotalString = args[++i];
                    break;
                default:
                    Console.Error.WriteLine($"Unknown option: {args[i]}");
                    return 2;
            }
        }

        if (Directory.Exists(logPath))
        {
            Console.Error.WriteLine($"Not a log file but a folder: {logPath}");
            return 2;
        }

        try
        {
            string logContent = File.ReadAllText(logPath);
            BuildReport report = BuildReportParser.Parse(logContent);

            if (maxTotalString is not null)
            {
                long maxTotalBytes = ParseSize(maxTotalString);
                if (report.TotalSizeBytes > maxTotalBytes)
                {
                    string totalFormatted = FormatBytes(report.TotalSizeBytes);
                    string maxFormatted = FormatBytes(maxTotalBytes);
                    Console.Error.WriteLine($"total size {totalFormatted} exceeds the limit {maxFormatted}");
                    return 1;
                }
            }

            if (format == "json")
            {
                var assets = top > 0 ? report.BySize(top) : report.BySize(0);
                var output = new
                {
                    totalSizeBytes = report.TotalSizeBytes,
                    assets = assets.Select(a => new
                    {
                        path = a.Path,
                        sizeBytes = a.SizeBytes,
                        percent = a.Percent
                    })
                };
                string json = JsonSerializer.Serialize(output, JsonOptions);
                Console.WriteLine(json);
            }
            else
            {
                var assets = top > 0 ? report.BySize(top) : report.BySize(0);
                foreach (var asset in assets)
                {
                    Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{FormatBytes(asset.SizeBytes),12}  {asset.Percent,5:F1}%  {asset.Path}"));
                }
                Console.WriteLine($"Total: {FormatBytes(report.TotalSizeBytes)}");
            }

            return 0;
        }
        catch (FileNotFoundException)
        {
            Console.Error.WriteLine($"File not found: {logPath}");
            return 2;
        }
        catch (DirectoryNotFoundException)
        {
            Console.Error.WriteLine($"Directory not found: {logPath}");
            return 2;
        }
        catch (IOException ex)
        {
            Console.Error.WriteLine($"Error reading file: {ex.Message}");
            return 2;
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.Error.WriteLine($"Error reading file: {ex.Message}");
            return 2;
        }
        catch (BuildReportException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }
    }

    private static long ParseSize(string sizeString)
    {
        Match match = Regex.Match(sizeString.Trim(), @"^(?<num>\d+(?:\.\d+)?)\s*(?<unit>kb|mb|gb)?$", RegexOptions.IgnoreCase);
        if (!match.Success)
        {
            throw new ArgumentException($"Invalid size format: {sizeString}");
        }

        double number = double.Parse(match.Groups["num"].Value, CultureInfo.InvariantCulture);
        string unit = match.Groups["unit"].Value.ToLowerInvariant();
        long multiplier = unit switch
        {
            "kb" => 1024L,
            "mb" => 1024L * 1024,
            "gb" => 1024L * 1024 * 1024,
            "" => 1L,
            _ => throw new ArgumentException($"Unsupported unit: {unit}")
        };
        return (long)Math.Round(number * multiplier);
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes >= 1024L * 1024 * 1024)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{bytes / (1024.0 * 1024 * 1024):F1} gb");
        }
        if (bytes >= 1024L * 1024)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{bytes / (1024.0 * 1024):F1} mb");
        }
        if (bytes >= 1024L)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{bytes / 1024.0:F1} kb");
        }
        return string.Create(CultureInfo.InvariantCulture, $"{bytes} b");
    }
}

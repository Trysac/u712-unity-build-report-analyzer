using System.Globalization;
using System.Text.RegularExpressions;

namespace Trysac.UnityBuildReportAnalyzer;

/// <summary>
/// Parses build report sections from Unity editor logs.
/// </summary>
public static class BuildReportParser
{
    private static readonly string[] LineSeparators = { "\r\n", "\r", "\n" };

    private static readonly Regex HeaderLineRegex = new(
        @"^\s*[-=\s]*Build Report[-=\s]*$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex SeparatorLineRegex = new(
        @"^\s*-{5,}\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex AssetLineRegex = new(
        @"^\s*(?<size>\d+(?:\.\d+)?)\s*(?<unit>kb|mb|gb)\s+(?<percent>\d+(?:\.\d+)?)\s*%\s+(?<path>.+?)\s*$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// Parses the last <c>Build Report</c> section from the provided editor log text.
    /// </summary>
    /// <param name="text">The full editor log text.</param>
    /// <returns>A <see cref="BuildReport"/> containing the parsed assets.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
    /// <exception cref="BuildReportException">No build report section was found.</exception>
    public static BuildReport Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        string[] lines = text.Split(LineSeparators, StringSplitOptions.None);
        int reportStart = -1;

        // Find the last header line of a "Build Report" section (optionally surrounded by dashes).
        for (int i = lines.Length - 1; i >= 0; i--)
        {
            if (HeaderLineRegex.IsMatch(lines[i]))
            {
                reportStart = i;
                break;
            }
        }

        if (reportStart < 0)
        {
            throw BuildReportException.NoBuildReport();
        }

        List<BuildAsset> assets = new();
        for (int i = reportStart + 1; i < lines.Length; i++)
        {
            Match match = AssetLineRegex.Match(lines[i]);
            if (match.Success)
            {
                double size = double.Parse(match.Groups["size"].Value, CultureInfo.InvariantCulture);
                string unit = match.Groups["unit"].Value.ToLowerInvariant();
                long multiplier = unit switch
                {
                    "kb" => 1024L,
                    "mb" => 1024L * 1024,
                    "gb" => 1024L * 1024 * 1024,
                    _ => throw new BuildReportException($"unsupported unit '{unit}'", "INVALID_UNIT")
                };
                long sizeBytes = (long)Math.Round(size * multiplier);
                double percent = double.Parse(match.Groups["percent"].Value, CultureInfo.InvariantCulture);
                string path = match.Groups["path"].Value.Trim();

                assets.Add(new BuildAsset(path, sizeBytes, percent));
            }
            else if (assets.Count > 0 && SeparatorLineRegex.IsMatch(lines[i]))
            {
                // Unity closes the section with a line of dashes; what follows is not part of it.
                break;
            }
        }

        return new BuildReport(assets);
    }
}

namespace Trysac.UnityBuildReportAnalyzer;

/// <summary>
/// Represents the difference status of an asset between two build reports.
/// </summary>
public enum DiffStatus
{
    /// <summary>The asset is not present in the before report.</summary>
    Added,

    /// <summary>The asset is not present in the after report.</summary>
    Removed,

    /// <summary>The asset size increased.</summary>
    Grown,

    /// <summary>The asset size decreased.</summary>
    Shrunk
}

/// <summary>
/// Represents a single diff entry between two builds.
/// </summary>
public sealed class BuildDiffEntry
{
    /// <summary>Gets the asset path.</summary>
    public string Path { get; }

    /// <summary>Gets the diff status.</summary>
    public DiffStatus Status { get; }

    /// <summary>Gets the difference in bytes (positive for added/grown, negative for removed/shrunk).</summary>
    public long DifferenceBytes { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="BuildDiffEntry"/> class.
    /// </summary>
    /// <param name="path">The asset path.</param>
    /// <param name="status">The diff status.</param>
    /// <param name="differenceBytes">The difference in bytes.</param>
    public BuildDiffEntry(string path, DiffStatus status, long differenceBytes)
    {
        Path = path;
        Status = status;
        DifferenceBytes = differenceBytes;
    }

    /// <inheritdoc/>
    public override string ToString() => $"{Status}: {Path} ({DifferenceBytes} bytes)";
}

/// <summary>
/// Compares two build reports and produces a list of differences.
/// </summary>
public static class BuildDiff
{
    /// <summary>
    /// Compares <paramref name="before"/> and <paramref name="after"/> reports.
    /// Assets that exist in both with identical size are omitted.
    /// </summary>
    /// <param name="before">The earlier report.</param>
    /// <param name="after">The later report.</param>
    /// <returns>A list of <see cref="BuildDiffEntry"/> objects, one for each difference.</returns>
    /// <exception cref="ArgumentNullException">Either argument is null.</exception>
    public static IReadOnlyList<BuildDiffEntry> Compare(BuildReport before, BuildReport after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);

        Dictionary<string, long> beforeByPath = SizeByPath(before);
        Dictionary<string, long> afterByPath = SizeByPath(after);

        List<BuildDiffEntry> entries = new();

        foreach (string path in afterByPath.Keys)
        {
            if (!beforeByPath.TryGetValue(path, out long beforeSize))
            {
                entries.Add(new BuildDiffEntry(path, DiffStatus.Added, afterByPath[path]));
            }
            else
            {
                long diff = afterByPath[path] - beforeSize;
                if (diff > 0)
                {
                    entries.Add(new BuildDiffEntry(path, DiffStatus.Grown, diff));
                }
                else if (diff < 0)
                {
                    entries.Add(new BuildDiffEntry(path, DiffStatus.Shrunk, diff));
                }
                // equal: skip
            }
        }

        foreach (string path in beforeByPath.Keys)
        {
            if (!afterByPath.ContainsKey(path))
            {
                entries.Add(new BuildDiffEntry(path, DiffStatus.Removed, -beforeByPath[path]));
            }
        }

        return entries
            .OrderBy(e => e.Path, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// Adds up the sizes per path, because a report can list the same path more than once.
    /// </summary>
    private static Dictionary<string, long> SizeByPath(BuildReport report) =>
        report.Assets
            .GroupBy(a => a.Path, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Sum(a => a.SizeBytes), StringComparer.Ordinal);
}

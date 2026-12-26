using System.Collections.ObjectModel;

namespace Trysac.UnityBuildReportAnalyzer;

/// <summary>
/// Represents a parsed build report with its assets.
/// </summary>
public sealed class BuildReport
{
    private readonly IReadOnlyList<BuildAsset> _assets;

    /// <summary>
    /// Gets the assets in the report in the order they were parsed.
    /// </summary>
    public IReadOnlyList<BuildAsset> Assets => _assets;

    /// <summary>
    /// Gets the total size of all assets, summing their reported sizes (approximate due to rounding in the log).
    /// </summary>
    public long TotalSizeBytes { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="BuildReport"/> class.
    /// </summary>
    /// <param name="assets">The assets in the report.</param>
    public BuildReport(IEnumerable<BuildAsset> assets)
    {
        ArgumentNullException.ThrowIfNull(assets);
        _assets = new ReadOnlyCollection<BuildAsset>(assets.ToList());
        TotalSizeBytes = _assets.Sum(a => a.SizeBytes);
    }

    /// <summary>
    /// Returns the top <paramref name="top"/> assets ordered by size descending, then by path ascending.
    /// If <paramref name="top"/> is 0 or negative, all assets are returned in that order.
    /// </summary>
    /// <param name="top">The number of assets to return, or 0 for all.</param>
    /// <returns>An ordered list of assets.</returns>
    public IReadOnlyList<BuildAsset> BySize(int top)
    {
        IOrderedEnumerable<BuildAsset> ordered = _assets
            .OrderByDescending(a => a.SizeBytes)
            .ThenBy(a => a.Path, StringComparer.Ordinal);

        if (top > 0)
        {
            return ordered.Take(top).ToList();
        }
        return ordered.ToList();
    }

    /// <summary>
    /// Groups assets by their lower-case file extension. Assets without an extension are grouped under <c>(none)</c>.
    /// Within each group, assets are ordered by size descending, then by path ascending.
    /// </summary>
    /// <returns>A dictionary mapping extension to the ordered asset list.</returns>
    public IReadOnlyDictionary<string, IReadOnlyList<BuildAsset>> ByType()
    {
        return _assets
            .GroupBy(GetExtension)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<BuildAsset>)g
                    .OrderByDescending(a => a.SizeBytes)
                    .ThenBy(a => a.Path, StringComparer.Ordinal)
                    .ToList(),
                StringComparer.Ordinal);
    }

    private static string GetExtension(BuildAsset asset)
    {
        string name = asset.Path[(asset.Path.LastIndexOf('/') + 1)..];
        int lastDot = name.LastIndexOf('.');
        if (lastDot < 0 || lastDot == name.Length - 1)
        {
            return "(none)";
        }
        return name[(lastDot + 1)..].ToLowerInvariant();
    }
}

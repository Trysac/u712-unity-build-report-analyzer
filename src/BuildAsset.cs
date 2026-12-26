using System.Globalization;

namespace Trysac.UnityBuildReportAnalyzer;

/// <summary>
/// Represents a single asset entry from a Unity build report.
/// </summary>
public sealed class BuildAsset
{
    /// <summary>
    /// Gets the asset path as it appears in the log.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// Gets the uncompressed size of the asset in bytes.
    /// </summary>
    public long SizeBytes { get; }

    /// <summary>
    /// Gets the percentage of the total build size (e.g., 12.0 for 12%).
    /// </summary>
    public double Percent { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="BuildAsset"/> class.
    /// </summary>
    /// <param name="path">The asset path.</param>
    /// <param name="sizeBytes">The size in bytes.</param>
    /// <param name="percent">The percentage.</param>
    public BuildAsset(string path, long sizeBytes, double percent)
    {
        Path = path ?? throw new ArgumentNullException(nameof(path));
        SizeBytes = sizeBytes;
        Percent = percent;
    }

    /// <inheritdoc/>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Path} ({SizeBytes} bytes, {Percent}%)");
}
